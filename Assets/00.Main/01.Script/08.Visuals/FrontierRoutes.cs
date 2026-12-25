using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    internal sealed class FrontierRoutes
    {
        sealed class Crossing
        {
            internal Vector3 Start, End;
        }

        enum Feature { Shelf, Narrow, RunUp, Wall }

        readonly struct LandingProfile
        {
            internal readonly float Offset, Shift, Rise, Width, Length;
            internal readonly Feature Detail;

            internal LandingProfile(float offset, float shift, float rise, float width, float length, Feature detail)
            {
                Offset = offset;
                Shift = shift;
                Rise = rise;
                Width = width;
                Length = length;
                Detail = detail;
            }
        }

        static readonly LandingProfile EndShelf = new(0f, 0f, 0f, 2.3f, 1.16f, Feature.Shelf);
        static readonly LandingProfile[] CoastalShelves =
        {
            new(-1.8f, -.23f, .22f, 2.2f, .92f, Feature.Shelf),
            new(2.15f, -.31f, .60f, 1.62f, .73f, Feature.Narrow),
            new(2.65f, -.63f, .37f, 2.7f, 1.24f, Feature.RunUp),
            new(-1.55f, .55f, .80f, 1.58f, .70f, Feature.Narrow),
            new(-2.40f, .18f, .44f, 2.86f, 1.17f, Feature.Wall),
            new(.85f, -.28f, .10f, 2.12f, 1.04f, Feature.Shelf)
        };
        static readonly LandingProfile[] CavernShelves =
        {
            new(1.70f, -.31f, .32f, 2.45f, 1.15f, Feature.Wall),
            new(-1.75f, -.21f, .63f, 1.75f, .83f, Feature.Narrow),
            new(-2.65f, -.54f, .28f, 2.8f, 1.18f, Feature.RunUp),
            new(1.48f, .56f, .78f, 1.55f, .70f, Feature.Narrow),
            new(2.10f, .20f, .48f, 2.8f, 1.23f, Feature.Wall),
            new(-.62f, -.22f, .04f, 2.24f, 1.12f, Feature.Shelf)
        };
        static readonly LandingProfile[] EmberShelves =
        {
            new(-2.25f, -.39f, .24f, 1.60f, 1.05f, Feature.RunUp),
            new(2f, .32f, .98f, 1.18f, .82f, Feature.Narrow)
        };
        static readonly LandingProfile[] MeadowShelves =
        {
            new(1.1f, -.28f, .22f, 2.55f, 1.18f, Feature.Shelf),
            new(-.85f, -.11f, .24f, 1.85f, .98f, Feature.Narrow),
            new(-1.2f, -.35f, .18f, 2.58f, 1.22f, Feature.RunUp)
        };

        readonly Dictionary<Collider, (Crossing Route, Vector3 Checkpoint)> landings = new();
        readonly List<Mesh> meshes = new();
        Crossing lastCrossing;
        Vector3 lastLanding;

        const float EastMargin = 16f, WestMargin = 22f, SouthMargin = 8f;

        // Shift whole regions, including their gates, habitats and approach geometry, before spawning.
        internal static void MakeRoom(Transform frontiers)
        {
            if (frontiers.Find("Ember") is Transform ember) ember.position += Vector3.right*EastMargin;
            if (frontiers.Find("Echolime Cavern") is Transform cave) cave.position += Vector3.left*WestMargin;
            if (frontiers.Find("Moonmist Wetland") is Transform marsh) marsh.position += Vector3.back*SouthMargin;
            Physics.SyncTransforms();
        }

        internal FrontierRoutes(Transform ranch, Transform frontiers)
        {
            if (ranch != null && ranch.Find("SR_Ground") is Transform field)
                ReshapePlains(field);
            if (frontiers == null) return;
            var beach = frontiers.Find("Beach");
            var coastRoad = beach != null ? beach.Find("Shellway Causeway") : null;
            var beachGate = beach != null ? beach.GetComponentInChildren<RegionGate>() : null;
            if (coastRoad != null && beachGate != null)
            {
                coastRoad.gameObject.SetActive(false);
                AddCrossing(beach, "Shellway stepping rocks", new Vector3(20f, .02f, 35.7f),
                    beachGate.transform.position + beachGate.transform.right * .7f,
                    "Sand", "Yard", 5.7f, 1.65f, CoastalShelves);
            }

            var cave = frontiers.Find("Echolime Cavern");
            if (cave != null)
            {
                var haulway = cave.Find("Southwest haulway");
                var mouth = Find(cave, "Entry_AbandonedHaulway");
                if (haulway != null && mouth != null)
                {
                    haulway.gameObject.SetActive(false);
                    Vector3 toDoor = SlimeNavigation.Flat(cave.position - mouth.position).normalized;
                    AddCrossing(cave, "Echolime stepping shelves", new Vector3(-36.7f-WestMargin, .05f, -43.8f),
                        mouth.position - toDoor * .9f, "Yard", "Loam", 6f, 1.55f, CavernShelves, habitatAt: .34f);
                }
            }

            var ember = frontiers.Find("Ember");
            var approach = ember != null ? Find(ember, "Terrain_Approach_from_Ember") : null;
            if (ember != null && approach != null)
            {
                approach.gameObject.SetActive(false);
                AddCrossing(ember, "Emberglass basalt steps", new Vector3(39.6f+EastMargin, .02f, 6f),
                    new Vector3(50f+EastMargin, .03f, 6f), "Basalt", "Yard", 3.45f, .95f, EmberShelves);
            }

            var dewwind = Object.FindFirstObjectByType<DewwindConnection>();
            if (dewwind != null && dewwind.CliffLip != null)
            {
                var trail = dewwind.transform.Find("Dewwind entrance dirt trail");
                if (trail != null && !trail.TryGetComponent<Collider>(out _)) trail.gameObject.SetActive(false);
                // Leave a full double-jump climb at the lip. A running single jump peaks at 1.33 m.
                Vector3 takeoff = dewwind.CliffLip.position - dewwind.CliffLip.forward * 4.65f;
                takeoff.y -= 2.15f;
                AddCrossing(dewwind.transform, "Dewwind cliff steps", new Vector3(-23f, .02f, 24f),
                    takeoff, "Grass", "Loam", 4.95f, 1.4f, MeadowShelves, habitatAt: .76f);
            }
        }

        static Transform Find(Transform root, string name)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        void AddCrossing(Transform parent, string label, Vector3 start, Vector3 end,
            string surface, string accent, float spacing, float gap, LandingProfile[] profiles, float habitatAt = 0f)
        {
            Vector3 route = SlimeNavigation.Flat(end - start);
            float distance = route.magnitude;
            if (distance < .1f) return;
            Vector3 forward = route / distance;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            int steps = Mathf.Max(2, Mathf.RoundToInt(distance / spacing));
            float segment = distance / steps;
            int habitatIndex = habitatAt > 0f ? Mathf.Clamp(Mathf.RoundToInt(steps * habitatAt), 1, steps - 1) : -1;
            Material landing = WorkshopAssets.GroundMaterial(surface);
            Material accentSurface = WorkshopAssets.GroundMaterial(accent);
            Material rock = WorkshopAssets.GroundMaterial("Basalt");
            var group = new GameObject(label).transform;
            group.SetParent(parent, false);
            group.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var crossing = new Crossing { Start = start, End = end };
            Vector3 previousPoint = start;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                bool endStone = i == 0 || i == steps;
                bool hasHabitat = i == habitatIndex;
                var profile = endStone ? EndShelf : profiles[(i - 1) % profiles.Length];
                Vector3 point = Vector3.Lerp(start, end, t);
                point += side * profile.Offset + forward * profile.Shift + Vector3.up * profile.Rise;
                float halfLength = Mathf.Max(.7f, (segment - gap) * .5f) * profile.Length;
                float halfWidth = profile.Width;
                if (hasHabitat)
                {
                    halfWidth = Mathf.Max(halfWidth, 2.65f);
                    halfLength = Mathf.Max(halfLength, 2.25f);
                }
                Mesh mesh = CreateRock(i, halfWidth, halfLength);
                string detail = hasHabitat ? "Grass overlook" : profile.Detail switch
                {
                    Feature.Narrow => "Narrow step",
                    Feature.RunUp => "Run-up shelf",
                    Feature.Wall => "Walled turn",
                    _ => "Rock shelf"
                };
                Material top = hasHabitat || profile.Detail == Feature.Narrow ? accentSurface : landing;
                var stone = AddMesh(group, $"{detail} {i + 1}", mesh, top, rock);
                stone.SetPositionAndRotation(point, Quaternion.LookRotation(forward));
                meshes.Add(mesh);

                Vector3 checkpoint = stone.TransformPoint(Vector3.up * .08f);
                if (hasHabitat)
                    AddGrassHabitat(stone, crossing, halfWidth, profile.Offset >= 0f ? 1f : -1f, rock);
                else if (profile.Detail == Feature.Wall)
                    checkpoint = AddBaffle(stone, i, halfWidth, profile.Offset >= 0f ? 1f : -1f, rock);

                landings.Add(stone.GetComponent<Collider>(), (crossing, checkpoint));
                if (i > 0 && profile.Detail == Feature.RunUp)
                    AddWalkableSaddle(group, crossing, previousPoint, point, i, accentSurface, rock);
                previousPoint = point;
            }
        }

        void AddWalkableSaddle(Transform group, Crossing crossing, Vector3 start, Vector3 end, int index,
            Material top, Material rock)
        {
            Vector3 span = end - start;
            var mesh = CreateRock(index + 24, .92f, Mathf.Max(.5f, span.magnitude * .5f - .46f));
            meshes.Add(mesh);
            var path = AddMesh(group, "Walkable rock saddle", mesh, top, rock);
            path.SetPositionAndRotation((start + end) * .5f - Vector3.up * .02f, Quaternion.LookRotation(span));
            landings.Add(path.GetComponent<Collider>(), (crossing, path.TransformPoint(Vector3.up * .08f)));
        }

        Vector3 AddBaffle(Transform stone, int index, float halfWidth, float closedSide, Material rock)
        {
            var mesh = CreateRock(index + 15, halfWidth * .62f, .46f, 2.14f);
            meshes.Add(mesh);
            var baffle = AddMesh(stone, "Rock wall", mesh, rock, rock);
            baffle.localPosition = new Vector3(closedSide * halfWidth * .56f, 0f, .12f);
            baffle.localRotation = Quaternion.Euler(0f, closedSide * 11f, 0f);
            return stone.TransformPoint(new Vector3(-closedSide * halfWidth * .53f, .085f, 0f));
        }

        void AddGrassHabitat(Transform stone, Crossing crossing, float halfWidth, float side, Material rock)
        {
            Material grass = WorkshopAssets.GroundMaterial("Grass");
            var mesh = CreateRock(42, 3.08f, 2.45f);
            meshes.Add(mesh);
            var terrace = AddMesh(stone, "Plains slime habitat", mesh, grass, rock);
            terrace.localPosition = new Vector3(side * (halfWidth + 1.68f), -.11f, 0f);
            landings.Add(terrace.GetComponent<Collider>(), (crossing, terrace.TransformPoint(Vector3.up * .085f)));

            var area = terrace.gameObject.AddComponent<SpawnArea>();
            area.center = Vector3.right * (side * .36f);
            area.halfSize = new Vector3(1.24f, .27f, 1.3f);
            var spawner = terrace.gameObject.AddComponent<SlimeSpawner>();
            spawner.area = area;
            spawner.species = new[] { SlimeKind.Pink, SlimeKind.Clear, SlimeKind.Rock };
            spawner.initialCount = 2;
            spawner.maxCount = 3;
            spawner.interval = 12f;
            spawner.playerExclusionRadius = 5.5f;
            spawner.aimExclusionRadius = 3f;
            spawner.ConfigureHabitat(ZoneType.Grassland, .27f, false);

            AddWildFood(terrace, new Vector3(side * 1.13f, .03f, -.88f), ItemId.Carrot);
            AddWildFood(terrace, new Vector3(side * .44f, .03f, .92f), ItemId.Carrot);
            AddWildFood(terrace, new Vector3(-side * .50f, .03f, -.64f), ItemId.Turnip);
        }

        static void AddWildFood(Transform terrace, Vector3 offset, ItemId item)
        {
            var node = new GameObject(ItemCatalog.DisplayName(item) + " food point").transform;
            node.SetParent(terrace, false);
            node.localPosition = offset;
            node.gameObject.AddComponent<FieldFoodPoint>().Configure(item, 90f);
        }

        static Mesh CreateRock(int index, float halfWidth, float halfLength, float wallHeight = 0f)
        {
            const int sides = 12;
            float[] heights = wallHeight > 0f
                ? new[] { wallHeight - .12f, wallHeight * .70f, wallHeight * .23f, -.14f }
                : new[] { -.05f, -.42f, -2.9f, -8.2f };
            float[] flare = wallHeight > 0f ? new[] { .75f, .86f, 1f, 1.04f } : new[] { 1f, 1.08f, .90f, .65f };
            var vertices = new List<Vector3>(heights.Length * sides + 2) { Vector3.up * (wallHeight + .035f) };
            var top = new List<int>();
            var baseRock = new List<int>();
            for (int row = 0; row < heights.Length; row++)
            for (int j = 0; j < sides; j++)
            {
                float angle = j * Mathf.PI * 2f / sides;
                float ripple = 1f + .084f * Mathf.Sin(j * 2.76f + index * 1.89f + row * .63f);
                vertices.Add(new Vector3(Mathf.Cos(angle) * halfWidth * ripple * flare[row],
                    heights[row] + .045f * Mathf.Sin(j * 1.72f + index),
                    Mathf.Sin(angle) * halfLength * ripple * flare[row]));
                int current = 1 + row * sides + j;
                int next = 1 + row * sides + (j + 1) % sides;
                if (row == 0) Triangle(top, 0, next, current);
                if (row + 1 < heights.Length) Quad(baseRock, current, next, next + sides, current + sides);
            }
            int bottom = vertices.Count;
            vertices.Add(Vector3.up * heights[^1]);
            for (int j = 0; j < sides; j++)
                Triangle(baseRock, bottom, 1 + (heights.Length - 1) * sides + j,
                    1 + (heights.Length - 1) * sides + (j + 1) % sides);
            return MeshFrom("Layered stepping rock", vertices, top, baseRock);
        }

        void ReshapePlains(Transform old)
        {
            Material grass = WorkshopAssets.GroundMaterial("Grass");
            Material earth = WorkshopAssets.GroundMaterial("Yard");
            if (grass == null || earth == null) return;
            const int sections = 40;
            int stride = sections + 1;
            float halfX = old.localScale.x * .5f, halfZ = old.localScale.z * .5f;
            var vertices = new List<Vector3>(stride * stride + sections * 4);
            var top = new List<int>();
            var skirt = new List<int>();
            for (int z = 0; z <= sections; z++)
            for (int x = 0; x <= sections; x++)
            {
                float u = 2f * x / sections - 1f, v = 2f * z / sections - 1f;
                float edgeX = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.77f, 1f, Mathf.Abs(u)));
                float edgeZ = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.77f, 1f, Mathf.Abs(v)));
                float corner = edgeX * edgeZ * 2.5f;
                float mouth = u > 0f ? 5.8f * Mathf.Exp(-Mathf.Pow((v * halfZ + old.localPosition.z - 6f) / 5.2f, 2f)) : 0f;
                float px = u * halfX + Mathf.Sign(u) * edgeX * (.7f * Mathf.Sin(v * 19f) - corner - mouth);
                float pz = v * halfZ + Mathf.Sign(v) * edgeZ * (.72f * Mathf.Sin(u * 17f + 1.2f) - corner);
                // Extend only the factory banks. Leave the northern jump routes unchanged.
                float worldZ = old.localPosition.z + pz;
                float east = Mathf.SmoothStep(0,1,Mathf.InverseLerp(29f,12f,worldZ));
                float west = Mathf.SmoothStep(0,1,Mathf.InverseLerp(5f,-15f,worldZ));
                px += edgeX * (u > 0 ? EastMargin*east : -16f*west);
                if (v < 0) pz -= SouthMargin*edgeZ;
                float edge = Mathf.Max(edgeX, edgeZ);
                float height = edge * (.09f * Mathf.Sin(px * .41f + pz * .31f) - .21f * edge);
                vertices.Add(new Vector3(px, height, pz));
                int i = z * stride + x;
                if (x < sections && z < sections) Quad(top, i, i + stride, i + stride + 1, i + 1);
            }
            var rim = new List<int>(sections * 4);
            for (int i = 0; i < sections; i++) rim.Add(i);
            for (int i = 0; i < sections; i++) rim.Add(i * stride + sections);
            for (int i = sections; i > 0; i--) rim.Add(sections * stride + i);
            for (int i = sections; i > 0; i--) rim.Add(i * stride);
            int first = vertices.Count;
            foreach (int index in rim)
            {
                Vector3 edge = vertices[index];
                vertices.Add(new Vector3(edge.x * .965f, -6.2f, edge.z * .965f));
            }
            for (int i = 0; i < rim.Count; i++)
            {
                int next = (i + 1) % rim.Count;
                Quad(skirt, rim[i], rim[next], first + next, first + i);
            }
            Mesh mesh = MeshFrom("Sculpted plains boundary", vertices, top, skirt);
            var land = AddMesh(old.parent, "Sculpted plains", mesh, grass, earth);
            land.localPosition = old.localPosition + Vector3.up * (old.localScale.y * .5f);
            meshes.Add(mesh);
            old.gameObject.SetActive(false);
        }

        static Transform AddMesh(Transform parent, string label, Mesh mesh, Material top, Material sides)
        {
            var terrain = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            terrain.transform.SetParent(parent, false);
            terrain.GetComponent<MeshFilter>().sharedMesh = mesh;
            terrain.GetComponent<MeshRenderer>().sharedMaterials = new[] { top, sides };
            terrain.GetComponent<MeshCollider>().sharedMesh = mesh;
            return terrain.transform;
        }

        static Mesh MeshFrom(string label, List<Vector3> vertices, List<int> top, List<int> side)
        {
            var mesh = new Mesh { name = label, subMeshCount = 2 };
            mesh.SetVertices(vertices);
            var uv = new List<Vector2>(vertices.Count);
            foreach (var v in vertices) uv.Add(new Vector2(v.x, v.z) * .23f);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(top, 0);
            mesh.SetTriangles(side, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Triangle(List<int> indices, int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        static void Quad(List<int> indices, int a, int b, int c, int d)
        {
            Triangle(indices, a, b, c);
            Triangle(indices, a, c, d);
        }

        internal bool CheckCrossings(Vector3 feet, bool grounded, out Vector3 recovery)
        {
            recovery = default;
            if (grounded)
            {
                if (Physics.Raycast(feet + Vector3.up * .14f, Vector3.down, out var floor, .5f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    landings.TryGetValue(floor.collider, out var landing))
                {
                    lastCrossing = landing.Route;
                    lastLanding = landing.Checkpoint;
                }
                return false;
            }

            if (lastCrossing == null || feet.y >= lastLanding.y - 3f) return false;
            Vector3 path = SlimeNavigation.Flat(lastCrossing.End - lastCrossing.Start);
            float t = Mathf.Clamp01(Vector3.Dot(SlimeNavigation.Flat(feet - lastCrossing.Start), path) / path.sqrMagnitude);
            if (SlimeNavigation.Flat(feet - Vector3.Lerp(lastCrossing.Start, lastCrossing.End, t)).sqrMagnitude > 144f)
                return false;
            recovery = lastLanding;
            return true;
        }

        internal void Dispose()
        {
            foreach (var mesh in meshes) Object.Destroy(mesh);
        }
    }
}
