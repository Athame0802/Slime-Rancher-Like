using UnityEngine;

namespace SlimeRancher
{
    public sealed partial class WorkStation
    {
        const int RanchCapacity = 3;
        MagicRanchVisuals ranch;
        int ranchResidents;

        float RanchBatchLabor => 72f / (1f + .125f * Mathf.Max(0, ranchResidents - 1));
        internal Vector3 RanchThrowTarget => ranch.Intake.position;

        public override bool CanStore(ItemStack item)
        {
            if (kind == StationKind.Ranch && item.id == ItemId.LiveFieldRabbit)
                return IsReady && !item.Empty && item.count <= RanchCapacity - ranchResidents;
            return base.CanStore(item);
        }

        public override bool TryStore(ItemStack item)
        {
            if (kind != StationKind.Ranch || item.id != ItemId.LiveFieldRabbit) return base.TryStore(item);
            if (!CanStore(item)) return false;
            ranchResidents += item.count;
            labor = System.Math.Min(labor, BatchLabor);
            ranch.SetResidents(ranchResidents);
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
