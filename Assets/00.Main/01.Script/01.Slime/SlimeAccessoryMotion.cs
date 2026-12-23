using UnityEngine;

namespace SlimePrototype
{
    [DefaultExecutionOrder(215)]
    public sealed class SlimeAccessoryMotion : MonoBehaviour
    {
        [SerializeField] SlimePrototypeBody body;
        [SerializeField] Vector3 axis = Vector3.up;
        [SerializeField] float turnRate;
        [SerializeField] float swingAngle;
        [SerializeField] float phaseOffset;
        Quaternion rest;

        public void Configure(SlimePrototypeBody owner, Vector3 bodyAxis, float rate, float swing, float phase = 0f)
        {
            body = owner;
            axis = transform.InverseTransformDirection(body.transform.TransformDirection(bodyAxis));
            turnRate = rate;
            swingAngle = swing;
            phaseOffset = phase;
        }

        void OnEnable() => rest = transform.localRotation;

        void LateUpdate()
        {
            if (body == null || !body.VisualsActive) return;
            float phase = Time.time * turnRate + phaseOffset;
            float angle = swingAngle > 0f ? Mathf.Sin(phase * Mathf.Deg2Rad) * swingAngle : phase;
            transform.localRotation = rest * Quaternion.AngleAxis(angle, axis);
        }

        void OnDisable() => transform.localRotation = rest;
    }
}
