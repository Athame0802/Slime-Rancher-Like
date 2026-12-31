using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlimeRancher
{
    [DefaultExecutionOrder(20)]
    public sealed class SlimeSpawner : MonoBehaviour
    {
        public SpawnArea area;
        public PlayerController player;
        public SlimeKind[] species = { SlimeKind.Clear, SlimeKind.Rock, SlimeKind.Pink, SlimeKind.Water, SlimeKind.Fire };
        [Min(1)] public int maxCount = 12;
        [Min(0)] public int initialCount = 5;
        [Min(0.25f)] public float interval = 10f;
        [Min(0f)] public float playerExclusionRadius = 9f;
        [Min(0f)] public float aimExclusionRadius = 5f;
        [Min(0f)] public float viewPadding = 0.35f;
        [SerializeField] ZoneType requiredPass;
        [SerializeField, Tooltip("Relative weights among species of the same rarity.")] float[] speciesWeights;
        [SerializeField, Min(0f)] float surfaceSearchHeight;
        [SerializeField, Min(0f)] float habitatHalfHeight;
        [SerializeField] bool singleSpeciesEncounter;
        [SerializeField, Min(0f)] float habitatActivationDistance;

        const int MaxWildPopulation = 24;
        const float InitialSpawnInterval = 2.5f;
        const float RareChance = .005f;
        const float UncommonChance = .025f;
        static readonly List<SlimeAgent> wildPopulation = new(MaxWildPopulation);

        readonly Plane[] planes = new Plane[6];
        float nextAttempt;
        int seeded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPopulation() => wildPopulation.Clear();

        internal static void ReleaseFromWildPopulation(SlimeAgent slime)
        {
            slime.SetWildSleeping(false);
            wildPopulation.Remove(slime);
        }

        internal static void UpdateWildActivity(Vector3 observer, float range)
        {
            foreach (var slime in wildPopulation)
                if (slime && slime.isActiveAndEnabled) slime.UpdateWildActivity(observer, range);
        }

        internal void ConfigureHabitat(ZoneType pass, float height, bool fixedSpecies)
        {
            requiredPass = pass;
            habitatHalfHeight = height;
            surfaceSearchHeight = height + .06f;
            singleSpeciesEncounter = fixedSpecies;
            habitatActivationDistance = 42f;
        }

        void Start()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
        }

        void LateUpdate()
        {
            if (area == null || player == null || species == null || species.Length == 0 || Time.time < nextAttempt) return;
            if (requiredPass != ZoneType.Grassland && !GameManager.HasPass(requiredPass)) return;
            if (habitatActivationDistance > 0f &&
                (player.transform.position - transform.position).sqrMagnitude > habitatActivationDistance * habitatActivationDistance) return;
            var camera = player.ViewCamera;
            if (camera == null || !camera.isActiveAndEnabled) return;

            nextAttempt = Time.time + (seeded < initialCount ? Mathf.Min(InitialSpawnInterval, interval) : interval);
            Vector3 playerPosition = player.transform.position;
            TrimWildPopulation(playerPosition);
            int inArea = 0;
            foreach (var slime in wildPopulation)
                if (ContainsHabitatPosition(slime.transform.position)) inArea++;
            if (inArea >= maxCount) return;

            // The center ray captures the point the player is looking at, even near a frustum edge.
            var ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            bool lookingAtSurface = Physics.Raycast(ray, out var hit, 120f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            if (!TryChooseSpecies(out var kind)) return;
            var prefab = SlimeAgent.PrefabFor(kind);
            if (prefab == null) return;

            for (int i = 0; i < 36; i++)
            {
                Vector3 point = area.RandomSurfacePoint();
                if (!CanSpawnHere(ref point, playerPosition, lookingAtSurface ? hit.point : (Vector3?)null, prefab) ||
                    !TrySpawnWild(prefab, point, playerPosition)) continue;
                seeded++;
                if (seeded == initialCount) nextAttempt = Time.time + interval;
                return;
            }
        }

        bool TrySpawnWild(SlimeAgent prefab, Vector3 point, Vector3 playerPosition)
        {
            int replace = -1;
            if (wildPopulation.Count >= MaxWildPopulation)
            {
                replace = FindFarthestWild(playerPosition, (point - playerPosition).sqrMagnitude);
                if (replace < 0) return false;
            }

            var slime = Instantiate(prefab, point, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            if (slime.gameObject.scene != gameObject.scene)
                SceneManager.MoveGameObjectToScene(slime.gameObject, gameObject.scene);
            if (replace >= 0) DespawnWild(replace);
            wildPopulation.Add(slime);
            return true;
        }

        static void TrimWildPopulation(Vector3 playerPosition)
        {
            wildPopulation.RemoveAll(slime => slime == null || !slime.isActiveAndEnabled);
            while (wildPopulation.Count > MaxWildPopulation)
            {
                int farthest = FindFarthestWild(playerPosition, -1f);
                if (farthest < 0) return;
                DespawnWild(farthest);
            }
        }

        static int FindFarthestWild(Vector3 playerPosition, float distanceSquared)
        {
            int farthest = -1;
            var selected = GameManager.Instance?.SelectedSlime;
            for (int i = 0; i < wildPopulation.Count; i++)
            {
                var slime = wildPopulation[i];
                float candidateDistance = (slime.transform.position - playerPosition).sqrMagnitude;
                if (candidateDistance <= distanceSquared || slime == selected || slime.IsSucked || slime.IsEating ||
                    GameManager.IsInsideFactory(slime.transform.position)) continue;
                farthest = i;
                distanceSquared = candidateDistance;
            }
            return farthest;
        }

        static void DespawnWild(int index)
        {
            var slime = wildPopulation[index];
            wildPopulation.RemoveAt(index);
            slime.gameObject.SetActive(false);
            Destroy(slime.gameObject);
        }

        bool TryChooseSpecies(out SlimeKind kind)
        {
            if (singleSpeciesEncounter && species.Length == 1)
            {
                kind = species[0];
                return true;
            }
            bool useWeights = speciesWeights != null && speciesWeights.Length == species.Length;
            float common = 0f, uncommon = 0f, rare = 0f;
            for (int i = 0; i < species.Length; i++)
            {
                float weight = useWeights ? Mathf.Max(0f, speciesWeights[i]) : 1f;
                switch (ItemCatalog.RarityOf(species[i]))
                {
                    case SlimeRarity.Common: common += weight; break;
                    case SlimeRarity.Uncommon: uncommon += weight; break;
                    case SlimeRarity.Rare: rare += weight; break;
                }
            }

            kind = default;
            if (common + uncommon + rare <= 0f) return false;
            float roll = Random.value;
            float rareChance = rare > 0f ? RareChance : 0f;
            SlimeRarity chosen = SlimeRarity.Common;
            float total = common;
            if (rare > 0f && (roll < rareChance || common + uncommon <= 0f))
            {
                chosen = SlimeRarity.Rare;
                total = rare;
            }
            else if (uncommon > 0f && (roll < rareChance + UncommonChance || common <= 0f))
            {
                chosen = SlimeRarity.Uncommon;
                total = uncommon;
            }

            roll = Random.value * total;
            for (int i = 0; i < species.Length; i++)
            {
                if (ItemCatalog.RarityOf(species[i]) != chosen) continue;
                float weight = useWeights ? speciesWeights[i] : 1f;
                if (weight <= 0f) continue;
                kind = species[i];
                roll -= weight;
                if (roll <= 0f) break;
            }
            return true;
        }

        bool CanSpawnHere(ref Vector3 point, Vector3 playerPosition, Vector3? aim, SlimeAgent prefab)
        {
            var capsule = prefab.GetComponent<CharacterController>();
            float bodyRadius = capsule.radius;
            if (InsideRadius(point, playerPosition, playerExclusionRadius + bodyRadius)) return false;
            if (aim.HasValue && InsideRadius(point, aim.Value, aimExclusionRadius + bodyRadius)) return false;
            Vector3 floor;
            bool canStand = surfaceSearchHeight > 0f
                ? SlimeNavigation.TryStand(point, bodyRadius, capsule.height, out floor, avoidActors: true, vertical: surfaceSearchHeight)
                : SlimeNavigation.TryStand(point, bodyRadius, capsule.height, out floor, avoidActors: true);
            if (!canStand || !ContainsHabitatPosition(floor) || GameManager.IsInsideFactory(floor)) return false;
            var visual = new Bounds(floor + Vector3.up * 0.65f,
                new Vector3(1.65f, 1.6f, 1.65f) + Vector3.one * (2f * viewPadding));
            if (GeometryUtility.TestPlanesAABB(planes, visual)) return false;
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

        bool ContainsHabitatPosition(Vector3 position) => area.ContainsXZ(position) &&
            (habitatHalfHeight <= 0f ||
             Mathf.Abs(area.transform.InverseTransformPoint(position).y - area.center.y) <= habitatHalfHeight);

        static bool InsideRadius(Vector3 point, Vector3 center, float radius) =>
            Vector3.ProjectOnPlane(point - center, Vector3.up).sqrMagnitude < radius * radius;
    }
}
