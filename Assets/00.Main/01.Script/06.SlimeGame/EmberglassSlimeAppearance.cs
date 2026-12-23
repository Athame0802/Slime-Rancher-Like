using SlimePrototype;
using UnityEngine;

namespace SlimeRancher
{
    [DefaultExecutionOrder(215)]
    public sealed class EmberglassSlimeAppearance : MonoBehaviour
    {
        [SerializeField] SlimePrototypeBody body;
        [SerializeField] Transform needle;
        Quaternion needleRest;

        public void Configure(SlimePrototypeBody jelly, Transform gaugeNeedle)
        {
            body = jelly;
            needle = gaugeNeedle;
        }

        void Awake()
        {
            if (needle != null) needleRest = needle.localRotation;
        }

        void LateUpdate()
        {
            if (body == null || !body.VisualsActive || needle == null) return;
            needle.localRotation = needleRest * Quaternion.AngleAxis(Mathf.Sin(Time.time * 4.2f) * 18f, Vector3.forward);
        }
    }
}
