using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    internal static class SlimeNavigation
    {
        const float CellSize = 0.70f;
        const float MaxStep = 0.34f;
        const int CellBudget = 5000;
        static readonly Vector2Int[] Neighbors =
        {
            Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down,
            new(1, 1), new(-1, 1), new(-1, -1), new(1, -1)
        };
        static readonly Collider[] Overlaps = new Collider[32];
        static readonly RaycastHit[] Hits = new RaycastHit[32];

        internal static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
        static Vector2Int Cell(Vector3 p) => new(Mathf.RoundToInt(p.x / CellSize), Mathf.RoundToInt(p.z / CellSize));
        static bool Dynamic(Collider c) => c.attachedRigidbody != null ||
            c.GetComponentInParent<SlimeAgent>() != null || c.GetComponentInParent<PlayerController>() != null;

        static bool Obstructs(Collider collider, SlimeAgent traveler)
        {
            if (collider.attachedRigidbody != null) return false;
            if (collider.TryGetComponent(out SlimeAgent slime))
                return traveler != null && slime != traveler && slime.BlocksTravel;
            return collider.GetComponentInParent<PlayerController>() == null;
        }

        // Ground within this height of a destination still counts as that destination (a raised floor, a ramp).
        internal const float GoalHeightRange = 1.6f;

        internal static bool TryStand(Vector3 p, float radius, float height, out Vector3 point, bool avoidActors = false,
            SlimeAgent self = null, SlimeAgent traveler = null, float vertical = MaxStep)
        {
            point = p;
            if (vertical > MaxStep)
            {
                // Try the walkable surfaces in this column, nearest the requested height first.
                int found = Physics.RaycastNonAlloc(p + Vector3.up * (vertical + 0.11f), Vector3.down, Hits, vertical * 2f + 0.2f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                var heights = new List<float>(found);
                for (int i = 0; i < found; i++)
                    if (Hits[i].normal.y >= 0.72f && !Dynamic(Hits[i].collider)) heights.Add(Hits[i].point.y);
                heights.Sort((a, b) => Mathf.Abs(a - p.y).CompareTo(Mathf.Abs(b - p.y)));
                foreach (float y in heights)
                    if (TryStand(new Vector3(p.x, y, p.z), radius, height, out point, avoidActors, self, traveler)) return true;
                point = p;
                return false;
            }
            int hits = Physics.RaycastNonAlloc(p + Vector3.up * (MaxStep + 0.11f), Vector3.down, Hits, 1.05f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float highest = float.NegativeInfinity, upright = 1f;
            for (int i = 0; i < hits; i++)
            {
                var hit = Hits[i];
                if (hit.normal.y < 0.72f || Dynamic(hit.collider) || hit.point.y <= highest) continue;
                highest = hit.point.y;
                upright = hit.normal.y;
            }
            if (float.IsNegativeInfinity(highest) || Mathf.Abs(highest - p.y) > MaxStep) return false;
            point.y = highest;
            // On a slope the ground rises within the body's radius; lift the clearance check by that much so
            // the slope itself doesn't count as an obstacle.
            float clearance = 0.045f + radius * Mathf.Sqrt(Mathf.Max(0f, 1f - upright * upright)) / Mathf.Max(0.72f, upright);
            int count = Physics.OverlapCapsuleNonAlloc(point + Vector3.up * (radius + clearance),
                point + Vector3.up * Mathf.Max(radius + clearance, height - radius), radius, Overlaps,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == Overlaps.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var collider = Overlaps[i];
                if (Obstructs(collider, traveler)) return false;
                if (avoidActors && (self == null || collider.GetComponentInParent<SlimeAgent>() != self)) return false;
            }
            return true;
        }

        internal static bool ClearSegment(Vector3 a, Vector3 b, float radius, float height, bool checkGround = true,
            SlimeAgent traveler = null)
        {
            Vector3 delta = Flat(b - a);
            float distance = delta.magnitude;
            if (distance < 0.035f) return true;
            float lift = Mathf.Max(0f, b.y - a.y);
            int count = Physics.CapsuleCastNonAlloc(a + Vector3.up * (radius + lift + 0.065f),
                a + Vector3.up * (Mathf.Max(radius + 0.065f, height - radius) + lift), radius,
                delta / distance, Hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == Hits.Length) return false;
            for (int i = 0; i < count; i++)
                if (Obstructs(Hits[i].collider, traveler)) return false;

            if (!checkGround) return true;
            // Walk the ground along the line: every sample must be standable and no rise between neighbours
            // may be taller than a step, so a ledge between two samples cannot slip through.
            int steps = Mathf.CeilToInt(distance / (CellSize * 0.5f));
            float previous = a.y;
            for (int i = 1; i <= steps; i++)
            {
                if (!TryStand(Vector3.Lerp(a, b, (float)i / steps), radius, height, out var ground, traveler: traveler)) return false;
                if (Mathf.Abs(ground.y - previous) > MaxStep) return false;
                previous = ground.y;
            }
            return true;
        }

        internal static bool FindPath(Vector3 start, Vector3 target, float radius, float height, List<Vector3> path,
            SlimeAgent traveler = null)
        {
            path.Clear();
            if (!TryStand(target, radius, height, out var goal, traveler: traveler, vertical: GoalHeightRange)) return false;
            if (ClearSegment(start, goal, radius, height, traveler: traveler))
            {
                path.Add(goal);
                return true;
            }

            var origin = Cell(start);
            var end = Cell(target);
            const int margin = 17;
            var min = Vector2Int.Min(origin, end) - Vector2Int.one * margin;
            var max = Vector2Int.Max(origin, end) + Vector2Int.one * margin;
            var queue = new Queue<Vector2Int>();
            var previous = new Dictionary<Vector2Int, Vector2Int> { [origin] = origin };
            var floor = new Dictionary<Vector2Int, Vector3> { [origin] = start };
            var blocked = new HashSet<Vector2Int>();
            queue.Enqueue(origin);
            while (queue.Count > 0 && previous.Count < CellBudget)
            {
                var current = queue.Dequeue();
                Vector3 point = floor[current];
                if (Flat(goal - point).sqrMagnitude < 1.3f * 1.3f && ClearSegment(point, goal, radius, height, traveler: traveler))
                {
                    path.Add(goal);
                    while (current != origin)
                    {
                        path.Add(floor[current]);
                        current = previous[current];
                    }
                    path.Reverse();
                    return true;
                }

                foreach (var offset in Neighbors)
                {
                    var next = current + offset;
                    if (next.x < min.x || next.y < min.y || next.x > max.x || next.y > max.y ||
                        blocked.Contains(next) || previous.ContainsKey(next)) continue;
                    if (!floor.TryGetValue(next, out var candidate))
                    {
                        if (!TryStand(new Vector3(next.x * CellSize, point.y, next.y * CellSize),
                            radius, height, out candidate, traveler: traveler))
                        {
                            blocked.Add(next);
                            continue;
                        }
                        floor[next] = candidate;
                    }
                    if (Mathf.Abs(candidate.y - point.y) > MaxStep ||
                        !ClearSegment(point, candidate, radius, height, false, traveler)) continue;
                    previous[next] = current;
                    queue.Enqueue(next);
                }
            }
            return false;
        }

    }
}
