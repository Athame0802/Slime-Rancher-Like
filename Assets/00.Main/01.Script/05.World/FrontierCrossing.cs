using System;
using UnityEngine;

namespace SlimeRancher
{
    public sealed class FrontierCrossing : MonoBehaviour
    {
        [Serializable]
        public struct Landing
        {
            public Collider surface;
            public Vector3 checkpoint;
        }

        [SerializeField] Vector3 start, end;
        [SerializeField] Landing[] landings = Array.Empty<Landing>();

        internal Vector3 StartPoint => transform.TransformPoint(start);
        internal Vector3 EndPoint => transform.TransformPoint(end);
        internal Landing[] Landings => landings;

#if UNITY_EDITOR
        public void Configure(Vector3 worldStart, Vector3 worldEnd, Landing[] bakedLandings)
        {
            start = transform.InverseTransformPoint(worldStart);
            end = transform.InverseTransformPoint(worldEnd);
            landings = bakedLandings;
        }
#endif
    }
}
