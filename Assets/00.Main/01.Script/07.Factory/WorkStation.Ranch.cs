using UnityEngine;

namespace SlimeRancher
{
    public sealed partial class WorkStation
    {
        const int RanchCapacity = 3;
        MagicRanchVisuals ranch;
        int ranchResidents;
        readonly ItemId[] ranchAnimals = new ItemId[RanchCapacity];
        int ranchTurn;
        ItemId RanchAnimal => ranchAnimals[ranchTurn];
        internal string RanchStockSummary => $"동물 {ranchResidents}/{RanchCapacity} · 채소 {MaterialCount} · 고기 {Count}";

        void AdvanceRanchTurn()
        {
            if (ranchResidents < 2) return;
            ranchTurn = (ranchTurn + 1) % ranchResidents;
            ranch.SetNursery(RanchAnimal);
        }

        float RanchBatchLabor => ItemCatalog.FoodStats(Output).labor / (1f + .125f * Mathf.Max(0, ranchResidents - 1));
        internal Vector3 RanchThrowTarget => ranch.Intake.position;

        public override bool CanStore(ItemStack item)
        {
            if (kind == StationKind.Ranch && ItemCatalog.RanchProduct(item.id) != ItemId.None)
                return IsReady && !item.Empty && item.count <= RanchCapacity - ranchResidents;
            return base.CanStore(item);
        }

        public override bool TryStore(ItemStack item)
        {
            if (kind != StationKind.Ranch || ItemCatalog.RanchProduct(item.id) == ItemId.None) return base.TryStore(item);
            if (!CanStore(item)) return false;
            for (int i = 0; i < item.count; i++)
                ranchAnimals[ranchResidents++] = item.id;
            labor = System.Math.Min(labor, BatchLabor);
            ranch.SetResidents(item.id, ranchResidents);
            return true;
        }

        void StartRanch()
        {
            var prefab = MagicRanchVisuals.Prefab;
            if (prefab == null)
            {
                Debug.LogError("Magic ranch prefab is missing.", this);
                return;
            }

            ranch = Instantiate(prefab, transform, false);
            DisplayStockAt(transform.InverseTransformPoint(ranch.Harvest.position));
            DisplayMaterialsAt(transform.InverseTransformPoint(ranch.Intake.position), tray: false);
            BuildingAssembly.ApplyIfRequested(this);
        }
    }
}
