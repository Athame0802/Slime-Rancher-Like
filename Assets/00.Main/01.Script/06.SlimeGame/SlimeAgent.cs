using System.Collections.Generic;
using UnityEngine;
using SlimePrototype;

namespace SlimeRancher
{
    public enum WorkSkill { Magic, Fire, Water, Mining, Carrying, Crafting }

    [RequireComponent(typeof(CharacterController))]
    public sealed partial class SlimeAgent : MonoBehaviour, IFieldItem
    {
        const float DepletionPauseSeconds = 0.60f;

        [SerializeField] SlimeKind kind;
        public SlimeKind Kind => kind;
        public FoodCategory PreferredFood => ItemCatalog.PreferredFoodOf(kind);

        [Header("Work skills")]
        [Range(0, 5)] public int magic;
        [Range(0, 5)] public int fire;
        [Range(0, 5)] public int water;
        [Range(0, 5)] public int mining;
        [Range(0, 5)] public int carrying;
        [Range(0, 5)] public int crafting;

        [Header("Fullness")]
        [Range(0f, 100f)] public float hunger = 80f;
        [Min(1f)] public float feedAmount = ItemCatalog.StandardFoodFullness;
        [Min(0f)] public float workHungerDrain = 100f / 135f;
        [Min(0f)] public float wanderHungerDrain = 100f / 360f;
        [Min(0f)] public float foodSearchRadius = 3.4f;
        [Min(0.1f)] public float chewSeconds = 0.78f;
        [Min(0f)] public float fullRestSeconds = 4f;

        [Header("Movement")]
        [Min(0f)] public float moveSpeed = 1.3f;
        [Min(0f)] public float wanderRadius = 3.5f;
        [Min(0.1f)] public float suctionSnap = 0.5f;

        int pathVersion;
        bool pathPending, wideSearch;
        readonly List<Vector3> route = new List<Vector3>();
        [Min(1f)] public float workPullRange = 7f;
        readonly List<Vector3> transportCorridor = new();
        readonly List<Vector3> routeProbe = new List<Vector3>();
        readonly HashSet<FoodItem> unreachableFood = new HashSet<FoodItem>();
        readonly HashSet<SupplyDepot> unreachableDepots = new HashSet<SupplyDepot>();
        readonly List<Vector3> rejectedGatheringSpots = new List<Vector3>();
        readonly Collider[] nearbySlimes = new Collider[48];
        CharacterController motor;
        SlimePrototypeBody body;
        SlimeRig rig;
        FoodItem meal;
        SupplyDepot depot, mealSource;
        FoodItem nearbyFood;
        SlimeGatheringSpots gathering;
        Vector3 gatheringPosition;
        StockPoint cargoSource, cargoDestination;
        ItemStack cargo;
        GameObject cargoVisual;
        Vector3 home, wanderTarget, velocity, slideVelocity;
        float nextWanderAt, nextFoodScan, chewEnd, cheerEnd, fullUntil, nextGatheringAttempt;
        float dizzyUntil, deliverySmileUntil, depletionPauseEnd;
        float farmSquash;
        SlimeExpression cheerExpression;
        Vector3 routeGoal, desiredHeading, passingPoint;
        SlimeAgent passingPartner;
        float replanAt, stuckTime, bestRemaining, routeTailDistance, passingUntil, blockedUntil;
        Vector3 passingDirection;
        bool hauling;
        float clearFoodCacheAt, depotSwitchAt, gatheringRetryAt;
        float groundTravelSpeed, nextCrowdCheck;
        // Jelly: a damped spring that makes the body lag, overshoot and wobble, plus a splat on impacts.
        Vector3 wobble, wobbleVelocity, lastSlide, splatNormal = Vector3.up, contactNormal = Vector3.up;
        float splatStrength, splatTime = -10f, stuckFor, slipUntil;
        Vector3 slipDirection;
        Collider lastWallCollider;
        float lastWallContactAt, nextWallSoundAt, nextSlimeCallAt, soundVariation;
        int bounces;
        int routeIndex;
        bool wantsMove, hasRouteGoal, moveAside, triedDetour, replanForStall;
        const float StuckSeconds = 3.6f;
        float Radius => motor.radius + 0.025f;
        // Suction and player-released slimes use their own movement rules.
        internal bool AvoidFactory => !belongsToPlayer && !IsSucked;
        internal bool IsOptionalWander => !IsWorking && !IsCarrying && nearbyFood == null && depot == null;
        bool FreeRoaming => !IsWorking && !IsCarrying && depot == null && !GameManager.IsInsideFactory(transform.position);
        float Acceleration => moveSpeed / (FreeRoaming ? (kind == SlimeKind.Rock ? 0.70f : 0.94f) : kind switch
        {
            SlimeKind.Rock => 0.13f,
            SlimeKind.Water => 0.42f,
            _ => 0.25f
        });
        bool selected, airborneLaunch, hasGatheringPosition, fullnessDepleted, leftForMeal;

        // Set while leaving Play Mode or quitting, so OnDisable never spawns objects into a closing scene.
        static bool Quitting;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetQuitting()
        {
            Quitting = false;
            Application.quitting -= MarkQuitting;
            Application.quitting += MarkQuitting;
        }
        static void MarkQuitting() => Quitting = true;

        public WorkStation Station { get; private set; }
        internal WorkStation EchoStation { get; private set; }
        internal float NextStrawEffigy { get; set; }
        internal double HammerSeconds;
        internal int VeinBatches;
        internal float NextWindEcho { get; set; }
        internal float NextFoamCargo { get; set; }
        bool ashWaiting;
        SlimeSkillFlash skillFlash;
        float mealSeconds;

        internal void FlashSkill()
        {
            if (isActiveAndEnabled) SlimeSkillFlash.Emit(body, transform, ref skillFlash);
        }
        public bool IsWorking => Station != null;
        public bool IsCarrying => cargoSource != null && cargoDestination != null;
        internal StockPoint CargoSource => cargoSource;
        internal StockPoint CargoDestination => cargoDestination;
        internal ItemId AppearanceItem => Station != null ? Station.Output : cargo.id;
        public bool IsSucked { get; private set; }
        public bool IsEating => meal != null;
        public bool IsLaunched => airborneLaunch;
        internal bool IsMovingOnGround => groundTravelSpeed > 0.20f;
        internal bool BlocksTravel => isActiveAndEnabled && !IsSucked && !airborneLaunch &&
            (IsEating || Station != null && depot == null && nearbyFood == null && Station.AtWorkPosition(this));
        public bool CanCollect => kind is not (SlimeKind.MistLantern or SlimeKind.CompassFlower) && isActiveAndEnabled && !IsEating;
        public bool CanStartMeal => kind != SlimeKind.CompassFlower && isActiveAndEnabled && !IsSucked && !IsEating && hunger < 100f;
        public bool CanPerformWork => isActiveAndEnabled && hunger > 0f && !IsEating && depot == null && nearbyFood == null && !IsSucked && !airborneLaunch;
        internal bool CanProduceNow => CanPerformWork && Time.time >= fullUntil;
        internal const float PreferredFoodMultiplier = 1.5f;
        internal float MealScale => feedAmount / ItemCatalog.StandardFoodFullness;
        // Budget a full shift, independent of the frame in which the desk was opened.
        internal float ShiftDrain(float productionShare) => Station != null ? ProductionDrain * productionShare :
            IsCarrying ? workHungerDrain : NonProductionDrain(false, false);

        float NonProductionDrain(bool transporting, bool conserving) =>
            (transporting ? workHungerDrain : wanderHungerDrain * .5f) * (conserving ? .7f : 1f);

        float ProductionDrain => kind == SlimeKind.CushionCotton && Station != null &&
            Station.Kind == StationKind.Crafting ? workHungerDrain * .7f : workHungerDrain;
        internal double WorkSeconds(float seconds) => ProductionDrain > 0f
            ? System.Math.Min(seconds, hunger / (double)ProductionDrain) : seconds;

        internal void SpendWorkSeconds(double seconds)
        {
            hunger = Mathf.Max(0f, hunger - (float)(seconds * ProductionDrain));
        }
        public Vector3 PickupCenter => transform.TransformPoint(motor.center);
        internal float MapDiameter => body.bodyWidth * 2f * body.transform.lossyScale.x;
        public float SpawnRadius => GetComponent<CharacterController>().radius;

        public int Skill(WorkSkill skill) => Mathf.Max(BaseSkill(skill), DawnSkillBonus(skill));

        internal int BaseSkill(WorkSkill skill) => skill switch
        {
            WorkSkill.Magic => magic,
            WorkSkill.Fire => fire,
            WorkSkill.Water => water,
            WorkSkill.Mining => mining,
            WorkSkill.Carrying => carrying,
            WorkSkill.Crafting => crafting,
            _ => 0
        };

        void Awake()
        {
            motor = GetComponent<CharacterController>();
            body = GetComponentInChildren<SlimePrototypeBody>();
            rig = GetComponentInChildren<SlimeRig>();
            home = transform.position;
            PickWanderTarget();
            if (hunger >= 100f) fullUntil = Time.time + fullRestSeconds;
        }

