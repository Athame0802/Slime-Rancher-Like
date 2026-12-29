using System;
using System.Collections.Generic;

namespace SlimeRancher
{
    public sealed partial class WorkStation
    {
        const int GlassCapacity = 2;
        Queue<ItemId> glassOutput;
        bool outputWasFull, restartingAfterPickup;
        float nextChimneyBoost, nextSunsetBatch;
        int sunsetBatches;
        string lastThermometerHint = "";

        internal int GlassOutputCount => glassOutput?.Count ?? 0;
        bool GlassHasRoom => BatchOutputCount <= GlassCapacity - GlassOutputCount;
        bool HasGlassWorker
        {
            get
            {
                if (!GlassHasRoom) return false;
                foreach (var worker in workers)
                    if (worker != null && worker.Kind == SlimeKind.GlassFilm && CanProduce(worker)) return true;
                return false;
            }
        }

        bool CanUseOutput(SlimeAgent worker) => CanFitProduction ||
            (GlassHasRoom && worker != null && worker.Kind == SlimeKind.GlassFilm);

        void HoldInGlass(ItemStack product)
        {
            glassOutput ??= new Queue<ItemId>(GlassCapacity);
            for (int i = 0; i < product.count; i++) glassOutput.Enqueue(product.id);
        }

        internal string ThermometerHint
        {
            get
            {
                if (!IsReady || !HasWorker(SlimeKind.MoltenThermometer)) return "";
                if (!CanFitProduction && !HasGlassWorker) return "수령함 가득 참";
                if (!HasIngredients) return "재료 부족";
                foreach (var worker in workers)
                    if (worker != null && worker.hunger > 0f && !worker.IsEating) return "";
                return "먹이 부족";
            }
        }

        internal bool WaitingForProduction(SlimeAgent worker) =>
            IsReady && (!HasIngredients || !CanUseOutput(worker)) && worker.CanPerformWork;

        internal bool IsEmptyConsumableInput(ItemId item) => AvailableMaterial(item) == 0 && (kind switch
        {
            StationKind.Quarry or StationKind.Farm => false,
            StationKind.Crafting => SelectedRecipe.Uses(item),
            _ => Accepts(item)
        });

        void ObserveEmberglassStation()
        {
            while (GlassOutputCount > 0 && TryReturn(new ItemStack(glassOutput.Peek(), 1)))
                glassOutput.Dequeue();

            bool full = IsReady && !CanFitProduction;
            if (outputWasFull && !full) restartingAfterPickup = true;
            if (full) restartingAfterPickup = false;
            outputWasFull = full;

            string hint = ThermometerHint;
            if (hint.Length > 0 && hint != lastThermometerHint) WorkerOf(SlimeKind.MoltenThermometer)?.FlashSkill();
            lastThermometerHint = hint;
        }

        int ReadyBatches()
        {
            if (kind is StationKind.Farm or StationKind.Quarry or StationKind.FishTank) return OutputSpace / BatchOutputCount;
            if (kind != StationKind.Crafting)
                return Math.Min(OutputSpace / BatchOutputCount, AvailableMaterial(Input) / BatchInputCount);
            int batches = int.MaxValue;
            foreach (var ingredient in SelectedRecipe.Ingredients)
                batches = Math.Min(batches, AvailableMaterial(ingredient.id) / ingredient.count);
            return Math.Min(batches, OutputSpace / BatchOutputCount);
        }

        double EmberglassLabor(float threshold, float seconds, float now)
        {
            double bonus = 0;
            if (restartingAfterPickup && producingWorkers.Count > 0 && CanFitProduction)
            {
                restartingAfterPickup = false;
                if (now >= nextChimneyBoost)
                    foreach (var worker in producingWorkers)
                    {
                        if (worker.Kind != SlimeKind.ChimneyFlute) continue;
                        double boost = SpendSkillHeadroom(threshold * .08);
                        if (boost <= 0d) break;
                        bonus += boost;
                        nextChimneyBoost = now + 20f;
                        worker.FlashSkill();
                        break;
                    }
            }

            foreach (var worker in producingWorkers)
            {
                if (worker.Kind != SlimeKind.HeatShieldGlass) continue;
                int batches = ReadyBatches();
                float multiplier = batches >= 3 ? 1.3f : batches == 1 ? .85f : 1f;
                var state = meadowWorkers[worker];
                double change = (multiplier - 1f) * WorkRate(worker) * seconds;
                if (change > 0d) change = SpendSkillHeadroom(change);
                if (multiplier != state.heatMultiplier && change != 0d) worker.FlashSkill();
                state.heatMultiplier = multiplier;
                bonus += change;
                break;
            }
            return bonus;
        }

        void CompleteSunsetBatches(ItemId input, int inputCount, ItemStack product, float now)
        {
            foreach (var worker in workers)
            {
                if (worker.Kind != SlimeKind.SunsetWick || !meadowWorkers[worker].participated) continue;
                if (sunsetBatches < 4)
                {
                    sunsetBatches++;
                    return;
                }
                if (now < nextSunsetBatch || !HasRegularRecipe || Input != input || Output != product.id ||
                    skillHeadroom < BatchLabor) return;
                SpendSkillHeadroom(BatchLabor);
                ProduceUnit(input, inputCount, product);
                sunsetBatches = 0;
                nextSunsetBatch = now + 40f;
                worker.FlashSkill();
                return;
            }
        }
    }
}
