using UnityEngine;

namespace SlimeRancher
{
    [DefaultExecutionOrder(20)]
    public sealed class SlimeSpawner : MonoBehaviour
    {
        public SpawnArea area;
        public PlayerController player;
        public SlimeKind[] species = { SlimeKind.Clear, SlimeKind.Rock, SlimeKind.Clear, SlimeKind.Water, SlimeKind.Fire };
        [Min(1)] public int maxCount = 18;
        [Min(0)] public int initialCount = 7;
        [Min(0.25f)] public float interval = 6f;
        [Min(0f)] public float playerExclusionRadius = 9f;
        [Min(0f)] public float aimExclusionRadius = 5f;
        [Min(0f)] public float viewPadding = 0.35f;
        [SerializeField] ZoneType requiredPass;

        readonly Plane[] planes = new Plane[6];
        float nextAttempt;
        int seeded;

        void Start()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
        }

        void LateUpdate()
        {
            if (area == null || player == null || species == null || species.Length == 0 || Time.time < nextAttempt) return;
            if (requiredPass != ZoneType.Grassland && !GameManager.HasPass(requiredPass)) return;
            var camera = player.ViewCamera;
            if (camera == null || !camera.isActiveAndEnabled) return;

            nextAttempt = Time.time + (seeded < initialCount ? 0.3f : interval);
            int inArea = 0;
            foreach (var slime in FindObjectsByType<SlimeAgent>(FindObjectsSortMode.None))
                if (!slime.IsWorking && !slime.IsSucked && !slime.IsCarrying && area.ContainsXZ(slime.transform.position)) inArea++;
            if (inArea >= maxCount) return;

            // The center ray captures the point the player is looking at, even near a frustum edge.
            var ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            bool lookingAtSurface = Physics.Raycast(ray, out var hit, 120f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            var prefab = SlimeAgent.PrefabFor(species[seeded < initialCount ? seeded % species.Length : Random.Range(0, species.Length)]);
            if (prefab == null) return;

            for (int i = 0; i < 36; i++)
            {
                Vector3 point = area.RandomSurfacePoint();
                if (!CanSpawnHere(ref point, player.transform.position, lookingAtSurface ? hit.point : (Vector3?)null, prefab)) continue;
                Instantiate(prefab, point, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                seeded++;
                return;
            }
        }

        bool CanSpawnHere(ref Vector3 point, Vector3 playerPosition, Vector3? aim, SlimeAgent prefab)
        {
            var capsule = prefab.GetComponent<CharacterController>();
            float bodyRadius = capsule.radius;
            if (InsideRadius(point, playerPosition, playerExclusionRadius + bodyRadius)) return false;
            if (aim.HasValue && InsideRadius(point, aim.Value, aimExclusionRadius + bodyRadius)) return false;
            var visual = new Bounds(point + Vector3.up * 0.65f,
                new Vector3(1.65f, 1.6f, 1.65f) + Vector3.one * (2f * viewPadding));
            if (GeometryUtility.TestPlanesAABB(planes, visual)) return false;
            if (!SlimeNavigation.TryStand(point, bodyRadius, capsule.height, out var floor, avoidActors: true)) return false;
            point = floor + Vector3.up * (capsule.skinWidth + 0.015f + capsule.height * 0.5f - capsule.center.y);
            if (!SlimeAgent.HasSpawnClearance(prefab, point)) return false;
            for (int i = 0; i < 8; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                Vector3 exit = floor + direction * (2f * bodyRadius + 0.25f);
                if (SlimeNavigation.ClearSegment(floor, exit, bodyRadius, capsule.height)) return true;
            }
            return false;
        }

        static bool InsideRadius(Vector3 point, Vector3 center, float radius) =>
            Vector3.ProjectOnPlane(point - center, Vector3.up).sqrMagnitude < radius * radius;
    }
}
