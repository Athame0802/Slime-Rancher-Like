using UnityEngine;

namespace SlimePrototype
{
    [DefaultExecutionOrder(210)]
    public sealed class SlimeWaterLevel : MonoBehaviour
    {
        Vector3 rest;

        void Awake() => rest = transform.localPosition;

        void LateUpdate() => SetTime(Time.time);

        void SetTime(float seconds) =>
            transform.localPosition = rest + Vector3.up * (0.047f * Mathf.Sin(seconds * 2.15f));
    }
}