        void OnEnable()
        {
            fullnessDepleted = hunger <= 0f;
            uint soundSeed = unchecked((uint)GetInstanceID() * 2654435761u);
            soundVariation = (soundSeed >> 24) / 255f;
            nextSlimeCallAt = Time.time + Mathf.Lerp(2f, 10f, soundVariation);
            lastWallCollider = null;
            nextWallSoundAt = 0f;
        }

        bool wildSleeping;
        internal static bool SleepAtNight(SlimeKind species) => species is not (
            SlimeKind.Clear or SlimeKind.Dewseed or SlimeKind.SeedMirror or SlimeKind.Windseed or
            SlimeKind.SaltStar or SlimeKind.WaterClock or SlimeKind.FootprintInk or
            SlimeKind.MoltenThermometer or SlimeKind.SunsetWick or SlimeKind.RockEar or
            SlimeKind.CrystalSieve or SlimeKind.EchoHammer or SlimeKind.WhiteVeinBell or
            SlimeKind.MoonHollow or SlimeKind.FireflyDust or SlimeKind.MistLantern or SlimeKind.SignalLeaf);
        Animator sleepingAnimator;

        internal void UpdateWildActivity(Vector3 observer, float range)
        {
            float radius = range + (wildSleeping ? -6f : 4f);
            bool sleep = (transform.position - observer).sqrMagnitude > radius * radius &&
                         !IsWorking && !IsCarrying && !IsSucked && !IsEating && !airborneLaunch &&
                         motor.isGrounded && GameManager.Instance?.SelectedSlime != this &&
                         !GameManager.IsInsideFactory(transform.position);
            SetWildSleeping(sleep);
        }

        internal void SetWildSleeping(bool sleep)
        {
            if (wildSleeping == sleep) return;
            wildSleeping = sleep;
            if (sleep)
            {
                SetFoodTarget(null);
                ClearDepot();
                var animator = rig.GetComponent<Animator>();
                if (animator && animator.enabled)
                {
                    sleepingAnimator = animator;
                    animator.enabled = false;
                }
            }
            else if (sleepingAnimator)
            {
                sleepingAnimator.enabled = true;
                sleepingAnimator = null;
            }
        }

        void OnDisable()
        {
            SetWildSleeping(false);
            skillFlash?.Stop();
            DisableMoonmistSkills();
            CancelDepletionPause();
            ClearFarmSquash();
            if (meal != null) meal.ReturnToField();
            meal = null;
            mealSource = depot = null;
            ReleaseGathering();
            SetFoodTarget(null);
            if (Station != null) Station.Release(this);
            ClearRoute();
            if (GameManager.Instance != null && GameManager.Instance.SelectedSlime == this)
                GameManager.ClearSelection();
        }

        public ItemStack GetItem() => new ItemStack(ItemId.Slime, 1)
        {
            slimeKind = kind,
            slimeColor = body.bodyColor,
            fullness = hunger
        };

        public bool PullTowards(Vector3 hand, float speed)
        {
            if (!CanCollect) return false;
            SetWildSleeping(false);
            if (!IsSucked)
            {
                if (IsCarrying) BuildTransportPath(transportCorridor);
                Station?.InterruptMiningWalk(this);
                ClearNavigation();
                ClearFarmSquash();
                depot = null;
                ReleaseGathering();
                SetFoodTarget(null);
                IsSucked = true;
                rig.transform.localPosition = Vector3.zero;
                rig.transform.localScale = Vector3.one;
                body.SetWorkshopLighting(false, 1f);
                airborneLaunch = false;
                slideVelocity = Vector3.zero;
                dizzyUntil = deliverySmileUntil = 0f;
                CancelDepletionPause();
                body.SetExpression(SlimeExpression.Surprised);
                rig.Play(SlimeMotion.Wander);
            }

            Vector3 delta = hand - PickupCenter;
            FaceDirection(delta);
            body.pullDirection = body.transform.InverseTransformDirection(delta.normalized);
            float force = Mathf.Clamp01(speed / 7f) * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(delta.magnitude / 1.5f));
            body.pull = Mathf.MoveTowards(body.pull, force, 4.5f * Time.deltaTime);
            body.glide = Mathf.MoveTowards(body.glide, 0f, 4f * Time.deltaTime);
            velocity = Vector3.MoveTowards(velocity + Physics.gravity * Time.deltaTime,
                delta.normalized * speed, Mathf.Max(30f, speed * 6f) * Time.deltaTime);
            motor.Move(Vector3.ClampMagnitude(velocity * Time.deltaTime, delta.magnitude));
            if (Station != null && Vector3.Distance(transform.position, Station.WorkPosition(this)) > workPullRange)
                Station.Release(this);
            if (IsCarrying && !InsideTransportCorridor(transform.position)) ClearRoute();
            return (hand - PickupCenter).sqrMagnitude <= suctionSnap * suctionSnap;
        }

        public void CancelPull()
        {
            if (!IsSucked) return;
            IsSucked = false;
            wobbleVelocity += new Vector3(Random.Range(-1f, 1f), 1.8f, Random.Range(-1f, 1f));
            velocity = Vector3.zero;
            ClearNavigation();
            transportCorridor.Clear();
            if (!IsWorking && !IsCarrying)
            {
                home = transform.position;
                PickWanderTarget();
            }
        }

        // Strong carriers take several items per trip: 1, 3, 5... for carrying 1, 2, 3...
        int CarryCapacity => Mathf.Max(1, carrying * 2 - 1);

        // Hands over as much of the load as the destination takes. True once it is all delivered.
        bool Deliver()
        {
            if (!cargoDestination.IsReady) return false;
            int before = cargo.count;
            cargoDestination.ReleaseIncoming(this);
            TryPassCargo();
            if (cargo.Empty)
            {
                cargo = ItemStack.None;
                if (cargoVisual != null) Destroy(cargoVisual);
                cargoVisual = null;
                return true;
            }
            int offered = cargo.count;
            if (cargoDestination.TryStore(cargo)) cargo.count = 0;
            else
            {
                var unit = cargo;
                unit.count = 1;
                while (cargo.count > 0 && cargoDestination.TryStore(unit)) cargo.count--;
            }
            if (cargo.count < offered && cargoDestination is not Shop)
                GameManager.PlayWorldSound(GameSound.Deposit, cargoDestination.transform.position, .51f);
            if (cargo.count < before && cargoDestination is WorkStation station)
                station.NoteRouteDelivery(cargo.id);
            if (cargo.count > 0 && cargoDestination is WorkStation { Kind: StationKind.Crafting } crafting &&
                !crafting.UsesCraftMaterial(cargo.id))
            {
                if (cargoSource == null || !cargoSource.TryReturn(cargo))
                    FieldPickup.DropLoose(cargo, PickupCenter + transform.forward * (motor.radius + .45f), Vector3.down);
                cargo = ItemStack.None;
            }
            if (cargo.count > 0)
            {
                ShowCargo();
                return false;
            }
            cargo = ItemStack.None;
            if (cargoVisual != null) Destroy(cargoVisual);
            cargoVisual = null;
            return true;
        }

        // The load sits in front of the slime, stacked up when it carries several.
        static Material bundleTie;

        // Box-shaped goods stack neatly; everything else is held as a bunch.
        static bool Stacks(ItemId id) => id is ItemId.CopperIngot or ItemId.IronIngot or ItemId.Laundry or ItemId.CleanLaundry;

        void ShowCargo()
        {
            if (cargoVisual != null) Destroy(cargoVisual);
            cargoVisual = new GameObject("Cargo");
            cargoVisual.transform.SetParent(body.transform, false);
            cargoVisual.transform.localPosition = new Vector3(0f, 0.52f, body.bodyWidth + 0.08f);
            var unit = cargo;
            unit.count = 1;
            int count = cargo.count;
            if (count <= 1 || Stacks(cargo.id) || cargo.id == ItemId.Slime)
            {
                for (int i = 0; i < count; i++)
                {
                    var piece = FieldPickup.MakeVisual(unit, cargoVisual.transform).transform;
                    piece.localPosition = new Vector3(0f, i * 0.15f, 0f);
                    piece.localRotation = Quaternion.Euler(0f, (i % 2) * 8f - 4f, 0f);
                }
                return;
            }

            // A bunch: each piece leans out from a shared base, spread around it so none overlap.
            bool food = ItemCatalog.IsFood(cargo.id);
            float radius = (food ? 0.055f : 0.085f) + 0.018f * count;
            float lean = food ? 17f : 8f;
            for (int i = 0; i < count; i++)
            {
                float angle = i * (360f / count) + 20f;
                Vector3 radial = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                var piece = FieldPickup.MakeVisual(unit, cargoVisual.transform).transform;
                piece.localPosition = radial * radius + Vector3.up * (food ? 0f : 0.02f * (i % 2));
                piece.localRotation = Quaternion.AngleAxis(lean, Vector3.Cross(Vector3.up, radial)) *
                    Quaternion.Euler(0f, angle * 1.7f, 0f);
                piece.localScale *= 0.88f;
            }
            if (!food) return;
            // A little band tying the stems together.
            var tie = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tie.name = "Bundle tie";
            Destroy(tie.GetComponent<Collider>());
            tie.transform.SetParent(cargoVisual.transform, false);
            tie.transform.localPosition = Vector3.up * 0.06f;
            tie.transform.localScale = new Vector3(radius * 2f + 0.07f, 0.025f, radius * 2f + 0.07f);
            if (bundleTie == null)
            {
                bundleTie = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Bundle tie" };
                bundleTie.SetColor("_BaseColor", new Color(0.86f, 0.36f, 0.42f));
                bundleTie.SetFloat("_Smoothness", 0.2f);
            }
            tie.GetComponent<MeshRenderer>().sharedMaterial = bundleTie;
        }

