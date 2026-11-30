using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    // One physical shelf and its individual units. A tug reserves only the unit being lifted.
    internal sealed class StockPile
    {
        sealed class Unit
        {
            internal ItemStack item;
            internal Transform model;
            internal Vector3 rest;
            internal Quaternion rotation;
        }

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
        Transform display;
        BoxCollider contents;
        Unit held;
        float pullTime;
        bool dirty;
        internal int Count => goods.Count;
        internal ItemId First => goods.Count == 0 ? ItemId.None : goods[0].item.id;
        internal ItemId FirstAvailable => goods.Find(unit => unit != held)?.item.id ?? ItemId.None;
        internal bool Owns(Transform target) => display != null && target.IsChildOf(display);
        internal Vector3 Position => display.position;
        internal bool HasDisplay => display != null;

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
                if (unit.item.id == id && (!availableOnly || unit != held)) count++;
            return count;
        }

        internal bool Take(ItemId id)
        {
            foreach (var unit in goods)
                if (unit != held && unit.item.id == id) { Remove(unit); return true; }
            return false;
        }

        internal bool LoadFor(StockPoint target, out ItemStack cargo)
        {
            foreach (var unit in goods)
            {
                if (unit == held || !target.CanStore(unit.item)) continue;
                cargo = unit.item;
                Remove(unit);
                return true;
            }
            cargo = ItemStack.None;
            return false;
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
        }

        internal void Refresh()
        {
            if (!dirty || display == null) return;
            dirty = false;
            int looseCount = 0;
            foreach (var unit in goods)
                if (IsLoose(unit.item.id)) looseCount++;
            bool mixed = looseCount > 0 && looseCount < goods.Count;
            int pileIndex = 0, stackIndex = 0;
            Bounds bounds = default;
            for (int i = 0; i < goods.Count; i++)
            {
                var unit = goods[i];
                if (unit.model == null)
                {
                    unit.model = FieldPickup.MakeVisual(unit.item, display).transform;
                    unit.model.localScale *= 0.8f;
                }
                bool loose = IsLoose(unit.item.id);
                PositionStockUnit(unit.model, unit.item.id, loose ? pileIndex++ : stackIndex++, loose, mixed);
                unit.rest = unit.model.localPosition;
                unit.rotation = unit.model.localRotation;
                Bounds unitBounds = BoundsInTray(unit.model);
                if (i == 0) bounds = unitBounds;
                else bounds.Encapsulate(unitBounds);
            }
            contents.enabled = goods.Count > 0;
            if (goods.Count > 0)
            {
                contents.center = bounds.center;
                contents.size = Vector3.Max(bounds.size, Vector3.one * 0.12f);
            }
        }

        internal bool Pull(Inventory inventory, Vector3 hit, Vector3 hand, out bool full)
        {
            full = false;
            Refresh();
            if (held == null)
            {
                float closest = float.PositiveInfinity;
                foreach (var unit in goods)
                {
                    float distance = (unit.model.position - hit).sqrMagnitude;
                    if (distance >= closest) continue;
                    closest = distance;
                    held = unit;
                }
                if (held == null) return false;
            }
            if (!inventory.CanAdd(held.item))
            {
                full = true;
                CancelPull();
                return false;
            }

            pullTime += Mathf.Min(Time.deltaTime, 0.08f);
            float strength = Mathf.Clamp01(pullTime / FoodItem.UprootHoldSeconds);
            float flight = Mathf.Clamp01((pullTime - FoodItem.UprootHoldSeconds) / 0.17f);
            FoodItem.TugPose(strength, out Vector3 lift, out Quaternion wobble);
            held.model.localRotation = held.rotation * wobble;
            held.model.position = Vector3.Lerp(display.TransformPoint(held.rest + lift), hand, flight * flight);
            if (flight < 1f) return false;
            if (!inventory.Add(held.item)) { full = true; CancelPull(); return false; }
            Remove(held);
            held = null;
            pullTime = 0f;
            return true;
        }

        internal void CancelPull()
        {
            if (held?.model != null) held.model.SetLocalPositionAndRotation(held.rest, held.rotation);
            held = null;
            pullTime = 0f;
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
