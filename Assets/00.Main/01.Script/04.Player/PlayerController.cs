using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    [RequireComponent(typeof(CharacterController), typeof(PlayerRigBuilder))]
    public sealed partial class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 4.6f;
        public float runSpeed = 8.2f;
        public float mouseSensitivity = 2.4f;
        public float suctionRange = 7f;
        public float suctionConeDeg = 30f;
        public float suctionSpeed = 6f;
        public float aimRange = 15f;
        public float launchSpeed = 14f;
        [Min(0.08f)] public float shotInterval = 0.24f;
        [SerializeField] DewwindWindCourse windCourse;

        public Inventory Inventory { get; } = new Inventory();
        public Camera ViewCamera { get; private set; }
        public Transform CameraTransform { get; private set; }
        public Transform AimTarget { get; private set; }
        public float MaxHealth { get; private set; } = 100f;
        public float Health { get; private set; } = 100f;
        public float MaxStamina { get; private set; } = 100f;
        public float Stamina { get; private set; } = 100f;
        public bool HasDoubleJump { get; private set; }
        public bool HasWindGlide { get; private set; }
        internal TutorialQueue Tutorials { get; } = new();
        internal bool InDewwind { get; private set; }
        internal Vector3 FeetPosition => new Vector3(transform.position.x, controller.bounds.min.y, transform.position.z);
        internal bool IsGrounded => controller.isGrounded;
        internal event System.Action<SlimeKind> SlimeDiscovered;

        internal bool InInteractionRange => AimTarget != null && aimHit.distance <= 6f;
        internal bool CanUseWorldControls => cursorWanted && Cursor.lockState == CursorLockMode.Locked &&
            !IsRecovering && !EditingDawnLink && !waitForRelease;
        internal GameplayBindings Bindings { get; private set; }
        internal string InteractionKey => Bindings.Display(PlayerCommand.Interact);
        readonly HashSet<SlimeKind> discoveredSlimes = new();
        HudController hud;
        internal WorkshopMenu Workshop => hud.Menu;
        StockPile pulledPile;
        StockPoint pulledPoint;
        bool waitForRelease;
        int resumeFrame = -1;
        CharacterController controller;
        Collider[] nearby = new Collider[32];
        Collider pulledCollider;
        IFieldItem suctionTarget;
        RaycastHit aimHit;
        Vector3 spawn, ranchSpawn, horizontalVelocity;
        SuctionVortex vortex;
        readonly WindGlideVfx windGlideVfx = new();
        ShellwayTide shellway;
        InkFootprintTrail inkTrail;
        internal bool HasRockEarBrace { get; private set; }
        float lastDamageAt = float.NegativeInfinity;
        Vector3 canyonPush;
        SlimeSkillFlash rockEarFlash;
        bool showingWindGlide;
        float pitch, fallSpeed, nextSuctionAt, nextShotAt;
        const float FirstFootstepDistance = .31f;
        const float MinimumLandingAirTime = .32f;
        float distanceUntilStep = FirstFootstepDistance;
        float airborneAudioSeconds;
        bool jumpedForAudio, wasWading;
        Collider stepSupport;
        Vector3 stepContactPoint;
        const float WindGlideFallSpeed = 1.65f;
        bool blockedShot, usedAirJump, sprintExhausted, sprintLatched, dewwindSliding;
        IFieldItem rejected;
        int sellStreak;
        float firstSaleArrival;
        float rejectedUntil;
        // True while the game itself wants a locked cursor. The Editor and some platforms drop the lock
        // on the same Escape press that closes a menu, so the lock is re-applied every frame until the
        // player deliberately frees the cursor.
        bool cursorWanted;

        void Awake()
        {
            Inventory.ItemAdded += OnItemAdded;
            Bindings = new GameplayBindings();
        }

        internal bool HasDiscoveredSlime(SlimeKind kind) => discoveredSlimes.Contains(kind);

        void OnItemAdded(ItemStack item)
        {
            if (pulledPoint is WorkStation station && station.IsOutputPile(pulledPile))
                GameManager.Instance?.Workshop.CollectProduct(item.id);
            DiscoverSlime(item);
        }

        void DiscoverSlime(ItemStack item)
        {
            if (item.id == ItemId.Slime && SlimeGuide.Entries.ContainsKey(item.slimeKind) && discoveredSlimes.Add(item.slimeKind))
                SlimeDiscovered?.Invoke(item.slimeKind);
        }

        void Start()
        {
            controller = GetComponent<CharacterController>();
            hud = GetComponent<HudController>();
            ViewCamera = GetComponent<PlayerRigBuilder>().ViewCamera;
            if (GameOptions.FieldOfView > 0f) ViewCamera.fieldOfView = GameOptions.FieldOfView;
            WorldWaterSurface.RequestDepth(ViewCamera);
            CameraTransform = ViewCamera.transform;
            GameManager.Instance?.FollowPlayer(this);
            screenEffects = new PlayerScreenEffects(transform);
            ranchSpawn = spawn = transform.position;
            InDewwind = windCourse != null;
            windCourse?.Terrain?.ObserveWindFrom(this);
            vortex = new SuctionVortex(ViewCamera);
            shellway = FindFirstObjectByType<ShellwayTide>();
            gameObject.AddComponent<WorkOrderPath>();
            pitch = 9f;
            CameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            LockCursor();
        }

        void LockCursor()
        {
            cursorWanted = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        internal void FreeCursor()
        {
            sprintLatched = false;
            cursorWanted = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnDisable()
        {
            hud?.Training?.Close(false);
            hud?.Party?.Close();
            hud?.Dialogue?.Close(false);
            hud?.Pause?.Close(resume: false);
            if (hud != null) hud.Factory?.Close();
            if (hud != null && hud.Menu != null && hud.Menu.IsOpen) hud.Menu.Close();
            if (hud != null && hud.Codex != null && hud.Codex.IsOpen) hud.Codex.Close();
            StopSuction();
            ResetGroundAudio();
            windGlideVfx.Reset();
            FreeCursor();
        }

        void OnDestroy()
        {
            RemoveMistBeacon();
            Inventory.ItemAdded -= OnItemAdded;
            windGlideVfx.Dispose();
            inkTrail?.Dispose();
            screenEffects?.Dispose();
        }

        internal void ResumeWorldInput()
        {
            resumeFrame = Time.frameCount;
            waitForRelease = true;
            LockCursor();
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused && cursorWanted) LockCursor();
        }

        void Update()
        {
            if (WatchingParty) return;
            if (GameManager.Instance is { IsRestoring: true } or { Resting: true }) return;
            if (Time.frameCount == resumeFrame) return;
            bool escape = GameplayBindings.EscapePressed;
            if (hud?.Party?.IsOpen == true)
            {
                if (escape || Bindings.Pressed(PlayerCommand.Party)) hud.Party.Close();
                return;
            }
            if (hud?.Training?.IsOpen == true) { if (escape) hud.Training.Defer(); return; }
            if (hud?.Dialogue?.IsOpen == true) { hud.Dialogue.Tick(escape); return; }
            if (hud?.Pause?.IsOpen == true) { hud.Pause.Tick(escape); return; }
            if (IsRecovering) { TickRecovery(); return; }
            if (TryBeginWaterRecovery()) return;
            if (hud != null && hud.Factory != null && hud.Factory.IsOpen) { hud.Factory.Tick(escape); return; }
            showingWindGlide = false;
            TickMistBeacon();
            if (hud != null && hud.Menu != null && hud.Menu.IsOpen)
            {
                if (escape) hud.Menu.Close();
                return;
            }
            if (hud != null && hud.Codex != null)
            {
                bool toggleCodex = Bindings.Pressed(PlayerCommand.Codex);
                if (hud.Codex.IsOpen)
                {
                    if (toggleCodex || escape) hud.Codex.Close();
                    return;
                }
                if (!escape && !EditingDawnLink && Bindings.Pressed(PlayerCommand.Party) && hud.Party.Open())
                {
                    StopSuction();
                    return;
                }
                if (toggleCodex && !escape)
                {
                    StopSuction();
                    hud.Codex.Open();
                    return;
                }
            }
            if (escape)
            {
                if (EditingDawnLink) { CloseDawnDraft(); return; }
                StopSuction();
                ResetGroundAudio();
                windGlideVfx.Reset();
                hud?.Pause?.Open();
                return;
            }
            if (hud != null && !EditingDawnLink && hud.Training.TryPrompt(GameManager.Instance, hud.Dialogue))
            {
                StopSuction();
                return;
            }
            if (cursorWanted && Cursor.lockState != CursorLockMode.Locked) LockCursor();
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
                {
                    ResumeWorldInput();
                }
                StopSuction();
                return;
            }
            ApplyLook(new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")));
            Move();
            if (IsRecovering) return;
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.UpdatePlayerZone(transform.position);
            if (!EditingDawnLink) SelectSlot();
            if (Bindings.Pressed(PlayerCommand.WorkMode)) GameManager.TryToggleWorkMode();
            if (!gm.IsWorkMode) CloseDawnDraft();
            if (gm.IsWorkMode && !EditingDawnLink && Bindings.Pressed(PlayerCommand.Expand) && hud != null)
            {
                StopSuction();
                hud.Factory.Expand();
                return;
            }

            AimTarget = Physics.Raycast(CameraTransform.position, CameraTransform.forward, out aimHit,
                aimRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? aimHit.collider.transform : null;
            if (waitForRelease)
            {
                if (Bindings.Held(PlayerCommand.Primary) || Bindings.Held(PlayerCommand.Secondary) ||
                    Bindings.Held(PlayerCommand.Interact)) return;
                waitForRelease = false;
            }
            if (!EditingDawnLink && InInteractionRange && Bindings.Pressed(PlayerCommand.Interact) &&
                (AimTarget.GetComponentInParent<PartyKeepsake>() is PartyKeepsake gift && gift.Open(this) ||
                    TryMeadowInteraction() || hud != null && (AimTarget.GetComponentInParent<RestHouse>() && hud.Pause.OpenRest() ||
                    hud.Dialogue.Open(AimTarget) ||
                    AimTarget.GetComponentInParent<PartyStation>() is PartyStation station && hud.Party.OpenAt(station) ||
                    hud.Factory.Open(AimTarget) || hud.Menu.Open(AimTarget))))
            {
                StopSuction();
                return;
            }

            if (gm.IsWorkMode)
            {
                StopSuction();
                if (EditingDawnLink) { ReadDawnDraft(); return; }
                if (Bindings.Pressed(PlayerCommand.Primary)) GiveOrder();
                if (Bindings.Pressed(PlayerCommand.Secondary))
                {
                    var point = AimTarget != null ? AimTarget.GetComponentInParent<StockPoint>() : null;
                    if (point != null) GameManager.SetTransportPoint(point);
                    else GameManager.ClearSelection();
                }
                return;
            }
            if (AimTarget != null && Bindings.Pressed(PlayerCommand.Beacon)) TryPlaceMistBeacon(aimHit, Time.time);
            UpdateEjection();
            if (Bindings.Held(PlayerCommand.Secondary)) Suction();
            else StopSuction();
        }

        internal bool WatchingParty { get; set; }

        void LateUpdate()
        {
            if (WatchingParty) return;
            if (screenEffects != null)
            {
                Quaternion shake = screenEffects.TickImpact(Time.unscaledDeltaTime);
                if (hud?.Factory?.IsOpen != true)
                    CameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f) * shake;
            }
            windGlideVfx.Tick(ViewCamera, showingWindGlide, Time.deltaTime);
            inkTrail?.Draw(Time.time);
        }

        void Move()
        {
            Vector2 direction = Bindings.MoveDirection();
            Vector3 input = transform.forward * direction.y + transform.right * direction.x;
            Move(input, ReadSprint(), Bindings.Pressed(PlayerCommand.Jump),
                Bindings.Held(PlayerCommand.Jump), Time.deltaTime, Time.time);
        }

        void ApplyLook(Vector2 delta)
        {
            float sensitivity = mouseSensitivity * GameOptions.Sensitivity;
            transform.Rotate(0f, delta.x * sensitivity, 0f);
            pitch = Mathf.Clamp(pitch + delta.y * sensitivity * (GameOptions.InvertY ? 1f : -1f), -85f, 85f);
            CameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        bool ReadSprint()
        {
            if (!GameOptions.ToggleSprint) return Bindings.Held(PlayerCommand.Sprint);
            if (Bindings.Pressed(PlayerCommand.Sprint)) sprintLatched = !sprintLatched;
            return sprintLatched;
        }

        void Move(Vector3 input, bool sprint, bool jump, bool holdJump, float deltaTime, float now)
        {
            if (IsRecovering) return;
            if (!sprint) sprintExhausted = false;
            sprint = sprint && input.sqrMagnitude > 0.01f && !sprintExhausted;
            bool guided = GameManager.Instance != null && GameManager.Instance.PlayerZone == ZoneType.Echolime &&
                HasDiscoveredSlime(SlimeKind.CompassFlower);
            float sprintCost = guided ? 12.5f : 25f;
            Stamina = Mathf.Clamp(Stamina + (sprint ? -sprintCost : 19f) * deltaTime, 0f, MaxStamina);
            if (Stamina <= 0f)
            {
                sprintExhausted = true;
                sprintLatched = false;
            }
            Vector3 movement = Vector3.ClampMagnitude(input, 1f) * (sprint ? runSpeed : walkSpeed);
            bool grounded = controller.isGrounded;
            Vector3 feet = FeetPosition;
            if (grounded)
            {
                usedAirJump = false;
                if (fallSpeed < 0f) fallSpeed = -1f;
            }
            if (jump && (grounded || (HasDoubleJump && !usedAirJump)))
            {
                usedAirJump = !grounded;
                fallSpeed = usedAirJump ? 5.55f : 5.10f;
                jumpedForAudio = true;
                var audio = GameManager.Instance?.Audio;
                audio?.StopGroundSound();
                audio?.Play(usedAirJump ? GameSound.AirJump : GameSound.Jump, usedAirJump ? .61f : .79f);
                if (usedAirJump) Tutorials.Advance(TutorialId.DoubleJump, 1f);
            }
            fallSpeed += Physics.gravity.y * deltaTime;
            var terrain = windCourse != null ? windCourse.Terrain : null;
            bool wasSliding = dewwindSliding;
            dewwindSliding = false;
            if (terrain != null)
            {
                if (!jump && (grounded || wasSliding) && terrain.TrySlide(feet, input, wasSliding, out var slide))
                {
                    dewwindSliding = true;
                    movement = slide;
                    fallSpeed = Mathf.Min(fallSpeed, -3.7f);
                }
                movement += terrain.WindAt(feet, !grounded || jump, now);
            }
            if (shellway != null) movement += shellway.CurrentAt(feet, now);
            bool gliding = HasWindGlide && !grounded && !dewwindSliding && holdJump && fallSpeed < -WindGlideFallSpeed;
            if (gliding) fallSpeed = -WindGlideFallSpeed;
            float acceleration = grounded ? 34f : 18f;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, movement, acceleration * deltaTime);
            stepSupport = null;
            controller.Move((horizontalVelocity + canyonPush + Vector3.up * fallSpeed) * deltaTime);
            canyonPush = Vector3.MoveTowards(canyonPush, Vector3.zero, deltaTime * 16f);
            if (TryBeginWaterRecovery(feet.y)) return;
            if (GameManager.Instance != null &&
                GameManager.Instance.CheckFrontierCrossing(FeetPosition, controller.isGrounded, out var routeLanding) &&
                !WorldWaterSurface.ExistsIn(gameObject.scene))
            {
                BeginRecovery(Recovery.Fall, routeLanding);
                return;
            }
            if (deltaTime > 0f) PlayGroundAudio(feet, input, sprint, deltaTime);
            float feetHeight = controller.bounds.min.y;
            if (shellway != null) shellway.ObserveFeet(FeetPosition);
            if (controller.isGrounded)
            {
                if (HasDoubleJump) windCourse?.CheckSummit(FeetPosition, now);
                inkTrail?.Record(FeetPosition, transform.forward, now);
            }
            showingWindGlide = gliding && !controller.isGrounded && feetHeight < feet.y;
            if (gliding)
            {
                // Only count descent that happened, including the partial frame before landing.
                float glideSeconds = Mathf.Clamp((feet.y - feetHeight) / WindGlideFallSpeed, 0f, deltaTime);
                Tutorials.Advance(TutorialId.WindGlide, glideSeconds);
            }
            if (transform.position.y < -10f) BeginRecovery(Recovery.Fall);
        }

        void PlayGroundAudio(Vector3 previousFeet, Vector3 input, bool sprint, float deltaTime)
        {
            bool grounded = controller.isGrounded;
            bool moving = dewwindSliding || input.sqrMagnitude > .01f;
            Vector3 feet = FeetPosition;
            if (moving) distanceUntilStep -= Vector3.ProjectOnPlane(feet - previousFeet, Vector3.up).magnitude;
            else distanceUntilStep = FirstFootstepDistance;

            // A downhill stride can lose capsule contact briefly without starting a jump or fall.
            if ((!grounded && !dewwindSliding) || (jumpedForAudio && fallSpeed > 0f))
            {
                airborneAudioSeconds += deltaTime;
                return;
            }

            bool resumedContact = airborneAudioSeconds > 0f;
            bool landed = grounded && (jumpedForAudio || airborneAudioSeconds >= MinimumLandingAirTime);
            jumpedForAudio = false;
            airborneAudioSeconds = 0f;
            var audio = GameManager.Instance?.Audio;
            float stride = dewwindSliding || sprint ? 2.35f : 1.62f;
            bool wading = grounded && WorldWaterSurface.IsWading(gameObject.scene, feet);
            bool enteredWater = wading && !wasWading;
            wasWading = wading;
            if (enteredWater) audio?.PlayGroundSound(GameSound.WadeEnter, .65f);
            if (landed)
            {
                float weight = Mathf.InverseLerp(1f, 11f, -fallSpeed);
                if (!enteredWater)
                    audio?.PlayGroundSound(wading ? GameSound.WadeStep : GameSound.Landing, Mathf.Lerp(.56f, .92f, weight));
                distanceUntilStep = stride;
                return;
            }
            if (!moving || distanceUntilStep > 0f) return;
            // Play only the contact we just made when a stride was due during the gap.
            distanceUntilStep = resumedContact ? stride : Mathf.Max(.1f, distanceUntilStep + stride);
            if (wading)
            {
                if (!enteredWater) audio?.PlayGroundSound(GameSound.WadeStep, sprint ? .70f : .52f);
            }
            else if (dewwindSliding) audio?.PlayGroundSound(GameSound.Slide, .56f);
            else audio?.PlayFootstep(FootstepGround.At(feet, stepSupport, stepContactPoint), sprint);
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y < .5f || (stepSupport != null && hit.point.y < stepContactPoint.y)) return;
            stepSupport = hit.collider;
            stepContactPoint = hit.point;
        }

        void ResetGroundAudio()
        {
            jumpedForAudio = false;
            airborneAudioSeconds = 0f;
            wasWading = false;
            distanceUntilStep = FirstFootstepDistance;
            stepSupport = null;
            GameManager.Instance?.Audio?.StopGroundSound();
        }

        internal int HealthUpgradeLevel { get; private set; }
        internal int StaminaUpgradeLevel { get; private set; }
        public void IncreaseHealth()
        {
            if (HealthUpgradeLevel >= 3) return;
            HealthUpgradeLevel++;
            Health = MaxHealth += 25f;
        }

        public void IncreaseStamina()
        {
            if (StaminaUpgradeLevel >= 3) return;
            StaminaUpgradeLevel++;
            Stamina = MaxStamina += 25f;
        }
        public void EnableDoubleJump()
        {
            if (!HasDoubleJump) GameManager.Instance?.Audio.Play(GameSound.SkillLearned, .77f);
            HasDoubleJump = true;
            Tutorials.Begin(TutorialId.DoubleJump, "더블 점프", "공중에서 점프 키를 다시 누르세요.", 1f);
        }

        internal bool MeetAirPouch()
        {
            if (HasWindGlide) return false;
            HasWindGlide = true;
            GameManager.Instance?.Audio.Play(GameSound.SkillLearned, .77f);
            Tutorials.Begin(TutorialId.WindGlide, "바람 타기",
                "공중에서 길게 누르면\n천천히 내려와요.", 2f);
            return true;
        }

        internal bool CanInvite(ZoneType zone) => GameManager.Instance.Workshop.CanInvite(zone, this);

        internal bool GiveInvitation(ZoneType zone)
        {
            var gm = GameManager.Instance;
            if (!gm.Workshop.TryInvite(zone, this)) return false;
            gm.Audio.Play(GameSound.SkillLearned, .77f);
            GameManager.ShowMessage($"{GameManager.ZoneName(zone)} · 초대장 전달 완료  ({WorkshopProgress.InvitationCount - gm.Workshop.RemainingInvitations}/{WorkshopProgress.InvitationCount})");
            return true;
        }

        bool TryMeadowInteraction()
        {
            if (AimTarget.GetComponentInParent<SlimeAgent>() is { Kind: SlimeKind.CompassFlower } guide)
            {
                if (!HasDiscoveredSlime(guide.Kind))
                {
                    DiscoverSlime(new ItemStack(ItemId.Slime, 1) { slimeKind = guide.Kind });
                    guide.FlashSkill();
                }
                else if (GiveInvitation(ZoneType.Echolime)) guide.FlashSkill();
                return true;
            }
            if (Bindings.Held(PlayerCommand.Sprint) &&
                AimTarget.GetComponentInParent<FoodItem>() is FoodItem animal && animal.Capture(this)) return true;
            if (AimTarget.GetComponentInParent<MoonmistLandmark>() is MoonmistLandmark landmark)
            {
                landmark.Use(this);
                return true;
            }
            if (AimTarget.GetComponentInParent<EmberglassControl>() is EmberglassControl canyon)
            {
                canyon.Use(this);
                return true;
            }
            if (AimTarget.GetComponentInParent<ShellwayControl>() is ShellwayControl coast)
            {
                coast.Use(this);
                return true;
            }
            var interaction = AimTarget.GetComponentInParent<DewwindInteraction>();
            if (interaction == null) return false;
            interaction.Use(this);
            return true;
        }

        internal void EnableInkTrail()
        {
            if (inkTrail != null) return;
            inkTrail = new InkFootprintTrail();
            GameManager.Instance?.Audio.Play(GameSound.SkillLearned, .77f);
            DiscoverSlime(new ItemStack(ItemId.Slime, 1) { slimeKind = SlimeKind.FootprintInk });
        }

        internal bool LearnRockEarBrace()
        {
            if (HasRockEarBrace) return false;
            HasRockEarBrace = true;
            GameManager.Instance?.Audio.Play(GameSound.SkillLearned, .77f);
            DiscoverSlime(new ItemStack(ItemId.Slime, 1) { slimeKind = SlimeKind.RockEar });
            return true;
        }

        internal void TakeCanyonBlast(Vector3 away)
        {
            if (IsRecovering) return;
            canyonPush = Vector3.ProjectOnPlane(away, Vector3.up).normalized * 7f;
            TakeDamage(14f);
        }

        internal void SetMeadowCourse(DewwindWindCourse course, Transform arrival, DewwindMeadow meadow)
        {
            windCourse?.Terrain?.ObserveWindFrom(null);
            windCourse = course;
            InDewwind = course != null;
            visitedMeadow = InDewwind ? meadow : null;
            windCourse?.Terrain?.ObserveWindFrom(this);
            spawn = InDewwind ? arrival.position : ranchSpawn;
        }

        void MoveTo(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            fallSpeed = 0f;
            dewwindSliding = false;
            usedAirJump = false;
            horizontalVelocity = Vector3.zero;
            canyonPush = Vector3.zero;
            showingWindGlide = false;
            windGlideVfx.Reset();
            inkTrail?.Reset();
            StopSuction();
            ResetGroundAudio();
        }

        public void TakeDamage(float amount)
        {
            if (IsRecovering || !(amount > 0f)) return;
            float now = Time.time;
            if (HasRockEarBrace && now - lastDamageAt >= 20f)
            {
                amount *= .7f;
                SlimeSkillFlash.EmitAt(transform, FeetPosition + Vector3.up * .72f,
                    new Color(.55f, .48f, .65f), .32f, ref rockEarFlash);
            }
            lastDamageAt = now;
            Health = Mathf.Max(0f, Health - amount);
            GameManager.Instance?.Audio.Play(GameSound.Damage, Mathf.Lerp(.34f, .86f, Mathf.Clamp01(amount / 14f)));
            screenEffects?.Impact(amount, MaxHealth);
            if (Health <= 0f) BeginRecovery(Recovery.Collapse);
        }

        void MoveToFeet(Vector3 ground, Quaternion rotation)
        {
            float offset = controller.height * .5f - controller.center.y + controller.skinWidth;
            MoveTo(ground + Vector3.up * offset, rotation);
        }

        void SelectSlot()
        {
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f) Inventory.SelectDelta(wheel > 0f ? -1 : 1);
            for (int i = 0; i < Inventory.Count; i++)
                if (Bindings.Pressed(PlayerCommand.Slot1 + i))
                    Inventory.Select(i);
        }

        void GiveOrder()
        {
            if (AimTarget != null)
            {
                var slime = AimTarget.GetComponentInParent<SlimeAgent>();
                if (slime != null)
                {
                    if (slime.Kind == SlimeKind.DawnBell && Bindings.Held(PlayerCommand.Sprint))
                        BeginDawnDraft(slime);
                    else GameManager.SelectSlime(slime);
                    return;
                }
                var station = AimTarget.GetComponentInParent<WorkStation>();
                if (station != null)
                {
                    bool secondary = Bindings.Held(PlayerCommand.Sprint);
                    if (secondary) GameManager.SetWindEchoTarget(station);
                    else GameManager.AssignSelected(station);
                    return;
                }
            }
            GameManager.ClearSelection();
        }

        void StopSuction()
        {
            GameManager.Instance?.Audio.SetSuction(false);
            vortex?.Hide();
            pulledPile?.CancelPull();
            pulledPile = null;
            pulledPoint = null;
            ReleaseSuctionTarget();
        }

        void ReleaseSuctionTarget()
        {
            if (pulledCollider != null && controller != null && controller.enabled && pulledCollider.enabled)
                Physics.IgnoreCollision(controller, pulledCollider, false);
            pulledCollider = null;
            if (suctionTarget is Component target && target != null) suctionTarget.CancelPull();
            suctionTarget = null;
        }

        void Suction()
        {
            GameManager.Instance?.Audio.SetSuction(true);
            vortex.Show(suctionRange, suctionConeDeg);
            if (Time.time < nextSuctionAt) return;
            if (suctionTarget is Component existing && existing != null)
            {
                if (suctionTarget is not FoodItem { IsClearingSoil: true } && !CanReach(suctionTarget)) ReleaseSuctionTarget();
            }
            else suctionTarget = null;
            Vector3 hand = CameraTransform.position + CameraTransform.forward * 0.85f - CameraTransform.up * 0.12f;
            if (suctionTarget == null)
            {
                var point = AimTarget != null && aimHit.distance <= suctionRange ? AimTarget.GetComponentInParent<StockPoint>() : null;
                var pile = point != null ? point.PileAt(AimTarget, aimHit.point) : null;
                // Once a shelf starts emptying into the vacuum it keeps going while it stays in range,
                // even if the aim wanders off it.
                if (pile == null && pulledPile != null && pulledPile.IsStreaming && pulledPoint != null &&
                    pulledPoint.PileReachable(pulledPile, CameraTransform.position, suctionRange + 1.5f))
                {
                    pile = pulledPile;
                    point = pulledPoint;
                }
                if (pulledPile != pile)
                {
                    pulledPile?.CancelPull();
                    pulledPile = pile;
                    pulledPoint = point;
                }
                if (pile != null && pile.Count > 0)
                {
                    Vector3 hit = pile == pulledPile && AimTarget == null ? pile.Position : aimHit.point;
                    // A full inventory doesn't block the pull: the shelf spits the item back out itself.
                    point.PullStock(pile, Inventory, hit, hand, out _);
                    return;
                }
                var item = FindTarget();
                if (item == null) return;
                suctionTarget = item;
                pulledCollider = ((Component)item).GetComponent<Collider>();
                Physics.IgnoreCollision(controller, pulledCollider, true);
            }

            if (!suctionTarget.PullTowards(hand, suctionSpeed)) return;
            FinishSuction();
        }

        void FinishSuction()
        {
            Component collected = (Component)suctionTarget;
            var itemStack = suctionTarget.GetItem();
            if (Inventory.Add(itemStack))
            {
                bool slime = itemStack.id == ItemId.Slime;
                if (slime) GameManager.Instance?.Workshop.Complete(FactoryLesson.CaptureSlime);
                if (itemStack.id == ItemId.Carrot) GameManager.Instance?.Workshop.Complete(FactoryLesson.CollectCarrot);
                GameManager.Instance?.Audio.Play(slime ? GameSound.SlimeCapture : GameSound.ItemPickup,
                    slime ? .84f : .52f);
                collected.gameObject.SetActive(false);
                Destroy(collected.gameObject);
                pulledCollider = null;
                suctionTarget = null;
            }
            else
            {
                // No room: it reaches the nozzle and gets spat back out instead of a warning.
                var spat = suctionTarget;
                ReleaseSuctionTarget();
                spat.Reject(SpitVelocity());
                GameManager.Instance?.Audio.Play(GameSound.Reject, .63f);
                rejected = spat;
                rejectedUntil = Time.time + 1.1f;
            }
            nextSuctionAt = Time.time + 0.14f;
        }

        Vector3 SpitVelocity()
        {
            Vector3 side = CameraTransform.right * Random.Range(-1.2f, 1.2f);
            return CameraTransform.forward * 6.5f + Vector3.up * 3.2f + side;
        }

        bool CanReach(IFieldItem item)
        {
            if (!item.CanCollect) return false;
            Vector3 delta = item.PickupCenter - CameraTransform.position;
            if (delta.sqrMagnitude > suctionRange * suctionRange) return false;
            if (Vector3.Angle(CameraTransform.forward, delta) > suctionConeDeg) return false;
            return !Physics.Raycast(CameraTransform.position, delta.normalized, out RaycastHit hit,
                delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || hit.collider.GetComponentInParent<IFieldItem>() == item;
        }

        bool JustSpat(IFieldItem item) => item == rejected && Time.time < rejectedUntil;

        IFieldItem FindTarget()
        {
            var direct = AimTarget != null ? AimTarget.GetComponentInParent<IFieldItem>() : null;
            if (direct != null && !JustSpat(direct) && CanReach(direct)) return direct;
            Vector3 origin = CameraTransform.position;
            int count;
            while ((count = Physics.OverlapSphereNonAlloc(origin, suctionRange, nearby,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) == nearby.Length)
                System.Array.Resize(ref nearby, nearby.Length * 2);

            IFieldItem best = null;
            float closest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var item = nearby[i].GetComponentInParent<IFieldItem>();
                if (item == null || JustSpat(item)) continue;
                float distance = (item.PickupCenter - origin).sqrMagnitude;
                if (distance >= closest || !CanReach(item)) continue;
                closest = distance;
                best = item;
            }
            return best;
        }

        void UpdateEjection()
        {
            if (!Bindings.Held(PlayerCommand.Primary)) { blockedShot = false; sellStreak = 0; return; }
            if (!Bindings.Pressed(PlayerCommand.Primary) && Time.time < nextShotAt) return;
            // Holding the button into the sales chute speeds selling up: each throw comes a little sooner.
            var intake = AimTarget != null ? AimTarget.GetComponentInParent<ShopIntake>() : null;
            bool selling = intake != null && intake.IsAimingIntoOpening(AimTarget) && Shop.CanSell(Inventory.SelectedItem);
            sellStreak = selling ? sellStreak + 1 : 0;
            float interval = selling ? Mathf.Lerp(shotInterval, 0.06f, Mathf.Clamp01(sellStreak / 14f)) : shotInterval;
            nextShotAt = Time.time + interval;
            Eject();
        }

        void ShotFailed(string message)
        {
            if (!blockedShot) GameManager.ShowMessage(message);
            blockedShot = true;
        }

        void Eject()
        {
            if (Inventory.SelectedEmpty) return;
            ItemStack item = Inventory.SelectedItem;
            item.count = 1;
            bool slime = item.id == ItemId.Slime;
            bool isFood = ItemCatalog.IsFood(item.id);
            var saleIntake = AimTarget != null ? AimTarget.GetComponentInParent<ShopIntake>() : null;
            if (saleIntake != null && (saleIntake.Closed || Time.time < firstSaleArrival)) return;
            if (saleIntake != null && !saleIntake.IsAimingIntoOpening(AimTarget)) saleIntake = null;
            if (slime && saleIntake != null)
            {
                ShotFailed("슬라임을 놓아줄 바닥을 조준하세요.");
                return;
            }

            var station = AimTarget != null ? AimTarget.GetComponentInParent<WorkStation>() : null;
            if (station != null && station.RefusesCraftMaterial(item))
            {
                if (!station.TryFindSetAsidePosition(0, .28f, out var landing))
                {
                    ShotFailed("제작소 옆에 물건을 놓을 공간이 필요합니다.");
                    return;
                }
                if (!Inventory.TryTake(item.id)) return;
                blockedShot = false;
                FieldPickup.DropLoose(item, landing, Vector3.down * .35f);
                GameManager.Instance?.Audio.Play(GameSound.Launch, .44f);
                return;
            }

            float radius = slime ? 0.51f : 0.28f;
            Vector3 origin = CameraTransform.position;
            Vector3 forward = CameraTransform.forward;
            Vector3 muzzle = origin + transform.forward * (slime ? 1.15f : 0.85f) + Vector3.up * (forward.y * 0.55f);
            Vector3 offset = muzzle - origin;
            var recipient = !item.playerHarvested && isFood && AimTarget != null
                ? AimTarget.GetComponentInParent<SlimeAgent>() : null;
            if (recipient != null && aimHit.distance <= offset.magnitude + radius)
            {
                if (!recipient.CanStartMeal)
                {
                    ShotFailed(recipient.hunger >= 100f ? "슬라임이 배가 부릅니다." : "슬라임이 한 입씩 먹고 있습니다.");
                    return;
                }
                var food = FoodItem.Create(muzzle - Vector3.up * 0.25f, item);
                if (food.TryFeed(recipient))
                {
                    if (Inventory.TryTake(item.id)) GameManager.Instance?.Audio.Play(GameSound.Launch, .48f);
                }
                else Destroy(food.gameObject);
                return;
            }
            Vector3 slimeBase = muzzle - Vector3.up * 0.5f;
            if (slime && !SlimeAgent.HasSpawnClearance(SlimeAgent.PrefabFor(item.slimeKind), slimeBase) ||
                Physics.SphereCast(origin, radius, offset.normalized, out _, offset.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                Physics.CheckSphere(muzzle, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                ShotFailed("앞쪽에 아이템을 내보낼 공간이 필요합니다.");
                return;
            }

            Vector3 direction = forward;
            if (AimTarget != null) direction = (aimHit.point - muzzle).normalized;
            var depot = isFood
                ? SupplyDepot.FindAimedIntake(new Ray(origin, forward), AimTarget != null ? aimHit.distance : aimRange)
                    ?? (AimTarget != null ? AimTarget.GetComponentInParent<SupplyDepot>() : null)
                : null;
            if (!Inventory.TryTake(item.id)) return;
            blockedShot = false;
            var audio = GameManager.Instance?.Audio;
            audio?.Play(GameSound.Launch, slime ? .45f : .69f);
            if (slime)
            {
                var actor = SlimeAgent.Create(slimeBase, item);
                actor.Launch(direction * (launchSpeed * 0.65f));
                audio?.Play(GameSound.SlimeRelease, .78f);
            }
            else
            {
                Vector3 position = muzzle - Vector3.up * 0.25f;
                var food = isFood ? FoodItem.Create(position, item) : null;
                Vector3 pickupCenter = food != null ? food.PickupCenter : position;
                Vector3 velocity = direction * launchSpeed;
                if (saleIntake != null) velocity = AimThrow(pickupCenter, saleIntake.Target, launchSpeed);
                else if (depot != null) velocity = AimThrow(pickupCenter, depot.ThrowTarget, launchSpeed);
                else if (station != null && station.TryGetIntakeTarget(item, out var target))
                    velocity = AimThrow(pickupCenter, target, launchSpeed);
                else if (recipient != null) velocity = AimThrow(pickupCenter, recipient.PickupCenter, launchSpeed);
                if (food != null)
                {
                    food.LaunchedByPlayer = true;
                    food.Launch(velocity);
                    if (saleIntake && item.id == ItemId.Carrot && !GameManager.Instance.Workshop.PartyUnlocked)
                        firstSaleArrival = Time.time + Vector3.Distance(pickupCenter, saleIntake.Target) / launchSpeed + .1f;
                    if (item.id == ItemId.Carrot && (station != null || saleIntake != null || depot != null))
                        hud?.Training?.CarrotLaunched(aimHit.distance / launchSpeed + .1f);
                }
                else FieldPickup.DropSaleBundle(item, position, velocity).LaunchedByPlayer = true;
            }
        }

        static Vector3 AimThrow(Vector3 origin, Vector3 target, float speed)
        {
            Vector3 delta = target - origin;
            float flightTime = Mathf.Max(0.01f, delta.magnitude / speed);
            return delta / flightTime - 0.5f * Physics.gravity * flightTime;
        }
    }
}
