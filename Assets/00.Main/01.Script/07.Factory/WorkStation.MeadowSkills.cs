using System;
using System.Collections.Generic;
using SlimePrototype;
using UnityEngine;

namespace SlimeRancher
{
    public sealed partial class WorkStation
    {
        sealed class MeadowWorker
        {
            public float echoSeconds;
            public float heatMultiplier = 1f;
            public bool participated;
            public double preparedLabor;
        }

        readonly Dictionary<SlimeAgent, MeadowWorker> meadowWorkers = new();
        readonly List<SlimeAgent> producingWorkers = new();
        readonly SortedDictionary<ItemId, int> outingOutput = new();
        int reportOuting;
        SlimeAgent strawOwner, echoOwner;
        GameObject strawFigure;
        SlimePrototypeBody echoFigure, fadingEcho;
        int echoSlot = -1;
        float strawUntil, echoStartedAt, echoUntil, echoOpacity, fadingOpacity;
        double echoBatchRemaining;
        float flowerClockSeconds, nextDewFinish;
        int rainbowBatches;

        internal float OutputSuctionIntervalScale => HasWorker(SlimeKind.LeafParasol) ? 0.75f : 1f;
        internal void FlashOutputSuctionSkill() => WorkerOf(SlimeKind.LeafParasol)?.FlashSkill();
        internal bool HasWindEcho => echoOwner != null;
        float EchoPower => HasWindEcho ? 0.60f * WorkRate(echoOwner) : 0f;

        internal void AddOutingReport(List<string> notes)
        {
            var game = GameManager.Instance;
            if (game == null || game.Outing == 0 || !HasWorker(SlimeKind.FurrowPencil)) return;
            if (reportOuting != game.Outing || outingOutput.Count == 0)
            {
                notes.Add("이번 외출 생산 0개");
                return;
            }
            foreach (var entry in outingOutput)
                notes.Add($"이번 외출 생산 · {ItemCatalog.DisplayName(entry.Key)} {entry.Value}개");
        }

        bool HasWorker(SlimeKind species) => WorkerOf(species) != null;

        SlimeAgent WorkerOf(SlimeKind species)
        {
            foreach (var worker in workers)
                if (worker != null && worker.Kind == species) return worker;
            return null;
        }

        void RegisterMeadowWorker(SlimeAgent worker)
        {
            if (worker.Kind is SlimeKind.FlowerClock or SlimeKind.RainbowPod or SlimeKind.Windseed or SlimeKind.WaterClock
                or SlimeKind.HeatShieldGlass or SlimeKind.SunsetWick)
                meadowWorkers.Add(worker, new MeadowWorker());
        }

        void UnregisterMeadowWorker(SlimeAgent worker)
        {
            meadowWorkers.Remove(worker);
            if (worker == strawOwner) EndStraw();
            if (worker.Kind == SlimeKind.SoapCrest && !HasWorker(SlimeKind.SoapCrest)) soapDeliveries.Clear();
            if (worker.Kind == SlimeKind.FurrowPencil && !HasWorker(SlimeKind.FurrowPencil)) outingOutput.Clear();
        }

        void ResetBatchParticipation()
        {
            foreach (var state in meadowWorkers.Values) state.participated = false;
        }

        internal void WorkerLeftForMeal(SlimeAgent worker, float now)
        {
            if (worker.Kind != SlimeKind.StrawPillow || worker.Station != this ||
                strawOwner != null && now < strawUntil || now < worker.NextStrawEffigy || !HasRecipe) return;
            foreach (var other in workers)
            {
                if (other == worker || !CanProduce(other)) continue;
                EndStraw();
                strawOwner = worker;
                strawUntil = now + 6f;
                worker.NextStrawEffigy = now + 30f;
                strawFigure = worker.CreateWorkProjection(transform, "짚 인형", 0.68f);
                strawFigure.transform.position = WorkPosition(worker) + Vector3.up * 0.065f;
                worker.FlashSkill();
                return;
            }
        }

        void EndStraw()
        {
            strawOwner = null;
            RemoveProjection(strawFigure);
            strawFigure = null;
        }

        internal void ResetEchoWork(SlimeAgent owner)
        {
            if (meadowWorkers.TryGetValue(owner, out var state)) state.echoSeconds = 0f;
        }