        float nextSaleThrow;

        // Stand in front of the shop's chute and lob units into the middle of it.
        Vector3 DeliverToShop(Shop shop, float dt)
        {
            if (shop.SalesPaused) return Vector3.zero;
            ReleaseGathering();
            Vector3 aim = shop.Intake.Target;
            Vector3 spot = aim + shop.transform.forward * 2.3f +
                shop.transform.right * ((Mathf.Abs(GetInstanceID()) % 3 - 1) * 0.75f);
            spot.y = shop.transform.position.y;
            if (TryStandNearHeight(spot, out var stand)) spot = stand;
            if ((spot - transform.position).sqrMagnitude > 0.3f * 0.3f)
                return StepTowards(spot, dt, 1f + 0.2f * (carrying - 1));

            FaceDirection(aim - transform.position);
            if (Time.time < nextSaleThrow) return Vector3.zero;
            nextSaleThrow = Time.time + 0.45f;
            Vector3 facing = SlimeNavigation.Flat(aim - transform.position).normalized;
            Vector3 from = PickupCenter + facing * (motor.radius + 0.32f) + Vector3.up * 0.45f;
            var unit = cargo;
            unit.count = kind == SlimeKind.CoinBox ? Mathf.Min(2, cargo.count) : 1;
            Vector3 velocity = Lob(from, aim, 5.6f);
            FieldPickup.DropDelivery(shop, unit, from, velocity);
            if (unit.count == 2) FlashSkill();
            // The throw: a quick squash and a lean toward the chute.
            wobbleVelocity += Vector3.down * 1.5f + facing * 1.1f;
            cargo.count -= unit.count;
            if (cargo.count > 0)
            {
                ShowCargo();
                return Vector3.zero;
            }
            cargo = ItemStack.None;
            if (cargoVisual != null) Destroy(cargoVisual);
            cargoVisual = null;
            deliverySmileUntil = Time.time + 0.85f;
            return Vector3.zero;
        }

        static Vector3 Lob(Vector3 from, Vector3 to, float speed)
        {
            Vector3 delta = to - from;
            float time = Mathf.Max(0.05f, delta.magnitude / speed);
            return delta / time - 0.5f * Physics.gravity * time;
        }

        public void Reject(Vector3 velocity)
        {
            CancelPull();
            Launch(velocity);
        }

        internal void ReleaseAssignment()
        {
            if (Station != null) Station.Release(this);
            if (IsCarrying) ClearRoute();
            RefreshFactoryPath();
        }

        internal void RemoveWorkplace(StockPoint point)
        {
            if (EchoStation == point) SetEchoStation(null);
            if (Station == point || cargoSource == point || cargoDestination == point) ReleaseAssignment();
            if (depot == point) ClearDepot();
        }

        internal void RefreshFactoryPath()
        {
            ReleaseGathering();
            ClearNavigation();
            rejectedGatheringSpots.Clear();
            transportCorridor.Clear();
            if (IsCarrying) BuildTransportPath(transportCorridor);
        }

        internal void CopyWorkPath(List<Vector3> path)
        {
            path.Clear();
            if (IsCarrying) { BuildTransportPath(path); return; }
            path.Add(transform.position);
            if (route.Count > 0 && hasRouteGoal)
                for (int i = routeIndex; i < route.Count; i++) path.Add(route[i]);
            else if (Station != null && !Station.AtWorkPosition(this) && CanWalkTo(Station.WorkPosition(this)))
                path.AddRange(routeProbe);
        }

        internal bool BuildTransportPath(List<Vector3> points)
        {
            points.Clear();
            if (!IsCarrying) return false;
            Vector3 start = cargoSource.EdgeToward(cargoDestination);
            Vector3 end = cargoDestination.EdgeToward(cargoSource);
            // Use the same three approach rings as pickup and delivery. The nearest
            // edge can land on a roof or a ledge disconnected from the factory floor.
            for (int ring = 0; ring < SlimeGatheringSpots.Rings; ring++)
            {
                if (!cargoSource.Gathering.TryPreview(this, start, ring, out var from) ||
                    !cargoDestination.Gathering.TryPreview(this, end, ring, out var to) ||
                    !SlimeNavigation.FindPath(from, to, Radius, motor.height, points)) continue;
                points.Insert(0, from);
                return true;
            }
            points.Clear();
            return false;
        }

        bool InsideTransportCorridor(Vector3 position)
        {
            if (cargoSource.WithinGatheringRange(position, workPullRange) ||
                cargoDestination.WithinGatheringRange(position, workPullRange)) return true;
            if (transportCorridor.Count < 2)
                return NearSegment(position, cargoSource.EdgeToward(cargoDestination), cargoDestination.EdgeToward(cargoSource));
            for (int i = 1; i < transportCorridor.Count; i++)
                if (NearSegment(position, transportCorridor[i - 1], transportCorridor[i])) return true;
            return false;
        }

        bool NearSegment(Vector3 position, Vector3 from, Vector3 to)
        {
            Vector3 span = to - from;
            float t = Mathf.Clamp01(Vector3.Dot(position - from, span) / Mathf.Max(0.0001f, span.sqrMagnitude));
            return (position - (from + span * t)).sqrMagnitude <= workPullRange * workPullRange;
        }

        internal bool StartMeal(FoodItem food, SupplyDepot source)
        {
            if (!CanStartMeal) return false;
            CancelDepletionPause();
            ClearFarmSquash();
            rig.transform.localPosition = Vector3.zero;
            rig.transform.localScale = Vector3.one;
            body.SetWorkshopLighting(false, 1f);
            Station?.InterruptMiningWalk(this);
            meal = food;
            mealSource = source;
            RememberMealDepot(source);
            mealSeconds = chewSeconds * (kind == SlimeKind.PebbleTowel ? .7f : 1f);
            chewEnd = Time.time + mealSeconds;
            if (kind == SlimeKind.PebbleTowel) FlashSkill();
            SetFoodTarget(null);
            if (!airborneLaunch) FaceDirection(food.PickupCenter - PickupCenter, true);
            rig.Play(SlimeMotion.Eat, true);
            body.SetExpression(SlimeExpression.Chewing);
            GameManager.Instance?.PlaySoundAt(GameSound.SlimeEat, PickupCenter,
                kind == SlimeKind.Rock ? .89f : 1.04f);
            return true;
        }

        void UpdateMeal()
        {
            if (Time.time >= chewEnd)
            {
                ItemId food = meal.GetItem().id;
                FoodCategory category = ItemCatalog.CategoryOf(food);
                float recovered = ItemCatalog.FoodStats(food).fullness * MealScale *
                    100f / (ItemCatalog.CarrotsToFill(kind) * ItemCatalog.StandardFoodFullness);
                if (category != FoodCategory.None && category == PreferredFood) recovered *= PreferredFoodMultiplier;
                if (kind == SlimeKind.ApplePeel)
                {
                    if (hunger + recovered < 100f) FlashSkill();
                    recovered += 15f;
                }
                meal.FinishMeal();
                meal = null;
                var source = mealSource;
                mealSource = null;
                body.SetChew(0f);
                hunger = Mathf.Min(100f, hunger + recovered);
                if (hunger >= 100f) fullUntil = Time.time + fullRestSeconds;
                if (source != null && source == depot && !airborneLaunch &&
                    CloseToGatheringPoint() && source.TryServe(this)) return;

                cheerEnd = Time.time + 0.68f;
                cheerExpression = SlimeExpression.Happy;
                depot = null;
                ReleaseGathering();
                return;
            }

            float progress = 1f - (chewEnd - Time.time) / mealSeconds;
            body.SetChew(0.5f - 0.5f * Mathf.Cos(progress * 8f * Mathf.PI));
        }

        void LateUpdate()
        {
            skillFlash?.FollowBody();
            if (!IsEating) return;
            float progress = Mathf.Clamp01(1f - (chewEnd - Time.time) / mealSeconds);
            Vector3 mouth = body.transform.TransformPoint(body.GetMouthPosition());
            meal.ShowBite(mouth, body.transform.rotation, progress);
        }

