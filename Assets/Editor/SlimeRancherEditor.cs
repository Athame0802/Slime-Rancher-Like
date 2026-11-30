using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace SlimeRancher.EditorTools
{
    public static class SlimeRancherEditor
    {
        const string RootPrefix = "SR_";

        [MenuItem("Tools/Slime Rancher/Build Test Map")]
        public static void BuildTestMap()
        {
            var scene = EditorSceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
                if (root.name.StartsWith(RootPrefix)) Object.DestroyImmediate(root);
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (camera.CompareTag("MainCamera")) Object.DestroyImmediate(camera.gameObject);

            var ranch = new GameObject("SR_Rancher").transform;
            var light = new GameObject("SR_Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 2.15f;
            light.color = new Color(1f, 0.85f, 0.84f);
            light.transform.rotation = Quaternion.Euler(17f, 26f, 0f);
            light.shadows = LightShadows.Soft;
            RenderSettings.sun = light;
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/Ranch Sky.mat");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.57f, 0.75f, 0.91f);
            RenderSettings.ambientEquatorColor = new Color(0.60f, 0.64f, 0.81f);
            RenderSettings.ambientGroundColor = new Color(0.45f, 0.35f, 0.49f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 22f;
            RenderSettings.fogEndDistance = 108f;
            RenderSettings.fogColor = new Color(0.83f, 0.77f, 0.88f);
            var atmosphere = light.gameObject.AddComponent<Volume>();
            atmosphere.isGlobal = true;
            atmosphere.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/Ranch Daylight.asset");

            FieldVisuals.Ground(ranch, "SR_Ground", new Vector3(0f, -0.5f, -8f), new Vector3(90f, 1f, 90f), "Grass");
            MakeZone(ranch, ZoneType.Grassland, new Vector3(0f, 2f, 2f), new Vector3(44f, 4f, 50f));
            MakeSlimeArea(ranch, new Vector3(0f, 0f, 9f), new Vector3(18f, 0f, 16f), ZoneType.Grassland,
                new[] { SlimeKind.Clear, SlimeKind.Rock, SlimeKind.Clear, SlimeKind.Water, SlimeKind.Fire }, 18, 9);
            var carrots = Node(ranch, "SR_CarrotFactory", new Vector3(2f, 0f, 12f));
            var foodArea = carrots.AddComponent<SpawnArea>();
            foodArea.halfSize = new Vector3(10f, 0f, 10f);
            carrots.AddComponent<CarrotFactory>().area = foodArea;
            for (int i = 0; i < 5; i++) CarrotItem.Create(foodArea.RandomSurfacePoint()).transform.SetParent(ranch, true);
            BuildFactory(Node(ranch, "SR_Factory", Vector3.zero).transform);
            BuildFrontiers(ranch);
            BuildPlayer(ranch);
            new GameObject("SR_GameManager").AddComponent<GameManager>();
            EditorSceneManager.MarkSceneDirty(scene);
        }

        internal static void BuildFactory(Transform factory)
        {
            const float width = 43f, depth = 37f, center = -33.8f;
            WorkshopVisuals.BuildYard(factory, width, depth, center, 12.8f);
            MakeZone(factory, ZoneType.Factory, new Vector3(0f, 2.25f, center), new Vector3(width, 4.5f, depth));
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3; col++)
                {
                    Vector3 point = new Vector3((col - 1) * 13.1f, 0.068f, center + (1 - row) * 10.8f);
                    if (row == 0 && col == 0)
                    {
                        Node(factory, "Starter Magic Farm", point).AddComponent<WorkStation>().Configure(StationKind.Farm);
                        continue;
                    }
                    if (row == 0 && col == 2)
                    {
                        var shop = (GameObject)PrefabUtility.InstantiatePrefab(Shop.Prefab.gameObject, factory);
                        shop.name = "Starter Shop";
                        shop.transform.localPosition = point;
                        continue;
                    }
                    Node(factory, "Build Plot " + (row * 3 + col), point).AddComponent<BuildSite>();
                }
        }

        static void BuildFrontiers(Transform root)
        {
            var fronts = Node(root, "SR_Frontiers", Vector3.zero).transform;
            Region(fronts, -1, ZoneType.Beach, new Color(0.82f, 0.71f, 0.49f),
                new Color(0.26f, 0.62f, 0.70f), new[] { SlimeKind.Water, SlimeKind.Clear });
            Region(fronts, 1, ZoneType.Ember, new Color(0.53f, 0.26f, 0.21f),
                new Color(0.91f, 0.35f, 0.13f), new[] { SlimeKind.Fire, SlimeKind.Rock });
        }

        static void Region(Transform root, int side, ZoneType type, Color floor, Color accent, SlimeKind[] species)
        {
            var parent = Node(root, type.ToString(), Vector3.zero).transform;
            FieldVisuals.Ground(parent, "Frontier terrain", new Vector3(side * 58.75f, -0.5f, 6f), new Vector3(27.5f, 1f, 29f),
                type == ZoneType.Beach ? "Sand" : "Basalt");
            Solid(parent, "Cliff north", new Vector3(side * 44.5f, 2f, 23f), new Vector3(1.1f, 4f, 27.8f), floor);
            Solid(parent, "Cliff south", new Vector3(side * 44.5f, 2f, -24.65f), new Vector3(1.1f, 4f, 54.7f), floor);
            var gate = Node(parent, "Pass Gate", new Vector3(side * 44.5f, 0f, 6f));
            gate.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            gate.AddComponent<RegionGate>().destination = type;
            MakeZone(parent, type, new Vector3(side * 59f, 2.7f, 6f), new Vector3(28.8f, 5.4f, 29f));
            MakeSlimeArea(parent, new Vector3(side * 58.5f, 0f, 6f), new Vector3(9.8f, 0f, 10.4f),
                type, species, 10, 4);

            if (type == ZoneType.Beach)
            {
                FieldVisuals.Primitive("Sea", PrimitiveType.Cube, parent, new Vector3(8f, 0.28f, 37f),
                    new Vector3(side * 75.9f, -0.36f, 6f), accent);
                for (int i = 0; i < 7; i++)
                {
                    float z = -7f + i * 4.1f;
                    FieldVisuals.Primitive("Surf", PrimitiveType.Cube, parent, new Vector3(0.23f, 0.02f, 2.3f),
                        new Vector3(side * 72.2f, -0.21f, z), Color.white, new Vector3(0f, i * 14f, 0f));
                    FieldVisuals.Primitive("Shell", PrimitiveType.Sphere, parent, new Vector3(0.56f, 0.26f, 0.37f),
                        new Vector3(side * (61f + 1.8f * (i % 4)), 0.04f, z), new Color(0.98f, 0.78f, 0.68f));
                }
            }
            else
            {
                for (int i = 0; i < 5; i++)
                {
                    var spot = Node(parent, "Heat Vent", new Vector3(54f + i * 3.5f, 0f, -5.8f + (i % 3) * 8.1f));
                    spot.AddComponent<HeatVent>();
                    FieldVisuals.Primitive("Lava pool", PrimitiveType.Cylinder, spot.transform, new Vector3(3.7f, 0.04f, 3.7f),
                        new Vector3(0f, 0.02f, 0f), accent);
                    FieldVisuals.Primitive("Vent glow", PrimitiveType.Cylinder, spot.transform, new Vector3(1.8f, 0.03f, 1.8f),
                        new Vector3(0f, 0.055f, 0f), new Color(1f, 0.67f, 0.18f));
                }
            }
            for (int i = 0; i < 9; i++)
            {
                var stone = type == ZoneType.Ember ? new Color(0.27f, 0.21f, 0.23f) : new Color(0.63f, 0.57f, 0.46f);
                FieldVisuals.Primitive("Weathered stone", PrimitiveType.Sphere, parent, new Vector3(1.6f, 0.86f + i % 3, 1.5f),
                    new Vector3(side * (50f + (i % 5) * 4.2f), 0.27f, i < 5 ? 18.7f : -6.7f), stone, Vector3.zero, true);
            }
        }

        static GameObject Node(Transform parent, string name, Vector3 position)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            node.transform.position = position;
            return node;
        }

        static void Solid(Transform parent, string name, Vector3 position, Vector3 size, Color color) =>
            FieldVisuals.Primitive(name, PrimitiveType.Cube, parent, size, position, color, Vector3.zero, true);

        static void MakeZone(Transform parent, ZoneType zone, Vector3 center, Vector3 size)
        {
            var node = Node(parent, "SR_Zone_" + zone, center);
            var box = node.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            node.AddComponent<Zone>().SetType(zone);
        }

        static void MakeSlimeArea(Transform parent, Vector3 center, Vector3 extent, ZoneType gate,
            SlimeKind[] species, int maximum, int initial)
        {
            var node = Node(parent, "Habitat " + gate, center);
            var area = node.AddComponent<SpawnArea>();
            area.halfSize = extent;
            var spawner = node.AddComponent<SlimeSpawner>();
            spawner.area = area;
            spawner.maxCount = maximum;
            spawner.initialCount = initial;
            spawner.species = species;
            var serialized = new SerializedObject(spawner);
            serialized.FindProperty("requiredPass").enumValueIndex = (int)gate;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildPlayer(Transform root)
        {
            var player = Node(root, "SR_Player", new Vector3(0f, 1f, 14f));
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var motor = player.AddComponent<CharacterController>();
            motor.height = 1.8f;
            motor.radius = 0.4f;
            motor.skinWidth = 0.05f;
            motor.stepOffset = 0.43f;
            player.AddComponent<PlayerController>();
            player.AddComponent<HudController>();
            player.tag = "Player";
        }
    }
}