        bool TryBeginEcho(SlimeAgent owner, float now)
        {
            int vacancy = FindVacantWorkSlot();
            if (HasWindEcho || vacancy < 0 || !HasRequiredSkill(owner) || !HasRegularRecipe) return false;
            echoOwner = owner;
            echoSlot = vacancy;
            echoStartedAt = now;
            echoUntil = now + 12f;
            echoBatchRemaining = 1f;
            echoOpacity = 0f;
            echoFigure = owner.CreateWorkProjection(transform, "바람 분신", 0f).GetComponent<SlimePrototypeBody>();
            echoFigure.expression = SlimeExpression.Focused;
            echoFigure.pull = 0f;
            UpdateEchoPose(now);
            return true;
        }

        internal void EndEcho(SlimeAgent owner)
        {
            if (owner != echoOwner) return;
            echoOwner = null;
            echoSlot = -1;
            if (echoFigure == null) return;
            ClearFadingEcho();
            fadingEcho = echoFigure;
            fadingOpacity = echoOpacity;
            echoFigure = null;
        }

        void ClearFadingEcho()
        {
            if (fadingEcho != null) RemoveProjection(fadingEcho.gameObject);
            fadingEcho = null;
        }

        static void RemoveProjection(GameObject projection)
        {
            if (projection == null) return;
            if (Application.isPlaying) Destroy(projection);
            else DestroyImmediate(projection);
        }

        double EchoContribution(float seconds, float now, float threshold)
        {
            if (echoSlot < 0) return 0f;
            if (echoOwner == null || echoOwner.Station == null || echoOwner.EchoStation != this ||
                !HasRegularRecipe || now - seconds >= echoUntil || !HasRequiredSkill(echoOwner))
            {
                EndEcho(echoOwner);
                return 0f;
            }

            float activeSeconds = Mathf.Max(0f, Mathf.Min(seconds, now - echoStartedAt) - Mathf.Max(0f, now - echoUntil));
            double remainingLabor = threshold * echoBatchRemaining;
            double contribution = SpendSkillHeadroom(Math.Min(remainingLabor, EchoPower * (double)activeSeconds));
            echoBatchRemaining = contribution == remainingLabor ? 0d : echoBatchRemaining - contribution / threshold;
            return contribution;
        }

        void UpdateEchoVisual(float now, float seconds)
        {
            if (fadingEcho != null)
            {
                fadingOpacity = Mathf.MoveTowards(fadingOpacity, 0f, seconds * 2.25f);
                fadingEcho.SetWorkshopLighting(kind == StationKind.Laundry, fadingOpacity);
                if (fadingOpacity == 0f) ClearFadingEcho();
            }
            if (echoFigure == null) return;
            echoOpacity = Mathf.MoveTowards(echoOpacity, .55f, seconds * 3.6f);
            echoFigure.SetWorkshopLighting(kind == StationKind.Laundry, echoOpacity);
            UpdateEchoPose(now);
        }

