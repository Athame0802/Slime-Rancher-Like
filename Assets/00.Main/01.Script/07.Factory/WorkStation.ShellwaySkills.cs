using System;
using System.Collections.Generic;

namespace SlimeRancher
{
    public sealed partial class WorkStation
    {
        readonly HashSet<ItemId> soapDeliveries = new();
        SlimeAgent rhythmSource;
        float nextSoapStamp;

        ItemId RecipeMaterial => Kind == StationKind.Farm ? FirstMaterial : Input;
        bool NeedsMaterial => Kind != StationKind.Quarry && (Kind != StationKind.Ranch || ranchResidents > 0) &&
            !HasIngredients;

        internal void NoteRouteDelivery(ItemId item)
        {
            if (HasWorker(SlimeKind.SoapCrest)) soapDeliveries.Add(item);
        }

        void PrepareShellwayLabor(float threshold, float seconds)
        {
            if (meadowWorkers.Count == 0 || !IsReady || !CanFitProduction || !NeedsMaterial) return;
            foreach (var (worker, state) in meadowWorkers)
            {
                if (worker == null || worker.Kind != SlimeKind.WaterClock || !CanProduce(worker)) continue;
                state.preparedLabor = Math.Min(threshold * .25, state.preparedLabor + WorkRate(worker) * seconds);
                break;
            }
        }

        double ShellwayLabor(float threshold, float seconds, float now)
        {
            SlimeAgent drum = null;
            SlimeAgent soap = null;
            foreach (var worker in producingWorkers)
            {
                if (worker.Kind == SlimeKind.WaveDrum) drum ??= worker;
                if (worker.Kind == SlimeKind.SoapCrest) soap ??= worker;
            }

            double bonus = 0d;
            if (soap != null && now >= nextSoapStamp && skillHeadroom > 0d && ConsumeSoapDelivery())
            {
                nextSoapStamp = now + 20f;
                bonus += SpendSkillHeadroom(threshold * .08);
                soap.FlashSkill();
            }

            float coworkerSkill = 0;
            if (drum != null)
                foreach (var worker in producingWorkers)
                    if (worker != drum) coworkerSkill = Math.Max(coworkerSkill, WorkRate(worker));
            double rhythm = SpendSkillHeadroom(.10 * coworkerSkill * seconds);
            if (rhythm > 0d)
            {
                bonus += rhythm;
                if (rhythmSource != drum) drum.FlashSkill();
                rhythmSource = drum;
            }
            else rhythmSource = null;

            double remaining = threshold * .25;
            foreach (var worker in producingWorkers)
            {
                if (worker.Kind != SlimeKind.WaterClock || !meadowWorkers.TryGetValue(worker, out var state) ||
                    state.preparedLabor <= 0d || remaining <= 0d) continue;
                double released = SpendSkillHeadroom(Math.Min(remaining, state.preparedLabor));
                if (released <= 0d) break;
                bonus += released;
                remaining -= released;
                state.preparedLabor -= released;
                worker.FlashSkill();
                break;
            }
            return bonus;
        }

        bool ConsumeSoapDelivery()
        {
            if (Kind != StationKind.Crafting) return soapDeliveries.Remove(RecipeMaterial);
            foreach (var ingredient in SelectedRecipe.Ingredients)
                if (soapDeliveries.Remove(ingredient.id)) return true;
            return false;
        }
    }
}
