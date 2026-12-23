using UnityEngine;

namespace SlimePrototype
{
    [DisallowMultipleComponent, DefaultExecutionOrder(220)]
    public sealed class SlimeTailSway : MonoBehaviour
    {
        [SerializeField] SlimePrototypeBody body;
        [Tooltip("움직이는 관절을 꼬리 뿌리에서 끝 순서로 지정합니다. 몸에 고정된 뿌리 관절은 제외합니다.")]
        [SerializeField] Transform[] joints;
        [SerializeField, Range(0f, 35f)] float swayAngle = 18f;
        [SerializeField, Range(0.1f, 3f)] float frequency = 0.8f;
        [SerializeField, Range(0f, 25f)] float movementBend = 13f;

        JointPose[] rest;
        Vector3 previousPosition;
        float lag;
        float phase;

        struct JointPose
        {
            public Transform Joint;
            public Quaternion Rotation;
            public Vector3 PitchAxis;
        }

        void OnEnable()
        {
            if (joints == null || joints.Length == 0) return;
            if (body == null) body = GetComponentInParent<SlimePrototypeBody>();
            rest = new JointPose[joints.Length];
            for (int i = 0; i < joints.Length; i++)
            {
                var joint = joints[i];
                if (joint == null) continue;
                rest[i] = new JointPose
                {
                    Joint = joint,
                    Rotation = joint.localRotation,
                    PitchAxis = joint.InverseTransformDirection(transform.right)
                };
            }
            previousPosition = MotionOrigin;
            lag = 0f;
            phase = ((uint)GetInstanceID() % 997) * (2f * Mathf.PI / 997f);
        }

        Vector3 MotionOrigin => body != null ? body.transform.position : transform.position;

        void LateUpdate()
        {
            if (rest == null) return;
            Vector3 position = MotionOrigin;
            Vector3 step = position - previousPosition;
            previousPosition = position;
            if (body != null && !body.VisualsActive)
            {
                lag = 0f;
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 localSpeed = step.sqrMagnitude < 1f
                ? transform.InverseTransformDirection(step) / dt
                : Vector3.zero;
            float drag = Mathf.Clamp((-localSpeed.z - localSpeed.y * 0.55f) * 0.42f, -1f, 1f);
            lag = Mathf.Lerp(lag, drag, 1f - Mathf.Exp(-7f * dt));
            phase = Mathf.Repeat(phase + 2f * Mathf.PI * frequency * dt, 2f * Mathf.PI);

            float portion = 1f / rest.Length;
            for (int i = 0; i < rest.Length; i++)
            {
                var pose = rest[i];
                if (pose.Joint == null) continue;
                float t = (i + 1f) * portion;
                float wave = phase - t * 1.2f;
                float lift = portion * (Mathf.Sin(wave) * swayAngle + lag * movementBend);
                pose.Joint.localRotation = pose.Rotation * Quaternion.AngleAxis(lift, pose.PitchAxis);
            }
        }

        void OnDisable()
        {
            if (rest == null) return;
            foreach (var pose in rest)
                if (pose.Joint != null) pose.Joint.localRotation = pose.Rotation;
            rest = null;
        }
    }
}