        void UpdateEchoPose(float now)
        {
            if (kind == StationKind.Laundry)
            {
                PlaceWasherModel(echoSlot, echoFigure.transform);
                return;
            }

            float sway = Mathf.Sin((now - echoStartedAt) * 7f);
            Vector3 position = AssignedPosition(echoSlot) + Vector3.up * (.15f + .04f * sway);
            Vector3 facing = SlimeNavigation.Flat(WorkFacing - position);
            if (facing == Vector3.zero) facing = transform.forward;
            echoFigure.transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing));
            echoFigure.verticalScale = 1f + .06f * sway;
            echoFigure.lean = new Vector2(.035f * sway, .04f);
        }

        // Only accepted labor counts. Pauses and a full shelf grant no extra swings.
        double HammerLabor(SlimeAgent worker, double acceptedSeconds)
        {
            if (kind != StationKind.Crafting || worker.Kind != SlimeKind.EchoHammer) return 0d;
            worker.HammerSeconds += acceptedSeconds;
            int strikes = (int)(worker.HammerSeconds / 6d);
            if (strikes == 0) return 0d;
            worker.HammerSeconds -= strikes * 6d;
            worker.FlashSkill();
            return strikes * 2d * WorkRate(worker);
        }

        void AdvanceProduction(float seconds, float now)
        {
            if (strawOwner == null || strawOwner.CanPerformWork || now >= strawUntil) EndStraw();
            float threshold = BatchLabor;
            PrepareShellwayLabor(threshold, seconds);
            if (!HasRecipe || (producingWorkers.Count == 0 && !HasWindEcho))
            {
                rhythmSource = null;
                if (HasWindEcho && (!HasRecipe || now >= echoUntil)) EndEcho(echoOwner);
                return;
            }

            double proposedLabor = 0d;
            foreach (var worker in producingWorkers)
                proposedLabor += WorkRate(worker) * worker.WorkSeconds(seconds);
            double frameBudget = RateLimit * (double)seconds;
            int readyBatches = CanFitProduction ? ReadyBatches() : 1;
            double roomForLabor = Math.Max(0d, threshold * (double)readyBatches - labor);
            double nativeLabor = Math.Min(proposedLabor, Math.Min(frameBudget, roomForLabor));
            if (nativeLabor > 0d) PlayWorkSound(now);
            double hammerLabor = 0d;
            if (proposedLabor > 0d)
            {
                double scale = nativeLabor / proposedLabor;
                foreach (var worker in producingWorkers)
                {
                    double accepted = worker.WorkSeconds(seconds) * scale;
                    worker.SpendWorkSeconds(accepted);
                    hammerLabor += HammerLabor(worker, accepted);
                }
            }
            skillHeadroom = Math.Min(threshold, skillHeadroom + Math.Max(0d, frameBudget - nativeLabor));
            double extraLabor = hammerLabor + ShellwayLabor(threshold, seconds, now) + EmberglassLabor(threshold, seconds, now);
            if (strawFigure != null)
            {
                strawFigure.SetActive(nativeLabor > 0);
                if (nativeLabor > 0)
                    extraLabor += SpendSkillHeadroom(0.25f * WorkRate(strawOwner) * seconds);
            }
            var manager = GameManager.Instance;
            bool tutorial = kind == StationKind.Farm && Output == ItemId.Carrot &&
                manager && !manager.FirstCarrotShipped;
            if (tutorial && nativeLabor > 0)
            {
                // Keep normal labor units for the progress bar and v2 saves.
                labor = Math.Min(threshold, labor + threshold * (double)seconds / 7d);
                if (threshold - labor < 1e-5) labor = threshold;
            }
            else labor += Math.Max(0d, nativeLabor + extraLabor);

            bool usedFlowerClock = false;
            foreach (var worker in producingWorkers)
            {
                if (tutorial) break;
                if (!meadowWorkers.TryGetValue(worker, out var state)) continue;
                switch (worker.Kind)
                {
                    case SlimeKind.FlowerClock:
                        if (usedFlowerClock || nativeLabor <= 0d) break;
                        usedFlowerClock = true;
                        flowerClockSeconds = Mathf.Min(20f, flowerClockSeconds + seconds);
                        if (flowerClockSeconds >= 20f)
                        {
                            double bonus = SpendSkillHeadroom(Math.Clamp(threshold * 0.95f - labor, 0d, threshold * 0.12f));
                            labor += bonus;
                            if (bonus > 0d)
                            {
                                flowerClockSeconds = 0f;
                                worker.FlashSkill();
                            }
                        }
                        break;
                    case SlimeKind.Windseed:
                        if (worker.EchoStation == null) break;
                        state.echoSeconds = Mathf.Min(6f, state.echoSeconds + seconds);
                        if (state.echoSeconds < 6f || now < worker.NextWindEcho ||
                            !worker.EchoStation.TryBeginEcho(worker, now)) break;
                        state.echoSeconds = 0f;
                        worker.NextWindEcho = now + 40f;
                        worker.FlashSkill();
                        break;
                }
            }
            double echoLabor = EchoContribution(seconds, now, threshold);
            if (!tutorial) labor += echoLabor;
            if (echoLabor > 0d && labor < threshold && threshold - labor < 1e-9) labor = threshold;
            if (!tutorial && labor >= threshold * 0.95f && labor < threshold)
            {
                foreach (var worker in producingWorkers)
                {
                    if (worker.Kind != SlimeKind.Dewseed || now < nextDewFinish || skillHeadroom < threshold - labor) continue;
                    nextDewFinish = now + 20f;
                    labor += SpendSkillHeadroom(threshold - labor);
                    worker.FlashSkill();
                    break;
                }
            }

            MarkBatchParticipation();
            ItemId batchInput = Input;
            ItemId batchOutput = Output;
            while (labor >= threshold && HasRecipe && Input == batchInput && Output == batchOutput)
            {
                CompleteBatch(now);
                if (tutorial) manager.FirstCarrotShipped = true;
                if (kind == StationKind.Ranch) AdvanceRanchTurn();
                labor -= threshold;
                ResetBatchParticipation();
                if (labor > 0f && nativeLabor > 0f) MarkBatchParticipation();
            }
            labor = Math.Min(labor, threshold);
            if (HasWindEcho && (echoBatchRemaining <= 0d || now >= echoUntil || !HasRecipe))
                EndEcho(echoOwner);
        }

        void MarkBatchParticipation()
        {
            foreach (var worker in producingWorkers)
                if (worker.Kind is SlimeKind.RainbowPod or SlimeKind.SunsetWick)
                    meadowWorkers[worker].participated = true;
        }

        internal uint BatchSerial { get; private set; }

        void CompleteBatch(float now)
        {
            BatchSerial++;
            var input = Input;
            var output = Output;
            var product = new ItemStack(output, BatchOutputCount);
            int inputCount = BatchInputCount;
            GameSound batchSound = kind switch
            {
                StationKind.Farm => GameSound.ProduceFarm,
                StationKind.Quarry => GameSound.ProduceQuarry,
                StationKind.Smelter => GameSound.ProduceSmelter,
                StationKind.Laundry => GameSound.ProduceLaundry,
                StationKind.FishTank => GameSound.ProduceRanch,
                StationKind.Ranch => GameSound.ProduceRanch,
                _ => GameSound.ProduceCraft,
            };
            if (!CanFitProduction)
            {
                ProduceUnit(input, inputCount, product, intoGlass: true);
                GameManager.PlayWorldSound(batchSound, transform.position, .57f);
                foreach (var worker in producingWorkers)
                    if (worker.Kind == SlimeKind.GlassFilm) { worker.FlashSkill(); break; }
                return;
            }
            ProduceUnit(input, inputCount, product);
            GameManager.PlayWorldSound(batchSound, transform.position, .57f);
            if (kind == StationKind.Quarry)
            {
                foreach (var miner in producingWorkers)
                {
                    if (miner.Kind != SlimeKind.WhiteVeinBell) continue;
                    miner.VeinBatches++;
                    if (miner.VeinBatches < 3) continue;
                    miner.VeinBatches = 0;
                    if (OutputSpace > 0 && TryReturn(new ItemStack(output, 1)))
                    {
                        RecordProduction(1);
                        miner.FlashSkill();
                    }
                }
            }
            CompleteSunsetBatches(input, inputCount, product, now);
            // A seedless production batch can yield one extra unit. A recipe that
            // consumes ingredients keeps the normal ratio of inputs to output.
            var rainbowProduct = kind is StationKind.Farm or StationKind.Quarry or StationKind.FishTank ? new ItemStack(output, 1) : product;
            bool bonusSpace = IsReady && HasIngredients && Input == input && Output == output &&
                OutputSpace >= rainbowProduct.count;
            foreach (var worker in workers)
            {
                if (worker.Kind != SlimeKind.RainbowPod) continue;
                var state = meadowWorkers[worker];
                if (!state.participated) continue;
                double bonusCost = BatchLabor * ((double)rainbowProduct.count / product.count);
                if (rainbowBatches == 4 && bonusSpace && skillHeadroom >= bonusCost)
                {
                    SpendSkillHeadroom(bonusCost);
                    ProduceUnit(input, inputCount, rainbowProduct);
                    rainbowBatches = 0;
                    worker.FlashSkill();
                }
                else if (rainbowBatches < 4) rainbowBatches++;
                break;
            }
        }

        void ProduceUnit(ItemId input, int inputCount, ItemStack product, bool intoGlass = false)
        {
            if (kind == StationKind.Crafting)
            {
                foreach (var ingredient in SelectedRecipe.Ingredients)
                    for (int i = 0; i < ingredient.count; i++) TryConsume(ingredient.id);
            }
            else if (input != ItemId.None)
                for (int i = 0; i < inputCount; i++) TryConsume(input);
            RecordProduction(product.count);
            if (intoGlass) HoldInGlass(product);
            else
            {
                TryReturn(product);
                if (!CanFitProduction) outputWasFull = true;
            }
            var game = GameManager.Instance;
            if (game == null || game.PlayerZone == ZoneType.Factory || game.Outing == 0) return;
            var recorder = WorkerOf(SlimeKind.FurrowPencil);
            if (recorder == null) return;
            if (reportOuting != game.Outing)
            {
                outingOutput.Clear();
                reportOuting = game.Outing;
            }
            outingOutput.TryGetValue(product.id, out int count);
            outingOutput[product.id] = count + product.count;
            recorder.FlashSkill();
        }
    }
}
