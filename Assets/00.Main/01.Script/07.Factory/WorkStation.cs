using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    public enum StationKind { Farm, Quarry, Smelter, Laundry, Ranch, Crafting, FishTank }

    public sealed partial class WorkStation : StockPoint
    {
        static readonly Vector3[] FarmSeats =
        {
            new(-1.05f, 0f, 2.94f), new(1.02f, 0f, 2.83f),
            new(-2.63f, 0f, 1.75f), new(-3.25f, 0f, 0.02f),
            new(-2.70f, 0f, -1.77f), new(-1.02f, 0f, -2.98f),
            new(1.00f, 0f, -2.92f)
        };

        // Each miner has two walkable work spots on the open side of the hoist.
        static readonly Vector3[] MiningSpots =
        {
            new(-2.73f, 0f, 0.97f), new(-3.53f, 0f, 2.42f),
            new(-1.79f, 0f, 2.46f), new(-2.38f, 0f, 3.93f),
            new(-0.39f, 0f, 2.56f), new(-0.76f, 0f, 4.24f),
            new(1.03f, 0f, 2.48f), new(1.03f, 0f, 4.16f),
            new(2.28f, 0f, 0.68f), new(3.26f, 0f, 2.16f)
        };

        [SerializeField] StationKind kind;
        readonly List<SlimeAgent> workers = new List<SlimeAgent>();
        readonly SlimeAgent[] workSlots = new SlimeAgent[FarmSeats.Length];
        readonly Vector3?[] alternateSeats = new Vector3?[FarmSeats.Length];
        readonly List<Vector3>[] rejectedSeats = new List<Vector3>[FarmSeats.Length];
        readonly int[] farmPowers = new int[FarmSeats.Length];
        readonly List<SlimeAgent> activeWorkers = new List<SlimeAgent>();
        WorkshopMachines machines;
        readonly Transform[] drums = new Transform[3];
        readonly Transform[] washWater = new Transform[3];
        readonly ParticleSystem[] workParticles = new ParticleSystem[7];
        readonly int[] miningNode = new int[5];
        readonly bool[] walkingToNextMiningSpot = new bool[5];
        readonly Vector3[] miningDeparture = new Vector3[5];
        readonly float[] miningUntil = new float[5];
        float nextWorkSoundAt;
        double labor;
        bool buildFarm;
        MagicFarmVisuals farm;

        public StationKind Kind => kind;
        public int Assigned => workers.Count;
        public int WorkerCapacity => kind switch
        {
            StationKind.Farm => FarmSeats.Length, StationKind.Laundry or StationKind.Ranch or StationKind.Crafting or StationKind.FishTank => 3,
            StationKind.Smelter => 1, _ => 5
        };
        internal int AvailableWorkerSlots
        {
            get
            {
                if (!isActiveAndEnabled || !IsReady) return 0;
                int available = 0;
                for (int slot = 0; slot < WorkerCapacity; slot++)
                    if (IsVacantWorkSlot(slot)) available++;
                return available;
            }
        }
        public bool IsOccupied => Assigned > 0;
        public override bool IsReady => base.IsReady && (kind switch
        {
            StationKind.Farm => farm != null && !farm.IsBuilding,
            StationKind.Ranch => ranch != null,
            StationKind.Crafting => crafting != null,
            StationKind.FishTank => fishTank != null,
            _ => true
        });
        internal override float ConstructionProgress => farm != null && farm.IsBuilding
            ? farm.ConstructionProgress : base.ConstructionProgress;
        protected override float GatheringRadius => kind == StationKind.Smelter ? 3.45f : 4.05f;
        public Vector3 WorkFacing => farm != null ? farm.LanternPosition : ranch != null ? ranch.LanternPosition : transform.position;
        public WorkSkill RequiredSkill => kind switch
        {
            StationKind.Quarry => WorkSkill.Mining, StationKind.Smelter => WorkSkill.Fire,
            StationKind.Laundry or StationKind.FishTank => WorkSkill.Water, StationKind.Crafting => WorkSkill.Crafting, _ => WorkSkill.Magic
        };
        internal string RequiredSkillName => RequiredSkill switch
        {
            WorkSkill.Mining => "채광", WorkSkill.Fire => "불",
            WorkSkill.Water => "물", WorkSkill.Crafting => "제작", _ => "마법"
        };
        public SlimeMotion Motion => kind switch
        {
            StationKind.Quarry or StationKind.Crafting => SlimeMotion.Mine, StationKind.Smelter => SlimeMotion.Smelt,
            StationKind.Laundry or StationKind.FishTank => SlimeMotion.Wash, _ => SlimeMotion.Farm
        };
        public ItemId Output => kind switch
        {
            StationKind.Quarry => quarryMaterial,
            StationKind.Smelter => RefinedProduct(Input),
            StationKind.Laundry => ItemId.CleanLaundry,
            StationKind.Ranch => ItemCatalog.RanchProduct(RanchAnimal),
            StationKind.Crafting => SelectedRecipe.Output.id,
            StationKind.Farm or StationKind.FishTank => Accepts(FirstMaterial) ? FirstMaterial : ItemId.None,
            _ => ItemId.None
        };
        ItemId Input => kind switch
        {
            StationKind.Smelter => SmelterInput,
            StationKind.Laundry => ItemId.Laundry, StationKind.Ranch => FirstAvailableMaterial, _ => ItemId.None
        };
        int facilityNumber;
        internal int FacilityNumber
        {
            get
            {
                var plan = FactoryExpansion.Active;
                if (facilityNumber > 0 || !plan || GameManager.Instance?.IsRestoring == true)
                    return facilityNumber;
                int highest = 0;
                foreach (var plot in plan.plots)
                    if (plot.Stock is WorkStation other && other.kind == kind)
                        highest = Mathf.Max(highest, other.facilityNumber);
                return facilityNumber = highest + 1;
            }
        }
        public override string StockName => FacilityNumber > 0 ? $"{NameOf(kind)} {facilityNumber}" : NameOf(kind);
        internal string ProductionJob
        {
            get
            {
                ItemId output = Output;
                if (output == ItemId.None) return kind switch
                {
                    StationKind.Farm => "작물 대기",
                    StationKind.Ranch => "동물 대기",
                    StationKind.FishTank => "생선 대기",
                    _ => "제련 재료 대기"
                };
                string job = kind switch
                {
                    StationKind.Farm => $"{ItemCatalog.DisplayName(output)} 재배",
                    StationKind.Quarry => $"{ItemCatalog.DisplayName(output)} 채광",
                    StationKind.Smelter => $"{ItemCatalog.DisplayName(output)} 제련",
                    StationKind.Laundry => "빨랫감 세탁",
                    StationKind.FishTank => $"{ItemCatalog.DisplayName(output)} 양식",
                    StationKind.Ranch => $"{ItemCatalog.DisplayName(RanchAnimal)} 사육",
                    _ => $"{SelectedRecipe.Name} 제작"
                };
                return HasRecipe && (producingWorkers.Count > 0 || HasWindEcho) ? job : job + " 대기";
            }
        }

        internal string ProductionWork => Output == ItemId.None ? "작업량 0/0 (0%)" :
            $"작업량 {labor:0.#}/{BatchLabor:0.#} ({ProductionProgress:0%})";

        public static string NameOf(StationKind type) => type switch
        {
            StationKind.Quarry => "채석장", StationKind.Smelter => "제련소",
            StationKind.Laundry => "세탁소", StationKind.Ranch => "마법 목장", StationKind.Crafting => "제작소",
            StationKind.FishTank => "수조", _ => "마법 농장"
        };

        public void Configure(StationKind type, bool animateConstruction = false)
        {
            kind = type;
            buildFarm = animateConstruction && type == StationKind.Farm;
        }

        protected override bool SeparateMaterials => kind != StationKind.Quarry;
        protected override int MaterialCapacity => kind switch { StationKind.Farm or StationKind.FishTank => 1, StationKind.Ranch => 12, _ => base.OutputCapacity };
        protected override bool Accepts(ItemId id) => kind switch
        {
            StationKind.Smelter => CanRefine(id),
            StationKind.Laundry => id == ItemId.Laundry,
            StationKind.Farm => ItemCatalog.IsFarmCrop(id),
            StationKind.FishTank => ItemCatalog.CategoryOf(id) == FoodCategory.Fish,
            StationKind.Ranch => ItemCatalog.IsRanchFeed(id),
            StationKind.Crafting => SelectedRecipe.Uses(id),
            _ => false
        };

        protected override void MaterialsChanged()
        {
            if (kind is not (StationKind.Farm or StationKind.FishTank)) return;
            SyncProductionMode();
            if (kind == StationKind.Farm) farm?.SetCrop(Output);
        }

        public void SetOre(ItemId ore)
        {
            if (kind != StationKind.Quarry || System.Array.IndexOf(QuarryMaterials, ore) < 0 || ore == Output ||
                ore == ItemId.RockSalt && !GameManager.HasVisited(ZoneType.Beach)) return;
            quarryMaterial = ore;
            SyncProductionMode();
        }

        internal bool HasRequiredSkill(SlimeAgent slime) => slime != null && slime.Skill(RequiredSkill) > 0;

        // Display assignment order without moving seated workers when a slot is released.
        internal SlimeAgent AssignedWorker(int index) => workers[index];

        internal void CollectExtras(List<ItemStack> result)
        {
            for (int i = 0; i < ranchResidents; i++) result.Add(new ItemStack(ranchAnimals[i], 1));
            while (GlassOutputCount > 0) result.Add(new ItemStack(glassOutput.Dequeue(), 1));
        }

        internal void ResetMovedSeats()
        {
            for (int i = 0; i < workSlots.Length; i++)
            {
                alternateSeats[i] = null;
                rejectedSeats[i]?.Clear();
                if (kind != StationKind.Quarry || i >= WorkerCapacity) continue;
                walkingToNextMiningSpot[i] = false;
                miningUntil[i] = 0f;
            }
        }

        public bool Assign(SlimeAgent slime)
        {
            if (!HasRequiredSkill(slime) || slime.IsSucked || !isActiveAndEnabled || !IsReady) return false;
            if (workers.Contains(slime)) return true;
            int slot = FindVacantWorkSlot();
            if (slot < 0) return false;
            if (slime.Station != null) slime.Station.Release(slime);
            workSlots[slot] = slime;
            if (kind == StationKind.Quarry) miningNode[slot] = slot * 2;
            workers.Add(slime);
            if (kind == StationKind.Quarry && !CanOccupyAssignedPosition(slime)) TryRedirectWorker(slime);
            RegisterMeadowWorker(slime);
            slime.BeginWork(this, WorkPosition(slime));
            return true;
        }

        int FindVacantWorkSlot()
        {
            for (int slot = 0; slot < WorkerCapacity; slot++)
                if (IsVacantWorkSlot(slot)) return slot;
            return -1;
        }

        bool IsVacantWorkSlot(int slot) => slot != echoSlot && workSlots[slot] == null;

        public void Release(SlimeAgent slime)
        {
            if (!workers.Remove(slime) || slime == null) return;
            UnregisterMeadowWorker(slime);
            int slot = System.Array.IndexOf(workSlots, slime);
            if (slot >= 0)
            {
                workSlots[slot] = null;
                alternateSeats[slot] = null;
                rejectedSeats[slot]?.Clear();
                if (kind == StationKind.Quarry)
                {
                    miningUntil[slot] = 0f;
                    walkingToNextMiningSpot[slot] = false;
                }
            }
            slime.EndWork();
        }

        void OnDisable()
        {
            for (int i = workers.Count - 1; i >= 0; i--) Release(workers[i]);
            EndEcho(echoOwner);
            ClearFadingEcho();
            if (farm != null) farm.ClearMagic();
        }

        public Vector3 WorkPosition(SlimeAgent slime)
        {
            int index = Mathf.Max(0, System.Array.IndexOf(workSlots, slime));
            return alternateSeats[index] ?? AssignedPosition(index);
        }

        Vector3 AssignedPosition(int index)
        {
            if (kind == StationKind.Laundry)
                return transform.TransformPoint(new Vector3((index - 1) * 1.93f, 0f, 1.52f));
            if (kind == StationKind.FishTank)
                return transform.TransformPoint(new Vector3((index - 1) * 1.48f, 0f, 2.15f));
            if (kind == StationKind.Ranch)
                return transform.TransformPoint(new Vector3((index - 1) * 1.58f, 0f, index == 1 ? 2.85f : 3.34f));
            if (kind == StationKind.Crafting)
                return transform.TransformPoint(new Vector3((index - 1) * 1.27f, 0f, index == 1 ? 1.96f : 2.58f));
            if (kind == StationKind.Farm)
                return transform.TransformPoint(FarmSeats[index]);
            if (kind == StationKind.Smelter)
                return transform.TransformPoint(new Vector3(0f, 0f, 1.79f));
            return transform.TransformPoint(MiningSpots[miningNode[index]]);
        }

        internal bool AtWorkPosition(SlimeAgent slime)
        {
            Vector3 delta = slime.transform.position - WorkPosition(slime);
            return Mathf.Abs(delta.y) < 0.37f && SlimeNavigation.Flat(delta).sqrMagnitude < 0.23f * 0.23f;
        }

        internal Vector3 WorkingDirection(SlimeAgent slime) =>
            kind is StationKind.Laundry or StationKind.Smelter ? transform.forward : WorkFacing - slime.transform.position;

        internal void PlaceWasherModel(SlimeAgent slime, Transform model) =>
            PlaceWasherModel(Mathf.Max(0, System.Array.IndexOf(workSlots, slime)), model);

        void PlaceWasherModel(int slot, Transform model)
        {
            machines.WasherPose(slot, out var localCenter, out float roll);
            const float scale = 0.34f;
            Quaternion rotation = transform.rotation * Quaternion.AngleAxis(roll, Vector3.forward);
            // Rotate around the middle of the jelly so its base stays within the drum.
            model.SetPositionAndRotation(transform.TransformPoint(localCenter) - rotation * Vector3.up * (0.45f * scale), rotation);
            model.localScale = Vector3.one * scale;
        }

        internal bool IsMovingBetweenWorkSpots(SlimeAgent slime)
        {
            if (kind != StationKind.Quarry) return false;
            int slot = System.Array.IndexOf(workSlots, slime);
            return slot >= 0 && walkingToNextMiningSpot[slot];
        }

        internal bool TryRedirectWorker(SlimeAgent slime)
        {
            int slot = System.Array.IndexOf(workSlots, slime);
            if (slot < 0) return false;
            Vector3 failed = WorkPosition(slime);
            var rejected = rejectedSeats[slot] ??= new List<Vector3>();
            if (!IsRejected(slot, failed)) rejected.Add(failed);
            if (!TryFindWorkSeat(slime, slot, AssignedPosition(slot), failed, out var target))
            {
                if (kind != StationKind.Quarry || !walkingToNextMiningSpot[slot]) return false;
                target = miningDeparture[slot];
                if (!CanReserveSeat(slime, slot, target) || !slime.TryStandAt(target, out _)) return false;
                miningNode[slot] ^= 1;
            }
            alternateSeats[slot] = target;
            return true;
        }

        bool TryFindWorkSeat(SlimeAgent slime, int slot, Vector3 center, Vector3 previous, out Vector3 seat)
        {
            // Reserve a clear seat here. Movement checks its route under the shared frame budget.
            Vector3 outward = SlimeNavigation.Flat(center - transform.position).normalized;
            if (outward == Vector3.zero) outward = transform.forward;
            for (int ring = 1; ring <= 3; ring++)
                for (int point = 0; point < 10; point++)
                {
                    float angle = ((point + 1) / 2) * (point % 2 == 0 ? -36f : 36f);
                    Vector3 candidate = center + Quaternion.AngleAxis(angle, Vector3.up) * outward * (0.95f * ring);
                    if (SlimeNavigation.Flat(candidate - previous).sqrMagnitude < 0.90f * 0.90f ||
                        !CanReserveSeat(slime, slot, candidate) || !slime.TryStandAt(candidate, out seat)) continue;
                    return true;
                }
            seat = default;
            return false;
        }

        bool CanReserveSeat(SlimeAgent slime, int slot, Vector3 point)
        {
            if (IsRejected(slot, point) || kind == StationKind.Quarry && transform.InverseTransformPoint(point).z < .40f ||
                GameManager.IsInsideFactory(transform.position + Vector3.up * .5f) &&
                !GameManager.IsInsideFactory(point + Vector3.up * .5f)) return false;
            foreach (var other in workers)
            {
                if (other == null || other == slime) continue;
                float spacing = slime.SpawnRadius + other.SpawnRadius + 0.18f;
                if ((point - WorkPosition(other)).sqrMagnitude < spacing * spacing) return false;
            }
            return true;
        }

        internal bool CanOccupyAssignedPosition(SlimeAgent slime)
        {
            int slot = System.Array.IndexOf(workSlots, slime);
            return slot >= 0 && CanReserveSeat(slime, slot, WorkPosition(slime));
        }

        bool IsRejected(int slot, Vector3 point)
        {
            var rejected = rejectedSeats[slot];
            if (rejected == null) return false;
            foreach (var prior in rejected)
                if ((point - prior).sqrMagnitude < .50f * .50f) return true;
            return false;
        }

        internal void InterruptMiningWalk(SlimeAgent slime)
        {
            if (kind != StationKind.Quarry) return;
            int slot = System.Array.IndexOf(workSlots, slime);
            if (slot >= 0) walkingToNextMiningSpot[slot] = false;
        }

        bool HasIngredients => kind switch
        {
            StationKind.Farm or StationKind.FishTank => Output != ItemId.None && AvailableMaterial(Output) > 0,
            StationKind.Quarry => true,
            StationKind.Crafting => CraftMaterialsReady(),
            StationKind.Ranch => ranchResidents > 0 && Input != ItemId.None,
            _ => Input != ItemId.None && AvailableMaterial(Input) >= BatchInputCount
        };
        bool HasRegularRecipe => IsReady && HasIngredients && CanFitProduction;
        bool HasRecipe => IsReady && HasIngredients && (CanFitProduction || HasGlassWorker);

        float BatchLabor => kind switch
        {
            StationKind.Ranch => RanchBatchLabor,
            StationKind.Crafting => SelectedRecipe.Labor,
            StationKind.Farm or StationKind.FishTank => ItemCatalog.FoodStats(Output).labor,
            StationKind.Quarry => Output switch
            {
                ItemId.IronOre => 50f, ItemId.Sand => 24f, ItemId.Clay => 36f, _ => 32f
            },
            StationKind.Smelter => Input switch
            {
                ItemId.IronOre => 55f, ItemId.Sand => 42f, ItemId.Clay => 48f, _ => 38f
            },
            _ => 60f
        };
        internal float ProductionProgress => Mathf.Clamp01((float)(labor / BatchLabor));

        internal string ProductionStopReason(SlimeAgent worker)
        {
            if (!HasRequiredSkill(worker)) return "스탯 연결 대기";
            if (!HasIngredients) return "재료 부족";
            if (!CanUseOutput(worker)) return "출력 포화";
            return "";
        }

        public bool IsProducing(SlimeAgent slime) => HasRecipe && CanUseOutput(slime) && CanProduce(slime);

        bool CanProduce(SlimeAgent slime)
        {
            return HasRequiredSkill(slime) && slime.CanProduceNow && AtWorkPosition(slime);
        }

        void Update()
        {
            if (kind is StationKind.Crafting or StationKind.Farm) RetrySetAsideMaterials();
            if (kind == StationKind.FishTank) UpdateFishTank();
            SyncProductionMode();
            ObserveEmberglassStation();
            int productivity = 0;
            bool hasRecipe = HasRecipe;
            producingWorkers.Clear();
            if (kind == StationKind.Farm)
            {
                for (int i = 0; i < workSlots.Length; i++)
                {
                    var worker = workSlots[i];
                    int power = hasRecipe && CanUseOutput(worker) && CanProduce(worker) ? worker.Skill(RequiredSkill) : 0;
                    farmPowers[i] = power;
                    productivity += power;
                    if (power > 0) producingWorkers.Add(worker);
                }
            }
            else
            {
                activeWorkers.Clear();
                for (int slot = 0; slot < WorkerCapacity; slot++)
                {
                    var worker = workSlots[slot];
                    if (!hasRecipe || !HasRequiredSkill(worker) || !worker.CanProduceNow || !CanUseOutput(worker))
                    {
                        if (kind == StationKind.Quarry) miningUntil[slot] = 0f;
                        continue;
                    }
                    bool atWork = AtWorkPosition(worker);
                    if (!atWork) continue;
                    productivity += worker.Skill(RequiredSkill);
                    producingWorkers.Add(worker);
                    if (atWork && (kind != StationKind.Quarry || !ChangeMiningSpot(worker, slot)))
                        activeWorkers.Add(worker);
                }
            }

            float seconds = Time.deltaTime;
            float now = Time.time;
            AdvanceProduction(seconds, now);
            if (kind != StationKind.Farm) UpdateVisuals();
            UpdateEchoVisual(now, seconds);
            if (farm != null) farm.UpdateMagic(workSlots, farmPowers, productivity, echoFigure, EchoPower, seconds);
        }

        void PlayWorkSound(float now)
        {
            if (now < nextWorkSoundAt) return;
            var soundingWorkers = kind == StationKind.Quarry ? activeWorkers : producingWorkers;
            if (soundingWorkers.Count == 0) return;

            var (sound, interval) = kind switch
            {
                StationKind.Farm => (GameSound.WorkFarm, 1.85f),
                StationKind.Quarry => (GameSound.WorkQuarry, 1.25f),
                StationKind.Smelter => (GameSound.WorkSmelter, 2.25f),
                StationKind.Laundry or StationKind.FishTank => (GameSound.WorkLaundry, 1.7f),
                StationKind.Ranch => (GameSound.WorkRanch, 1.95f),
                _ => (GameSound.WorkCraft, 1.55f),
            };
            nextWorkSoundAt = now + interval;
            GameManager.PlayWorldSound(sound, soundingWorkers[0].PickupCenter, .50f);
        }

        bool ChangeMiningSpot(SlimeAgent worker, int slot)
        {
            walkingToNextMiningSpot[slot] = false;
            if (miningUntil[slot] <= 0f) miningUntil[slot] = Time.time + Random.Range(1f, 7.5f);
            if (Time.time < miningUntil[slot]) return false;

            int next = miningNode[slot] ^ 1;
            Vector3 previous = WorkPosition(worker);
            Vector3 target = transform.TransformPoint(MiningSpots[next]);
            Vector3? alternate = null;
            if (!CanReserveSeat(worker, slot, target) || !worker.TryStandAt(target, out _))
            {
                if (!TryFindWorkSeat(worker, slot, target, previous, out target))
                {
                    miningUntil[slot] = Time.time + Random.Range(1f, 7.5f);
                    return false;
                }
                alternate = target;
            }
            alternateSeats[slot] = alternate;
            miningDeparture[slot] = previous;
            miningNode[slot] = next;
            miningUntil[slot] = 0f;
            walkingToNextMiningSpot[slot] = true;
            return true;
        }

        void UpdateVisuals()
        {
            if (kind == StationKind.Quarry)
            {
                for (int i = 0; i < WorkerCapacity; i++)
                {
                    var dust = workParticles[i];
                    if (dust == null) continue;
                    var worker = workSlots[i];
                    if (i == echoSlot || worker != null && activeWorkers.Contains(worker))
                    {
                        Vector3 position = i == echoSlot ? AssignedPosition(i) : worker.transform.position;
                        dust.transform.position = position + Vector3.up * 0.08f;
                        if (!dust.isEmitting) dust.Play();
                    }
                    else if (dust.isEmitting) dust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
            else if (kind == StationKind.Laundry)
            {
                for (int i = 0; i < WorkerCapacity; i++)
                    machines?.UpdateWasher(i, i == echoSlot || activeWorkers.Contains(workSlots[i]), Time.time, Time.deltaTime);
            }
            else if (kind == StationKind.Smelter)
            {
                machines?.UpdateFirebox(HasWindEcho || activeWorkers.Count > 0, Input, Time.time);
            }
            else if (ranch != null)
                ranch.UpdateHusbandry(ProductionProgress, HasRecipe && (HasWindEcho || activeWorkers.Count > 0), Time.time);
        }

        ParticleSystem CreateMiningDust()
        {
            var emitter = new GameObject("Mining dust");
            emitter.transform.SetParent(transform, false);
            var particles = emitter.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 0.95f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.11f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.77f, 0.63f, 0.53f, 0.65f),
                new Color(0.95f, 0.81f, 0.67f, 0.77f));
            var emission = particles.emission;
            emission.rateOverTime = 16f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = 0.14f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            shape.angle = 62f;
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            emitter.GetComponent<ParticleSystemRenderer>().sharedMaterial = SuctionVortex.EffectMaterial;
            return particles;
        }

        void Start()
        {
            _ = FacilityNumber;
            Vector3 stockPosition;
            switch (kind)
            {
                case StationKind.FishTank:
                    StartFishTank();
                    return;
                case StationKind.Crafting:
                    StartCrafting();
                    return;
                case StationKind.Ranch:
                    StartRanch();
                    return;
                case StationKind.Farm:
                    var prefab = MagicFarmVisuals.Prefab;
                    if (prefab == null)
                    {
                        Debug.LogError("Magic farm prefab is missing.", this);
                        return;
                    }
                    farm = Instantiate(prefab, transform, false);
                    farm.SetCrop(Output);
                    // The seed crop is not shelved: it is the planted bed itself.
                    DisplayMaterialsPlanted(farm.PlantedCrops);
                    DisplayStockOn(farm.StockAnchor);
                    if (buildFarm) farm.BeginConstruction();
                    return;
                case StationKind.Quarry:
                    MakeCollider(new(3.10f, 0.97f, 3.10f), new(0f, 0.47f, 0f));
                    MakeCollider(new(3.34f, 2.26f, 0.88f), new(0f, 1.12f, -2.20f));
                    WorkshopBuildings.Quarry(transform);
                    stockPosition = new Vector3(-3.14f, 0.422f, -0.69f);
                    break;
                case StationKind.Smelter:
                    MakeCollider(new(2.70f, 2.30f, 2.10f), new(0f, 1.15f, -0.25f));
                    WorkshopBuildings.Smelter(transform);
                    stockPosition = new Vector3(-2.54f, 0.278f, 2.68f);
                    break;
                default:
                    MakeCollider(new(5.90f, 1.98f, 1.64f), new(0f, 1.00f, -0.45f));
                    WorkshopBuildings.Laundry(transform, drums, washWater);
                    stockPosition = new Vector3(-3.43f, 0.278f, 2.52f);
                    break;
            }

            // Seen from the front (+Z, looking back at the building): materials on the left (+X),
            // finished output on the right (-X).
            DisplayStockAt(stockPosition, tray: true);
            if (SeparateMaterials) DisplayMaterialsAt(new Vector3(-stockPosition.x, stockPosition.y, stockPosition.z));
            BuildingAssembly.ApplyIfRequested(this);
            if (kind == StationKind.Quarry)
                for (int i = 0; i < WorkerCapacity; i++) workParticles[i] = CreateMiningDust();
            else
                machines = new WorkshopMachines(transform, kind, drums, washWater);
        }
    }
}
