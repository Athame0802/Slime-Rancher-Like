using UnityEngine;

namespace SlimeRancher
{
    /// <summary>Local wind timing, coastal recovery and the summit's single rare spawn.</summary>
    public sealed class DewwindWindCourse : MonoBehaviour
    {
        [SerializeField] Transform[] stones;
        [SerializeField] Transform summitSpawn;
        [SerializeField] DewwindTerrain terrain;
        [SerializeField, Min(0.1f)] float calmSeconds = 8f;
        [SerializeField, Min(0.1f)] float gustSeconds = 12f;
        [SerializeField, Min(0f)] float respawnSeconds = 60f;
        [SerializeField] float seaHeight = -5.4f;

        const float HeightTolerance = 0.34f;
        const float CoastalWindSpeed = 1.25f;
        const float CoastalWindHalfWidth = 2.2f;

        float startedAt, nextSpawn, nextAttempt;
        SlimeAgent summitSlime;
        SlimeSkillFlash summitFlash;
        bool wasOccupied;

        void Awake() => startedAt = Time.time;

        internal DewwindTerrain Terrain => terrain;
        internal bool IsTailwind(float now) => !GameManager.Night && Phase(now) >= calmSeconds;
        internal bool IsWarning(float now)
        {
            float phase = Phase(now);
            return !GameManager.Night && phase >= calmSeconds - 2f && phase < calmSeconds;
        }
        internal int CompletedGusts(float now) => Mathf.Max(0, Mathf.FloorToInt((now - startedAt) / (calmSeconds + gustSeconds)));

        internal bool ShowWindVfx(float now) =>
            IsTailwind(now) || IsWarning(now) && Mathf.Repeat(now - startedAt, .38f) < .23f;

        float Phase(float now) => Mathf.Repeat(now - startedAt, calmSeconds + gustSeconds);

        internal Vector3 CoastalWindAt(Vector3 feet)
        {
            if (GameManager.Night || stones == null) return Vector3.zero;
            for (int i = 0; i + 1 < stones.Length; i++)
            {
                if (stones[i] == null || stones[i + 1] == null) continue;
                Vector3 start = stones[i].position;
                Vector3 end = stones[i + 1].position;
                Vector3 lane = Vector3.ProjectOnPlane(end - start, Vector3.up);
                float progress = Vector3.Dot(feet - start, lane) / lane.sqrMagnitude;
                if (progress < 0f || progress > 1f) continue;
                Vector3 offset = feet - Vector3.Lerp(start, end, progress);
                if (feet.y < Mathf.Min(start.y, end.y) - .65f || offset.y > 3.2f) continue;
                if (offset.x * offset.x + offset.z * offset.z <= CoastalWindHalfWidth * CoastalWindHalfWidth)
                    return lane.normalized * CoastalWindSpeed;
            }
            return Vector3.zero;
        }

        internal void DrawCoastalWind(DewwindTerrain effect, float now, bool gust)
        {
            if (stones == null) return;
            const int RibbonsPerLane = 5;
            for (int lane = 0; lane + 1 < stones.Length; lane++)
            {
                if (stones[lane] == null || stones[lane + 1] == null) continue;

                Vector3 start = stones[lane].position;
                Vector3 end = stones[lane + 1].position;
                Vector3 segment = end - start;
                Vector3 forward = Vector3.ProjectOnPlane(segment, Vector3.up).normalized;
                if (forward == Vector3.zero) continue;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                float length = Mathf.Min((gust ? 3.3f : 1.9f) / segment.magnitude, .52f);
                for (int i = 0; i < RibbonsPerLane; i++)
                {
                    float progress = Mathf.Repeat((now - startedAt) * (gust ? .83f : .37f) + i * .23f + lane * .16f, 1f);
                    float headT = Mathf.Lerp(length, 1f, progress);
                    float fade = Mathf.Sin(progress * Mathf.PI);
                    Vector3 offset = right * ((i - 2f) * .66f) + Vector3.up * (.83f + .23f * (i % 3));
                    Vector3 head = start + segment * headT + offset;
                    Vector3 tail = head - segment * (length * Mathf.Lerp(.5f, 1f, fade));
                    Vector3 bend = Vector3.up * (.11f + .095f * (i % 3));
                    Color tint = new Color(.7f, 1f, .91f, fade * (gust ? .88f : .43f));
                    effect.AddOutdoorRibbon(tail, head, bend, forward, .16f + .025f * (i % 3), tint);
                }
            }
        }