        public void BeginWork(WorkStation station, Vector3 seat)
        {
            belongsToPlayer = true;
            SlimeSpawner.ReleaseFromWildPopulation(this);
            CancelPull();
            ClearRoute();
            Station = station;
            assignmentVersion++;
            ClearNavigation();
            depot = null;
            ReleaseGathering();
            airborneLaunch = false;
            velocity = Vector3.zero;
            slideVelocity = Vector3.zero;
            if (station.Kind != StationKind.Quarry && !station.CanOccupyAssignedPosition(this))
                station.TryRedirectWorker(this);
            cheerEnd = IsEating ? 0f : Time.time + 0.65f;
            cheerExpression = SlimeExpression.Excited;
            FaceDirection(station.Kind == StationKind.Quarry ? seat - transform.position : station.WorkingDirection(this), true);
        }

        public void EndWork()
        {
            EndMoonmistAssignment();
            SetEchoStation(null);
            Station = null;
            body.SetWorkshopLighting(false, 1f);
            rig.transform.localPosition = Vector3.zero;
            rig.transform.localScale = Vector3.one;
            ClearNavigation();
            depot = null;
            ReleaseGathering();
            home = transform.position;
            PickWanderTarget();
        }

        internal void SetEchoStation(WorkStation station)
        {
            if (EchoStation == station) return;
            if (EchoStation != null) EchoStation.EndEcho(this);
            EchoStation = station;
            Station?.ResetEchoWork(this);
        }

        internal GameObject CreateWorkProjection(Transform parent, string projectionName, float opacity)
        {
            var copy = Instantiate(body, parent);
            copy.name = projectionName;
            copy.verticalScale = 1f;
            copy.lean = Vector2.zero;
            copy.glide = 0f;
            copy.SetWorkshopLighting(false, opacity);
            return copy.gameObject;
        }

        public bool AssignRoute(StockPoint source, StockPoint destination)
        {
            if (carrying <= 0 || source == null || destination == null || !source.CanSend || source == destination || IsSucked)
                return false;
            belongsToPlayer = true;
            SlimeSpawner.ReleaseFromWildPopulation(this);
            if (Station != null) Station.Release(this);
            ClearRoute();
            ClearNavigation();
            cargoSource = source;
            cargoDestination = destination;
            assignmentVersion++;
            Transporters.Add(this);
            cheerEnd = Time.time + 0.65f;
            cheerExpression = SlimeExpression.Excited;
            return true;
        }

        void ClearRoute()
        {
            hauling = false;
            if (IsCarrying) EndMoonmistAssignment();
            Transporters.Remove(this);
            knotRefilling = false;
            ClearNavigation();
            if (cargoDestination != null) cargoDestination.ReleaseIncoming(this);
            // Material already picked up is returned to the source or dropped into the world.
            if (!cargo.Empty && !Quitting && (cargoSource == null || !cargoSource.TryReturn(cargo)))
                FieldPickup.Drop(cargo, PickupCenter + Vector3.up * 0.2f, Vector3.zero);
            cargo = ItemStack.None;
            cargoSource = cargoDestination = null;
            ReleaseGathering();
            if (cargoVisual != null) Destroy(cargoVisual);
            cargoVisual = null;
        }

        public void SetSelected(bool on) => selected = on;

        public void Launch(Vector3 initialVelocity)
        {
            CancelDepletionPause();
            ClearFarmSquash();
            airborneLaunch = true;
            dizzyUntil = 0f;
            velocity = initialVelocity;
            bounces = 0;
            stuckFor = 0f;
            wobbleVelocity += Vector3.up * 1.4f;
            slideVelocity = Vector3.zero;
            ReleaseGathering();
            SetFoodTarget(null);
            body.glide = 0f;
        }

        void Update()
        {
            // Preserve the last movement and food state while management panels pause simulation.
            if (wildSleeping || IsSucked || Time.deltaTime <= 0f) return;
            if (GameManager.Night && !IsWorking && !IsCarrying && !IsEating &&
                !airborneLaunch && motor.isGrounded && SleepAtNight(kind))
            {
                body.glide = 0;
                rig.Play(SlimeMotion.Idle);
                body.SetExpression(SlimeExpression.Sleepy);
                ApplyVisualScale(Time.time);
                var pose = rig.transform.localScale;
                pose.y *= .83f + .035f * Mathf.Sin(Time.time*1.9f + soundVariation*6);
                rig.transform.localScale = pose;
                return;
            }
            if (kind == SlimeKind.CompassFlower)
            {
                rig.Play(SlimeMotion.Idle);
                body.SetExpression(SlimeExpression.Pleased);
                return;
            }
            float now = Time.time;
            float dt = Time.deltaTime;
            body.pull = Mathf.MoveTowards(body.pull, 0f, 5f * dt);
            if (IsEating) UpdateMeal();
            else UpdateFoodTarget();
            UpdateDepletionPause(now);
            hauling = false;
            if (airborneLaunch) MoveLaunched(dt);
            else MoveOnGround(dt);
            // A collision during Move can deposit this slime in a chest.
            if (!isActiveAndEnabled) return;
            if (!IsEating && !airborneLaunch && motor.isGrounded && now >= nextSlimeCallAt)
            {
                nextSlimeCallAt = now + Mathf.Lerp(11f, 23f, soundVariation);
                float callPitch = Mathf.Lerp(.97f, 1.19f, soundVariation);
                GameManager.Instance?.PlaySoundAt(GameSound.SlimeVoice, PickupCenter, callPitch, .55f);
            }
            if (!IsEating && now >= fullUntil)
            {
                // Productive seconds are already billed by WorkStation.
                bool producing = Station != null && Station.IsProducing(this);
                bool conserving = kind == SlimeKind.AshInsulator && Station != null && Station.WaitingForProduction(this);
                if (conserving && !ashWaiting) FlashSkill();
                ashWaiting = conserving;
                if (!producing)
                    hunger = Mathf.Max(0f, hunger - dt * NonProductionDrain(hauling, conserving));
            }
            UpdateJelly(dt);
            if (!IsEating) UpdatePose();
            UpdateSignalLeaves();
            if (transform.position.y < -20f) Destroy(gameObject);
        }

        void UpdateDepletionPause(float now)
        {
            if (hunger > 0f)
            {
                fullnessDepleted = false;
                return;
            }

            if (fullnessDepleted || IsEating || airborneLaunch || !motor.isGrounded) return;
            fullnessDepleted = true;
            depletionPauseEnd = now + DepletionPauseSeconds;
        }

        void CancelDepletionPause()
        {
            if (depletionPauseEnd == 0f) return;
            depletionPauseEnd = 0f;
            if (rig != null) ApplyVisualScale(Time.time);
        }

        void UpdateFoodTarget()
        {
            if (BeforeMealSearch(Time.time)) return;
            if (hunger >= 100f || airborneLaunch)
            {
                SetFoodTarget(null);
                return;
            }
            if (Time.time >= nextFoodScan)
            {
                nextFoodScan = Time.time + 0.3f;
                if (Time.time >= clearFoodCacheAt)
                {
                    clearFoodCacheAt = Time.time + 6f;
                    unreachableFood.Clear();
                    unreachableDepots.Clear();
                }
                if (depot != null && !depot.HasFood) ClearDepot();
                bool hungry = hunger <= MealThreshold;
                bool inFactory = GameManager.IsInsideFactory(PickupCenter);
                if (!AvoidFactory && hungry && inFactory && (depot == null || Time.time >= depotSwitchAt &&
                    (IsWorking || IsCarrying) && !depot.HasFoodIn(PreferredFood))) FindFoodDepot(true);
                if (depot == null && (hungry || !IsWorking && !IsCarrying))
                {
                    if (nearbyFood == null || !nearbyFood.IsAvailableTo(this))
                    {
                        float searchRadius = Mathf.Max(foodSearchRadius, hungry ? (inFactory ? 18f : 28f) : 7f);
                        SetFoodTarget(FoodItem.FindNearest(this, searchRadius, unreachableFood));
                    }
                    if (!AvoidFactory && nearbyFood == null && hungry && !inFactory) FindFoodDepot(false);
                }
            }

            if (nearbyFood != null && nearbyFood.IsAvailableTo(this) &&
                (nearbyFood.PickupCenter - PickupCenter).sqrMagnitude < 0.72f * 0.72f)
                nearbyFood.TryFeed(this);
        }

        void SetFoodTarget(FoodItem food)
        {
            if (nearbyFood == food) return;
            if (nearbyFood != null) nearbyFood.ReleaseClaim(this);
            nearbyFood = food;
            if (nearbyFood != null)
            {
                Station?.InterruptMiningWalk(this);
                nearbyFood.Claim(this);
            }
        }

        void FindFoodDepot(bool inFactory)
        {
            FoodCategory preference = inFactory && (IsWorking || IsCarrying) ? PreferredFood : FoodCategory.None;
            var candidate = SupplyDepot.ClosestTo(transform.position, inFactory ? float.PositiveInfinity : 19f,
                inFactory, unreachableDepots, preference);
            if (candidate == null || candidate == depot) return;
            // Keep the current walking route unless the new stop can serve the preferred food.
            if (depot != null && !candidate.HasFoodIn(preference)) return;
            depot = candidate;
            leftForMeal = false;
            depotSwitchAt = Time.time + 1.8f;
            Station?.InterruptMiningWalk(this);
            ReleaseGathering();
            SetFoodTarget(null);
            ClearNavigation();
        }

