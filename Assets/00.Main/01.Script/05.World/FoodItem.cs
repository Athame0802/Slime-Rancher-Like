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
        bool pulling, reserved, tugging;
        Transform visual;
        float tugTime, wobble, popEndsAt, extractionEndsAt;
        SlimeAgent forager;
        Vector3 hand, biteStart, extractionStart;
        float pullSpeed;
        Vector3 restScale;

        public Vector3 PickupCenter => transform.TransformPoint(shape.center);
        public bool CanCollect => isActiveAndEnabled && !reserved;
        internal bool IsPlanted { get; private set; }
        internal static float PlantDepth(ItemId item) => item == ItemId.Carrot ? CarrotSoilDepth : 0.078f;

        internal void Plant(Vector3 position)
        {
            IsPlanted = true;
            physicsBody.collisionDetectionMode = CollisionDetectionMode.Discrete;
            physicsBody.isKinematic = true;
            transform.position = position;
            if (id == ItemId.Carrot)
            {
                shape.center = new Vector3(0f, 0.555f, 0f);
                shape.size = new Vector3(0.35f, 0.36f, 0.30f);
            }
            tugTime = wobble = 0f;
            tugging = false;
        }

        void ReleasePlant()
        {
            IsPlanted = false;
            tugTime = wobble = 0f;
            tugging = false;
            if (visual != null) visual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        void FitLooseCarrotCollider()
        {
            if (id != ItemId.Carrot) return;
            shape.center = new Vector3(0f, 0.35f, 0f);
            shape.size = new Vector3(0.31f, 0.70f, 0.29f);
        }

        void PopFromGround()
        {
            FitLooseCarrotCollider();
            physicsBody.isKinematic = false;
            physicsBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Vector3 towardHand = SlimeNavigation.Flat(hand - PickupCenter).normalized;
            physicsBody.linearVelocity = Vector3.up * 3.05f + towardHand * 0.8f;
            popEndsAt = Time.time + 0.09f;
        }

        public bool IsLaunched { get; private set; }
        public ItemStack GetItem() => new ItemStack(id, 1);
        internal bool IsAvailableTo(SlimeAgent slime) => CanCollect && !pulling && !tugging && extractionEndsAt == 0f &&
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
                FitLooseCarrotCollider();
                foreach (Transform child in transform)
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
                visual = MakeVisual(transform, id);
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

            if (IsPlanted)
            {
                tugging = true;
                tugTime += Mathf.Min(0.08f, Time.deltaTime);
                if (tugTime < UprootHoldSeconds) return false;

                Vector3 surface = transform.position + Vector3.up * PlantDepth(id);
                ReleasePlant();
                if (id == ItemId.Carrot)
                {
                    // Move the buried root clear of the ground before enabling its full-size collider.
                    extractionStart = transform.position;
                    extractionEndsAt = Time.time + CarrotExtractionSeconds;
                }
                else
                {
                    transform.position += Vector3.up * 0.075f;
                    PopFromGround();
                }
                var dirt = ConstructionDust.Create(transform.parent);
                ConstructionDust.Emit(dirt, surface, 0.13f);
                Destroy(dirt.gameObject, ConstructionDust.Lifetime);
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
        }

        protected void LateUpdate()
        {
            if (!IsPlanted || visual == null) return;
            float strength = tugging ? Mathf.Clamp01(tugTime / UprootHoldSeconds) : 0f;
            wobble = Mathf.MoveTowards(wobble, strength, Time.deltaTime * (tugging ? 9f : 6f));
            TugPose(wobble, out Vector3 lift, out Quaternion rotation);
            visual.SetLocalPositionAndRotation(lift, rotation);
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
            if (extractionEndsAt != 0f)
            {
                float t = Mathf.Clamp01(1f - (extractionEndsAt - Time.time) / CarrotExtractionSeconds);
                float lift = (CarrotSoilDepth + 0.018f) * t * (2f - t);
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
            physicsBody.linearVelocity = velocity;
        }

        protected void OnCollisionEnter(Collision collision)
        {
            if (collision.collider.GetComponentInParent<StockPoint>() is StockPoint point && point.TryReceive(this)) return;
            if (collision.collider.TryGetComponent(out SlimeAgent slime)) TryFeed(slime);
        }

        public bool TryFeed(SlimeAgent slime) => TryFeed(slime, null);

        internal bool TryFeed(SlimeAgent slime, SupplyDepot source)
        {
            if (slime == null || !IsAvailableTo(slime) || !slime.StartMeal(this, source)) return false;
            if (IsPlanted)
            {
                ReleasePlant();
                FitLooseCarrotCollider();
                if (id == ItemId.Carrot) transform.position += Vector3.up * CarrotSoilDepth;
            }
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

        public static FoodItem Create(Vector3 position, ItemId id)
        {
            var go = new GameObject(ItemCatalog.DisplayName(id));
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(0.28f, 0.5f, 0.28f);
            box.center = new Vector3(0f, 0.25f, 0f);
            FoodItem item = id == ItemId.Carrot ? go.AddComponent<CarrotItem>() : go.AddComponent<FoodItem>();
            item.id = id;
            item.FitLooseCarrotCollider();
            item.visual = MakeVisual(go.transform, id);
            return item;
        }

        internal static Transform MakeVisual(Transform parent, ItemId id) =>
            WorkshopAssets.Place(id == ItemId.Turnip ? "Turnip" : "Carrot", parent);
    }
}
