using UnityEngine;

namespace SlimeRancher
{
    public abstract class StockPoint : MonoBehaviour
    {
        [SerializeField, Min(1)] int capacity = 30;
        readonly StockPile stock = new();
        readonly StockPile materials = new();
        SlimeGatheringSpots gathering;

        public Vector3 Approach => transform.TransformPoint(Vector3.forward * GatheringRadius);
        protected virtual float GatheringRadius => 1.8f;
        internal Vector3 EdgeToward(StockPoint other) => transform.position +
            SlimeNavigation.Flat(other.transform.position - transform.position).normalized * GatheringRadius;
        internal bool WithinGatheringRange(Vector3 position, float margin)
        {
            Vector3 offset = position - transform.position;
            float radial = Mathf.Max(0f, SlimeNavigation.Flat(offset).magnitude - GatheringRadius);
            return radial * radial + offset.y * offset.y <= margin * margin;
        }

        internal SlimeGatheringSpots Gathering => gathering ??= new SlimeGatheringSpots(transform, GatheringRadius);
        public int Count => stock.Count;
        protected ItemId FirstStockItem => stock.FirstAvailable;
        protected ItemId FirstMaterial => materials.First;
        public int MaterialCount => materials.Count;
        public int Capacity => capacity;
        public abstract string StockName { get; }
        protected virtual bool Accepts(ItemId id) => id != ItemId.None;
        protected virtual bool SeparateMaterials => false;
        protected virtual int MaterialCapacity => capacity;
        protected virtual void MaterialsChanged() { }
        internal virtual bool CanSend => true;
        public virtual bool IsReady => isActiveAndEnabled && !BuildingAssembly.IsRunning(this);

        public int CountOf(ItemId id) => stock.CountOf(id) + materials.CountOf(id);
        protected int AvailableMaterial(ItemId id) => materials.CountOf(id, availableOnly: true);

        public virtual bool CanStore(ItemStack item) => IsReady && !item.Empty && Accepts(item.id) &&
            (SeparateMaterials ? materials.Count + item.count <= MaterialCapacity : Count + item.count <= capacity);

        public virtual bool TryStore(ItemStack item)
        {
            if (!CanStore(item)) return false;
            if (SeparateMaterials)
            {
                materials.Add(item);
                MaterialsChanged();
            }
            else stock.Add(item);
            return true;
        }

        // Production and undelivered cargo always go back to the outgoing shelf.
        public bool TryReturn(ItemStack item)
        {
            if (item.Empty || Count + item.count > capacity) return false;
            stock.Add(item);
            return true;
        }

        protected bool TryConsume(ItemId id) => (SeparateMaterials ? materials : stock).Take(id);

        public bool TryLoadFor(StockPoint target, out ItemStack cargo) => TryLoadFor(target, 1, out cargo);

        public bool TryLoadFor(StockPoint target, int max, out ItemStack cargo)
        {
            cargo = ItemStack.None;
            return IsReady && CanSend && stock.LoadFor(target, max, out cargo);
        }

        internal bool TryReceive(IFieldItem item)
        {
            if (this is Shop || !item.CanCollect || !item.IsLaunched || !TryStore(item.GetItem())) return false;
            var actor = ((Component)item).gameObject;
            actor.SetActive(false);
            Destroy(actor);
            return true;
        }

        internal StockPile PileAt(Transform surface, Vector3 hit)
        {
            if (!IsReady || !stock.HasDisplay) return null;
            if (!SeparateMaterials || stock.Owns(surface)) return stock;
            if (materials.Owns(surface)) return materials;
            if (stock.IsNear(hit)) return stock;
            return materials.IsNear(hit) ? materials : null;
        }

        internal string PileHint(Transform surface, Vector3 hit)
        {
            var pile = PileAt(surface, hit);
            if (pile == null) return $"재료 {materials.Count} · 수령 {stock.Count}";
            string label = pile == materials ? (pile.IsPlanted ? "심은 작물" : "재료") : "수령";
            return pile.Count == 0 ? label + " 비어 있음" : $"{label} {pile.Count}";
        }

        internal bool PileReachable(StockPile pile, Vector3 eye, float range) =>
            pile != null && pile.HasDisplay && (pile.Position - eye).sqrMagnitude <= range * range;

        internal bool PullStock(StockPile pile, Inventory inventory, Vector3 hit, Vector3 hand, out bool full)
        {
            if (!pile.Pull(inventory, hit, hand, out full)) return false;
            if (pile == materials) MaterialsChanged();
            return true;
        }

        protected void DisplayStockAt(Vector3 localPosition, bool tray = false) => stock.Attach(transform, localPosition, tray);
        protected void DisplayStockOn(Transform anchor) => stock.Attach(anchor, Vector3.zero, false);
        protected void DisplayMaterialsAt(Vector3 position, bool tray = true) => materials.Attach(transform, position, tray);
        protected void DisplayMaterialsPlanted(System.Func<System.Collections.Generic.IReadOnlyList<Transform>> plants) =>
            materials.AttachPlanted(transform, plants);

        protected void LateUpdate()
        {
            stock.Refresh();
            materials.Refresh();
        }

        protected void MakeCollider(Vector3 size, Vector3 center)
        {
            var box = gameObject.AddComponent<BoxCollider>();
            box.size = size;
            box.center = center;
        }
    }
}