        internal bool BelowSea(float feetHeight) => feetHeight <= transform.position.y + seaHeight;

        internal bool TryGetCoastRestart(Vector3 position, out Vector3 restartFeet)
        {
            restartFeet = default;
            if (stones == null || stones.Length < 3) return false;
            Vector3 towardsCourse = Vector3.ProjectOnPlane(position - stones[2].position, Vector3.up);
            if (towardsCourse.sqrMagnitude > 22f * 22f) return false;
            restartFeet = stones[0].position;
            return true;
        }

        internal void CheckSummit(Vector3 feet, float now)
        {
            if (wasOccupied && summitSlime == null)
            {
                wasOccupied = false;
                nextSpawn = now + respawnSeconds;
            }

            if (stones != null && stones.Length > 0 && IsOnSummit(feet, stones[^1]))
                TrySummon(now);
        }

        void TrySummon(float now)
        {
            if (GameManager.Night || summitSpawn == null || summitSlime != null || now < nextSpawn || now < nextAttempt)
                return;
            nextAttempt = now + 0.4f;
            var prefab = SlimeAgent.PrefabFor(SlimeKind.RainbowPod);
            if (prefab == null) return;
            var body = prefab.GetComponent<CharacterController>();
            if (body == null) return;
            for (int i = 0; i < 9; i++)
            {
                Vector3 side = i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 1.45f;
                Vector3 sample = summitSpawn.position + side;
                if (!Physics.Raycast(sample + Vector3.up * 1.5f, Vector3.down, out var floor, 2.1f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || !IsSummitCollider(floor.collider)) continue;
                Vector3 position = floor.point + Vector3.up *
                    (body.height * .5f - body.center.y + body.skinWidth + .06f);
                if (!SlimeAgent.HasSpawnClearance(prefab, position)) continue;
                summitSlime = Instantiate(prefab, position, summitSpawn.rotation);
                wasOccupied = true;
                SlimeSkillFlash.EmitAt(transform, position + Vector3.up * .45f,
                    new Color(.78f, 1f, .75f), .9f, ref summitFlash);
                return;
            }
        }

        static bool IsOnSummit(Vector3 feet, Transform stone)
        {
            if (stone == null || Mathf.Abs(feet.y - stone.position.y) > HeightTolerance + .16f ||
                SlimeNavigation.Flat(feet - stone.position).sqrMagnitude > 8f * 8f) return false;
            return Physics.Raycast(feet + Vector3.up * .12f, Vector3.down, out var floor, .42f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && IsSummitCollider(floor.collider);
        }

        static bool IsSummitCollider(Collider floor) => floor.name == "Solid_Windcourse_Summit";

        void OnDrawGizmosSelected()
        {
            if (stones != null)
            {
                Gizmos.color = new Color(0.33f, 0.94f, 0.79f, 0.9f);
                for (int i = 0; i < stones.Length; i++)
                {
                    if (stones[i] == null) continue;
                    Gizmos.DrawWireSphere(stones[i].position, 1f);
                    if (i + 1 < stones.Length && stones[i + 1] != null)
                        Gizmos.DrawLine(stones[i].position, stones[i + 1].position);
                }
            }
            if (summitSpawn != null)
            {
                Gizmos.color = new Color(0.78f, 0.59f, 1.0f);
                Gizmos.DrawWireSphere(summitSpawn.position + Vector3.up * 0.4f, 0.4f);
            }
        }
    }
}
