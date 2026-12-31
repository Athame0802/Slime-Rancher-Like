using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SlimeRancher
{
    public sealed partial class WorkStation
    {
        internal int SaveWorkerOrder(SlimeAgent worker) => workers.IndexOf(worker);

        internal void CaptureProduction(PlotSave saved)
        {
            saved.facilityNumber = FacilityNumber;
            saved.recipe = recipeIndex;
            saved.ore = quarryMaterial;
            saved.labor = labor;
            saved.modeIds = modeProgress.Keys.ToArray();
            saved.modeLabor = saved.modeIds.Select(mode => modeProgress[mode]).ToArray();
            saved.animals = ranchAnimals.Take(ranchResidents).ToArray();
            saved.ranchTurn = ranchTurn;
            saved.glassOutput = glassOutput?.ToArray() ?? System.Array.Empty<ItemId>();
        }

        internal void RestoreProduction(PlotSave saved)
        {
            facilityNumber = saved.facilityNumber;
            recipeIndex = saved.recipe;
            if (System.Array.IndexOf(QuarryMaterials, saved.ore) >= 0) quarryMaterial = saved.ore;
            RestoreSave(saved);
            bool legacyFarmMaterial = kind == StationKind.Farm && FirstMaterial != ItemId.None && !Accepts(FirstMaterial);
            if (legacyFarmMaterial) SetAsideUnusedMaterials();
            if (kind == StationKind.Ranch && ranch != null)
            {
                foreach (var animal in saved.animals)
                    TryStore(new ItemStack(animal, 1));
                ranchTurn = Mathf.Clamp(saved.ranchTurn, 0, Mathf.Max(0, ranchResidents - 1));
                if (ranchResidents > 0) ranch.SetNursery(RanchAnimal);
            }
            glassOutput = saved.glassOutput.Length > 0 ? new Queue<ItemId>(saved.glassOutput) : null;
            SyncProductionMode();
            modeProgress.Clear();
            for (int i = 0; i < saved.modeIds.Length; i++) modeProgress[saved.modeIds[i]] = saved.modeLabor[i];
            if (kind == StationKind.Farm && HasOutput(ItemId.Carrot))
                GameManager.Instance.FirstCarrotShipped = true;
            labor = legacyFarmMaterial ? 0d : saved.labor;
        }
    }
}
