using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    public static class EcholimeCavernBuilder
    {
        const string Art = "Assets/00.Main/02.Art/Models/EcholimeCavern/";
        const string RootName = "Echolime Cavern";
        const string LayoutName = "Factory five-point layout";
        const float Radius = 146f;
        const int CaveSpoke = 3;
        static readonly string[] Spokes = { "조개물길 해안", "잔불유리 협곡", "달안개 습지 예정", "울림석회 동굴", "이슬바람 초지" };

        [MenuItem("Slime Rancher/Bake Echolime Cavern into Demo")]
        public static void BakeDemo()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene("Assets/00.Main/06.Scene/Demo.unity");
            var frontiers = GameObject.Find("SR_Frontiers").transform;
            Build(frontiers, GameObject.Find("SR_Zone_Factory").GetComponent<Zone>());
            FrontierRouteBuilder.Bake(frontiers.parent);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("Slime Rancher/Bake Echolime Food into Demo")]
        public static void BakeFood()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EcholimeFoodAssets.Generate();
            var scene = EditorSceneManager.OpenScene("Assets/00.Main/06.Scene/Demo.unity");
            var cavern = GameObject.Find("SR_Frontiers").transform.Find(RootName);
            if (cavern == null) throw new InvalidOperationException("Bake the Echolime cavern before placing its food.");
            var habitats = cavern.Find("Cave habitats");
            if (habitats == null) throw new InvalidOperationException("The cave has no baked habitats.");
            var markers = cavern.GetComponentsInChildren<Transform>(true).Where(t =>
                t.name.StartsWith("Food_", StringComparison.Ordinal) && !t.IsChildOf(habitats));
            AddFood(cavern, habitats, markers.ToArray());
            EditorSceneManager.SaveScene(scene);
        }

        static Vector3 Bearing(int point) => Quaternion.Euler(0f, 14f + 72f * point, 0f) * Vector3.forward;

        internal static void Build(Transform frontiers, Zone factory)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "EcholimeCavern.fbx");
            if (model == null) throw new InvalidOperationException("Missing Echolime cavern FBX.");
            var palette = AssetDatabase.LoadAllAssetsAtPath(Art + "Echolime Palette.mat").OfType<Material>()
                .ToDictionary(material => material.name);
            var floorMaterial = palette["Echolime_LowerFloor"];
            var cliffMaterial = palette["Echolime_Flint"];
            Clear(frontiers, LayoutName);
            Clear(frontiers, RootName);
            Vector3 center = factory.transform.TransformPoint(factory.GetComponent<BoxCollider>().center);
            center.y = 0f;
            var layout = Node(frontiers, LayoutName, center);
            for (int i = 0; i < Spokes.Length; i++) Node(layout, Spokes[i], center + Bearing(i) * Radius);

            Vector3 heading = Bearing(CaveSpoke);
            var cavern = Node(frontiers, RootName, center + heading * Radius);
            cavern.rotation = Quaternion.LookRotation(-heading);
            var asset = (GameObject)PrefabUtility.InstantiatePrefab(model, cavern);
            var terrain = asset.GetComponentsInChildren<MeshFilter>()
                .Where(m => m.name.StartsWith("Terrain_", StringComparison.Ordinal)).ToArray();
            foreach (var filter in terrain) AddCollider(filter);
            foreach (var leaf in asset.GetComponentsInChildren<MeshFilter>().Where(m =>
                         m.name.StartsWith("Gate_WhiteVein_Leaf", StringComparison.Ordinal))) AddCollider(leaf);
            foreach (var renderer in asset.GetComponentsInChildren<MeshRenderer>())
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic);

            var markers = asset.GetComponentsInChildren<Transform>();
            var entrance = markers.Single(t => t.name == "Entry_AbandonedHaulway");
            var start = new Vector3(center.x - 37.5f, -.08f, center.z - 10f);
            AddHaulway(cavern, start, entrance.position + heading * .72f - Vector3.up * .045f,
                heading, floorMaterial, cliffMaterial);
            AddExterior(cavern, cavern.InverseTransformPoint(entrance.position), palette);
            AddRegion(cavern, terrain);
            AddHabitats(cavern, markers);
            AddLighting(cavern);
            cavern.position += Vector3.left * FrontierRouteBuilder.WestMargin;
        }

        static void AddCollider(MeshFilter filter) => filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;

        static void AddRegion(Transform cavern, MeshFilter[] terrain)
        {
            var bounds = new Bounds(cavern.InverseTransformPoint(terrain[0].transform.position), Vector3.zero);
            foreach (var filter in terrain)
            {
                var meshBounds = filter.sharedMesh.bounds;
                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = meshBounds.center + Vector3.Scale(meshBounds.extents, new Vector3(x,y,z));
                    bounds.Encapsulate(cavern.InverseTransformPoint(filter.transform.TransformPoint(corner)));
                }
            }
            var region = Node(cavern, "Cavern region", cavern.position);
            region.rotation = cavern.rotation;
            var zone = region.gameObject.AddComponent<Zone>();
            var trigger = region.GetComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = bounds.center;
            trigger.size = bounds.size;
            zone.SetType(ZoneType.Echolime);
        }

        static void AddHabitats(Transform cavern, Transform[] markers)
        {
            var habitats = Node(cavern, "Cave habitats", cavern.position);
            foreach (var marker in markers.Where(t => t.name.StartsWith("Habitat_", StringComparison.Ordinal)))
            {
                var habitat = Node(habitats, marker.name.Substring("Habitat_".Length), marker.position);
                habitat.rotation = cavern.rotation;
            }

            EcholimeHabitats.Configure(habitats);
            AddFood(cavern, habitats, markers.Where(t => t.name.StartsWith("Food_", StringComparison.Ordinal)));
        }

        static void AddFood(Transform cavern, Transform habitats, IEnumerable<Transform> markers)
        {
            var placed = habitats.GetComponentsInChildren<FieldFoodPoint>(true).ToDictionary(p => p.name);
            FieldFoodPoint pond = null;
            foreach (var marker in markers.OrderBy(t => t.name, StringComparer.Ordinal))
            {
                string[] parts = marker.name.Split('_');
                string habitatName = string.Join("_", parts, 1, parts.Length - 3);
                Transform owner = habitats.Find(habitatName);
                if (owner == null) throw new InvalidOperationException("Missing habitat for " + marker.name);
                var food = parts.Last() switch
                {
                    "EchoBerry" => ItemId.EchoBerry,
                    "GlassLoach" => ItemId.GlassLoach,
                    "WhiteVeinMushroom" => ItemId.WhiteVeinMushroom,
                    _ => throw new InvalidOperationException("Unexpected cave food marker " + marker.name)
                };
                if (!placed.TryGetValue(marker.name, out var pickup))
                    pickup = Node(owner, marker.name, marker.position).gameObject.AddComponent<FieldFoodPoint>();
                else if (pickup.transform.parent != owner)
                    pickup.transform.SetParent(owner, true);
                Vector3 position = food == ItemId.GlassLoach
                    ? cavern.TransformPoint(new Vector3(29.90f, -2.65f, -.47f))
                    : marker.position;
                pickup.transform.SetPositionAndRotation(position, cavern.rotation);
                if (pickup.transform.Find("Wall vine") is Transform oldVine) Object.DestroyImmediate(oldVine.gameObject);

                var tuning = new SerializedObject(pickup);
                tuning.FindProperty("food").intValue = (int)food;
                tuning.FindProperty("regrowSeconds").floatValue = 90f;
                tuning.FindProperty("sharedPond").objectReferenceValue = food == ItemId.GlassLoach ? pond : null;
                if (food == ItemId.GlassLoach && pond == null) pond = pickup;
                tuning.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void AddLighting(Transform cavern)
        {
            var fixtures = Node(cavern, "Cave lighting", cavern.position);
            (Vector3 Blender, Color Color, float Range, float Power)[] lights =
            {
                (new(0,-31.6f,3.6f),new(1,.78f,.55f),11f,3f), (new(5.9f,-21.9f,2.6f),new(1,.70f,.45f),9f,2.8f),
                (new(-8.3f,-12.8f,2.1f),new(.46f,.87f,1),6f,2.7f), (new(21,-20,3.9f),new(.78f,.65f,1),12f,2.6f),
                (new(22,2.8f,6.4f),new(.74f,.58f,1),14f,3.5f), (new(32,3,6.3f),new(1,.83f,.67f),11f,3.3f),
                (new(-22,-26,0),new(.57f,.83f,1),11f,2.4f), (new(-25,-13,-.2f),new(.59f,.83f,1),10f,2.5f),
                (new(-30,2.1f,-.43f),new(.36f,.84f,1),12f,3.8f), (new(-20.4f,4.5f,.28f),new(1,.70f,.47f),11f,2.8f),
                (new(-23,16,1.3f),new(.62f,.86f,1),12f,2.4f), (new(22,18.4f,3.1f),new(.73f,.71f,1),12f,2.9f),
                (new(-7,22.4f,4.4f),new(1,.71f,.45f),14f,4.1f), (new(7.2f,19.8f,4.35f),new(.63f,.77f,1),13f,3.4f),
                (new(10,32.5f,2.5f),new(.84f,.81f,1),9f,2.7f), (new(22.4f,34.7f,3.6f),new(1,.79f,.58f),11f,3.5f),
                (new(34.9f,35.6f,4.1f),new(1,.88f,.70f),10f,4f), (new(27,24.2f,2.24f),new(.69f,.73f,1),10f,2.5f)
            };
            foreach (var (position, color, range, power) in lights)
            {
                var local = new Vector3(-position.x, position.z, -position.y);
                var light = Node(fixtures, "Cavern bounce", cavern.TransformPoint(local)).gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = range;
                light.color = color;
                light.intensity = power;
            }
        }

        static void AddHaulway(Transform cavern, Vector3 start, Vector3 end, Vector3 forward, Material floor, Material stone)
        {
            Vector3 lateral = Vector3.Cross(Vector3.up, forward);
            var vertices = new List<Vector3>();
            var top = new List<int>();
            var walls = new List<int>();
            const int rows = 23;
            for (int i = 0; i < rows; i++)
            {
                float t = i / (rows - 1f);
                Vector3 center = Vector3.Lerp(start, end, t) + lateral * (Mathf.Sin(t * Mathf.PI * 2f) * Mathf.Sin(t * Mathf.PI) * 2.1f);
                float crest = Mathf.Sin(t * Mathf.PI);
                center.y += crest * crest * .63f;
                float width = Mathf.Lerp(3.65f, 2.32f, Mathf.SmoothStep(0, 1, t));
                float rim = i == 0 || i == rows - 1 ? 0f : Mathf.Sin(i * 2.8f) * .29f;
                var left = center - lateral * width;
                var right = center + lateral * width;
                foreach (var point in new[] { left, right, right + lateral * rim - Vector3.up * 5.4f,
                             left - lateral * rim - Vector3.up * 5.4f }) vertices.Add(cavern.InverseTransformPoint(point));
                if (i == 0) continue;
                int a = (i - 1) * 4;
                for (int side = 0; side < 4; side++)
                {
                    int next = (side + 1) % 4;
                    Quad(side == 0 ? top : walls, a + side, a + side + 4, a + next + 4, a + next);
                }
            }
            Quad(walls, 0, 1, 2, 3);
            int endFace = (rows - 1) * 4;
            Quad(walls, endFace + 3, endFace + 2, endFace + 1, endFace);
            var mesh = new Mesh { name = "Echolime Haulway", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(top, 0);
            mesh.SetTriangles(walls, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AddMesh(cavern, "Southwest haulway", "Echolime Haulway.asset", mesh, new[] { floor, stone });
        }

        static void AddExterior(Transform cavern, Vector3 entrance, Dictionary<string, Material> palette)
        {
            var vertices = new List<Vector3>();
            var faces = new[] { new List<int>(), new List<int>(), new List<int>() };
            AddRock(new Vector3(-.7f,-14f,-.8f), 47.5f, 47.5f, 10.45f, .19f, .82f);
            AddRock(entrance + new Vector3(-6.15f,-3f,1.72f), 3.65f, 4.8f, 8.9f, .14f, .53f);
            AddRock(entrance + new Vector3(6.15f,-3f,1.06f), 3.55f, 4.55f, 8.2f, -.22f, .47f);
            AddRock(entrance + new Vector3(-10.55f,-5.8f,1.4f), 3.65f, 3.4f, 8.25f, .33f, .62f);
            AddRock(entrance + new Vector3(10.2f,-5.8f,.1f), 4.15f, 4.2f, 9.15f, -.31f, .66f);
            var mesh = new Mesh { name = "Echolime Exterior Rock", subMeshCount = 3 };
            mesh.SetVertices(vertices);
            for (int i = 0; i < faces.Length; i++) mesh.SetTriangles(faces[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AddMesh(cavern, "Limestone bedrock and entrance cliffs", "Echolime Exterior Rock.asset", mesh,
                new[] { palette["Echolime_Shale"], palette["Echolime_Flint"], palette["Echolime_Chalk"] });

            void AddRock(Vector3 root, float rx, float rz, float height, float phase, float taper)
            {
                const int sides = 12;
                int start = vertices.Count;
                float[] levels = { 0f, .35f, .70f, 1f };
                float[] widths = { .97f, 1f, Mathf.Lerp(1f, taper, .34f), taper };
                for (int band = 0; band < levels.Length; band++)
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * Mathf.PI * 2f / sides + phase;
                    float irregular = 1f + .071f * Mathf.Sin(i * 2.2f + band * .82f);
                    float stretch = widths[band] * irregular;
                    float jagged = (band == 0 ? 0f : Mathf.Cos(i * 2.38f + phase) * Mathf.Min(.65f, height * .075f));
                    vertices.Add(root + new Vector3(Mathf.Cos(angle)*rx*stretch, levels[band]*height+jagged,
                        Mathf.Sin(angle)*rz*stretch));
                }
                for (int band = 0; band < 3; band++)
                for (int i = 0; i < sides; i++)
                {
                    int a = start + band * sides + i;
                    int b = start + band * sides + (i + 1) % sides;
                    Quad(faces[(band + (i % 4 == 0 ? 1 : 0)) % 3], a, a+sides, b+sides, b);
                }
                int crown = start + sides*3;
                for (int i = 1; i < sides - 1; i++)
                {
                    faces[0].AddRange(new[] { start, start+i, start+i+1 });
                    faces[2].AddRange(new[] { crown, crown+i+1, crown+i });
                }
            }
        }

        static void AddMesh(Transform parent, string name, string file, Mesh mesh, Material[] materials)
        {
            string path = Art + file;
            var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (stored == null)
            {
                stored = mesh;
                AssetDatabase.CreateAsset(stored, path);
            }
            else
            {
                EditorUtility.CopySerialized(mesh, stored);
                Object.DestroyImmediate(mesh);
                AssetDatabase.SaveAssetIfDirty(stored);
            }
            var part = Node(parent, name, parent.position);
            part.rotation = parent.rotation;
            var filter = part.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = stored;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = materials;
            AddCollider(filter);
        }

        static void Quad(List<int> indices, int a, int b, int c, int d)
        {
            indices.AddRange(new[] { a, b, c, a, c, d });
        }

        static void Clear(Transform parent, string name)
        {
            var previous = parent.Find(name);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
        }

        static Transform Node(Transform parent, string name, Vector3 world)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.position = world;
            return node;
        }
    }
}
