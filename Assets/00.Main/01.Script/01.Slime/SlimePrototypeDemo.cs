using UnityEngine;

namespace SlimePrototype
{
    // Timeline demonstration only: no player input, Rigidbody or suction gameplay.
    public sealed class SlimePrototypeDemo : MonoBehaviour
    {
        public SlimePrototypeBody body;
        public bool autoCycle = true;
        [Tooltip("Change expressions with the demo motion. Leave off to test a chosen expression.")]
        public bool animateExpressions;
        [Range(0.1f, 2f)] public float jumpHeight = 0.65f;
        enum Phase { Idle, Jump, Land, Pull, Release, Manual }
        Phase phase;
        float elapsed;
        float phaseStartPull;
        Vector3 origin;
        bool nextIsPull;
        bool initialized;

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            origin = transform.localPosition;
            initialized = true;
            phase = Phase.Idle;
            elapsed = 0;
            if (body == null) body = GetComponentInChildren<SlimePrototypeBody>();
        }

        void Update()
        {
            if (body == null) return;
            elapsed += Time.deltaTime;
            switch (phase)
            {
                case Phase.Idle:
                    body.ResetPose();
                    body.verticalScale = 1f + 0.018f * Mathf.Sin(elapsed * 3f);
                    if (autoCycle && elapsed > 1.2f)
                    {
                        if (nextIsPull) Begin(Phase.Pull); else Begin(Phase.Jump);
                        nextIsPull = !nextIsPull;
                    }
                    break;
                case Phase.Jump:
                    float t = Mathf.Clamp01(elapsed / 0.85f);
                    transform.localPosition = origin + Vector3.up * (4 * jumpHeight * t * (1 - t));
                    body.verticalScale = 1f + 0.4f * Mathf.Sin(Mathf.PI * t);
                    body.lean = new Vector2(0.09f * Mathf.Sin(Mathf.PI * t), 0);
                    if (t >= 1) Begin(Phase.Land);
                    break;
                case Phase.Land:
                    body.verticalScale = 1f - 0.45f * Mathf.Exp(-5f * elapsed) * Mathf.Cos(17f * elapsed);
                    if (elapsed > 1.3f) Begin(Phase.Idle);
                    break;
                case Phase.Pull:
                    body.pull = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / 0.7f));
                    if (elapsed > 1.8f) Begin(Phase.Release);
                    break;
                case Phase.Release:
                    body.pull = Mathf.Lerp(phaseStartPull, 0, Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / 0.7f)));
                    if (elapsed > 0.7f) Begin(Phase.Idle);
                    break;
            }
        }

        void Begin(Phase next)
        {
            phaseStartPull = body != null ? body.pull : 0;
            if (body != null && next != Phase.Release) body.ResetPose();
            if (body != null && animateExpressions)
            {
                switch (next)
                {
                    case Phase.Idle: body.SetExpression(SlimeExpression.Neutral); break;
                    case Phase.Jump: body.SetExpression(SlimeExpression.Happy); break;
                    case Phase.Land: body.Blink(); break;
                    case Phase.Pull: body.SetExpression(SlimeExpression.Surprised); break;
                    case Phase.Release: body.SetExpression(SlimeExpression.Happy); break;
                }
            }
            transform.localPosition = origin;
            phase = next;
            elapsed = 0;
        }

        public void TestJump() { autoCycle = false; Begin(Phase.Jump); }
        public void TestLanding() { autoCycle = false; Begin(Phase.Land); }
        public void TestPull() { autoCycle = false; Begin(Phase.Pull); }
        public void ManualPose() { autoCycle = false; Begin(Phase.Manual); }
        public void RunCycle() { autoCycle = true; Begin(Phase.Idle); }

        void OnDisable()
        {
            if (!initialized) return;
            transform.localPosition = origin;
            if (body != null) body.ResetPose();
            initialized = false;
        }
    }
}
