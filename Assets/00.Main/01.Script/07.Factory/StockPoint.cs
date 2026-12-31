using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    public abstract partial class StockPoint : MonoBehaviour
    {
        [SerializeField, Min(1)] int capacity = 30;
        readonly StockPile stock = new();
        readonly StockPile materials = new();
        SlimeGatheringSpots gathering;
        Dictionary<SlimeAgent, ItemStack> incoming;
        int incomingCount;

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
        internal void CollectContents(List<ItemStack> result)
        {
            stock.CollectContents(result);
            materials.CollectContents(result);
        }

        internal void CaptureSave(PlotSave saved)
        {
            var items = new List<ItemStack>();
            stock.CollectContents(items);
            saved.stock = items.ToArray();
            items.Clear();
            materials.CollectContents(items);
            saved.materials = items.ToArray();
        }

        internal void RestoreSave(PlotSave saved)
        {
            stock.RestoreContents(saved.stock);
            materials.RestoreContents(saved.materials);
            MaterialsChanged();
        }

        public int Count => stock.Count;
        protected virtual int OutputCapacity => capacity;
        protected int OutputSpace => OutputCapacity - Count - (SeparateMaterials ? 0 : incomingCount);
        protected ItemId FirstStockItem => stock.FirstAvailable;
        protected ItemId FirstStockFoodIn(FoodCategory category) => stock.FirstAvailableIn(category);
        protected void CountAvailableFood(int[] byCategory) => stock.CountAvailableFood(byCategory);
        protected ItemId FirstMaterial => materials.First;
        protected ItemId FirstAvailableMaterial => materials.FirstAvailable;
        public int MaterialCount => materials.Count;
        internal int ReservedIncoming => incomingCount;
        public int Capacity => OutputCapacity;
        public abstract string StockName { get; }
        protected virtual bool Accepts(ItemId id) => id != ItemId.None;
        protected virtual bool SeparateMaterials => false;
        protected virtual int MaterialCapacity => capacity;
        protected virtual void MaterialsChanged() { }
        internal virtual bool CanSend => true;
        public virtual bool IsReady => isActiveAndEnabled && !BuildingAssembly.IsRunning(this);
        internal virtual float ConstructionProgress => BuildingAssembly.Progress(this);

        public int CountOf(ItemId id) => stock.CountOf(id) + materials.CountOf(id);
        internal int ReceivingCount(ItemId id) => (SeparateMaterials ? materials : stock).CountOf(id);
        protected int AvailableMaterial(ItemId id) => materials.CountOf(id, availableOnly: true);

        public virtual bool CanStore(ItemStack item) => IsReady && !item.Empty && Accepts(item.id) &&
            (SeparateMaterials ? materials.Count + item.count + incomingCount <= MaterialCapacity :
                Count + item.count + incomingCount <= OutputCapacity);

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
        public virtual bool TryReturn(ItemStack item)
        {
            if (item.Empty || item.count > OutputSpace) return false;
            stock.Add(item);
            return true;
        }

        protected bool TryConsume(ItemId id) => (SeparateMaterials ? materials : stock).Take(id);

        public bool TryLoadFor(StockPoint target, out ItemStack cargo) => TryLoadFor(target, 1, out cargo);

        public bool TryLoadFor(StockPoint target, int max, out ItemStack cargo) => TryLoadFor(target, max, null, out cargo);

        internal bool TryLoadFor(StockPoint target, int max, SlimeAgent carrier, out ItemStack cargo)
        {
            cargo = ItemStack.None;
            if (!IsReady || !CanSend || target == null || !target.IsReady || max <= 0) return false;
            if (carrier != null) max = carrier.LimitKnotLoad(target, max);
            if (max <= 0 || !stock.LoadFor(this, target, max, carrier, out cargo, out bool paired)) return false;
            if (carrier != null && !paired) NoteOrdinaryLoad(target, carrier, cargo.id);
            // Loading and reserving happen in the same call on the game thread.
            if (carrier != null && (target is WorkStation { Kind: StationKind.Crafting } ||
                carrier.Kind == SlimeKind.KnotPennant && target is SupplyDepot ||
                carrier.Kind == SlimeKind.SeedMirror && target is not Shop))
            {
                target.ReserveCargo(carrier, cargo);
                if (carrier.Kind == SlimeKind.SeedMirror) carrier.FlashSkill();
            }
            return true;
        }

        internal void ReleaseIncoming(SlimeAgent carrier)
        {
            if (incoming != null && incoming.Remove(carrier, out var reserved)) incomingCount -= reserved.count;
        }

        internal bool HasIncomingReservation(SlimeAgent carrier) => incoming?.ContainsKey(carrier) == true;

        protected void ReleaseIncompatibleIncoming()
        {
            if (incoming == null || incoming.Count == 0) return;
            var rejected = new List<SlimeAgent>();
            foreach (var reservation in incoming)
                if (!Accepts(reservation.Value.id)) rejected.Add(reservation.Key);
            foreach (var carrier in rejected) ReleaseIncoming(carrier);
        }

        internal virtual bool TryReceive(IFieldItem item)
        {
            if (this is Shop || !item.CanCollect || !item.IsLaunched || !TryStore(item.GetItem())) return false;
            if (item is FoodItem { LaunchedByPlayer: true } food)
            {
                var id = food.GetItem().id;
                if (this is SupplyDepot) GameManager.Instance?.Workshop.Deliver(id, sale: false);
                if (this is WorkStation { Kind: StationKind.Farm } && id == ItemId.Carrot)
                    GameManager.Instance?.Workshop.Complete(FactoryLesson.PlantCarrot);
            }
            GameManager.PlayWorldSound(GameSound.Deposit, item.PickupCenter, .72f);
            var actor = ((Component)item).gameObject;
            actor.SetActive(false);
            Destroy(actor);
            return true;
        }

        protected bool SetAsideMaterials(System.Predicate<ItemStack> shouldDrop, System.Func<ItemStack, int, bool> drop) =>
            materials.SetAside(shouldDrop, drop);

        internal StockPile PileAt(Transform surface, Vector3 hit)
        {
            if (!IsReady || !stock.HasDisplay) return null;
            if (!SeparateMaterials || stock.Owns(surface)) return stock;
            if (materials.Owns(surface)) return materials;
            if (stock.IsNear(hit)) return stock;
            return materials.IsNear(hit) ? materials : null;
        }

        internal bool PileReachable(StockPile pile, Vector3 eye, float range)
        {
            if (pile == null || !pile.HasDisplay || (pile.Position - eye).sqrMagnitude > range * range) return false;
            return !Physics.Linecast(eye, pile.Position, out var hit, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<StockPoint>() == this;
        }

        internal bool IsOutputPile(StockPile pile) => pile == stock;
        internal bool HasOutput(ItemId id) => stock.CountOf(id) > 0;

        internal bool PullStock(StockPile pile, Inventory inventory, Vector3 hit, Vector3 hand, out bool full)
        {
            var station = pile == stock ? this as WorkStation : null;
            float intervalScale = station != null ? station.OutputSuctionIntervalScale : 1f;
            var buoy = pile == (SeparateMaterials ? materials : stock) ? SlimeAgent.BuoyAssignedTo(this) : null;
            if (!pile.Pull(inventory, hit, hand, intervalScale, buoy, out full)) return false;
            if (intervalScale < 1f) station.FlashOutputSuctionSkill();
            if (pile == materials) MaterialsChanged();
            return true;
        }

        protected void DisplayStockAt(Vector3 localPosition, bool tray = false) => stock.Attach(transform, localPosition, tray);
        protected void DisplayStockOn(Transform anchor) => stock.Attach(anchor, Vector3.zero, false);
        protected void DisplayMaterialsAt(Vector3 position, bool tray = true) => materials.Attach(transform, position, tray);
        protected void DisplayMaterialsPlanted(System.Func<System.Collections.Generic.IReadOnlyList<Transform>> plants) =>
            materials.AttachPlanted(transform, plants);

        protected virtual void LateUpdate()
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
