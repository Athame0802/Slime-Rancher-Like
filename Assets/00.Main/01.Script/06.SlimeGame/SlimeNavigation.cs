using System.Collections.Generic;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace SlimeRancher
{
    internal static class SlimeNavigation
    {
        const float CellSize = 0.70f;
        internal const float MaxStep = 0.34f;
        internal const float MaxDrop = 2.4f;
        const int CellBudget = 5000;
        static readonly Vector2Int[] Neighbors =
        {
            Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down,
            new(1, 1), new(-1, 1), new(-1, -1), new(1, -1)
        };
        static readonly float[] Heights = new float[32];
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
                if (TryStand(p, radius, height, out point, avoidActors, self, traveler)) return true;
                // Try the walkable surfaces in this column, nearest the requested height first.
                int found = Physics.RaycastNonAlloc(p + Vector3.up * (vertical + 0.11f), Vector3.down, Hits, vertical * 2f + 0.2f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                // TryStand recurses below and overwrites Hits. Sort the heights without a capturing delegate.
                int countY = 0;
                for (int i = 0; i < found; i++)
                {
                    var hit = Hits[i];
                    if (hit.normal.y < .72f || Dynamic(hit.collider)) continue;
                    float y = hit.point.y;
                    int j = countY++;
                    while (j > 0 && Mathf.Abs(Heights[j-1]-p.y) > Mathf.Abs(y-p.y))
                    {
                        Heights[j] = Heights[j-1];
                        j--;
                    }
                    Heights[j] = y;
                }
                for (int j=0;j<countY;j++)
                    if (TryStand(new Vector3(p.x,Heights[j],p.z),radius,height,out point,avoidActors,self,traveler)) return true;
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
            var walker = traveler ? traveler : self;
            if (walker && walker.AvoidFactory && GameManager.IsInsideFactory(point)) return false;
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

        internal static bool ClearSegment(Vector3 a, Vector3 b, float radius, float height,
            SlimeAgent traveler = null)
        {
            Vector3 delta = Flat(b - a);
            float distance = delta.magnitude;
            if (distance < 0.035f) return Mathf.Abs(b.y - a.y) <= MaxStep;
            float lift = Mathf.Max(0f, b.y - a.y);
            int count = Physics.CapsuleCastNonAlloc(a + Vector3.up * (radius + lift + 0.065f),
                a + Vector3.up * (Mathf.Max(radius + 0.065f, height - radius) + lift), radius,
                delta / distance, Hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == Hits.Length) return false;
            for (int i = 0; i < count; i++)
                if (Obstructs(Hits[i].collider, traveler)) return false;

            // Short downward edges clear the lip horizontally, then fall onto the lower floor.
            // Never interpolate through the wall, or accept the reverse edge as a climb.
            if (a.y - b.y > .05f && distance <= CellSize * 2.1f)
            {
                return ClearDrop(a.y, b, radius, height, traveler);
            }

            int steps = Mathf.CeilToInt(distance / (CellSize * .5f));
            float previous = a.y;
            for (int i = 1; i <= steps; i++)
            {
                Vector3 sample = Vector3.Lerp(a, b, (float)i / steps);
                sample.y = previous;
                if (!TryStand(sample, radius, height, out var ground, traveler: traveler)) return false;
                previous = ground.y;
            }
            return Mathf.Abs(previous - b.y) <= MaxStep;
        }

        static bool ClearDrop(float fromY, Vector3 landing, float radius, float height, SlimeAgent traveler)
        {
            float drop = fromY - landing.y;
            if (drop > MaxDrop) return false;
            int obstacles = Physics.CapsuleCastNonAlloc(landing + Vector3.up * (radius + .065f),
                landing + Vector3.up * Mathf.Max(radius + .065f, height - radius), radius,
                Vector3.up, Hits, drop, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (obstacles == Hits.Length) return false;
            for (int i = 0; i < obstacles; i++)
                if (Obstructs(Hits[i].collider, traveler)) return false;
            return true;
        }

        static bool TryNeighbor(Vector3 sample, float radius, float height, SlimeAgent traveler,
            out Vector3 point, out bool atLip)
        {
            atLip = false;
            if (TryStand(sample, radius, height, out point, traveler: traveler)) return true;
            int hits = Physics.RaycastNonAlloc(sample + Vector3.up * .05f, Vector3.down, Hits,
                MaxDrop + .05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float top = float.NegativeInfinity;
            for (int i = 0; i < hits; i++)
                if (!Dynamic(Hits[i].collider)) top = Mathf.Max(top, Hits[i].point.y);
            if (float.IsNegativeInfinity(top) || sample.y - top <= .05f) return false;
            float fromY = sample.y;
            sample.y = top;
            if (TryStand(sample, radius, height, out point, traveler: traveler) &&
                ClearDrop(fromY, point, radius, height, traveler)) return true;
            atLip = true;
            point = sample;
            return false;
        }

        static bool TryLeaveContact(Vector3 start, Vector3 goal, float radius, float height,
            SlimeAgent traveler, out Vector3 exit)
        {
            Vector3 heading = Flat(goal - start).normalized;
            if (heading == Vector3.zero) heading = Vector3.forward;
            float bodyRadius = traveler != null ? traveler.SpawnRadius : radius;
            for (int i = 0; i < 16; i++)
            {
                int turn = ((i + 1) / 2) * (i % 2 == 0 ? 1 : -1);
                Vector3 sample = start + Quaternion.Euler(0f, turn * 22.5f, 0f) * heading * (bodyRadius + CellSize);
                if (!TryNeighbor(sample, radius, height, traveler, out var floor, out _)) continue;
                if (!ClearSegment(start, floor, bodyRadius, height, traveler)) continue;
                exit = floor;
                return true;
            }
            exit = default;
            return false;
        }

        // Reverse check for a small, isolated upper surface. Ignore actors and clearance here:
        // a ramp, a neighbouring step or a possible landing from above must still reach A*.
        static readonly Vector2Int[] plateau = new Vector2Int[81];
        static readonly bool[] checkedCells = new bool[81];
        static bool MayReachUpperSurface(Vector3 start, Vector3 goal)
        {
            if (goal.y - start.y <= MaxStep) return true;
            const int extent = 4;
            var center = Cell(goal);
            int count = 0;
            System.Array.Clear(checkedCells,0,checkedCells.Length);
            // Include all cells from which the final 1.3 m segment could enter the goal.
            for (int z=-2; z<=2; z++)
                for (int x=-2; x<=2; x++)
                {
                    var cell = center + new Vector2Int(x,z);
                    var delta = new Vector2(cell.x*CellSize-goal.x,cell.y*CellSize-goal.z);
                    if (delta.sqrMagnitude <= 1.3f*1.3f && Probe(cell)) return true;
                }
            for (int i=0;i<count;i++)
            {
                foreach (var direction in Neighbors)
                {
                    var cell = plateau[i]+direction;
                    if (Probe(cell)) return true;
                    // A drop may skip a lip cell. Test the higher take-off surface too.
                    if (direction.sqrMagnitude == 1 && Probe(cell+direction)) return true;
                }
            }
            return false;

            bool Probe(Vector2Int cell)
            {
                int x = cell.x-center.x, z = cell.y-center.y;
                if (Mathf.Abs(x)>extent || Mathf.Abs(z)>extent) return true;
                int index = (z+extent)*9+x+extent;
                if (checkedCells[index]) return false;
                checkedCells[index] = true;
                var above = new Vector3(cell.x*CellSize,goal.y+MaxDrop+.1f,cell.y*CellSize);
                int hits = Physics.RaycastNonAlloc(above,Vector3.down,Hits,MaxDrop+MaxStep+.12f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                if (hits == Hits.Length) return true;
                bool level = false;
                for (int h=0;h<hits;h++)
                {
                    var hit = Hits[h];
                    if (hit.normal.y < .72f || Dynamic(hit.collider)) continue;
                    if (Mathf.Abs(hit.point.y-goal.y) > .001f) return true;
                    level = true;
                }
                if (level) plateau[count++] = cell;
                return false;
            }
        }

        // Only the main thread touches Physics. Workers share the frame budget, not the search state.
        const int ConcurrentSearches = 4;
        static readonly Queue<(SlimeAgent agent, int version, Vector3 start, Vector3 target, float radius, float height)> pending = new(), deferred = new();
        static readonly List<Vector3> direct = new(1);
        static readonly Queue<Search> running = new();
        static readonly Stack<Search> pool = new();
        static readonly Search preview = new();
        internal static int LayoutVersion { get; private set; }
        internal static void LayoutChanged() => LayoutVersion++;
        static readonly Unity.Profiling.ProfilerMarker PathMarker = new("SlimeNavigation.ProcessPaths");

        internal static void Request(SlimeAgent agent, int version, Vector3 target, float radius, float height)
            => pending.Enqueue((agent,version,agent.transform.position,target,radius,height));

        internal static void ResetRequests()
        {
            pending.Clear();
            deferred.Clear();
            while (running.Count > 0) Recycle(running.Dequeue());
        }

        static void Recycle(Search search)
        {
            search.traveler = null;
            pool.Push(search);
        }

        internal static void ProcessPaths()
        {
            if (pending.Count == 0 && running.Count == 0 && deferred.Count == 0) return;
            using var scope = PathMarker.Auto();
            long deadline = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 1000;
            // Keep direct routes responsive even when every grid search is busy.
            int scan = Mathf.Min(4,pending.Count);
            while (Stopwatch.GetTimestamp() < deadline)
            {
                bool resume = deferred.Count > 0 && running.Count < ConcurrentSearches;
                if (resume || (pending.Count > 0 && (running.Count < ConcurrentSearches || scan > 0)))
                {
                    var job = resume ? deferred.Dequeue() : pending.Dequeue();
                    scan--;
                    if (job.agent == null || !job.agent.AcceptsPath(job.version)) continue;
                    if (running.Count == ConcurrentSearches)
                    {
                        if (TryStand(job.target,job.radius,job.height,out var end,traveler:job.agent) &&
                            ClearSegment(job.start,end,job.radius,job.height,job.agent))
                        {
                            direct.Clear();
                            direct.Add(end);
                            job.agent.FinishPath(direct);
                        }
                        else deferred.Enqueue(job);
                        continue;
                    }
                    var next = pool.Count > 0 ? pool.Pop() : new Search();
                    next.version = job.version;
                    if (!next.Begin(job.start,job.target,job.radius,job.height,job.agent))
                    {
                        job.agent.FinishPath(next.path);
                        Recycle(next);
                    }
                    else running.Enqueue(next);
                    continue;
                }
                if (running.Count == 0) break;
                var search = running.Dequeue();
                var agent = search.traveler;
                if (agent == null || !agent.AcceptsPath(search.version)) Recycle(search);
                else if (search.Advance(System.Math.Min(deadline,Stopwatch.GetTimestamp()+Stopwatch.Frequency/2000)))
                {
                    agent.FinishPath(search.path);
                    Recycle(search);
                }
                else running.Enqueue(search);
            }
        }

        // Explicit map previews have no movement callback and use separate storage.
        internal static bool FindPath(Vector3 start, Vector3 target, float radius, float height, List<Vector3> path,
            SlimeAgent traveler = null)
        {
            if (preview.Begin(start,target,radius,height,traveler)) preview.Advance(long.MaxValue);
            preview.traveler = null;
            path.Clear();
            path.AddRange(preview.path);
            return path.Count > 0;
        }

        sealed class Search
        {
            internal int version;
            internal SlimeAgent traveler;
            internal readonly List<Vector3> path = new();
            Vector3 original, start, goal;
            Vector2Int min, max;
            Vector3Int origin;
            float radius, height;
            int limit;
            readonly Dictionary<Vector3Int,Vector3Int> previous = new();
            readonly Dictionary<Vector3Int,Vector3> floor = new();
            readonly Dictionary<Vector3Int,(bool valid,Vector3 ground,bool atLip)> probes = new();
            readonly Dictionary<Vector3Int,float> cost = new();
            readonly HashSet<Vector3Int> visited = new();

            // Stable binary heap. Reuse its backing array instead of allocating a tree node per cell.
            readonly List<(float priority,int serial,Vector3Int key)> heap = new();
            int serial;
            static bool Before((float priority,int serial,Vector3Int key) a,(float priority,int serial,Vector3Int key) b)
                => a.priority < b.priority || (a.priority == b.priority && a.serial < b.serial);

            void Push(float priority, Vector3Int key)
            {
                var entry = (priority,serial++,key);
                int i = heap.Count;
                heap.Add(entry);
                while (i > 0)
                {
                    int parent = (i-1)/2;
                    if (!Before(entry,heap[parent])) break;
                    heap[i] = heap[parent];
                    i = parent;
                }
                heap[i] = entry;
            }

            Vector3Int Pop()
            {
                var key = heap[0].key;
                var end = heap[^1];
                heap.RemoveAt(heap.Count-1);
                if (heap.Count == 0) return key;
                int i = 0;
                while (2*i+1 < heap.Count)
                {
                    int child = 2*i+1;
                    if (child+1 < heap.Count && Before(heap[child+1],heap[child])) child++;
                    if (!Before(heap[child],end)) break;
                    heap[i] = heap[child];
                    i = child;
                }
                heap[i] = end;
                return key;
            }

            // Distinct elevations keep a bridge and the path below it independent.
            static Vector3Int Key(Vector2Int cell, float y) => new(cell.x, Mathf.RoundToInt(y * 10f), cell.y);

            internal bool Begin(Vector3 from,Vector3 target,float r,float h,SlimeAgent owner)
            {
                path.Clear();
                original = start = from;
                traveler = owner;
                radius = r;
                height = h;
                if (!TryStand(target,r,h,out goal,traveler:owner)) return false;
                if (ClearSegment(start,goal,r,h,owner))
                {
                    path.Add(goal);
                    return false;
                }
                if (!MayReachUpperSurface(start,goal)) return false;
                // Optional roaming may pick another nearby point. Never shorten a work or food search.
                limit = owner != null && owner.IsOptionalWander ? 48 : CellBudget;
                if (!TryStand(start,r,h,out _,traveler:owner) &&
                    TryLeaveContact(start,goal,r,h,owner,out var exit)) start = exit;
                var first = Cell(start);
                var end = Cell(goal);
                min = Vector2Int.Min(first,end)-Vector2Int.one*24;
                max = Vector2Int.Max(first,end)+Vector2Int.one*24;
                origin = Key(first,start.y);
                previous.Clear();
                floor.Clear();
                probes.Clear();
                cost.Clear();
                heap.Clear();
                visited.Clear();
                floor[origin] = start;
                cost[origin] = 0;
                serial = 0;
                Push(0,origin);
                return true;
            }

            internal bool Advance(long deadline)
            {
                while (heap.Count > 0 && visited.Count < limit)
                {
                    if (Stopwatch.GetTimestamp() >= deadline) return false;
                    var current = Pop();
                    if (!visited.Add(current)) continue;
                    Vector3 point = floor[current];
                    if (Flat(goal - point).sqrMagnitude < 1.3f * 1.3f && ClearSegment(point, goal, radius, height, traveler: traveler))
                    {
                        path.Add(goal);
                        while (current != origin)
                        {
                            path.Add(floor[current]);
                            current = previous[current];
                        }
                        if (start != original) path.Add(start);
                        path.Reverse();
                        return true;
                    }

                    foreach (var offset in Neighbors)
                    {
                        var cell = new Vector2Int(current.x, current.z) + offset;
                        if (cell.x < min.x || cell.y < min.y || cell.x > max.x || cell.y > max.y) continue;
                        var probe = Key(cell, point.y);
                        if (!probes.TryGetValue(probe, out var result))
                        {
                            Vector3 sample = new(cell.x * CellSize, point.y, cell.y * CellSize);
                            bool valid = TryNeighbor(sample, radius, height, traveler, out var ground, out bool atLip);
                            result = (valid, ground, atLip);
                            probes[probe] = result;
                        }
                        var candidate = result.ground;
                        if (!result.valid)
                        {
                            // The first landing cell can overlap the cliff face. Check one more
                            // cell outward only if a lower floor was found within the drop limit.
                            if (!result.atLip || offset.sqrMagnitude != 1) continue;
                            var beyond = candidate + new Vector3(offset.x, 0f, offset.y) * CellSize;
                            if (!TryStand(beyond, radius, height, out candidate, traveler: traveler) ||
                                point.y - candidate.y <= .05f) continue;
                        }
                        var next = Key(Cell(candidate), candidate.y);
                        float distance = cost[current] + Vector3.Distance(point, candidate);
                        if (visited.Contains(next) || cost.TryGetValue(next, out float best) && best <= distance ||
                            candidate.y - point.y > MaxStep || point.y - candidate.y > MaxDrop ||
                            !ClearSegment(point, candidate, radius, height, traveler: traveler)) continue;
                        floor[next] = candidate;
                        cost[next] = distance;
                        previous[next] = current;
                        Push(distance + Vector3.Distance(candidate, goal), next);
                    }
                }
                return true;
            }
        }
    }
}