        void ClearDepot()
        {
            depot = null;
            ReleaseGathering();
            ClearNavigation();
        }

        void MoveOnGround(float dt)
        {
            if (dt <= 0f) return;
            float now = Time.time;
            bool farmProducing = Station != null && Station.Kind == StationKind.Farm && Station.IsProducing(this);
            bool resting = (!farmProducing && now < cheerEnd) || now < depletionPauseEnd;
            wantsMove = false;
            Vector3 step = !IsEating && !resting ? FindStep(dt) : Vector3.zero;
            desiredHeading = step.normalized;
            bool seated = Station != null && Station.AtWorkPosition(this) && !wantsMove;
            bool passing = !IsEating && !resting && !seated && ResolvePassing(ref step, dt);
            bool waiting = passing ? step == Vector3.zero : wantsMove && route.Count == 0;
            slideVelocity = IsEating || seated || waiting
                ? Vector3.zero : Vector3.MoveTowards(slideVelocity, step / dt, Acceleration * dt);
            bool wasGrounded = motor.isGrounded;
            if (wasGrounded && velocity.y < 0f) velocity.y = -1f;
            velocity += Physics.gravity * dt;
            Vector3 previousPosition = transform.position;
            // Jelly on jelly doesn't hold: slide straight off another slime instead of stacking up.
            Vector3 slip = Time.time < slipUntil ? slipDirection * 4.2f : Vector3.zero;
            motor.Move((slideVelocity + slip + Vector3.up * velocity.y) * dt);
            // Steering, sliding and controller depenetration can push a valid route across the edge.
            if (AvoidFactory && GameManager.IsInsideFactory(transform.position) &&
                !GameManager.IsInsideFactory(previousPosition))
            {
                Teleport(previousPosition);
                SetFoodTarget(null);
                PickWanderTarget();
                return;
            }
            float travelled = motor.isGrounded
                ? Vector3.ProjectOnPlane(transform.position - previousPosition, Vector3.up).magnitude : 0f;
            if (!wasGrounded && motor.isGrounded && isActiveAndEnabled && velocity.y < -1.4f)
                PlayJellyImpact(GameSound.SlimeHop, PickupCenter, -velocity.y);
            groundTravelSpeed = travelled / dt;
            hauling = IsCarrying && CanPerformWork && wantsMove && step != Vector3.zero &&
                (!passing || !moveAside) && travelled > .001f;
            // Starting, turning and stopping throw the soft top around: it lags behind and overshoots.
            wobbleVelocity -= SlimeNavigation.Flat(slideVelocity - lastSlide) * 0.9f;
            lastSlide = slideVelocity;
            // Trying to move but barely moving: wedged somewhere. Hop out once it lasts a moment.
            float intended = step.magnitude;
            if (!passing && wantsMove && intended > 0.0005f && travelled < intended * 0.2f) stuckFor += dt;
            else stuckFor = Mathf.Max(0f, stuckFor - 2f * dt);
            if (stuckFor > 1.6f) Unstick();
            if (travelled > 0.001f) FaceDirection(SlimeNavigation.Flat(transform.position - previousPosition).normalized);
            else if (seated && Station.IsProducing(this)) FaceDirection(Station.WorkingDirection(this));
            TrackTravel(dt, passing);
            body.SetGroundGlide(travelled, travelled / (dt * Mathf.Max(0.1f, moveSpeed * 0.85f)), dt);
        }

        Vector3 FindStep(float dt)
        {
            if (nearbyFood != null && nearbyFood.IsAvailableTo(this) && hunger < 100f)
            {
                Vector3 food = nearbyFood.PickupCenter;
                Vector3 approach = food + SlimeNavigation.Flat(transform.position - food).normalized * 0.47f;
                if (TryStandNearHeight(approach, out var ground)) approach = ground;
                var step = StepTowards(approach, dt, hunger <= 35f ? 1.85f : 1.1f);
                if (pathPending || route.Count != 0) return step;
                unreachableFood.Add(nearbyFood);
                SetFoodTarget(null);
                ClearNavigation();
            }
            if (depot != null && !depot.HasFood) ClearDepot();
            if (depot != null)
            {
                if (TryGetGatheringPoint(depot))
                {
                    if (!CloseToGatheringPoint())
                    {
                        Vector3 step = StepTowards(gatheringPosition, dt, hunger <= 35f ? 1.7f : 1f);
                        if (!leftForMeal && step.sqrMagnitude > 0.00001f)
                        {
                            leftForMeal = true;
                            Station?.WorkerLeftForMeal(this, Time.time);
                        }
                        return step;
                    }
                    FaceDirection(depot.transform.position - transform.position);
                    depot.TryServe(this);
                    return Vector3.zero;
                }
                if (Time.time < depotSwitchAt) return Vector3.zero;
                unreachableDepots.Add(depot);
                ClearDepot();
            }
            if (Station != null)
            {
                ReleaseGathering();
                Vector3 target = Station.WorkPosition(this);
                if (Station.AtWorkPosition(this)) return Vector3.zero;
                bool stepping = kind == SlimeKind.StepStone && Station.IsMovingBetweenWorkSpots(this);
                return StepTowards(target, dt, stepping ? 1.35f : 1f);
            }
            if (cargoSource != null && cargoDestination != null)
            {
                if (!cargo.Empty && cargoDestination is Shop market && market.IsReady && market.Intake != null)
                    return DeliverToShop(market, dt);
                var target = cargo.Empty ? cargoSource : cargoDestination;
                if (!TryGetGatheringPoint(target)) return Vector3.zero;
                if (CloseToGatheringPoint())
                {
                    FaceDirection(target.transform.position - transform.position);
                    if (cargo.Empty)
                    {
                        if (cargoSource.TryLoadFor(cargoDestination, CarryCapacity, this, out cargo))
                        {
                            ShowCargo();
                            ReleaseGathering();
                        }
                    }
                    else if (Deliver())
                    {
                        deliverySmileUntil = Time.time + 0.85f;
                        ReleaseGathering();
                    }
                    return Vector3.zero;
                }
                float pace = 1f + .2f * (carrying - 1);
                if (kind == SlimeKind.WheelGel && cargo.Empty) pace *= 1.3f;
                return StepTowards(gatheringPosition, dt, pace);
            }
            if (cargoSource != null || cargoDestination != null || !cargo.Empty) ClearRoute();

            if (passingPartner != null && Time.time < passingUntil && moveAside) return Vector3.zero;
            if (!pathPending && Time.time >= nextWanderAt) PickWanderTarget();
            if (Time.time >= nextCrowdCheck) AvoidCrowd();
            return StepTowards(wanderTarget, dt, FreeRoaming ? 1.32f : 1f);
        }

        bool TryGetGatheringPoint(StockPoint destination)
        {
            var spots = destination.Gathering;
            if (gathering != spots)
            {
                ReleaseGathering();
                gathering = spots;
            }
            if (hasGatheringPosition || Time.time < nextGatheringAttempt) return hasGatheringPosition;
            nextGatheringAttempt = Time.time + 0.28f;
            // Reserve once. The movement search also validates access to this spot.
            if (gathering.TryReserve(this, rejectedGatheringSpots, out gatheringPosition))
            {
                ClearNavigation();
                blockedUntil = 0f;
                return hasGatheringPosition = true;
            }
            blockedUntil = Time.time + .6f;
            if (depot == null && Time.time >= gatheringRetryAt) rejectedGatheringSpots.Clear();
            return false;
        }

        void RejectGatheringPosition()
        {
            rejectedGatheringSpots.Add(gatheringPosition);
            gatheringRetryAt = Time.time + 5f;
            gathering.Release(this);
            hasGatheringPosition = false;
        }

        bool CloseToGatheringPoint() => hasGatheringPosition &&
            (gatheringPosition - transform.position).sqrMagnitude < 0.23f * 0.23f;

        void ReleaseGathering()
        {
            if (gathering == null) return;
            gathering.Release(this);
            gathering = null;
            hasGatheringPosition = false;
            rejectedGatheringSpots.Clear();
            nextGatheringAttempt = 0f;
        }

