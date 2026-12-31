using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    public sealed partial class GameManager
    {
        internal bool Resting { get; private set; }
        internal bool CanRest => !Resting && !IsRestoring && player && player.IsGrounded &&
            !player.IsRecovering && PlayerZone == ZoneType.Factory && IsInsideFactory(player.transform.position);
        internal float RestFraction { get; private set; }
        float previousScale, previousStep, previousMaximum;
        int previousInterval;

        internal static double SecondsUntil(double phase, bool morning)
        {
            double remaining = (morning ? Cycle : DayEnd) - phase;
            return remaining <= 0 ? remaining + Cycle : remaining;
        }

        // Run the existing simulation, including pathfinding, meals, deliveries and skill cooldowns.
        // Thin out rendering instead of granting products without paying their resource costs.
        internal void BeginRest(bool morning)
        {
            if (CanRest) StartCoroutine(Rest(morning));
        }

        IEnumerator Rest(bool morning)
        {
            double duration = SecondsUntil(DayTime, morning);
            double target = WorldSeconds + duration;
            previousScale = Time.timeScale;
            previousStep = Time.fixedDeltaTime;
            previousMaximum = Time.maximumDeltaTime;
            previousInterval = OnDemandRendering.renderFrameInterval;
            Resting = true;
            RestFraction = 0;
            try
            {
                Time.timeScale = 80f;
                Time.maximumDeltaTime = .2f;
                Time.fixedDeltaTime = .04f;
                OnDemandRendering.renderFrameInterval = 5;
                while (WorldSeconds < target)
                {
                    yield return null;
                    WorldSeconds = System.Math.Min(target, WorldSeconds + Time.deltaTime);
                    RestFraction = 1f - (float)((target - WorldSeconds) / duration);
                }
            }
            finally { EndFastForward(); }

            // Suppress a second clock tick on the frame that finishes the rest.
            justRested = true;
            if (!SaveProgress())
            {
                autoSaveRemaining = AutoSaveRetryDelay;
                ShowMessage("휴식 후 저장에 실패했습니다.");
            }
            else ShowMessage(morning ? "아침이 되었어요. 저장했습니다." : "밤이 되었어요. 저장했습니다.");
        }

        bool justRested;
        void EndFastForward()
        {
            if (!Resting) return;
            Resting = false;
            Time.timeScale = previousScale;
            Time.fixedDeltaTime = previousStep;
            Time.maximumDeltaTime = previousMaximum;
            OnDemandRendering.renderFrameInterval = previousInterval;
        }
    }
}
