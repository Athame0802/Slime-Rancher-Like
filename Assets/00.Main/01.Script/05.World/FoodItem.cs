using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public class FoodItem : MonoBehaviour, IFieldItem
    {
        static readonly HashSet<FoodItem> Available = new HashSet<FoodItem>();
        [SerializeField] ItemId id = ItemId.Carrot;
        Rigidbody physicsBody;
        BoxCollider shape;
        internal const float UprootHoldSeconds = 0.52f;
        const float CarrotSoilDepth = 0.385f;
        const float CarrotExtractionSeconds = 0.12f;
        internal enum Attachment { Soil, Branch, Stump }
        bool pulling, reserved, tugging, growing, uprootedByPlayer;
        bool looseFromInventory;
        internal bool IncludeInSave => looseFromInventory && !reserved && !IsAtSource;
        byte impactContacts;
        Attachment attachment;
        Vector3 growthAnchor, growthPivot;
        float growthStartsAt, growthDuration, autoDropAt, expiresAt, extractionLift;
        Transform visual;
        float tugTime, wobble, popEndsAt, extractionEndsAt;
        SlimeAgent forager;
        Vector3 hand, biteStart, extractionStart;
        float pullSpeed;
        Vector3 restScale;
        bool swimming;
        Vector3 swimOrigin;
        Vector2 swimRadii;
        float swimPhase, swimSpeed;
        WildAnimalRoam roaming;

        public Vector3 PickupCenter => transform.TransformPoint(shape.center);
        float collectAfter;
        internal const float WildDelay = 150f, WildGrowth = 80f;
        string sourceKey;
        float youngUntil;
        internal void TrackSource(string key, float age)
        {
            sourceKey = key;
            restScale = transform.localScale;
            if (!IsPlanted && age < WildGrowth)
            {
                youngUntil = Time.time + WildGrowth - age;
                UpdateYoung();
            }
        }

        void UpdateYoung()
        {
            float t = 1f - (youngUntil - Time.time) / WildGrowth;
            transform.localScale = restScale * Mathf.SmoothStep(.36f, 1f, t);
            if (t >= 1f) youngUntil = 0f;
        }

        void LeaveSource()
        {
            if (sourceKey == null || !GameManager.Instance) return;
            GameManager.Instance.WildStarts[sourceKey] = GameManager.Instance.WorldSeconds + WildDelay;
            sourceKey = null;
        }

        public bool CanCollect => youngUntil <= 0 && isActiveAndEnabled && !growing && !reserved && Time.time >= collectAfter;
        internal bool IsPlanted { get; private set; }
        internal ItemId CapturableAnimal => roaming == null || !CanCollect ? ItemId.None : id switch
        {
            ItemId.StonebackQuailMeat => ItemId.LiveStonebackQuail,
            ItemId.ReedDuckMeat => ItemId.LiveReedDuck,
            _ => ItemId.None
        };

        internal bool Capture(PlayerController player)
        {
            var animal = CapturableAnimal;
            if (animal == ItemId.None || !player.Inventory.Add(new ItemStack(animal, 1))) return false;
            reserved = true;
            player.Tutorials.CompleteCapture();
            GameManager.Instance?.Audio.Play(GameSound.AnimalCapture, .72f);
            Destroy(gameObject);
            return true;
        }

        internal bool IsAtSource => IsPlanted || swimming || roaming != null;
        internal bool IsClearingSoil => extractionEndsAt > 0f;

        internal static float PlantDepth(ItemId item) => item switch
        {
            ItemId.Carrot => CarrotSoilDepth,
            ItemId.Turnip => 0.078f,
            ItemId.AshRoot => 0.19f,
            _ => 0.06f
        };

        internal void Grow(Vector3 anchor, Quaternion rotation, Attachment mount, float start, float duration,
            float ripeSeconds)
        {
            attachment = mount;
            growthAnchor = anchor;
            growthPivot = mount switch
            {
                Attachment.Soil => Vector3.up * PlantDepth(id),
                Attachment.Branch => Vector3.up * (shape.center.y + shape.size.y * .5f - .025f),
                _ => Vector3.up * (shape.center.y - shape.size.y * .5f)
            };
            transform.rotation = rotation;
            growthStartsAt = start;
            growthDuration = Mathf.Max(.01f, duration);
            autoDropAt = start + growthDuration + ripeSeconds;
            IsPlanted = growing = true;
            HoldInPlace();
            shape.enabled = false;
            AdvanceGrowth(Time.time);
        }

        void HoldInPlace()
        {
            physicsBody.collisionDetectionMode = CollisionDetectionMode.Discrete;
            physicsBody.isKinematic = true;
        }

        void AdvanceGrowth(float now)
        {
            float t = Mathf.Clamp01((now - growthStartsAt) / growthDuration);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            float size = Mathf.Lerp(.10f, 1f, eased);
            float rise = attachment == Attachment.Soil ? (id == ItemId.Carrot ? .09f : .15f) * (1f - eased) : 0f;
            transform.position = growthAnchor - transform.rotation * (growthPivot * size) - Vector3.up * rise;
            if (visual != null) visual.localScale = Vector3.one * size;
            if (t < 1f) return;
            growing = false;
            if (attachment == Attachment.Soil)
            {
                if (id == ItemId.Carrot)
                {
                    shape.center = new Vector3(0f, .555f, 0f);
                    shape.size = new Vector3(.35f, .36f, .30f);
                }
                else
                {
                    float bottom = Mathf.Max(growthPivot.y + .01f, shape.center.y - shape.size.y * .5f);
                    float top = Mathf.Max(bottom + .10f, shape.center.y + shape.size.y * .5f);
                    shape.center = new Vector3(shape.center.x, (top + bottom) * .5f, shape.center.z);
                    shape.size = new Vector3(shape.size.x, top - bottom, shape.size.z);
                }
            }
            shape.enabled = true;
        }

        internal void SwimAt(Vector3 center, Vector2 radii, float phase)
        {
            swimming = true;
            swimOrigin = center;
            swimRadii = radii;
            swimPhase = phase;
            swimSpeed = 1.2f / Mathf.Max(.7f, radii.magnitude);
            if (visual != null)
            {
                visual.localRotation = id == ItemId.MoonScaleCrucian
                    ? Quaternion.identity : Quaternion.Euler(0f, id == ItemId.GlassLoach ? 90f : -90f, 0f);
                FitLooseCollider();
            }
            HoldInPlace();
            SwimPose(out Vector3 position, out Quaternion rotation);
            transform.SetPositionAndRotation(position, rotation);
        }

        void SwimPose(out Vector3 position, out Quaternion rotation)
        {
            float wag = Mathf.Sin(swimPhase * 16f);
            position = swimOrigin + new Vector3(Mathf.Cos(swimPhase) * swimRadii.x,
                Mathf.Sin(swimPhase * 2f) * .027f, Mathf.Sin(swimPhase) * swimRadii.y);
            Vector3 forward = new Vector3(-Mathf.Sin(swimPhase) * swimRadii.x, 0f,
                Mathf.Cos(swimPhase) * swimRadii.y);
            rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(0f, wag * 13f, wag * 7f);
        }

        internal void Roam(WildAnimalRoam animal)
        {
            roaming = animal;
            HoldInPlace();
        }

        void ReleaseAnimal()
        {
            LeaveSource();
            if (roaming != null)
            {
                if (visual != null)
                {
                    visual.gameObject.SetActive(false);
                    Destroy(visual.gameObject);
                }
                visual = MakeVisual(transform, id);
                FitLooseCollider();
            }
            roaming = null;
            swimming = false;
            MakeDynamic();
        }

        void ReleasePlant(bool byPlayer)
        {
            LeaveSource();
            IsPlanted = false;
            uprootedByPlayer = byPlayer;
            expiresAt = Time.time + WildDelay;
            tugTime = wobble = 0f;
            tugging = false;
            if (visual != null) visual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            FitLooseCollider();
            if (byPlayer)
                GameManager.PlayWorldSound(attachment == Attachment.Soil ? GameSound.HarvestRoot : GameSound.HarvestBranch,
                    growthAnchor, .75f);
            if (attachment == Attachment.Soil)
            {
                // Clear buried roots before activating their full collider.
                extractionStart = transform.position;
                extractionLift = growthPivot.y + .025f;
                extractionEndsAt = Time.time + CarrotExtractionSeconds;
                if (byPlayer)
                {
                    var dirt = ConstructionDust.Create(transform.parent);
                    ConstructionDust.Emit(dirt, growthAnchor, .13f);
                    Destroy(dirt.gameObject, ConstructionDust.Lifetime);
                }
                return;
            }

            MakeDynamic();
            if (attachment == Attachment.Stump)
                physicsBody.linearVelocity = SlimeNavigation.Flat(transform.forward).normalized * 1.1f + Vector3.up * .32f;
        }

        void MakeDynamic()
        {
            physicsBody.isKinematic = false;
            physicsBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        void FitLooseCollider()
        {
            if (id == ItemId.Carrot)
            {
                shape.center = new Vector3(0f, 0.35f, 0f);
                shape.size = new Vector3(0.31f, 0.70f, 0.29f);
                return;
            }
            if (visual == null) return;
            bool initialized = false;
            Bounds whole = default;
            foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>())
            {
                var bounds = renderer.localBounds;
                Matrix4x4 basis = transform.worldToLocalMatrix * renderer.localToWorldMatrix;
                Vector3 width = basis.MultiplyVector(Vector3.right * bounds.size.x);
                Vector3 height = basis.MultiplyVector(Vector3.up * bounds.size.y);
                Vector3 depth = basis.MultiplyVector(Vector3.forward * bounds.size.z);
                var part = new Bounds(basis.MultiplyPoint3x4(bounds.center),
                    Absolute(width) + Absolute(height) + Absolute(depth));
                if (initialized) whole.Encapsulate(part);
                else whole = part;
                initialized = true;
            }
            if (!initialized) return;
            shape.center = whole.center;
            shape.size = Vector3.Max(whole.size, Vector3.one * .08f);
        }

        static Vector3 Absolute(Vector3 value) =>
            new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));

        void PopFromGround()
        {
            MakeDynamic();
            Vector3 away = pulling ? SlimeNavigation.Flat(hand - PickupCenter).normalized : transform.forward;
            physicsBody.linearVelocity = Vector3.up * (pulling ? 3.05f : 1.75f) + away * .8f;
            popEndsAt = Time.time + .09f;
        }

        public bool IsLaunched { get; private set; }
        internal bool LaunchedByPlayer { get; set; }
        public ItemStack GetItem() => new ItemStack(id, 1) { playerHarvested = uprootedByPlayer };
        internal bool IsAvailableTo(SlimeAgent slime) => CanCollect && !IsPlanted && !uprootedByPlayer &&
            !pulling && extractionEndsAt == 0f && Time.time >= popEndsAt &&
            (forager == null || forager == slime);
        internal void Claim(SlimeAgent slime) => forager = slime;
        internal void ReleaseClaim(SlimeAgent slime)
        {
            if (forager == slime) forager = null;
        }

        protected void Awake()
        {
            shape = GetComponent<BoxCollider>();
            physicsBody = GetComponent<Rigidbody>();
            physicsBody.mass = 0.25f;
            physicsBody.constraints = RigidbodyConstraints.FreezeRotation;
            physicsBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            physicsBody.interpolation = RigidbodyInterpolation.Interpolate;
            // Baked-in scene carrots still have their original mesh children.
            if (transform.childCount != 0)
            {
                foreach (Transform child in transform)
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
                visual = MakeVisual(transform, id);
                FitLooseCollider();
            }
            restScale = transform.localScale;
        }

        protected void OnEnable() => Available.Add(this);
        protected void OnDisable() => Available.Remove(this);

        internal static FoodItem FindNearest(SlimeAgent slime, float range, HashSet<FoodItem> excluded)
        {
            FoodItem nearest = null;
            float nearestDistance = range * range;
            foreach (var food in Available)
            {
                if (!food.IsAvailableTo(slime) || excluded.Contains(food)) continue;
                float distance = (food.PickupCenter - slime.PickupCenter).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                if (slime.AvoidFactory && GameManager.IsInsideFactory(food.PickupCenter)) continue;
                nearestDistance = distance;
                nearest = food;
            }
            return nearest;
        }

        public bool PullTowards(Vector3 target, float speed)
        {
            if (!CanCollect) return false;
            hand = target;
            pullSpeed = speed;

            if (swimming || roaming != null) ReleaseAnimal();

            if (IsPlanted)
            {
                tugging = true;
                tugTime += Mathf.Min(.08f, Time.deltaTime);
                if (tugTime < UprootHoldSeconds) return false;
                ReleasePlant(true);
            }

            IsLaunched = false;
            pulling = true;
            return extractionEndsAt == 0f && Time.time >= popEndsAt && (PickupCenter - hand).sqrMagnitude <= 0.25f;
        }

        public void CancelPull()
        {
            pulling = tugging = false;
            tugTime = 0f;
        }

        public void Reject(Vector3 velocity)
        {
            CancelPull();
            if (IsPlanted || reserved || physicsBody.isKinematic) return;
            IsLaunched = false;
            physicsBody.linearVelocity = velocity;
            collectAfter = Time.time + .35f;
        }

        protected void Update()
        {
            if (youngUntil > 0) UpdateYoung();
            if (growing) AdvanceGrowth(Time.time);
            if (IsPlanted && !growing && Time.time >= autoDropAt && !tugging) ReleasePlant(false);
            if (!reserved && expiresAt > 0f && Time.time >= expiresAt && !pulling) Destroy(gameObject);
        }

        protected void LateUpdate()
        {
            if (!IsPlanted || growing || visual == null) return;
            float strength = tugging ? Mathf.Clamp01(tugTime / UprootHoldSeconds) : 0f;
            wobble = Mathf.MoveTowards(wobble, strength, Time.deltaTime * (tugging ? 9f : 6f));
            if (wobble == 0f && visual.localRotation == Quaternion.identity) return;
            TugPose(wobble, out Vector3 lift, out Quaternion rotation);
            Vector3 pivotOffset = growthPivot - rotation * growthPivot;
            visual.SetLocalPositionAndRotation(pivotOffset + (attachment == Attachment.Soil ? lift : Vector3.zero), rotation);
        }

        internal static void TugPose(float strength, out Vector3 lift, out Quaternion rotation)
        {
            float phase = Time.time * (26f + strength * 12f);
            float swing = strength * (4.5f + strength * 12f);
            lift = Vector3.up * (0.047f * strength);
            rotation = Quaternion.Euler(Mathf.Sin(phase * 0.81f) * swing * 0.63f, 0f, Mathf.Sin(phase) * swing);
        }

        protected void FixedUpdate()
        {
            if (swimming)
            {
                swimPhase += Time.fixedDeltaTime * swimSpeed;
                SwimPose(out Vector3 position, out Quaternion rotation);
                physicsBody.MovePosition(position);
                physicsBody.MoveRotation(rotation);
                return;
            }
            if (roaming != null)
            {
                roaming.Advance(Time.fixedDeltaTime, out Vector3 position, out Quaternion rotation);
                physicsBody.MovePosition(position);
                physicsBody.MoveRotation(rotation);
                return;
            }
            if (extractionEndsAt != 0f)
            {
                float t = Mathf.Clamp01(1f - (extractionEndsAt - Time.time) / CarrotExtractionSeconds);
                float lift = extractionLift * t * (2f - t);
                transform.position = extractionStart + Vector3.up * lift;
                if (t < 1f) return;
                extractionEndsAt = 0f;
                PopFromGround();
            }
            if (pulling && Time.time >= popEndsAt)
            {
                Vector3 delta = hand - PickupCenter;
                Vector3 desired = Vector3.ClampMagnitude(delta / Time.fixedDeltaTime, pullSpeed);
                physicsBody.linearVelocity = Vector3.MoveTowards(physicsBody.linearVelocity, desired, 45f * Time.fixedDeltaTime);
            }
            if (!reserved && transform.position.y < -20f) Destroy(gameObject);
        }

        public void Launch(Vector3 velocity)
        {
            IsLaunched = velocity.sqrMagnitude > 0.01f;
            impactContacts = 0;
            physicsBody.linearVelocity = velocity;
        }

        protected void OnCollisionEnter(Collision collision)
        {
            if (collision.collider.GetComponentInParent<StockPoint>() is StockPoint point && point.TryReceive(this)) return;
            if (collision.collider.TryGetComponent(out SlimeAgent slime) && TryFeed(slime)) return;
            if (IsLaunched && !reserved) GameAudio.PlayThrownImpact(collision, false, ref impactContacts);
        }

        public bool TryFeed(SlimeAgent slime) => TryFeed(slime, null);

        internal bool TryFeed(SlimeAgent slime, SupplyDepot source)
        {
            if (slime == null || !IsAvailableTo(slime) || !slime.StartMeal(this, source)) return false;
            if (swimming || roaming != null) ReleaseAnimal();
            reserved = true;
            biteStart = transform.position;
            shape.enabled = false;
            if (!physicsBody.isKinematic) physicsBody.linearVelocity = Vector3.zero;
            physicsBody.collisionDetectionMode = CollisionDetectionMode.Discrete;
            physicsBody.isKinematic = true;
            return true;
        }

        internal void ShowBite(Vector3 mouth, Quaternion facing, float progress)
        {
            float reach = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress * 3.5f));
            transform.position = Vector3.Lerp(biteStart, mouth - Vector3.up * 0.04f, reach);
            transform.rotation = facing * Quaternion.Euler(-62f, 0f, 13f);
            float bites = Mathf.Floor(Mathf.Clamp01(progress) * 4f) / 4f;
            transform.localScale = restScale * Mathf.Max(0.08f, 1f - bites);
        }

        internal void FinishMeal() => Destroy(gameObject);

        internal void ReturnToField()
        {
            if (!reserved) return;
            reserved = false;
            transform.localScale = restScale;
            shape.enabled = true;
            physicsBody.isKinematic = false;
            physicsBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        public static FoodItem Create(Vector3 position, ItemId id) => Create(position, id, null);

        internal static FoodItem Create(Vector3 position, ItemStack stack)
        {
            var food = Create(position, stack.id);
            food.uprootedByPlayer = stack.playerHarvested;
            food.looseFromInventory = true;
            return food;
        }

        internal static FoodItem Create(Vector3 position, ItemId id, string liveModel)
        {
            var go = new GameObject(ItemCatalog.DisplayName(id));
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(0.28f, 0.5f, 0.28f);
            box.center = new Vector3(0f, 0.25f, 0f);
            FoodItem item = id == ItemId.Carrot ? go.AddComponent<CarrotItem>() : go.AddComponent<FoodItem>();
            item.id = id;
            item.visual = liveModel == null ? MakeVisual(go.transform, id) : WorkshopAssets.Place(liveModel, go.transform);
            item.FitLooseCollider();
            return item;
        }

        internal static Transform MakeVisual(Transform parent, ItemId id) =>
            WorkshopAssets.Place(id.ToString(), parent);
    }
}
