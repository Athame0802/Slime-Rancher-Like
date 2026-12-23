using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    public sealed partial class WorkStation
    {
        internal const int ShelfUpgradePrice = 165;
        internal const int ExpandedShelfCapacity = 45;
        internal static readonly ItemId[] QuarryMaterials =
            { ItemId.CopperOre, ItemId.IronOre, ItemId.Sand, ItemId.Clay, ItemId.RockSalt };
        internal static readonly ItemId[] SmelterMaterials =
            { ItemId.None, ItemId.CopperOre, ItemId.IronOre, ItemId.Sand, ItemId.Clay };

        readonly Dictionary<int, double> modeProgress = new();
        int progressMode;
        double skillHeadroom;
        ItemId quarryMaterial = ItemId.CopperOre, smelterMaterial;
        bool expandedShelf;

        internal bool ShelfExpanded => expandedShelf;
        protected override int OutputCapacity => expandedShelf ? ExpandedShelfCapacity : base.OutputCapacity;
        internal int SmelterMode => Array.IndexOf(SmelterMaterials, smelterMaterial);

        internal bool ExpandShelf(PlayerController player)
        {
            if (!IsReady || expandedShelf || GameManager.Instance == null ||
                GameManager.Instance.Money < ShelfUpgradePrice ||
                !player.Inventory.Has(ItemId.AssemblyKit)) return false;
            expandedShelf = true;
            player.Inventory.Take(ItemId.AssemblyKit);
            GameManager.TrySpend(ShelfUpgradePrice);
            return true;
        }

        internal static float WorkRate(int stat) => stat switch
        {
            <= 0 => 0f,
            1 => 1f,
            2 => 1.23f,
            3 => 1.40f,
            4 => 1.54f,
            _ => 1.65f
        };

        float WorkRate(SlimeAgent worker) => WorkRate(worker.Skill(RequiredSkill));

        float RateLimit => kind switch
        {
            StationKind.Farm => 3f,
            StationKind.Quarry => 2.6f,
            StationKind.Smelter => 1.65f,
            StationKind.Laundry or StationKind.Ranch => 2.2f,
            _ => 2.4f
        };

        static float CropLabor(ItemId crop) => ItemCatalog.FoodFullness(crop) switch
        {
            <= 40f => 80f,
            <= 45f => 98f,
            <= 50f => 120f,
            <= 55f => 140f,
            _ => 160f
        };

        internal string FarmBalance
        {
            get
            {
                if (FirstMaterial == ItemId.None) return "";
                float fullness = ItemCatalog.FoodFullness(FirstMaterial);
                int recommended = fullness <= 50f ? 1 : 2;
                if (Assigned == 0) return $"권장 마법 {recommended}";
                double rate = 0;
                foreach (var worker in workers)
                    if (worker != null) rate += WorkRate(worker);
                int harvests = (int)Math.Floor(135d * rate / CropLabor(FirstMaterial));
                return $"권장 마법 {recommended} · 자급 {harvests * 3 * fullness:0}/{100 * Assigned}";
            }
        }

        ItemId SmelterInput
        {
            get
            {
                if (smelterMaterial != ItemId.None) return smelterMaterial;
                // Finish a running batch before switching to newly delivered materials.
                var workingInput = (ItemId)progressMode;
                if (labor > 0d && CanRefine(workingInput) &&
                    AvailableMaterial(workingInput) >= SmelterInputCount(workingInput)) return workingInput;
                for (int i = 1; i < SmelterMaterials.Length; i++)
                    if (AvailableMaterial(SmelterMaterials[i]) >= SmelterInputCount(SmelterMaterials[i])) return SmelterMaterials[i];
                return ItemId.None;
            }
        }

        internal static bool CanRefine(ItemId item) => item != ItemId.None && Array.IndexOf(SmelterMaterials, item) >= 0;
        static int SmelterInputCount(ItemId item) => item == ItemId.Sand ? 3 : item == ItemId.Clay ? 2 : 1;
        internal static ItemId RefinedProduct(ItemId input) => input switch
        {
            ItemId.CopperOre => ItemId.CopperIngot,
            ItemId.IronOre => ItemId.IronIngot,
            ItemId.Sand => ItemId.Glass,
            ItemId.Clay => ItemId.FiredClay,
            _ => ItemId.None
        };

        internal void SetSmelterMode(int index)
        {
            if (kind != StationKind.Smelter || index < 0 || index >= SmelterMaterials.Length) return;
            smelterMaterial = SmelterMaterials[index];
            SyncProductionMode();
        }

        int BatchInputCount => kind == StationKind.Smelter ? SmelterInputCount(Input) : 1;
        int BatchOutputCount => kind switch
        {
            StationKind.Farm => 3,
            StationKind.Quarry => Output == ItemId.RockSalt ? 1 : 2,
            StationKind.Smelter when Input is ItemId.Sand or ItemId.Clay => 2,
            StationKind.Crafting => SelectedRecipe.Output.count,
            _ => 1
        };

        void SyncProductionMode()
        {
            int mode = kind switch
            {
                StationKind.Farm or StationKind.Quarry => (int)Output,
                StationKind.Smelter => (int)Input,
                StationKind.Crafting => RecipeIndex,
                _ => 0
            };
            if (mode == progressMode) return;
            modeProgress[progressMode] = labor;
            progressMode = mode;
            labor = modeProgress.TryGetValue(mode, out var saved) ? saved : 0d;
            skillHeadroom = 0d;
            ResetBatchParticipation();
            foreach (var state in meadowWorkers.Values) state.preparedLabor = 0d;
            EndEcho(echoOwner);
        }

        double SpendSkillHeadroom(double requested)
        {
            double credited = Math.Min(Math.Max(0d, requested), skillHeadroom);
            skillHeadroom -= credited;
            return credited;
        }
    }
}
