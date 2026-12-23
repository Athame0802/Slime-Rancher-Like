using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SlimeRancher
{
    public sealed class SupplyDepot : StockPoint
    {
        const float MealTargetFullness = 90f;
        internal uint KnotFullRevision { get; private set; }
        const float PreferredDetour = 8f;
        static readonly List<SupplyDepot> Active = new List<SupplyDepot>();
        readonly HashSet<SlimeAgent> emptyWatchers = new();
        EmptyDepotSignal emptySignal;
        BoxCollider intakeTrigger;
        readonly int[] foodCounts = new int[(int)FoodCategory.Mushroom + 1];
        public override string StockName => "배급소";
        protected override float GatheringRadius => 3.05f;
        protected override bool Accepts(ItemId id) => IsReady && ItemCatalog.IsFood(id);

        public override bool TryStore(ItemStack item)
        {
            int before = Count;
            if (!base.TryStore(item)) return false;
            if (before < 8 && Count >= 8) KnotFullRevision++;
            return true;
        }

        public override bool TryReturn(ItemStack item)
        {
            int before = Count;
            if (!base.TryReturn(item)) return false;
            if (before < 8 && Count >= 8) KnotFullRevision++;
            return true;
        }
        internal override bool CanSend => false;
        internal bool HasFood => IsReady && FirstStockItem != ItemId.None;
        internal bool HasFoodIn(FoodCategory category) => IsReady && FirstStockFoodIn(category) != ItemId.None;
        internal Vector3 ThrowTarget => transform.TransformPoint(new Vector3(0f, 1.31f, 0.03f));

        internal string AvailableFoodSummary()
        {
            CountAvailableFood(foodCounts);
            var result = new StringBuilder();
            for (int i = 1; i < foodCounts.Length; i++)
            {
                if (foodCounts[i] == 0) continue;
                if (result.Length > 0) result.Append(" · ");
                result.Append(ItemCatalog.FoodCategoryName((FoodCategory)i)).Append(' ').Append(foodCounts[i]);
            }
            return result.ToString();
        }

        internal void WatchEmptyStock(SlimeAgent worker) => emptyWatchers.Add(worker);
        internal void StopWatchingEmptyStock(SlimeAgent worker) => emptyWatchers.Remove(worker);

        protected override void LateUpdate()
        {
            base.LateUpdate();
            bool show = IsReady && Count == 0 && emptyWatchers.Count > 0;
            if (show && emptySignal == null)
            {
                var sign = new GameObject("Empty food indicator");
                sign.SetActive(false);
                sign.transform.SetParent(transform, false);
                sign.transform.localPosition = new Vector3(0f, 3.89f, 1.31f);
                emptySignal = sign.AddComponent<EmptyDepotSignal>();
                emptySignal.Initialize();
            }
            if (emptySignal != null && emptySignal.gameObject.activeSelf != show)
            {
                emptySignal.gameObject.SetActive(show);
                if (show) foreach (var worker in emptyWatchers) worker?.FlashSkill();
            }
        }

        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        void Start()
        {
            MakeCollider(new(4.72f, 0.89f, 2.31f), new(0f, 0.45f, 0f));
            var intake = new GameObject("Ration bin intake", typeof(BoxCollider), typeof(SupplyIntake));
            intake.transform.SetParent(transform, false);
            intakeTrigger = intake.GetComponent<BoxCollider>();
            intakeTrigger.isTrigger = true;
            intakeTrigger.center = new Vector3(0f, 1.25f, 0f);
            intakeTrigger.size = new Vector3(1.66f, 0.62f, 1.34f);
            WorkshopAssets.Place("RationStall", transform);
            WorkshopAssets.Place("BowlSign", transform, new Vector3(0f, 3.24f, 1.31f));
            DisplayStockAt(new(0f, 1.08f, 0f));
            BuildingAssembly.ApplyIfRequested(this);
        }

        internal static SupplyDepot FindAimedIntake(Ray ray, float distance)
        {
            SupplyDepot nearest = null;
            foreach (var depot in Active)
            {
                if (!depot.IsReady || depot.intakeTrigger == null ||
                    !depot.intakeTrigger.Raycast(ray, out var hit, distance)) continue;
                nearest = depot;
                distance = hit.distance;
            }
            return nearest;
        }

        public bool TryServe(SlimeAgent slime)
        {
            if (!IsReady || slime == null || !slime.CanStartMeal ||
                slime.hunger >= MealTargetFullness) return false;
            ItemId meal = FirstStockFoodIn(slime.PreferredFood);
            if (meal == ItemId.None) meal = FirstStockItem;
            if (!ItemCatalog.IsFood(meal) || !TryConsume(meal)) return false;
            Vector3 towardDepot = Vector3.ProjectOnPlane(transform.position - slime.transform.position, Vector3.up).normalized;
            var food = FoodItem.Create(slime.transform.position + towardDepot * 0.53f + Vector3.up * 0.18f, meal);
            if (food.TryFeed(slime, this)) return true;
            TryReturn(new ItemStack(meal, 1));
            Destroy(food.gameObject);
            return false;
        }

        public static SupplyDepot ClosestTo(Vector3 position, float range) =>
            ClosestTo(position, range, false, null);

        internal static SupplyDepot ClosestTo(Vector3 position, float range, bool insideFactory,
            HashSet<SupplyDepot> excluded, FoodCategory preferred = FoodCategory.None)
        {
            float nearestDistance = range * range;
            float preferredDistance = nearestDistance;
            SupplyDepot nearest = null, favorite = null;
            foreach (var depot in Active)
            {
                if (!depot.HasFood || excluded != null && excluded.Contains(depot) ||
                    insideFactory && !GameManager.IsInsideFactory(depot.transform.position + Vector3.up * 0.5f)) continue;
                float next = (depot.Approach - position).sqrMagnitude;
                if (next < nearestDistance)
                {
                    nearest = depot;
                    nearestDistance = next;
                }
                if (next < preferredDistance && depot.HasFoodIn(preferred))
                {
                    favorite = depot;
                    preferredDistance = next;
                }
            }
            return favorite != null && Mathf.Sqrt(preferredDistance) <= Mathf.Sqrt(nearestDistance) + PreferredDetour
                ? favorite : nearest;
        }
    }
}
