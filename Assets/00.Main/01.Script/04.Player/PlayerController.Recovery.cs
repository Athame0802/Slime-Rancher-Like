using UnityEngine;

namespace SlimeRancher
{
    public sealed partial class PlayerController
    {
        enum Recovery { None, Water, Fall, Collapse }

        const float WaterHealthFraction = .15f;
        PlayerScreenEffects screenEffects;
        DewwindMeadow visitedMeadow;
        Recovery recovery;
        Vector3? recoveryGround;
        float recoveryElapsed;
        bool relocated;

        internal bool IsRecovering => recovery != Recovery.None;

        bool TryBeginWaterRecovery(float? previousFeetY = null)
        {
            var feet = FeetPosition;
            if (!WorldWaterSurface.TryGetContact(gameObject.scene, feet, out float surface) &&
                !(windCourse != null && !WorldWaterSurface.ExistsIn(gameObject.scene) && windCourse.BelowSea(feet.y)))
                return false;

            Vector3? ground = null;
            if (shellway != null && shellway.TryGetCoastalRecovery(feet, out var dry)) ground = dry;
            if (!ground.HasValue && GameManager.Instance != null &&
                GameManager.Instance.CheckFrontierCrossing(feet, false, out var landing) &&
                !WorldWaterSurface.TryGetContact(gameObject.scene, landing, out _)) ground = landing;
            if (!ground.HasValue && windCourse != null && windCourse.TryGetCoastRestart(feet, out var shore)) ground = shore;

            if (previousFeetY.HasValue && previousFeetY.Value > surface && feet.y < surface && !controller.isGrounded)
                MoveTo(transform.position + Vector3.up * (surface - feet.y), transform.rotation);

            float remaining = Mathf.Min(Health, MaxHealth * WaterHealthFraction);
            if (remaining < Health) screenEffects?.Impact(Health - remaining, MaxHealth);
            Health = remaining;
            BeginRecovery(Recovery.Water, ground);
            return true;
        }

        void BeginRecovery(Recovery kind, Vector3? ground = null)
        {
            recovery = kind;
            recoveryGround = ground;
            recoveryElapsed = 0f;
            relocated = false;
            hud?.Factory?.Close();
            hud?.Menu?.Close();
            hud?.Codex?.Close();
            CloseDawnDraft();
            StopSuction();
            AimTarget = null;
            horizontalVelocity = canyonPush = Vector3.zero;
            sprintLatched = false;
            fallSpeed = 0f;
            ResetGroundAudio();
            showingWindGlide = false;
            windGlideVfx.Reset();
            blockedShot = false;
            sellStreak = 0;
            if (kind == Recovery.Collapse)
            {
                Inventory.Clear();
                GameManager.Instance?.SetWorkMode(false);
                RemoveMistBeacon();
            }
        }

        void TickRecovery()
        {
            bool collapsed = recovery == Recovery.Collapse;
            float fadeOut = collapsed ? .54f : .37f;
            float fadeInAt = fadeOut + (collapsed ? 1.55f : .15f);
            const float FadeIn = .48f;
            recoveryElapsed += Time.unscaledDeltaTime;
            if (!relocated && recoveryElapsed >= fadeOut)
            {
                // Complete the teleport under a fully opaque frame even after a long frame.
                recoveryElapsed = fadeOut;
                screenEffects?.SetRecovery(1f, 0f);
                relocated = true;
                RestorePosition();
                return;
            }

            float uncovered = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fadeInAt, fadeInAt + FadeIn, recoveryElapsed));
            float black = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(recoveryElapsed / fadeOut)) * (1f - uncovered);
            float notice = collapsed ? Mathf.InverseLerp(fadeOut, fadeOut + .20f, recoveryElapsed) * (1f - uncovered) : 0f;
            screenEffects?.SetRecovery(black, notice);
            if (recoveryElapsed < fadeInAt + FadeIn) return;
            recovery = Recovery.None;
            ResumeWorldInput();
        }

        void RestorePosition()
        {
            var game = GameManager.Instance;
            if (recovery == Recovery.Collapse)
            {
                Health = MaxHealth;
                lastDamageAt = float.NegativeInfinity;
                if (game != null && game.TryGetFactoryEntrance(out var entrance, out var rotation))
                {
                    if (visitedMeadow != null) visitedMeadow.SetVisit(this, false);
                    pitch = 9f;
                    if (Physics.Raycast(entrance + Vector3.up * 1.8f, Vector3.down, out var floor, 3.7f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floor.normal.y >= .55f)
                        MoveToFeet(floor.point, rotation);
                    else MoveTo(ranchSpawn, rotation);
                }
                else MoveTo(spawn, transform.rotation);
            }
            else if (recoveryGround.HasValue && !WorldWaterSurface.TryGetContact(gameObject.scene, recoveryGround.Value, out _))
                MoveToFeet(recoveryGround.Value, transform.rotation);
            else MoveTo(spawn, transform.rotation);

            Stamina = MaxStamina;
            sprintExhausted = false;
            game?.UpdatePlayerZone(transform.position);
        }
    }
}
