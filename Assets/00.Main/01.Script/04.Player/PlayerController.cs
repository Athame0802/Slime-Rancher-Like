using UnityEngine;

namespace SlimeRancher
{
    [RequireComponent(typeof(CharacterController), typeof(PlayerRigBuilder))]
    public sealed class PlayerController : MonoBehaviour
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

        public Inventory Inventory { get; } = new Inventory();
        public Camera ViewCamera { get; private set; }
        public Transform CameraTransform { get; private set; }
        public Transform AimTarget { get; private set; }
        public float MaxHealth { get; private set; } = 100f;
        public float Health { get; private set; } = 100f;
        public float MaxStamina { get; private set; } = 100f;
        public float Stamina { get; private set; } = 100f;
        public bool HasDoubleJump { get; private set; }

        internal Vector3 AimPoint => aimHit.point;
        internal bool InInteractionRange => AimTarget != null && aimHit.distance <= 6f;
        HudController hud;
        StockPile pulledPile;
        StockPoint pulledPoint;
        bool waitForRelease;
        CharacterController controller;
        Collider[] nearby = new Collider[32];
        Collider pulledCollider;
        IFieldItem suctionTarget;
        RaycastHit aimHit;
        Vector3 spawn, horizontalVelocity;
        SuctionVortex vortex;
        float pitch, fallSpeed, nextSuctionAt, nextShotAt;
        bool blockedShot, usedAirJump, sprintExhausted;
        IFieldItem rejected;
        int sellStreak;
        float rejectedUntil;
        // True while the game itself wants a locked cursor. The Editor and some platforms drop the lock
        // on the same Escape press that closes a menu, so the lock is re-applied every frame until the
        // player deliberately frees the cursor.
        bool cursorWanted;

        void Start()
        {
            controller = GetComponent<CharacterController>();
            hud = GetComponent<HudController>();
            ViewCamera = GetComponent<PlayerRigBuilder>().ViewCamera;
            CameraTransform = ViewCamera.transform;
            spawn = transform.position;
            vortex = new SuctionVortex(ViewCamera);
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
            cursorWanted = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnDisable()
        {
            if (hud != null && hud.Menu != null && hud.Menu.IsOpen) hud.Menu.Close();
            StopSuction();
            FreeCursor();
        }

        internal void ResumeWorldInput()
        {
            waitForRelease = true;
            LockCursor();
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused && cursorWanted) LockCursor();
        }

        void Update()
        {
            if (hud != null && hud.Menu != null && hud.Menu.IsOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) hud.Menu.Close();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                FreeCursor();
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
            transform.Rotate(0f, Input.GetAxis("Mouse X") * mouseSensitivity, 0f);
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, -85f, 85f);
            CameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            Move();
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.UpdatePlayerZone(transform.position);
            SelectSlot();
            if (Input.GetKeyDown(KeyCode.G)) GameManager.TryToggleWorkMode();

            AimTarget = Physics.Raycast(CameraTransform.position, CameraTransform.forward, out aimHit,
                aimRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? aimHit.collider.transform : null;
            if (waitForRelease)
            {
                if (Input.GetMouseButton(0) || Input.GetMouseButton(1)) return;
                waitForRelease = false;
            }
            if (InInteractionRange && Input.GetKeyDown(KeyCode.E) && hud != null && hud.Menu.Open(AimTarget))
            {
                StopSuction();
                return;
            }

            if (gm.IsWorkMode)
            {
                StopSuction();
                if (Input.GetMouseButtonDown(0)) GiveOrder();
                if (Input.GetMouseButtonDown(1))
                {
                    var point = AimTarget != null ? AimTarget.GetComponentInParent<StockPoint>() : null;
                    if (point != null) GameManager.SetTransportPoint(point);
                    else GameManager.ClearSelection();
                }
                return;
            }
            UpdateEjection();
            if (Input.GetMouseButton(1)) Suction();
            else StopSuction();
        }

