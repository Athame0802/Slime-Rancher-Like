using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    // A reservation stays with a slime until it leaves, so other arrivals do not reshuffle the group.
    internal sealed class SlimeGatheringSpots
    {
        const float Spacing = 1.47f;
        internal const int Rings = 3;
        readonly Transform destination;
        readonly float firstRadius;
        readonly Dictionary<SlimeAgent, Vector3> reserved = new Dictionary<SlimeAgent, Vector3>();
        readonly Collider[] occupants = new Collider[12];

        internal SlimeGatheringSpots(Transform destination, float firstRadius)
        {
            this.destination = destination;
            this.firstRadius = firstRadius;
        }

        // Preview endpoints are independent of temporary traffic and never reserve a seat.
        internal bool TryPreview(SlimeAgent slime, Vector3 edge, int ring, out Vector3 position)
        {
            var center = destination.position;
            var direction = SlimeNavigation.Flat(edge - center).normalized;
            float radius = firstRadius + ring * Spacing;
            bool inFactory = GameManager.IsInsideFactory(center + Vector3.up * .5f);
            for (int i = 0; i < 36; i++)
            {
                int step = (i + 1) / 2 * (i % 2 == 0 ? -1 : 1);
                var sample = center + Quaternion.Euler(0f, step * 10f, 0f) * direction * radius;
                if (inFactory && !GameManager.IsInsideFactory(sample + Vector3.up * .5f)) continue;
                if (slime.TryPreviewStand(sample, out position)) return true;
            }
            position = default;
            return false;
        }

        internal bool TryReserve(SlimeAgent slime, IReadOnlyList<Vector3> rejected, out Vector3 position)
        {
            if (reserved.TryGetValue(slime, out position)) return true;
            for (int ring = 0; ring < Rings; ring++)
            {
                float radius = firstRadius + ring * Spacing;
                int slots = Mathf.FloorToInt(Mathf.PI / Mathf.Asin(Spacing / (2f * radius)));
                float nearest = float.PositiveInfinity;
                for (int slot = 0; slot < slots; slot++)
                {
                    float angle = 2f * Mathf.PI * (slot + 0.5f * (ring % 2)) / slots;
                    var offset = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
                    var point = destination.position + destination.rotation * offset;
                    if (!CanStand(slime, ref point) || WasRejected(point, rejected)) continue;
                    float distance = (point - slime.transform.position).sqrMagnitude;
                    if (distance >= nearest) continue;
                    nearest = distance;
                    position = point;
                }

                if (float.IsPositiveInfinity(nearest)) continue;
                reserved.Add(slime, position);
                return true;
            }
            position = default;
            return false;
        }

        internal void Release(SlimeAgent slime) => reserved.Remove(slime);

        static bool WasRejected(Vector3 point, IReadOnlyList<Vector3> rejected)
        {
            foreach (var failed in rejected)
                if ((point - failed).sqrMagnitude < 0.36f * 0.36f) return true;
            return false;
        }

        bool CanStand(SlimeAgent slime, ref Vector3 point)
        {
            if (!slime.TryStandNearHeight(point, out var stand)) return false;
            point = stand;
            foreach (var other in reserved.Values)
                if ((point - other).sqrMagnitude < Spacing * Spacing - 0.01f)
                    return false;

            if (GameManager.IsInsideFactory(destination.position + Vector3.up * 0.5f) &&
                !GameManager.IsInsideFactory(point + Vector3.up * 0.5f)) return false;

            int count = Physics.OverlapSphereNonAlloc(point + Vector3.up * 0.53f, 0.47f, occupants,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var collider = occupants[i];
                if (collider.attachedRigidbody != null) continue;
                if (collider.TryGetComponent(out SlimeAgent actor) && (actor == slime || actor.IsMovingOnGround)) continue;
                return false;
            }
            return true;
        }
    }
}
