using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    public static class FrontierRouteBuilder
    {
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

        const string Demo = "Assets/00.Main/06.Scene/Demo.unity";
        const string GroundMesh = "Assets/00.Main/02.Art/Models/LayeredCliffs/Sculpted Plains.asset";
        internal const float EastMargin = 16f, WestMargin = 22f, SouthMargin = 8f;

        [MenuItem("Slime Rancher/Bake Frontier Routes into Demo")]
        public static void BakeDemo()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.GetActiveScene().path == Demo
                ? EditorSceneManager.GetActiveScene() : EditorSceneManager.OpenScene(Demo);
            var ranch = GameObject.Find("SR_Rancher");
            if (ranch == null) throw new InvalidOperationException("Demo has no ranch root.");
            Bake(ranch.transform);
            EditorSceneManager.SaveScene(scene);
        }

        internal static void Bake(Transform ranch)
        {
            var frontiers = ranch.Find("SR_Frontiers");
            if (frontiers == null) return;
            var (prefabs, strata) = LayeredCliffAssets.Bake();
            if (ranch.Find("SR_Ground") is Transform field)
                ReshapePlains(field, strata);

            var beach = frontiers.Find("Beach");
            if (beach != null && beach.GetComponentInChildren<RegionGate>(true) is RegionGate beachGate)
            {
                Disable(beach.Find("Shellway Causeway"));
                AddCrossing(prefabs, beach, "Shellway stepping rocks", new Vector3(20f, .02f, 35.7f),
                    beachGate.transform.position + beachGate.transform.right * .7f,
                    "Sand", "Yard", 5.7f, 1.65f, CoastalShelves);
                DressCliffs(prefabs, beach, false);
            }

            var cave = frontiers.Find("Echolime Cavern");
            if (cave != null && Find(cave, "Entry_AbandonedHaulway") is Transform mouth)
            {
                Disable(cave.Find("Southwest haulway"));
                Vector3 toDoor = Flat(cave.position - mouth.position).normalized;
                AddCrossing(prefabs, cave, "Echolime stepping shelves", new Vector3(-36.7f-WestMargin, .05f, -43.8f),
                    mouth.position - toDoor * .9f, "Yard", "Loam", 6f, 1.55f, CavernShelves, habitatAt: .34f);

                if (cave.Find("Haulway gate") == null)
                {
                    var gate = Node(cave, "Haulway gate");
                    gate.position = mouth.position - cave.forward * .9f;
                    gate.gameObject.AddComponent<RegionGate>().destination = ZoneType.Echolime;
                }
            }

            var ember = frontiers.Find("Ember");
            if (ember != null && Find(ember, "Terrain_Approach_from_Ember") is Transform approach)
            {
                Disable(approach);
                AddCrossing(prefabs, ember, "Emberglass basalt steps", ember.TransformPoint(new Vector3(39.6f, .02f, 6f)),
                    ember.TransformPoint(new Vector3(50f, .03f, 6f)), "Basalt", "Yard", 3.45f, .95f, EmberShelves, basalt: true);
                DressCliffs(prefabs, ember, true);
            }

            foreach (var root in ranch.gameObject.scene.GetRootGameObjects())
            {
                var connection = root.GetComponentInChildren<DewwindConnection>(true);
                if (connection == null) continue;
                var lip = (Transform)new SerializedObject(connection).FindProperty("cliffLip").objectReferenceValue;
                if (lip == null) continue;
                var trail = connection.transform.Find("Dewwind entrance dirt trail");
                if (trail != null && !trail.TryGetComponent<Collider>(out _)) Disable(trail);
                Vector3 takeoff = lip.position - lip.forward * 4.65f - Vector3.up * 2.15f;
                AddCrossing(prefabs, connection.transform, "Dewwind cliff steps", new Vector3(-23f, .02f, 24f),
                    takeoff, "Grass", "Loam", 4.95f, 1.4f, MeadowShelves, habitatAt: .76f);
            }

            var wetland = frontiers.Find("Moonmist Wetland");
            if (wetland != null) BakeMoonstoneCrossing(prefabs, wetland);
            foreach (var gate in frontiers.GetComponentsInChildren<RegionGate>(true)) BakeGate(gate);

            EditorSceneManager.MarkSceneDirty(ranch.gameObject.scene);
        }

        static void AddCrossing(GameObject[] prefabs, Transform parent, string label, Vector3 start, Vector3 end,
            string surface, string accent, float spacing, float gap, LandingProfile[] profiles,
            float habitatAt = 0f, bool basalt = false)
        {
            Vector3 route = Flat(end - start);
            float distance = route.magnitude;
            if (distance < .1f) return;
            Vector3 forward = route / distance;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            int steps = Mathf.Max(2, Mathf.RoundToInt(distance / spacing));
            float segment = distance / steps;
            int habitatIndex = habitatAt > 0f ? Mathf.Clamp(Mathf.RoundToInt(steps * habitatAt), 1, steps - 1) : -1;
            var landing = LayeredCliffAssets.Ground(surface);
            var accentSurface = LayeredCliffAssets.Ground(accent);
            var group = ReplaceGroup(parent, label);
            var crossing = group.gameObject.AddComponent<FrontierCrossing>();
            var checkpoints = new List<FrontierCrossing.Landing>();
            Vector3 previousPoint = start;
            for (int i = 0; i <= steps; i++)
            {
                bool hasHabitat = i == habitatIndex;
                var profile = i == 0 || i == steps ? EndShelf : profiles[(i - 1) % profiles.Length];
                Vector3 point = Vector3.Lerp(start, end, i / (float)steps) +
                    side * profile.Offset + forward * profile.Shift + Vector3.up * profile.Rise;
                float halfLength = Mathf.Max(.7f, (segment - gap) * .5f) * profile.Length;
                float halfWidth = profile.Width;
                if (hasHabitat)
                {
                    halfWidth = Mathf.Max(halfWidth, 2.65f);
                    halfLength = Mathf.Max(halfLength, 2.25f);
                }
                string detail = hasHabitat ? "Grass overlook" : profile.Detail switch
                {
                    Feature.Narrow => "Narrow step",
                    Feature.RunUp => "Run-up shelf",
                    Feature.Wall => "Walled turn",
                    _ => "Rock shelf"
                };
                Material top = hasHabitat || profile.Detail == Feature.Narrow ? accentSurface : landing;
                var prefab = prefabs[basalt ? 3 : i % 3];
                var (stone, collider) = PlaceCliff(prefab, group, $"{detail} {i + 1}", new Vector3(halfWidth, 8.2f, halfLength), top);
                stone.SetPositionAndRotation(point, Quaternion.LookRotation(forward));

                float closedSide = profile.Offset >= 0f ? 1f : -1f;
                Vector3 checkpoint = stone.TransformPoint(Vector3.up * .08f);
                if (hasHabitat) AddHabitat(prefabs[0], stone, group, checkpoints, halfWidth, closedSide);
                else if (profile.Detail == Feature.Wall) checkpoint = AddBaffle(prefabs[2], stone, halfWidth, closedSide);
                Remember(group, checkpoints, collider, checkpoint);

                if (i > 0 && profile.Detail == Feature.RunUp)
                {
                    Vector3 span = point - previousPoint;
                    var (path, pathFloor) = PlaceCliff(prefab, group, "Walkable rock saddle",
                        new Vector3(.92f, 8.2f, Mathf.Max(.5f, span.magnitude * .5f - .46f)), accentSurface);
                    path.SetPositionAndRotation((previousPoint + point) * .5f - Vector3.up * .02f, Quaternion.LookRotation(span));
                    Remember(group, checkpoints, pathFloor, path.TransformPoint(Vector3.up * .08f));
                }
                previousPoint = point;
            }
            crossing.Configure(start, end, checkpoints.ToArray());
            RecordCliffOverrides(group);
        }

        static void Remember(Transform group, List<FrontierCrossing.Landing> checkpoints, Collider floor, Vector3 point)
        {
            checkpoints.Add(new FrontierCrossing.Landing { surface = floor, checkpoint = group.InverseTransformPoint(point) });
        }

        static Vector3 AddBaffle(GameObject prefab, Transform stone, float halfWidth, float closedSide)
        {
            var (baffle, _) = PlaceCliff(prefab, stone, "Rock wall",
                new Vector3(halfWidth * .62f, 2.28f, .46f), LayeredCliffAssets.Ground("Basalt"));
            baffle.localPosition = new Vector3(closedSide * halfWidth * .56f, 2.14f, .12f);
            baffle.localRotation = Quaternion.Euler(0f, closedSide * 11f, 0f);
            return stone.TransformPoint(new Vector3(-closedSide * halfWidth * .53f, .085f, 0f));
        }

        static void AddHabitat(GameObject prefab, Transform stone, Transform group, List<FrontierCrossing.Landing> checkpoints,
            float halfWidth, float side)
        {
            var (terrace, floor) = PlaceCliff(prefab, stone, "Plains slime habitat", new Vector3(3.08f, 8.2f, 2.45f),
                LayeredCliffAssets.Ground("Grass"));
            terrace.localPosition = new Vector3(side * (halfWidth + 1.68f), -.11f, 0f);
            Remember(group, checkpoints, floor, terrace.TransformPoint(Vector3.up * .085f));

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
            var settings = new SerializedObject(spawner);
            settings.FindProperty("requiredPass").intValue = (int)ZoneType.Grassland;
            settings.FindProperty("habitatHalfHeight").floatValue = .27f;
            settings.FindProperty("surfaceSearchHeight").floatValue = .33f;
            settings.FindProperty("habitatActivationDistance").floatValue = 42f;
            settings.ApplyModifiedPropertiesWithoutUndo();

            AddWildFood(terrace, new Vector3(side * 1.13f, .03f, -.88f), ItemId.Carrot);
            AddWildFood(terrace, new Vector3(side * .44f, .03f, .92f), ItemId.Carrot);
            AddWildFood(terrace, new Vector3(-side * .50f, .03f, -.64f), ItemId.Turnip);
        }

        static void AddWildFood(Transform terrace, Vector3 offset, ItemId item)
        {
            var node = Node(terrace, ItemCatalog.DisplayName(item) + " food point");
            node.localPosition = offset;
            var settings = new SerializedObject(node.gameObject.AddComponent<FieldFoodPoint>());
            settings.FindProperty("food").intValue = (int)item;
            settings.FindProperty("regrowSeconds").floatValue = 90f;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        static void DressCliffs(GameObject[] prefabs, Transform parent, bool basalt)
        {
            var group = ReplaceGroup(parent, "Layered gate cliffs");
            foreach (string label in new[] { "Cliff north", "Cliff south" })
            {
                var cliff = parent.Find(label);
                if (cliff == null || !cliff.TryGetComponent<Renderer>(out var original)) continue;
                float length = cliff.localScale.z;
                int blocks = Mathf.CeilToInt(length / 4.2f);
                float width = length / blocks;
                for (int i = 0; i < blocks; i++)
                {
                    var (stone, collider) = PlaceCliff(prefabs[basalt ? 3 : i % 3], group, label + " " + (i + 1),
                        new Vector3(cliff.localScale.x * 1.1f, cliff.localScale.y, width * .68f), null);
                    stone.localPosition = cliff.localPosition + Vector3.forward * ((i + .5f) * width - length * .5f)
                        + Vector3.up * (cliff.localScale.y * (.5f + .046f * (i % 3 - 1)));
                    stone.localRotation = Quaternion.Euler(0f, 180f * (i % 2), 0f);
                    collider.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
                }
                original.enabled = false;
            }
            RecordCliffOverrides(group);
        }

        static void BakeGate(RegionGate gate)
        {
            var bars = gate.transform.Find("Gate bars");
            if (bars == null)
            {
                bars = Node(gate.transform, "Gate bars");
                PlaceModel("FrontierBars", bars);
                var box = bars.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 1.85f, 0f);
                box.size = new Vector3(6.25f, 3.7f, .44f);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var post = Node(gate.transform, "FrontierPost");
                    post.localPosition = new Vector3(sign * 3.34f, 0f, 0f);
                    PlaceModel("FrontierPost", post);
                    var collider = post.gameObject.AddComponent<BoxCollider>();
                    collider.center = new Vector3(0f, 1.76f, 0f);
                    collider.size = new Vector3(.81f, 3.53f, .85f);
                }
            }
            bars.gameObject.SetActive(true);
            var tuning = new SerializedObject(gate);
            tuning.FindProperty("bars").objectReferenceValue = bars.gameObject;
            tuning.ApplyModifiedPropertiesWithoutUndo();
        }

        static void PlaceModel(string name, Transform parent)
        {
            var model = Resources.Load<GameObject>("WorkshopKit/" + name);
            if (model == null) throw new InvalidOperationException("Missing gate model " + name);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            instance.name = "Mesh components";
        }

        static void BakeMoonstoneCrossing(GameObject[] prefabs, Transform wetland)
        {
            var from = Find(wetland, "Feature_BridgeFrom");
            var to = Find(wetland, "Feature_BridgeTo");
            var model = wetland.Find("Wetland terrain and landmarks");
            if (from == null || to == null || model == null) return;
            var bridge = ReplaceGroup(wetland, "Raised moonstone crossing");
            Material moss = null;
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
                if (renderer.name.StartsWith("Walk_MossFerry_", StringComparison.Ordinal))
                {
                    moss = renderer.sharedMaterial;
                    break;
                }
            float depth = Vector3.Distance(from.position, to.position) * .73f / 7f;
            Quaternion rotation = Quaternion.LookRotation(Flat(to.position - from.position));
            for (int i = 0; i <= 7; i++)
            {
                var (stone, collider) = PlaceCliff(prefabs[i % 3], bridge, "Raised moss stone " + (i + 1),
                    new Vector3(1.51f, .30f, depth), moss);
                if (moss != null) collider.GetComponent<MeshRenderer>().sharedMaterials = new[] { moss, moss };
                stone.SetPositionAndRotation(Vector3.Lerp(from.position, to.position, i / 7f), rotation);
            }
            RecordCliffOverrides(bridge);
            bridge.gameObject.SetActive(false);
        }

        static (Transform Root, MeshCollider Collider) PlaceCliff(GameObject prefab, Transform parent, string name,
            Vector3 scale, Material surface)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            var collider = instance.GetComponentInChildren<MeshCollider>();
            collider.transform.localScale = scale;
            if (surface != null)
            {
                var renderer = collider.GetComponent<MeshRenderer>();
                var materials = renderer.sharedMaterials;
                materials[0] = surface;
                renderer.sharedMaterials = materials;
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            return (instance.transform, collider);
        }

        static void RecordCliffOverrides(Transform group)
        {
            foreach (var floor in group.GetComponentsInChildren<MeshCollider>(true))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(floor.transform.parent);
                PrefabUtility.RecordPrefabInstancePropertyModifications(floor.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(floor.GetComponent<MeshRenderer>());
            }
        }

        static void ReshapePlains(Transform old, Material strata)
        {
            const int sections = 40;
            int stride = sections + 1;
            float halfX = old.localScale.x * .5f, halfZ = old.localScale.z * .5f;
            var vertices = new List<Vector3>(stride * stride);
            var top = new List<int>();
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
                float worldZ = old.localPosition.z + pz;
                float east = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(29f, 12f, worldZ));
                float west = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5f, -15f, worldZ));
                px += edgeX * (u > 0 ? EastMargin * east : -16f * west);
                if (v < 0) pz -= SouthMargin * edgeZ;
                float edge = Mathf.Max(edgeX, edgeZ);
                float height = edge * (.09f * Mathf.Sin(px * .41f + pz * .31f) - .21f * edge);
                vertices.Add(new Vector3(px, height, pz));
                int i = z * stride + x;
                if (x < sections && z < sections)
                    top.AddRange(new[] { i, i + stride, i + stride + 1, i, i + stride + 1, i + 1 });
            }
            var rim = new List<int>(sections * 4);
            for (int i = 0; i < sections; i++) rim.Add(i);
            for (int i = 0; i < sections; i++) rim.Add(i * stride + sections);
            for (int i = sections; i > 0; i--) rim.Add(sections * stride + i);
            for (int i = sections; i > 0; i--) rim.Add(i * stride);
            // Short, uneven facets give the continuous coast the same texture as the freestanding bluffs.
            var cliffs = new List<int>(rim.Count * 3);
            for (int i = 0; i < rim.Count; i++)
            {
                int a = rim[i], b = rim[(i + 1) % rim.Count];
                cliffs.Add(a);
                cliffs.Add(vertices.Count);
                vertices.Add(Vector3.Lerp(vertices[a], vertices[b], .28f + .07f * Mathf.Sin(i * 1.9f)));
                cliffs.Add(vertices.Count);
                vertices.Add(Vector3.Lerp(vertices[a], vertices[b], .67f + .08f * Mathf.Sin(i * 1.6f)));
            }
            var mesh = LayeredCliffAssets.Build("Sculpted plains boundary", vertices, top, cliffs, 6.2f, 4.5f, 0, false, false);
            var land = ReplaceGroup(old.parent, "Sculpted plains");
            land.localPosition = old.localPosition + Vector3.up * (old.localScale.y * .5f);
            LayeredCliffAssets.Attach(land, LayeredCliffAssets.SaveMesh(GroundMesh, mesh), LayeredCliffAssets.Ground("Grass"), strata);
            Disable(old);
        }

        static Vector3 Flat(Vector3 position) => Vector3.ProjectOnPlane(position, Vector3.up);

        static Transform Find(Transform root, string name)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        static Transform ReplaceGroup(Transform parent, string name)
        {
            var previous = parent.Find(name);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            return Node(parent, name);
        }

        static Transform Node(Transform parent, string name)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            return node;
        }

        static void Disable(Transform node)
        {
            if (node != null) node.gameObject.SetActive(false);
        }
    }
}
