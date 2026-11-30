using UnityEngine;

namespace SlimeRancher
{
    /// <summary>
    /// A trigger volume that tells the <see cref="GameManager"/> which region the player is standing in.
    /// Assign one per area (grassland / factory). The collider is added by the scene builder.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    [DefaultExecutionOrder(10)] // Crop beds initialize before meadow grass is generated.
    public sealed class Zone : MonoBehaviour
    {
        [SerializeField] ZoneType zoneType;
        BoxCollider bounds;
        Mesh grass, hills;

        void Awake() => bounds = GetComponent<BoxCollider>();

        void Start()
        {
            if (zoneType != ZoneType.Grassland) return;
            var volume = new Bounds(bounds.center, bounds.size);
            grass = FieldVisuals.MeadowGrass(transform, volume);
            hills = FieldVisuals.DistantHills(transform, volume);
        }

        void OnDestroy()
        {
            if (grass != null) Destroy(grass);
            if (hills != null) Destroy(hills);
        }

        public ZoneType ZoneType { get { return zoneType; } }

        public void SetType(ZoneType type) { zoneType = type; }

        public bool Contains(Vector3 point)
        {
            if (bounds == null) bounds = GetComponent<BoxCollider>();
            Vector3 offset = transform.InverseTransformPoint(point) - bounds.center;
            Vector3 half = bounds.size * 0.5f;
            return Mathf.Abs(offset.x) <= half.x && Mathf.Abs(offset.y) <= half.y && Mathf.Abs(offset.z) <= half.z;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = zoneType == ZoneType.Factory ? new Color(0.8f, 0.5f, 0.2f) : new Color(0.3f, 0.8f, 0.3f);
            Vector3 size = Vector3.zero;
            var box = GetComponent<BoxCollider>();
            if (box != null) size = box.size;
            Gizmos.DrawWireCube(transform.position + (box != null ? box.center : Vector3.zero), size);
        }
    }
}