        bool ResolvePassing(ref Vector3 step, float dt)
        {
            if (passingPartner != null && passingPartner.passingPartner == this && Time.time < passingUntil)
            {
                if (moveAside)
                {
                    var remaining = SlimeNavigation.Flat(passingPoint - transform.position);
                    step = remaining.sqrMagnitude < .05f * .05f ? Vector3.zero :
                        Vector3.ClampMagnitude(remaining, 1.65f * moveSpeed * dt);
                    return true;
                }
                Vector3 gap = SlimeNavigation.Flat(passingPartner.transform.position - transform.position);
                float clearance = motor.radius + passingPartner.motor.radius + .08f;
                float along = Vector3.Dot(gap, passingDirection);
                if (along < -clearance)
                {
                    passingPartner.passingPartner = null;
                    passingPartner = null;
                    return false;
                }
                if (along > 0f && (gap - passingDirection * along).sqrMagnitude < clearance * clearance)
                    step = Vector3.zero;
                return true;
            }
            if (desiredHeading == Vector3.zero) return false;

            int count = Physics.OverlapSphereNonAlloc(PickupCenter, 1.85f, nearbySlimes,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!nearbySlimes[i].TryGetComponent(out SlimeAgent other) || other == this ||
                    other.IsSucked || other.IsLaunched || other.BlocksTravel || other.Kind == SlimeKind.CompassFlower ||
                    Mathf.Abs(other.transform.position.y - transform.position.y) > motor.height ||
                    other.passingPartner != null && Time.time < other.passingUntil) continue;
                Vector3 delta = SlimeNavigation.Flat(other.transform.position - transform.position);
                float clearance = motor.radius + other.motor.radius;
                if (delta.sqrMagnitude > (clearance + 0.62f) * (clearance + 0.62f) ||
                    Vector3.Dot(desiredHeading, delta.normalized) < 0.62f) continue;
                bool otherMoving = other.wantsMove && other.desiredHeading.sqrMagnitude > 0.01f;
                if (otherMoving && Vector3.Dot(desiredHeading, other.desiredHeading) > .64f && other.IsMovingOnGround)
                {
                    if (delta.magnitude > clearance + .12f) continue;
                    step = Vector3.zero;
                    return true;
                }
                // The obstacle steps perpendicular to the approaching slime's original route.
                var mover = other;
                var waiter = this;
                if (!mover.TryPassingPoint(waiter, out var point))
                {
                    step = Vector3.zero;
                    return true;
                }
                mover.passingPoint = point;
                mover.moveAside = true;
                waiter.moveAside = false;
                mover.passingPartner = waiter;
                waiter.passingPartner = mover;
                waiter.passingDirection = desiredHeading;
                mover.passingUntil = waiter.passingUntil = Time.time + 3.5f;
                step = Vector3.zero;
                return true;
            }
            return false;
        }

        bool TryPassingPoint(SlimeAgent other, out Vector3 point)
        {
            Vector3 side = Vector3.Cross(Vector3.up, other.desiredHeading);
            Vector3 away = SlimeNavigation.Flat(transform.position - other.transform.position).normalized;
            for (int i = 0; i < 2; i++)
            {
                Vector3 offset = (i == 0 ? side : -side) * (motor.radius + other.motor.radius + 0.20f);
                Vector3 candidate = transform.position + offset + away * 0.29f;
                if (Mathf.Abs(Vector3.Dot(candidate - other.transform.position, side)) < motor.radius + other.motor.radius + .12f) continue;
                if (SlimeNavigation.TryStand(candidate, Radius, motor.height, out point, true, this) &&
                    SlimeNavigation.ClearSegment(transform.position, point, Radius, motor.height, traveler: this)) return true;
            }
            point = default;
            return false;
        }

        Vector3 StepTowards(Vector3 target, float dt, float factor)
        {
            Vector3 remaining = SlimeNavigation.Flat(target - transform.position);
            wantsMove = moveSpeed > 0f && (remaining.sqrMagnitude > .075f * .075f || Mathf.Abs(target.y - transform.position.y) > SlimeNavigation.MaxStep);
            if (!wantsMove) return Vector3.zero;
            bool changed = !hasRouteGoal || (routeGoal - target).sqrMagnitude > 0.36f * 0.36f;
            if (changed)
            {
                hasRouteGoal = true;
                routeGoal = target;
                bestRemaining = float.PositiveInfinity;
                stuckTime = 0f;
                triedDetour = replanForStall = false;
            }
            if (!changed && pathPending) return Vector3.zero;
            if (changed || replanForStall || Time.time >= replanAt)
            {
                replanAt = Time.time + 0.48f + 0.18f * Mathf.Abs(Mathf.Sin(GetInstanceID()));
                if (changed || replanForStall || route.Count == 0 || !NextSegmentIsClear())
                    PlanRoute(target);
                if (pathPending) return Vector3.zero;
            }
            if (route.Count == 0)
            {
                blockedUntil = Time.time + .55f;
                return Vector3.zero;
            }
            blockedUntil = 0f;

            while (routeIndex < route.Count - 1)
            {
                if (Mathf.Abs(route[routeIndex].y - transform.position.y) > SlimeNavigation.MaxStep) break;
                float gap = SlimeNavigation.Flat(route[routeIndex] - transform.position).sqrMagnitude;
                if (gap > 0.30f * 0.30f || gap > 0.085f * 0.085f && !HasClearSegment(route[routeIndex + 1])) break;
                routeTailDistance -= SlimeNavigation.Flat(route[routeIndex + 1] - route[routeIndex]).magnitude;
                routeIndex++;
            }

            Vector3 offset = SlimeNavigation.Flat(route[routeIndex] - transform.position);
            if (routeIndex == route.Count - 1 && HasMovingFoodTarget(target)) offset = remaining;
            float speed = moveSpeed * factor * (hunger > 0f || nearbyFood != null || depot != null ? 1f : 0.42f);
            speed = Mathf.Min(speed, Mathf.Sqrt(2f * Acceleration * offset.magnitude));
            return Vector3.ClampMagnitude(offset, dt * speed);
        }

        bool HasMovingFoodTarget(Vector3 target) => nearbyFood != null && !nearbyFood.IsPlanted &&
            SlimeNavigation.Flat(target - routeGoal).sqrMagnitude > 0.001f && HasClearSegment(target);

        bool NextSegmentIsClear()
        {
            Vector3 waypoint = route[routeIndex];
            float distance = SlimeNavigation.Flat(waypoint - transform.position).magnitude;
            Vector3 ahead = Vector3.Lerp(transform.position, waypoint, distance > 1.4f ? 1.4f / distance : 1f);
            return HasClearSegment(ahead);
        }

        bool HasClearSegment(Vector3 waypoint) =>
            SlimeNavigation.ClearSegment(transform.position, waypoint, Radius, motor.height, traveler: this);

        void PlanRoute(Vector3 target)
        {
            wideSearch = replanForStall;
            replanForStall = false;
            routeIndex = 0;
            route.Clear();
            routeGoal = target;
            pathPending = true;
            SlimeNavigation.Request(this,++pathVersion,target,Radius+(wideSearch ? .06f : 0),motor.height);
        }

        internal bool AcceptsPath(int version) => pathPending && pathVersion == version && isActiveAndEnabled;

        internal void FinishPath(List<Vector3> result)
        {
            if (result.Count == 0 && wideSearch)
            {
                wideSearch = false;
                SlimeNavigation.Request(this,++pathVersion,routeGoal,Radius,motor.height);
                return;
            }
            pathPending = false;
            replanAt = Time.time + .48f + .18f*Mathf.Abs(Mathf.Sin(GetInstanceID()));
            if (result.Count == 0)
            {
                blockedUntil = Time.time + .6f;
                if (hasGatheringPosition && gathering != null && nearbyFood == null)
                {
                    RejectGatheringPosition();
                    nextGatheringAttempt = Time.time + .08f;
                }
                else if (IsOptionalWander)
                {
                    // A random destination is expendable. Do not retry a blocked one every half second.
                    wanderTarget = transform.position;
                    nextWanderAt = Time.time + Random.Range(.65f,1.3f);
                    ClearNavigation();
                }
                return;
            }
            route.AddRange(result);
            routeTailDistance = 0f;
            for (int i = 1; i < route.Count; i++)
                routeTailDistance += SlimeNavigation.Flat(route[i] - route[i - 1]).magnitude;
        }

        internal bool CanWalkTo(Vector3 target) =>
            SlimeNavigation.FindPath(transform.position, target, Radius, motor.height, routeProbe, this);

        internal bool TryPreviewStand(Vector3 target, out Vector3 stand) =>
            SlimeNavigation.TryStand(target, Radius, motor.height, out stand);

        internal bool TryStandNearHeight(Vector3 target, out Vector3 stand) =>
            SlimeNavigation.TryStand(target, Radius, motor.height, out stand, traveler: this,
                vertical: SlimeNavigation.GoalHeightRange);

        internal bool TryStandAt(Vector3 target, out Vector3 stand) =>
            SlimeNavigation.TryStand(target, Radius, motor.height, out stand, true, this);

        void TrackTravel(float dt, bool passing)
        {
            if (pathPending || passing || !wantsMove) return;
            float remaining = route.Count == 0 ? float.PositiveInfinity :
                SlimeNavigation.Flat(route[routeIndex] - transform.position).magnitude + routeTailDistance;
            if (remaining < bestRemaining - 0.14f)
            {
                bestRemaining = remaining;
                stuckTime = 0f;
                triedDetour = false;
                return;
            }
            stuckTime += dt;
            if (stuckTime >= 1.15f && !triedDetour)
            {
                triedDetour = true;
                replanForStall = true;
            }
            if (stuckTime < StuckSeconds) return;
            if (nearbyFood != null)
            {
                unreachableFood.Add(nearbyFood);
                SetFoodTarget(null);
            }
            else if (depot != null || IsCarrying)
            {
                if (hasGatheringPosition) RejectGatheringPosition();
                if (depot != null) depotSwitchAt = Time.time + 1.8f;
            }
            else if (Station != null) RecoverWorkPosition();
            else PickWanderTarget();
            ClearNavigation();
        }

        void RecoverWorkPosition()
        {
            if (!Station.TryRedirectWorker(this)) blockedUntil = Time.time + 1f;
        }

        void ClearNavigation()
        {
            pathPending = false;
            hasRouteGoal = wantsMove = false;
            route.Clear();
            passingPartner = null;
            stuckTime = 0f;
            replanForStall = false;
        }

        void Teleport(Vector3 position)
        {
            motor.enabled = false;
            transform.position = position;
            motor.enabled = true;
            slideVelocity = velocity = Vector3.zero;
            ClearNavigation();
        }

        void MoveLaunched(float dt)
        {
            velocity += Physics.gravity * dt;
            Vector3 before = velocity;
            CollisionFlags contact = motor.Move(velocity * dt);
            if ((contact & CollisionFlags.Sides) != 0)
            {
                Vector3 wall = SlimeNavigation.Flat(contactNormal).normalized;
                Vector3 flat = SlimeNavigation.Flat(before);
                float into = wall == Vector3.zero ? 0f : -Vector3.Dot(flat, wall);
                if (into > 1.2f)
                {
                    // Flatten against the wall, then spring off it.
                    Splat(wall, into);
                    flat = Vector3.Reflect(flat, wall) * 0.45f;
                    velocity.x = flat.x;
                    velocity.z = flat.z;
                }
                else velocity.x = velocity.z = 0f;
            }
            if ((contact & CollisionFlags.Above) != 0) velocity.y = Mathf.Min(0f, velocity.y);
            if ((contact & CollisionFlags.Below) == 0) return;
            if (Time.time < slipUntil)
            {
                velocity = slipDirection * 3.6f + Vector3.up * 1.2f;
                return;
            }
            float fall = -before.y;
            Splat(Vector3.up, fall);
            if (fall > 1.4f && isActiveAndEnabled)
                PlayJellyImpact(GameSound.SlimeHop, PickupCenter, fall);
            if (fall > 4.2f && bounces < 2)
            {
                // A hard landing squashes flat and bounces back up a little.
                bounces++;
                velocity.y = fall * 0.34f;
                velocity.x *= 0.6f;
                velocity.z *= 0.6f;
                return;
            }
            airborneLaunch = false;
            slideVelocity = SlimeNavigation.Flat(velocity) * (kind == SlimeKind.Water ? 0.34f : 0.15f);
            ClearNavigation();
            dizzyUntil = Time.time + 0.65f;
            home = transform.position;
            PickWanderTarget();
        }

        void FaceDirection(Vector3 direction, bool instant = false)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) return;
            Transform model = rig.transform;
            var facing = Quaternion.LookRotation(direction);
            model.rotation = instant ? facing : Quaternion.RotateTowards(model.rotation, facing, 285f * Time.deltaTime);
        }

        // Idle slimes that end up packed together drift a little apart instead of piling up in one spot.
        void AvoidCrowd()
        {
            nextCrowdCheck = Time.time + Random.Range(0.4f, 0.7f);
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * motor.height * 0.5f, 3.2f,
                nearbySlimes, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Vector3 away = Vector3.zero;
            int crowd = 0;
            for (int i = 0; i < count; i++)
            {
                if (!nearbySlimes[i].TryGetComponent(out SlimeAgent other) || other == this ||
                    other.IsSucked || other.IsLaunched) continue;
                Vector3 delta = SlimeNavigation.Flat(transform.position - other.transform.position);
                float personal = motor.radius + other.motor.radius + 1.6f;
                float distance = delta.magnitude;
                if (distance >= personal) continue;
                if (distance < 0.01f) delta = Quaternion.Euler(0f, (GetInstanceID() & 255) * 1.41f, 0f) * Vector3.forward;
                away += delta.normalized * (1f - distance / personal + 0.2f);
                crowd++;
            }
            if (crowd == 0) return;
            if (away.sqrMagnitude < 0.0001f) away = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            Vector3 direction = away.normalized;
            float reach = 1.8f + 0.5f * Mathf.Min(crowd, 4);
            for (int attempt = 0; attempt < 3; attempt++)
            {
                Vector3 candidate = transform.position +
                    Quaternion.Euler(0f, attempt == 0 ? 0f : (attempt == 1 ? 35f : -35f), 0f) * direction * reach;
                if (!TryStandAt(candidate, out var stand)) continue;
                wanderTarget = stand;
                // Shift the home a bit as well so the next wander does not pull the group back together.
                home = Vector3.Lerp(home, stand, 0.85f);
                nextWanderAt = Time.time + Random.Range(2.5f, 4.5f);
                ClearNavigation();
                return;
            }
        }

        void PickWanderTarget()
        {
            // Of a few random spots, head for the one with the fewest slimes around it.
            wanderTarget = transform.position;
            int fewest = int.MaxValue;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * wanderRadius;
                Vector3 candidate = home + new Vector3(offset.x, 0f, offset.y);
                if (!TryStandNearHeight(candidate, out var stand)) continue;
                candidate = stand;
                int crowd = SlimesNear(candidate, 2.2f);
                if (crowd >= fewest) continue;
                fewest = crowd;
                wanderTarget = candidate;
                if (crowd == 0) break;
            }
            nextWanderAt = Time.time + Random.Range(1.5f, 4f);
        }

        int SlimesNear(Vector3 point, float radius)
        {
            if (motor == null) return 0;
            int count = Physics.OverlapSphereNonAlloc(point + Vector3.up * 0.5f, radius, nearbySlimes,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            int slimes = 0;
            for (int i = 0; i < count; i++)
                if (nearbySlimes[i].TryGetComponent(out SlimeAgent other) && other != this) slimes++;
            return slimes;
        }

        void UpdateJelly(float dt)
        {
            if (dt <= 0f) return;
            const float stiffness = 150f, damping = 9f, step = 1f / 120f;
            // Small fixed sub-steps keep the spring stable through long frames (a hitch, leaving Play Mode).
            dt = Mathf.Min(dt, 0.1f);
            while (dt > 0f)
            {
                float h = Mathf.Min(step, dt);
                dt -= h;
                wobbleVelocity += (-stiffness * wobble - damping * wobbleVelocity) * h;
                wobbleVelocity = Vector3.ClampMagnitude(wobbleVelocity, 8f);
                wobble += wobbleVelocity * h;
            }
            if (wobble.sqrMagnitude > 0.25f) wobble = wobble.normalized * 0.5f;
            if (!IsFinite(wobble) || !IsFinite(wobbleVelocity)) wobble = wobbleVelocity = Vector3.zero;
        }

        static bool IsFinite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);

        void Splat(Vector3 normal, float speed)
        {
            float strength = Mathf.Clamp01((speed - 1f) / 9f) * 0.9f;
            if (strength <= 0.04f) return;
            // A fresh, stronger hit replaces a fading one.
            float current = splatStrength * Mathf.Exp(-5.5f * (Time.time - splatTime));
            if (strength < current) return;
            splatNormal = normal;
            splatStrength = strength;
            splatTime = Time.time;
            wobbleVelocity += -normal * (0.6f * strength);
        }

        // Wedged against something: teleport to the nearest safe spot (ground underneath, room to stand,
        // no other slime there), preferring the way it was trying to go.
        void Unstick()
        {
            stuckFor = 0f;
            Vector3 start = transform.position;
            Vector3 heading = desiredHeading.sqrMagnitude > 0.01f ? desiredHeading : transform.forward;
            float[] rings = { 0.9f, 1.4f, 2.0f, 2.8f, 3.6f };
            foreach (float ring in rings)
                for (int i = 0; i < 16; i++)
                {
                    float angle = ((i + 1) / 2) * (i % 2 == 0 ? 22.5f : -22.5f);
                    Vector3 candidate = start + Quaternion.Euler(0f, angle, 0f) * heading * ring;
                    if (!SlimeNavigation.TryStand(candidate, Radius + 0.06f, motor.height, out var safe, true, this,
                        vertical: 0.9f)) continue;
                    if (GameManager.IsInsideFactory(start + Vector3.up * 0.5f) != GameManager.IsInsideFactory(safe + Vector3.up * 0.5f))
                        continue;
                    if (!HasClearSegment(safe)) continue;
                    Teleport(safe + Vector3.up * 0.02f);
                    wobbleVelocity += Vector3.up * 2.2f;
                    if (!IsWorking && !IsCarrying)
                    {
                        home = safe;
                        PickWanderTarget();
                    }
                    return;
                }
        }


        void UpdatePose()
        {
            float now = Time.time;
            bool moving = body.glide > 0.08f;
            bool cheering = now < cheerEnd;
            bool waitingForFood = depot != null && CloseToGatheringPoint();
            bool producing = Station != null && depot == null && Station.IsProducing(this);
            bool channeling = producing && Station.Kind == StationKind.Farm;
            farmSquash = Mathf.MoveTowards(farmSquash, channeling ? 1f : 0f, Time.deltaTime * (channeling ? 0.56f : 3.8f));
            var motion = moving ? SlimeMotion.Wander : SlimeMotion.Idle;
            if (airborneLaunch) motion = SlimeMotion.Idle;
            else if (hunger <= 0f) motion = SlimeMotion.Hungry;
            else if (channeling) motion = SlimeMotion.Idle;
            else if (cheering) motion = SlimeMotion.Cheer;
            else if (producing && !moving) motion = Station.Motion;
            else if (waitingForFood) motion = SlimeMotion.Hungry;
            else if (IsCarrying && depot == null && moving) motion = SlimeMotion.Carry;

            rig.Play(motion);
            ApplyVisualScale(now);
            body.SetExpression(ChooseExpression(now, moving, cheering && !channeling, waitingForFood, producing));
        }

        void ClearFarmSquash()
        {
            if (farmSquash <= 0f) return;
            farmSquash = 0f;
            ApplyVisualScale(Time.time);
        }

        void ApplyVisualScale(float now)
        {
            float remaining = depletionPauseEnd - now;

            float depletionSquash = 0f;
            if (remaining > 0f)
            {
                float press = Mathf.SmoothStep(0f, 1f, (DepletionPauseSeconds - remaining) / 0.14f);
                float release = Mathf.SmoothStep(0f, 1f, remaining / 0.24f);
                depletionSquash = press * release;
            }

            float channelSquash = Mathf.SmoothStep(0f, 1f, farmSquash);
            float width = 1f + Mathf.Max(0.06f * depletionSquash, 0.18f * channelSquash);
            float height = 1f - Mathf.Max(0.16f * depletionSquash, 0.38f * channelSquash);
            StationKind? work = Station != null && Station.IsProducing(this) ? Station.Kind : null;
            var model = rig.transform;
            if (work == StationKind.Laundry)
            {
                Station.PlaceWasherModel(this, model);
                body.SetWorkshopLighting(true, 1f);
                return;
            }
            if (work == StationKind.Smelter)
            {
                float surge = 0.5f + 0.5f * Mathf.Sin(now * 7.4f);
                model.SetPositionAndRotation(Station.transform.TransformPoint(WorkshopMachines.FireWorkerBase), Station.transform.rotation);
                width *= Mathf.Lerp(0.82f, 0.66f, surge);
                height *= Mathf.Lerp(0.68f, 0.93f, surge);
                body.SetWorkshopLighting(true, Mathf.Lerp(0.36f, 0.24f, surge));
            }
            else
            {
                model.localPosition = Vector3.zero;
                Vector3 facing = SlimeNavigation.Flat(model.forward);
                if (facing.sqrMagnitude > 0.01f) model.rotation = Quaternion.LookRotation(facing);
                body.SetWorkshopLighting(false, 1f);
            }

            Vector3 squash = Vector3.one;
            if (work == null)
            {
                // Wobble: the top leans with the spring, and the body stretches/squashes vertically.
                Vector3 lean = model.InverseTransformDirection(new Vector3(wobble.x, 0f, wobble.z));
                body.lean = Vector2.ClampMagnitude(new Vector2(lean.x, lean.z), 0.36f);
                float stretch = Mathf.Clamp(wobble.y, -0.28f, 0.28f);
                height *= 1f + stretch;
                width /= Mathf.Sqrt(1f + stretch);

                // Splat: flatten toward whatever was hit, then overshoot round again as it springs back.
                float since = now - splatTime;
                float s = since < 1.2f ? splatStrength * Mathf.Exp(-5.5f * since) * Mathf.Cos(15f * since) : 0f;
                if (Mathf.Abs(s) > 0.001f)
                {
                    if (splatNormal.y > 0.6f)
                    {
                        height *= 1f - 0.42f * s;
                        width *= 1f + 0.26f * s;
                    }
                    else
                    {
                        model.rotation = Quaternion.LookRotation(splatNormal);
                        squash = new Vector3(1f + 0.24f * s, 1f + 0.2f * s, 1f - 0.5f * s);
                    }
                }
            }
            else body.lean = Vector2.zero;

            Vector3 finalScale = new Vector3(width * squash.x, height * squash.y, width * squash.z);
            model.localScale = IsFinite(finalScale) ? Vector3.Max(finalScale, Vector3.one * 0.2f) : Vector3.one;
        }

        SlimeExpression ChooseExpression(float now, bool moving, bool cheering, bool waitingForFood, bool producing)
        {
            if (airborneLaunch) return SlimeExpression.Surprised;
            if (now < dizzyUntil || now < blockedUntil) return SlimeExpression.Dizzy;
            if (cheering)
                return cheerExpression == SlimeExpression.Excited && cheerEnd - now > 0.40f
                    ? SlimeExpression.Calling : cheerExpression;
            if (nearbyFood != null && nearbyFood.IsAvailableTo(this)) return SlimeExpression.Eager;
            if (hunger <= 0f) return SlimeExpression.Teary;
            if (waitingForFood) return SlimeExpression.Hungry;
            if (depot != null) return SlimeExpression.Worried;
            if (producing)
                return Station.Kind switch
                {
                    StationKind.Laundry => SlimeExpression.Playful,
                    StationKind.Quarry or StationKind.Smelter => SlimeExpression.Determined,
                    _ => SlimeExpression.Focused
                };
            if (now < deliverySmileUntil) return SlimeExpression.Relieved;
            if (IsCarrying && !cargo.Empty)
                return CloseToGatheringPoint() ? SlimeExpression.Angry : SlimeExpression.Determined;
            if (hunger <= 20f) return SlimeExpression.Hungry;
            if (selected) return SlimeExpression.Bashful;
            if (IsWorking && !moving) return SlimeExpression.Curious;
            if (hunger >= 100f) return SlimeExpression.Happy;
            return hunger >= 60f ? SlimeExpression.Pleased : SlimeExpression.Neutral;
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            contactNormal = hit.normal;
            if (hit.normal.y > 0.3f && hit.collider.TryGetComponent(out SlimeAgent below) && below != this)
            {
                Vector3 off = SlimeNavigation.Flat(transform.position - below.transform.position);
                if (off.sqrMagnitude < 0.0001f) off = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                slipDirection = off.normalized;
                slipUntil = Time.time + 0.3f;
            }
            if (IsLaunched && hit.collider.GetComponentInParent<StockPoint>() is StorageChest chest && chest.TryReceive(this)) return;
            if (Mathf.Abs(hit.normal.y) < .42f && hit.collider is not CharacterController)
                PlayWallContact(hit);
            if (hit.collider.TryGetComponent(out FoodItem carrot)) carrot.TryFeed(this);
        }

        void PlayWallContact(ControllerColliderHit hit)
        {
            float now = Time.time;
            bool firstContact = hit.collider != lastWallCollider || now - lastWallContactAt > .14f;
            lastWallCollider = hit.collider;
            lastWallContactAt = now;
            if (!firstContact || now < nextWallSoundAt) return;

            Vector3 motion = SlimeNavigation.Flat(IsLaunched ? velocity : slideVelocity);
            float speed = -Vector3.Dot(motion, hit.normal);
            if (speed < .6f) return;
            nextWallSoundAt = now + .22f;
            PlayJellyImpact(GameSound.SlimeWall, hit.point, speed);
        }

        void PlayJellyImpact(GameSound sound, Vector3 position, float speed)
        {
            float impactPitch = Mathf.Lerp(.94f, 1.11f, soundVariation);
            if (kind == SlimeKind.Rock) impactPitch *= .91f;
            float volume = Mathf.Lerp(.43f, .86f, Mathf.InverseLerp(.6f, 8f, speed));
            GameManager.Instance?.PlaySoundAt(sound, position, impactPitch, volume);
        }

        internal static bool HasSpawnClearance(SlimeAgent prefab, Vector3 position)
        {
            if (prefab == null) return false;
            var capsule = prefab.GetComponent<CharacterController>();
            Vector3 center = position + capsule.center;
            Vector3 half = Vector3.up * Mathf.Max(0f, capsule.height * 0.5f - capsule.radius);
            return !Physics.CheckCapsule(center - half, center + half, capsule.radius + capsule.skinWidth,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
        }

        public static SlimeAgent PrefabFor(SlimeKind species)
        {
            var prefab = Resources.Load<GameObject>("Slimes/" + species + "Slime");
            return prefab != null ? prefab.GetComponent<SlimeAgent>() : null;
        }

        public static SlimeAgent Create(Vector3 position, ItemStack item)
        {
            var slime = Instantiate(PrefabFor(item.slimeKind), position, Quaternion.identity);
            slime.belongsToPlayer = true;
            slime.body.bodyColor = item.slimeColor;
            slime.hunger = Mathf.Clamp(item.fullness, 0f, 100f);
            slime.fullnessDepleted = slime.hunger <= 0f;
            if (slime.hunger >= 100f) slime.fullUntil = Time.time + slime.fullRestSeconds;
            return slime;
        }
    }
}
