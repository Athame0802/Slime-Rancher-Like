using UnityEngine;

namespace SlimeRancher
{
    /// <summary>A flat rectangular region (XZ) that spawners pick random surface points from.</summary>
    [ExecuteAlways]
    public sealed class SpawnArea : MonoBehaviour
    {
        [Tooltip("Area center, relative to this object.")]
        public Vector3 center;
        [Tooltip("Half-size of the region. Y only gives the box visual thickness.")]
        public Vector3 halfSize = new Vector3(12f, 2f, 12f);

        public Vector3 RandomSurfacePoint()
        {
            // UnityEngine.Random (static) — no instance needed.
            float x = center.x + Random.Range(-halfSize.x, halfSize.x);
            float z = center.z + Random.Range(-halfSize.z, halfSize.z);
            return transform.TransformPoint(new Vector3(x, center.y, z));
        }

        public bool ContainsXZ(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point) - center;
            return Mathf.Abs(local.x) <= halfSize.x && Mathf.Abs(local.z) <= halfSize.z;
        }

        public bool TryGetClearPoint(float radius, out Vector3 point)
        {
            for (int i = 0; i < 8; i++)
            {
                point = RandomSurfacePoint();
                if (!Physics.CheckSphere(point + Vector3.up * (radius + 0.05f), radius,
                    Physics.AllLayers, QueryTriggerInteraction.Ignore)) return true;
            }
            point = default;
            return false;
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
            Gizmos.DrawWireCube(center, halfSize * 2f);
        }
    }
}