        void Move()
        {
            bool sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            Vector3 input = transform.forward * Input.GetAxisRaw("Vertical") + transform.right * Input.GetAxisRaw("Horizontal");
            if (!sprint) sprintExhausted = false;
            sprint = sprint && input.sqrMagnitude > 0.01f && !sprintExhausted;
            Stamina = Mathf.Clamp(Stamina + (sprint ? -25f : 19f) * Time.deltaTime, 0f, MaxStamina);
            if (Stamina <= 0f) sprintExhausted = true;
            Vector3 movement = Vector3.ClampMagnitude(input, 1f) * (sprint ? runSpeed : walkSpeed);
            if (controller.isGrounded)
            {
                usedAirJump = false;
                if (fallSpeed < 0f) fallSpeed = -1f;
            }
            if (Input.GetKeyDown(KeyCode.Space) && (controller.isGrounded || (HasDoubleJump && !usedAirJump)))
            {
                usedAirJump = !controller.isGrounded;
                fallSpeed = usedAirJump ? 5.55f : 5.10f;
            }
            fallSpeed += Physics.gravity.y * Time.deltaTime;
            float acceleration = controller.isGrounded ? 34f : 18f;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, movement, acceleration * Time.deltaTime);
            controller.Move((horizontalVelocity + Vector3.up * fallSpeed) * Time.deltaTime);
            if (transform.position.y < -10f) Respawn();
        }

        public void IncreaseHealth() => Health = MaxHealth += 25f;
        public void IncreaseStamina() => Stamina = MaxStamina += 25f;
        public void EnableDoubleJump() => HasDoubleJump = true;

        public void TakeDamage(float amount)
        {
            Health = Mathf.Max(0f, Health - amount);
            if (Health <= 0f)
            {
                Respawn();

            }
        }

        void Respawn()
        {
            controller.enabled = false;
            transform.position = spawn;
            controller.enabled = true;
            fallSpeed = 0f;
            horizontalVelocity = Vector3.zero;
            Health = MaxHealth;
            Stamina = MaxStamina;
            StopSuction();
        }

        void SelectSlot()
        {
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f) Inventory.SelectDelta(wheel > 0f ? -1 : 1);
            for (int i = 0; i < Inventory.SlotCount; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
                    Inventory.Select(i);
        }

        void GiveOrder()
        {
            if (AimTarget != null)
            {
                var slime = AimTarget.GetComponentInParent<SlimeAgent>();
                if (slime != null) { GameManager.SelectSlime(slime); return; }
                var station = AimTarget.GetComponentInParent<WorkStation>();
                if (station != null) { GameManager.AssignSelected(station); return; }
            }
            GameManager.ClearSelection();
        }

        void StopSuction()
        {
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
            vortex.Show(suctionRange, suctionConeDeg);
            if (Time.time < nextSuctionAt) return;
            if (suctionTarget is Component existing && existing != null)
            {
                if (!CanReach(suctionTarget)) ReleaseSuctionTarget();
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
            Component collected = (Component)suctionTarget;
            if (Inventory.Add(suctionTarget.GetItem()))
            {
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
            if (!Input.GetMouseButton(0)) { blockedShot = false; sellStreak = 0; return; }
            if (!Input.GetMouseButtonDown(0) && Time.time < nextShotAt) return;
            // Holding the button into the sales chute speeds selling up: each throw comes a little sooner.
            var intake = AimTarget != null ? AimTarget.GetComponentInParent<ShopIntake>() : null;
            bool selling = intake != null && intake.IsAimingIntoOpening(AimTarget);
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
            float radius = slime ? 0.51f : 0.28f;
            Vector3 origin = CameraTransform.position;
            Vector3 forward = CameraTransform.forward;
            Vector3 muzzle = origin + transform.forward * (slime ? 1.15f : 0.85f) + Vector3.up * (forward.y * 0.55f);
            Vector3 offset = muzzle - origin;
            var recipient = ItemCatalog.IsFood(item.id) && AimTarget != null ? AimTarget.GetComponentInParent<SlimeAgent>() : null;
            if (recipient != null && aimHit.distance <= offset.magnitude + radius)
            {
                if (!recipient.CanStartMeal)
                {
                    ShotFailed(recipient.hunger >= 100f ? "슬라임이 배가 부릅니다." : "슬라임이 한 입씩 먹고 있습니다.");
                    return;
                }
                var food = FoodItem.Create(muzzle - Vector3.up * 0.25f, item.id);
                if (food.TryFeed(recipient)) Inventory.TryTake(item.id);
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
            var saleIntake = AimTarget != null ? AimTarget.GetComponentInParent<ShopIntake>() : null;
            if (saleIntake != null && !saleIntake.IsAimingIntoOpening(AimTarget)) saleIntake = null;
            var depot = ItemCatalog.IsFood(item.id) && AimTarget != null ? AimTarget.GetComponentInParent<SupplyDepot>() : null;
            if (!Inventory.TryTake(item.id)) return;
            blockedShot = false;
            if (slime)
            {
                var actor = SlimeAgent.Create(slimeBase, item);
                actor.Launch(saleIntake != null
                    ? AimThrow(actor.PickupCenter, saleIntake.Target, launchSpeed * 0.65f)
                    : direction * (launchSpeed * 0.65f));
            }
            else
            {
                Vector3 position = muzzle - Vector3.up * 0.25f;
                Vector3 pickupCenter = item.id == ItemId.Carrot ? muzzle : position;
                Vector3 velocity = direction * launchSpeed;
                if (saleIntake != null) velocity = AimThrow(pickupCenter, saleIntake.Target, launchSpeed);
                else if (depot != null) velocity = AimThrow(pickupCenter, depot.ThrowTarget, launchSpeed);
                else if (recipient != null) velocity = AimThrow(pickupCenter, recipient.PickupCenter, launchSpeed);
                FieldPickup.Drop(item, position, velocity);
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
