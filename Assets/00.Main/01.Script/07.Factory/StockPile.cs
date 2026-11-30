using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace SlimeRancher
{
    // One physical shelf and its individual units.
    // Suction tugs one unit loose; once it is free the whole shelf streams into the inventory.
    // Units knocked off the shelf by an interrupted pull drop where they are and, if left alone for a few
    // seconds, hop back onto their spot from above.
    internal sealed class StockPile
    {
        enum State { Resting, Tugging, Flying, Loose, Returning }

        sealed class Unit
        {
            internal ItemStack item;
            internal Transform model;
            internal Vector3 rest;
            internal Quaternion rotation;
            internal Vector3 scale;
            internal State state;
            internal float time;
            internal Vector3 from, velocity;
            internal Quaternion fromRotation;
            internal float spin;
        }

        struct PlantPose
        {
            internal Transform plant;
            internal Vector3 position, scale;
            internal Quaternion rotation;
        }

        const float ReturnDelay = 5f;
        const float StreamInterval = 0.07f;
        const float FlightSeconds = 0.24f;
        const float ReturnDrop = 1.05f;
        const float PlantRiseSeconds = 0.14f;

        static readonly Vector2[] MoundBase =
        {
            new(0.03f, -0.01f), new(-0.43f, -0.22f), new(0.38f, 0.22f),
            new(0.43f, -0.28f), new(-0.43f, 0.31f), new(0.08f, -0.68f), new(-0.04f, 0.65f),
            new(-0.81f, -0.03f), new(0.80f, 0.03f), new(-0.55f, -0.58f),
            new(0.51f, 0.65f), new(0.60f, -0.60f), new(-0.58f, 0.60f), new(0.07f, 0.34f)
        };

        static readonly Vector2[] MoundUpper =
        {
            new(-0.12f, 0.09f), new(0.40f, 0.11f), new(-0.41f, -0.30f),
            new(0.23f, -0.54f), new(-0.33f, 0.49f), new(0.60f, -0.23f),
            new(0.13f, 0.59f), new(-0.65f, 0.03f), new(0.48f, 0.50f)
        };

        readonly List<Unit> goods = new();
        readonly List<PlantPose> plantPoses = new();
        readonly List<Vector3> plantFrom = new();
        Transform display;
        BoxCollider contents;
        Func<IReadOnlyList<Transform>> plants;
        float pullTime, nextLaunch, lastTouched = float.NegativeInfinity, spitUntil;
        bool dirty, streaming;
        int animatedFrame = -1;
        internal int Count => goods.Count;
        internal ItemId First => goods.Count == 0 ? ItemId.None : goods[0].item.id;
        internal ItemId FirstAvailable => goods.Find(unit => !Reserved(unit))?.item.id ?? ItemId.None;
        internal bool IsStreaming => streaming;
        internal bool IsPlanted => plants != null;
        internal Vector3 Position => display.position;
        internal bool HasDisplay => display != null;

        static bool Reserved(Unit unit) => unit.state is State.Tugging or State.Flying;

        internal bool Owns(Transform target)
        {
            if (display != null && target.IsChildOf(display)) return true;
            if (plants == null || goods.Count == 0) return false;
            foreach (var plant in plants())
                if (plant != null && target.IsChildOf(plant)) return true;
            return false;
        }

        // Is the aim point close enough to this pile to count as pulling it?
        internal bool IsNear(Vector3 hit)
        {
            if (display == null) return false;
            if (plants == null) return Vector3.Distance(hit, display.position) < 0.9f;
            if (goods.Count == 0) return false;
            // Mid-pull the crops are leaving the bed, so judge by where they were planted; otherwise the
            // aim slips onto the bed, the pull is cancelled and the tug starts over forever.
            if (plantPoses.Count > 0)
            {
                foreach (var pose in plantPoses)
                    if (pose.plant != null && NearPlant(pose.plant.parent.TransformPoint(pose.position), hit)) return true;
                return false;
            }
            foreach (var plant in plants())
                if (plant != null && plant.gameObject.activeInHierarchy && NearPlant(plant.position, hit)) return true;
            return false;
        }

        static bool NearPlant(Vector3 plant, Vector3 hit) =>
            SlimeNavigation.Flat(plant - hit).sqrMagnitude < 0.42f * 0.42f && Mathf.Abs(plant.y - hit.y) < 0.8f;

        internal void Attach(Transform parent, Vector3 localPosition, bool tray)
        {
            display = new GameObject("Stock pile").transform;
            display.SetParent(parent, false);
            display.localPosition = localPosition;
            if (tray)
            {
                var board = display.gameObject.AddComponent<BoxCollider>();
                board.center = new Vector3(0f, -0.13f, 0f);
                board.size = new Vector3(1.64f, 0.34f, 1.20f);
                WorkshopAssets.Place("StockTray", display);
            }
            contents = display.gameObject.AddComponent<BoxCollider>();
            contents.enabled = false;
            dirty = true;
        }

        // The pile has no models of its own: its contents are the crops planted in a field. Pulling any
        // crop uproots all of them together.
        internal void AttachPlanted(Transform parent, Func<IReadOnlyList<Transform>> plantedModels)
        {
            display = new GameObject("Planted crop").transform;
            display.SetParent(parent, false);
            plants = plantedModels;
        }

        internal void Add(ItemStack stack)
        {
            int count = stack.count;
            stack.count = 1;
            for (int i = 0; i < count; i++) goods.Add(new Unit { item = stack });
            dirty = true;
        }

        internal int CountOf(ItemId id, bool availableOnly = false)
        {
            int count = 0;
            foreach (var unit in goods)
                if (unit.item.id == id && (!availableOnly || !Reserved(unit))) count++;
            return count;
        }

        internal bool Take(ItemId id)
        {
            foreach (var unit in goods)
                if (!Reserved(unit) && unit.item.id == id) { Remove(unit); return true; }
            return false;
        }

        // Takes up to max units of one kind that the target will accept.
        internal bool LoadFor(StockPoint target, int max, out ItemStack cargo)
        {
            cargo = ItemStack.None;
            Unit first = goods.Find(unit => !Reserved(unit) && target.CanStore(unit.item));
            if (first == null) return false;
            cargo = first.item;
            cargo.count = 1;
            Remove(first);
            while (cargo.count < Mathf.Max(1, max))
            {
                var more = cargo;
                more.count++;
                if (!target.CanStore(more)) break;
                ItemId id = cargo.id;
                Unit next = goods.Find(unit => !Reserved(unit) && unit.item.id == id);
                if (next == null) break;
                Remove(next);
                cargo.count++;
            }
            return true;
        }

        void Remove(Unit unit)
        {
            if (unit.model != null)
            {
                unit.model.gameObject.SetActive(false);
                Object.Destroy(unit.model.gameObject);
            }
            goods.Remove(unit);
            dirty = true;
            if (goods.Count == 0) streaming = false;
        }

        internal void Refresh()
        {
            Animate();
            if (!dirty || display == null) return;
            dirty = false;
            if (plants != null) return;
            int looseCount = 0;
            foreach (var unit in goods)
                if (IsLoose(unit.item.id)) looseCount++;
            bool mixed = looseCount > 0 && looseCount < goods.Count;
            int pileIndex = 0, stackIndex = 0;
            Bounds bounds = default;
            bool any = false;
            for (int i = 0; i < goods.Count; i++)
            {
                var unit = goods[i];
                bool fresh = unit.model == null;
                if (fresh)
                {
                    unit.model = FieldPickup.MakeVisual(unit.item, display).transform;
                    unit.model.localScale *= 0.8f;
                    unit.scale = unit.model.localScale;
                }
                // Units away from the shelf keep their current pose; only their resting spot is recomputed.
                Vector3 position = unit.model.position;
                Quaternion rotation = unit.model.rotation;
                Vector3 scale = unit.model.localScale;
                unit.model.localScale = unit.scale;
                bool loose = IsLoose(unit.item.id);
                PositionStockUnit(unit.model, unit.item.id, loose ? pileIndex++ : stackIndex++, loose, mixed);
                unit.rest = unit.model.localPosition;
                unit.rotation = unit.model.localRotation;
                Bounds unitBounds = BoundsInTray(unit.model);
                if (!any) bounds = unitBounds;
                else bounds.Encapsulate(unitBounds);
                any = true;
                if (!fresh && unit.state != State.Resting)
                {
                    unit.model.SetPositionAndRotation(position, rotation);
                    unit.model.localScale = scale;
                }
            }
            contents.enabled = any;
            if (any)
            {
                contents.center = bounds.center;
                contents.size = Vector3.Max(bounds.size, Vector3.one * 0.12f);
            }
        }

        // Called every frame while the player holds suction on this pile. Returns true when a unit reached
        // the inventory this frame.
        internal bool Pull(Inventory inventory, Vector3 hit, Vector3 hand, out bool full)
        {
            full = false;
            Refresh();
            lastTouched = Time.time;
            if (goods.Count == 0) return false;
            if (plants != null) return PullPlanted(inventory, hand, out full);

            if (!streaming && Time.time >= spitUntil)
            {
                Unit target = goods.Find(unit => unit.state == State.Tugging);
                if (target == null)
                {
                    // Anything already knocked off the shelf comes first and needs no tug.
                    float closest = float.PositiveInfinity;
                    foreach (var unit in goods)
                    {
                        float distance = (unit.model.position - hit).sqrMagnitude *
                            (unit.state is State.Loose or State.Returning ? 0.01f : 1f);
                        if (distance >= closest) continue;
                        closest = distance;
                        target = unit;
                    }
                    if (target == null) return false;
                    if (target.state == State.Resting)
                    {
                        target.state = State.Tugging;
                        pullTime = 0f;
                    }
                    else
                    {
                        Launch(target);
                        streaming = true;
                        nextLaunch = Time.time + StreamInterval;
                    }
                }
                if (target.state == State.Tugging)
                {
                    pullTime += Mathf.Min(Time.deltaTime, 0.08f);
                    float strength = Mathf.Clamp01(pullTime / FoodItem.UprootHoldSeconds);
                    FoodItem.TugPose(strength, out Vector3 lift, out Quaternion wobble);
                    target.model.SetLocalPositionAndRotation(target.rest + lift, target.rotation * wobble);
                    if (pullTime < FoodItem.UprootHoldSeconds) return false;
                    Launch(target);
                    streaming = true;
                    nextLaunch = Time.time + StreamInterval;
                }
            }
            else if (Time.time >= nextLaunch)
            {
                Unit next = null;
                float closest = float.PositiveInfinity;
                foreach (var unit in goods)
                {
                    if (Reserved(unit)) continue;
                    float distance = (unit.model.position - hand).sqrMagnitude;
                    if (distance >= closest) continue;
                    closest = distance;
                    next = unit;
                }
                if (next != null && inventory.CanAdd(next.item))
                {
                    Launch(next);
                    nextLaunch = Time.time + StreamInterval;
                }
            }

            bool collected = false;
            for (int i = goods.Count - 1; i >= 0; i--)
            {
                var unit = goods[i];
                if (unit.state != State.Flying) continue;
                unit.time += Time.deltaTime / FlightSeconds;
                float t = Mathf.Clamp01(unit.time);
                float eased = t * t;
                Vector3 arc = Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.22f);
                unit.model.position = Vector3.Lerp(unit.from, hand, eased) + arc;
                unit.model.rotation = unit.fromRotation * Quaternion.Euler(0f, unit.spin * t, unit.spin * 0.4f * t);
                unit.model.localScale = unit.scale * Mathf.Lerp(1f, 0.55f, eased);
                if (t < 1f) continue;
                if (inventory.Add(unit.item))
                {
                    Remove(unit);
                    collected = true;
                }
                else
                {
                    full = true;
                    Spit(unit, hand);
                }
            }
            if (full) streaming = false;
            return collected;
        }

        void Launch(Unit unit)
        {
            unit.state = State.Flying;
            unit.time = 0f;
            unit.from = unit.model.position;
            unit.fromRotation = unit.model.rotation;
            unit.spin = Random.Range(-260f, 260f);
        }

        // No room in the inventory: the unit bounces off the nozzle back toward its shelf and lands nearby.
        void Spit(Unit unit, Vector3 hand)
        {
            Drop(unit);
            spitUntil = Time.time + 1f;
            Vector3 back = SlimeNavigation.Flat(display.position - hand).normalized;
            unit.velocity = back * Random.Range(2.6f, 3.6f) + Vector3.up * Random.Range(3.2f, 4.2f) +
                Vector3.Cross(Vector3.up, back) * Random.Range(-1f, 1f);
        }

        // An interrupted pull: whatever left the shelf falls to the ground and waits there.
        void Drop(Unit unit)
        {
            unit.state = State.Loose;
            unit.time = 0f;
            unit.velocity = Vector3.down * 0.3f;
            unit.model.localScale = unit.scale;
        }

        internal void CancelPull()
        {
            streaming = false;
            pullTime = 0f;
            if (plants != null)
            {
                RestorePlants();
                foreach (var unit in goods) unit.state = State.Resting;
                return;
            }
            foreach (var unit in goods)
            {
                if (unit.state == State.Tugging)
                {
                    unit.state = State.Resting;
                    unit.model.SetLocalPositionAndRotation(unit.rest, unit.rotation);
                }
                else if (unit.state == State.Flying) Drop(unit);
            }
        }

        void Animate()
        {
            if (display == null || animatedFrame == Time.frameCount) return;
            animatedFrame = Time.frameCount;
            if (plants != null)
            {
                AnimatePlantReturn(Time.deltaTime);
                return;
            }
            float dt = Time.deltaTime;
            bool idle = Time.time - lastTouched >= ReturnDelay;
            foreach (var unit in goods)
            {
                if (unit.model == null) continue;
                if (unit.state == State.Loose)
                {
                    unit.time += dt;
                    FallToGround(unit, dt);
                    if (idle && unit.time >= ReturnDelay) BeginReturn(unit);
                }
                else if (unit.state == State.Returning) AnimateReturn(unit, dt);
            }
        }

        void FallToGround(Unit unit, float dt)
        {
            if (unit.velocity == Vector3.zero) return;
            unit.velocity += Physics.gravity * dt;
            Vector3 position = unit.model.position;
            Vector3 step = unit.velocity * dt;
            float reach = 0.09f - step.y;
            if (Physics.Raycast(position + Vector3.up * 0.05f, Vector3.down, out var ground, reach,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                unit.model.position = ground.point + Vector3.up * 0.04f;
                unit.velocity = Vector3.zero;
                return;
            }
            unit.model.position = position + step;
            if (unit.model.position.y < display.position.y - 30f) unit.velocity = Vector3.zero;
        }

        void BeginReturn(Unit unit)
        {
            unit.state = State.Returning;
            unit.time = 0f;
            unit.model.SetLocalPositionAndRotation(unit.rest + Vector3.up * ReturnDrop, unit.rotation);
            unit.model.localScale = Vector3.zero;
        }

        // Pop in above the spot, fall onto it, squash and bounce once.
        void AnimateReturn(Unit unit, float dt)
        {
            const float pop = 0.16f, fall = 0.34f, settle = 0.42f;
            unit.time += dt;
            float t = unit.time;
            Vector3 height;
            Vector3 squash = Vector3.one;
            if (t < pop)
            {
                float k = t / pop;
                float overshoot = 1f + Mathf.Sin(k * Mathf.PI) * 0.25f;
                unit.model.localScale = unit.scale * (k * overshoot);
                height = Vector3.up * (ReturnDrop + Mathf.Sin(k * Mathf.PI * 0.5f) * 0.06f);
            }
            else if (t < pop + fall)
            {
                float k = (t - pop) / fall;
                height = Vector3.up * ((ReturnDrop + 0.06f) * (1f - k * k));
                float stretch = 1f + 0.18f * k;
                squash = new Vector3(1f / Mathf.Sqrt(stretch), stretch, 1f / Mathf.Sqrt(stretch));
            }
            else if (t < pop + fall + settle)
            {
                float k = (t - pop - fall) / settle;
                float bounce = Mathf.Sin(k * Mathf.PI * 2f) * (1f - k) * (1f - k);
                height = Vector3.up * (Mathf.Max(0f, Mathf.Sin(k * Mathf.PI)) * 0.09f * (1f - k));
                float squish = Mathf.Max(0.3f, 1f - 0.28f * bounce);
                squash = new Vector3(1f / Mathf.Sqrt(squish), squish, 1f / Mathf.Sqrt(squish));
            }
            else
            {
                unit.state = State.Resting;
                unit.model.SetLocalPositionAndRotation(unit.rest, unit.rotation);
                unit.model.localScale = unit.scale;
                return;
            }
            unit.model.SetLocalPositionAndRotation(unit.rest + height, unit.rotation);
            if (t >= pop) unit.model.localScale = Vector3.Scale(unit.scale, squash);
        }

        bool PullPlanted(Inventory inventory, Vector3 hand, out bool full)
        {
            full = false;
            var unit = goods[0];
            if (unit.state == State.Returning) return false;
            if (unit.state == State.Resting)
            {
                unit.state = State.Tugging;
                pullTime = 0f;
                CapturePlants();
            }
            pullTime += Mathf.Min(Time.deltaTime, 0.08f);
            float strength = Mathf.Clamp01(pullTime / FoodItem.UprootHoldSeconds);
            float rise = Mathf.Clamp01((pullTime - FoodItem.UprootHoldSeconds) / PlantRiseSeconds);
            float flight = Mathf.Clamp01((pullTime - FoodItem.UprootHoldSeconds - PlantRiseSeconds) / FlightSeconds);
            if (rise > 0f) unit.state = State.Flying;
            float depth = FoodItem.PlantDepth(unit.item.id) + 0.02f;
            FoodItem.TugPose(strength * (1f - rise), out Vector3 lift, out Quaternion wobble);
            for (int i = 0; i < plantPoses.Count; i++)
            {
                var pose = plantPoses[i];
                if (pose.plant == null) continue;
                Transform parent = pose.plant.parent;
                Vector3 rooted = parent.TransformPoint(pose.position);
                Vector3 freed = rooted + Vector3.up * (depth * rise * (2f - rise)) + parent.TransformVector(lift);
                // Stagger the flight a little so the bunch streams in instead of moving as one block.
                float share = Mathf.Clamp01(flight * 1.3f - 0.3f * i / Mathf.Max(1, plantPoses.Count - 1));
                float eased = share * share;
                pose.plant.position = Vector3.Lerp(freed, hand, eased) + Vector3.up * (Mathf.Sin(share * Mathf.PI) * 0.25f);
                pose.plant.localRotation = pose.rotation * wobble * Quaternion.Euler(0f, 220f * eased, 0f);
                pose.plant.localScale = pose.scale * Mathf.Lerp(1f, 0.4f, eased);
            }
            if (flight < 1f) return false;
            if (!inventory.Add(unit.item))
            {
                full = true;
                BounceBackIntoBed(unit);
                return false;
            }
            RestorePlants();
            Remove(unit);
            return true;
        }

        // No room: the uprooted crops spring back out of the nozzle and hop into their holes.
        void BounceBackIntoBed(Unit unit)
        {
            unit.state = State.Returning;
            unit.time = 0f;
            plantFrom.Clear();
            foreach (var pose in plantPoses) plantFrom.Add(pose.plant != null ? pose.plant.position : Vector3.zero);
            pullTime = 0f;
        }

        void AnimatePlantReturn(float dt)
        {
            if (goods.Count == 0 || goods[0].state != State.Returning) return;
            var unit = goods[0];
            unit.time += dt / 0.55f;
            float t = Mathf.Clamp01(unit.time);
            float eased = 1f - (1f - t) * (1f - t);
            for (int i = 0; i < plantPoses.Count; i++)
            {
                var pose = plantPoses[i];
                if (pose.plant == null) continue;
                Vector3 home = pose.plant.parent.TransformPoint(pose.position);
                pose.plant.position = Vector3.Lerp(plantFrom[i], home, eased) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.7f);
                pose.plant.localRotation = pose.rotation * Quaternion.Euler(0f, 360f * (1f - eased), 0f);
                pose.plant.localScale = pose.scale * Mathf.Lerp(0.55f, 1f, eased);
            }
            if (t < 1f) return;
            RestorePlants();
            unit.state = State.Resting;
        }

        void CapturePlants()
        {
            plantPoses.Clear();
            foreach (var plant in plants())
                if (plant != null)
                    plantPoses.Add(new PlantPose
                    {
                        plant = plant, position = plant.localPosition, rotation = plant.localRotation, scale = plant.localScale
                    });
        }

        void RestorePlants()
        {
            foreach (var pose in plantPoses)
                if (pose.plant != null)
                {
                    pose.plant.SetLocalPositionAndRotation(pose.position, pose.rotation);
                    pose.plant.localScale = pose.scale;
                }
            plantPoses.Clear();
        }

        static bool IsLoose(ItemId id) => ItemCatalog.IsFood(id) || id is ItemId.IronOre or ItemId.CopperOre;

        static void PositionStockUnit(Transform model, ItemId id, int index, bool loose, bool mixed)
        {
            if (loose)
            {
                PlaceInMound(model, id, index, mixed);
                return;
            }

            int columns = mixed ? 2 : 3;
            int column = index % columns;
            int row = index / columns % 2;
            int level = index / (columns * 2);
            float horizontal = (column - (columns - 1) * 0.5f) * 0.33f + (mixed ? 0.35f : 0f);
            float height = id == ItemId.Slime ? 0.22f : 0.13f;
            float forward = (row - 0.5f) * 0.31f;
            if (id == ItemId.Slime)
            {
                model.localPosition = new Vector3(horizontal, 0.03f + level * height, forward);
                return;
            }
            model.SetLocalPositionAndRotation(new Vector3(horizontal, 0.015f + height * (level + 0.5f), forward),
                Quaternion.identity);
        }

        static void PlaceInMound(Transform model, ItemId id, int index, bool mixed)
        {
            int tier = 0, withinTier = index;
            int count = mixed ? 10 : MoundBase.Length;
            while (withinTier >= count)
            {
                withinTier -= count;
                tier++;
                count = Mathf.Max(1, Mathf.RoundToInt(count * 0.66f));
            }

            Vector2 support = (tier == 0 ? MoundBase : MoundUpper)[withinTier];
            float contraction = Mathf.Pow(0.73f, tier);
            float seed = (index + 1) * 2.39996f;
            float x = support.x * (mixed ? 0.31f : 0.54f) * contraction - (mixed ? 0.33f : 0f);
            float z = support.y * 0.43f * contraction;
            x += Mathf.Sin(seed) * 0.015f;
            z += Mathf.Cos(seed) * 0.017f;

            bool food = ItemCatalog.IsFood(id);
            float yaw = food ? Mathf.Sin(seed) * (mixed ? 24f : 38f) + tier * 18f : seed * Mathf.Rad2Deg;
            float pitch = id == ItemId.Carrot ? 86f : id == ItemId.Turnip ? 78f : 5f;
            var rotation = Quaternion.Euler(pitch + 9f * Mathf.Sin(seed * 0.64f), yaw, 12f * Mathf.Cos(seed));
            model.SetLocalPositionAndRotation(Vector3.zero, rotation);

            // Use the tilted mesh footprint to keep the food rooted in the mound instead of pivoting at a tip.
            var bounds = BoundsInTray(model);
            if (id == ItemId.Carrot)
            {
                float usableWidth = Mathf.Max(0f, 0.74f - bounds.extents.x);
                float usableDepth = Mathf.Max(0f, 0.53f - bounds.extents.z);
                x = Mathf.Clamp(x, -usableWidth, usableWidth);
                z = Mathf.Clamp(z, -usableDepth, usableDepth);
            }
            float floor = 0.017f + tier * 0.135f + Mathf.Sin(seed * 2f) * 0.012f;
            model.localPosition = new Vector3(x - bounds.center.x, floor - bounds.min.y, z - bounds.center.z);
        }

        static Bounds BoundsInTray(Transform unit)
        {
            var bounds = new Bounds();
            bool first = true;
            Matrix4x4 toTray = unit.parent.worldToLocalMatrix;
            foreach (var part in unit.GetComponentsInChildren<MeshFilter>())
            {
                if (part.sharedMesh == null) continue;
                var mesh = part.sharedMesh.bounds;
                Matrix4x4 placement = toTray * part.transform.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    var point = placement.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents,
                        new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1)));
                    if (first) { bounds = new Bounds(point, Vector3.zero); first = false; }
                    else bounds.Encapsulate(point);
                }
            }
            return bounds;
        }
    }
}
