using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    public enum StationKind { Farm, Quarry, Smelter, Laundry }

    public sealed class WorkStation : StockPoint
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
        [SerializeField, Min(0.1f)] float laborPerBatch = 6f;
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
        float labor;
        bool iron, buildFarm;
        MagicFarmVisuals farm;

        public StationKind Kind => kind;
        public int Assigned => workers.Count;
        public int WorkerCapacity => kind switch { StationKind.Farm => FarmSeats.Length, StationKind.Laundry => 3, StationKind.Smelter => 1, _ => 5 };
        public bool IsOccupied => Assigned > 0;
        public override bool IsReady => base.IsReady && (kind != StationKind.Farm || farm != null && !farm.IsBuilding);
        protected override float GatheringRadius => kind == StationKind.Smelter ? 3.45f : 4.05f;
        public Vector3 WorkFacing => farm != null ? farm.LanternPosition : transform.position;
        public WorkSkill RequiredSkill => kind switch
        {
            StationKind.Quarry => WorkSkill.Mining, StationKind.Smelter => WorkSkill.Fire,
            StationKind.Laundry => WorkSkill.Water, _ => WorkSkill.Magic
        };
        internal string RequiredSkillName => RequiredSkill switch
        {
            WorkSkill.Mining => "채광", WorkSkill.Fire => "불",
            WorkSkill.Water => "물", _ => "마법"
        };
        public SlimeMotion Motion => kind switch
        {
            StationKind.Quarry => SlimeMotion.Mine, StationKind.Smelter => SlimeMotion.Smelt,
            StationKind.Laundry => SlimeMotion.Wash, _ => SlimeMotion.Farm
        };
        public ItemId Output => kind switch
        {
            StationKind.Quarry => iron ? ItemId.IronOre : ItemId.CopperOre,
            StationKind.Smelter => Input == ItemId.IronOre ? ItemId.IronIngot : ItemId.CopperIngot,
            StationKind.Laundry => ItemId.CleanLaundry,
            _ => FirstMaterial
        };
        ItemId Input => kind switch
        {
            StationKind.Smelter => AvailableMaterial(ItemId.CopperOre) > 0 ? ItemId.CopperOre : ItemId.IronOre,
            StationKind.Laundry => ItemId.Laundry, _ => ItemId.None
        };
        public override string StockName => NameOf(kind);
        public string Status => kind switch
        {
            StationKind.Farm => FirstMaterial == ItemId.None ? "당근이나 순무 던져 심기" : ItemCatalog.DisplayName(FirstMaterial) + " 재배 중",
            StationKind.Quarry => ItemCatalog.DisplayName(Output) + $" {ProductionProgress:P0} · E 광종 선택",
            StationKind.Smelter => "광석 " + (CountOf(ItemId.CopperOre) + CountOf(ItemId.IronOre)),
            StationKind.Laundry => "빨랫감 " + CountOf(ItemId.Laundry),
            _ => ""
        };

        public static string NameOf(StationKind type) => type switch
        {
            StationKind.Quarry => "채석장", StationKind.Smelter => "제련소",
            StationKind.Laundry => "세탁소", _ => "마법 농장"
        };

        public void Configure(StationKind type, bool animateConstruction = false)
        {
            kind = type;
            buildFarm = animateConstruction && type == StationKind.Farm;
        }

        protected override bool SeparateMaterials => kind != StationKind.Quarry;
        protected override int MaterialCapacity => kind == StationKind.Farm ? 1 : Capacity;
        protected override bool Accepts(ItemId id) => kind switch
        {
            StationKind.Smelter => id is ItemId.CopperOre or ItemId.IronOre,
            StationKind.Laundry => id == ItemId.Laundry,
            StationKind.Farm => ItemCatalog.IsFood(id),
            _ => false
        };

        protected override void MaterialsChanged()
        {
            if (kind != StationKind.Farm) return;
            labor = 0f;
            farm.SetCrop(FirstMaterial);
        }

        public void SetOre(ItemId ore)
        {
            if (kind != StationKind.Quarry || ore is not (ItemId.IronOre or ItemId.CopperOre) || ore == Output) return;
            iron = ore == ItemId.IronOre;
            labor = 0f;
        }

        internal bool HasRequiredSkill(SlimeAgent slime) => slime != null && slime.Skill(RequiredSkill) > 0;

        public bool Assign(SlimeAgent slime)
        {
            if (!HasRequiredSkill(slime) || slime.IsSucked || !isActiveAndEnabled || !IsReady) return false;
            if (workers.Contains(slime)) return true;
            if (Assigned >= WorkerCapacity) return false;
            if (slime.Station != null) slime.Station.Release(slime);
            int slot = System.Array.IndexOf(workSlots, null);
            workSlots[slot] = slime;
            if (kind == StationKind.Quarry) miningNode[slot] = slot * 2;
            workers.Add(slime);
            if (kind == StationKind.Quarry && !CanOccupyAssignedPosition(slime)) TryRedirectWorker(slime, true, out _);
            slime.BeginWork(this, WorkPosition(slime));
            return true;
        }

        public void Release(SlimeAgent slime)
        {
            if (!workers.Remove(slime) || slime == null) return;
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

        internal void WasherPose(SlimeAgent slime, out Vector3 center, out Quaternion rotation)
        {
            int slot = Mathf.Max(0, System.Array.IndexOf(workSlots, slime));
            machines.WasherPose(slot, out var localCenter, out float roll);
            center = transform.TransformPoint(localCenter);
            rotation = transform.rotation * Quaternion.AngleAxis(roll, Vector3.forward);
        }

        internal bool IsMovingBetweenWorkSpots(SlimeAgent slime)
        {
            if (kind != StationKind.Quarry) return false;
            int slot = System.Array.IndexOf(workSlots, slime);
            return slot >= 0 && walkingToNextMiningSpot[slot];
        }

        internal bool TryRedirectWorker(SlimeAgent slime, bool mustWalk, out Vector3 target)
        {
            target = default;
            int slot = System.Array.IndexOf(workSlots, slime);
            if (slot < 0) return false;
            Vector3 failed = WorkPosition(slime);
            var rejected = rejectedSeats[slot] ??= new List<Vector3>();
            if (!IsRejected(slot, failed)) rejected.Add(failed);
            if (!TryFindWorkSeat(slime, slot, AssignedPosition(slot), failed, mustWalk, out target))
            {
                if (kind != StationKind.Quarry || !walkingToNextMiningSpot[slot]) return false;
                target = miningDeparture[slot];
                if (!CanReserveSeat(slime, slot, target) || !slime.CanWalkTo(target)) return false;
                miningNode[slot] ^= 1;
            }
            alternateSeats[slot] = target;
            return true;
        }

        bool TryFindWorkSeat(SlimeAgent slime, int slot, Vector3 center, Vector3 previous, bool mustWalk, out Vector3 seat)
        {
            int pathChecks = 0;
            Vector3 outward = SlimeNavigation.Flat(center - transform.position).normalized;
            if (outward == Vector3.zero) outward = transform.forward;
            for (int ring = 1; ring <= 3 && pathChecks < 6; ring++)
                for (int point = 0; point < 10; point++)
                {
                    float angle = ((point + 1) / 2) * (point % 2 == 0 ? -36f : 36f);
                    Vector3 candidate = center + Quaternion.AngleAxis(angle, Vector3.up) * outward * (0.95f * ring);
                    if (SlimeNavigation.Flat(candidate - previous).sqrMagnitude < 0.90f * 0.90f ||
                        !CanReserveSeat(slime, slot, candidate) || !slime.TryStandAt(candidate, out seat, mustWalk ? 0f : 0.07f)) continue;
                    if (!mustWalk || slime.CanWalkTo(seat)) return true;
                    if (++pathChecks >= 6) break;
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
                if (SlimeNavigation.Flat(point - WorkPosition(other)).sqrMagnitude < spacing * spacing) return false;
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
                if (SlimeNavigation.Flat(point - prior).sqrMagnitude < .50f * .50f) return true;
            return false;
        }

        internal void InterruptMiningWalk(SlimeAgent slime)
        {
            if (kind != StationKind.Quarry) return;
            int slot = System.Array.IndexOf(workSlots, slime);
            if (slot >= 0) walkingToNextMiningSpot[slot] = false;
        }

        bool HasRecipe => IsReady && Count < Capacity && (kind != StationKind.Farm || AvailableMaterial(FirstMaterial) > 0)
            && (Input == ItemId.None || AvailableMaterial(Input) > 0);

        float BatchLabor => Mathf.Max(0.1f, laborPerBatch) * (kind == StationKind.Quarry && iron ? 1.75f : 1f);
        internal float ProductionProgress => Mathf.Clamp01(labor / BatchLabor);

        public bool IsProducing(SlimeAgent slime) => HasRecipe && CanProduce(slime);

        bool CanProduce(SlimeAgent slime)
        {
            return HasRequiredSkill(slime) && slime.CanPerformWork && AtWorkPosition(slime);
        }

        void Update()
        {
            int productivity = 0;
            bool hasRecipe = HasRecipe;
            if (kind == StationKind.Farm)
            {
                for (int i = 0; i < workSlots.Length; i++)
                {
                    var worker = workSlots[i];
                    int power = hasRecipe && CanProduce(worker) ? worker.Skill(RequiredSkill) : 0;
                    farmPowers[i] = power;
                    productivity += power;
                }
                if (farm != null) farm.UpdateMagic(workSlots, farmPowers, productivity, Time.deltaTime);
            }
            else
            {
                activeWorkers.Clear();
                for (int slot = 0; slot < WorkerCapacity; slot++)
                {
                    var worker = workSlots[slot];
                    if (!hasRecipe || !HasRequiredSkill(worker) || !worker.CanPerformWork)
                    {
                        if (kind == StationKind.Quarry) miningUntil[slot] = 0f;
                        continue;
                    }
                    bool atWork = AtWorkPosition(worker);
                    if (!atWork && (kind != StationKind.Quarry || !walkingToNextMiningSpot[slot] || !worker.IsMovingOnGround)) continue;
                    productivity += worker.Skill(RequiredSkill);
                    if (atWork && (kind != StationKind.Quarry || !ChangeMiningSpot(worker, slot)))
                        activeWorkers.Add(worker);
                }
                UpdateVisuals();
            }

            if (productivity == 0) return;
            float threshold = BatchLabor;
            labor += productivity * Time.deltaTime;
            while (labor >= threshold && HasRecipe)
            {
                var output = Output;
                if (Input != ItemId.None) TryConsume(Input);
                TryReturn(new ItemStack(output, 1));
                labor -= threshold;
            }
            labor = Mathf.Min(labor, threshold);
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
            if (!CanReserveSeat(worker, slot, target) || !worker.CanWalkTo(target))
            {
                if (!TryFindWorkSeat(worker, slot, target, previous, true, out target))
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
                    if (worker != null && activeWorkers.Contains(worker))
                    {
                        dust.transform.position = worker.transform.position + Vector3.up * 0.08f;
                        if (!dust.isEmitting) dust.Play();
                    }
                    else if (dust.isEmitting) dust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
            else if (kind == StationKind.Laundry)
            {
                for (int i = 0; i < WorkerCapacity; i++)
                    machines?.UpdateWasher(i, activeWorkers.Contains(workSlots[i]), Time.time, Time.deltaTime);
            }
            else if (kind == StationKind.Smelter)
            {
                machines?.UpdateFirebox(activeWorkers.Count > 0, Input, Time.time);
            }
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
            Vector3 stockPosition;
            switch (kind)
            {
                case StationKind.Farm:
                    var prefab = MagicFarmVisuals.Prefab;
                    if (prefab == null)
                    {
                        Debug.LogError("Magic farm prefab is missing.", this);
                        return;
                    }
                    farm = Instantiate(prefab, transform, false);
                    farm.SetCrop(FirstMaterial);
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
