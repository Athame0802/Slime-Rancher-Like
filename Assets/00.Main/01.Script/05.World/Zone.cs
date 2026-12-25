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
        [SerializeField] Transform coastHorizonOpening;
        BoxCollider bounds;
        Mesh grass, hills;

        void Awake() => bounds = GetComponent<BoxCollider>();

        void Start()
        {
            if (zoneType == ZoneType.Factory) FactoryExpansion.Install(this);
            if (zoneType == ZoneType.Echolime && transform.parent != null)
            {
                EcholimeHabitats.Configure(transform.parent.Find("Cave habitats"));
                foreach (var marker in transform.parent.GetComponentsInChildren<Transform>(true))
                {
                    if (marker.name == "Bond_CompassFlower")
                        EcholimeHabitats.CreateCompassNook(transform.parent.Find("Cave habitats"), marker);
                    if (marker.name != "Entry_AbandonedHaulway") continue;
                    var gate = new GameObject("Haulway gate");
                    gate.transform.SetParent(transform.parent, false);
                    gate.transform.position = marker.position - transform.parent.forward * .9f;
                    gate.AddComponent<RegionGate>().destination = ZoneType.Echolime;
                }
            }
            if (zoneType != ZoneType.Grassland) return;
            var volume = new Bounds(bounds.center, bounds.size);
            grass = FieldVisuals.MeadowGrass(transform, volume);
            var connection = FindAnyObjectByType<DewwindConnection>();
            Vector3 opening = connection != null
                ? transform.InverseTransformPoint(connection.MeadowOrigin) - volume.center
                : Vector3.zero;
            Vector3 coastOpening = coastHorizonOpening != null
                ? transform.InverseTransformPoint(coastHorizonOpening.position) - volume.center
                : Vector3.zero;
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
            if (zoneType == ZoneType.Factory && TryGetComponent<FactoryExpansion>(out var plan) && plan.ContainsExtension(point)) return true;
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
