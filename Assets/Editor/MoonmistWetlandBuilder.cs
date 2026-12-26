using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    public static class MoonmistWetlandBuilder
    {
        const string Demo = "Assets/00.Main/06.Scene/Demo.unity";
        const string Art = "Assets/00.Main/02.Art/Models/MoonmistWetland/";
        const string Kit = "Assets/00.Main/02.Art/Models/Resources/WorkshopKit/";
        const string Map = "MoonmistWetland";
        const string Root = "Moonmist Wetland";
        static readonly string[] FoodModels = { "LanternLotus", "ReedDuckMeat", "MoonScaleCrucian", "WetlandLotusBed", "ReedDuck", "WetlandFishPond" };

        [MenuItem("Slime Rancher/Bake Moonmist Wetland into Demo")]
        public static void BakeDemo()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene().path == Demo ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(Demo);
            var frontiers = GameObject.Find("SR_Frontiers")?.transform;
            BuildOnFactoryLayout(frontiers, GameObject.Find("SR_Zone_Factory").GetComponent<Zone>());
            FrontierRouteBuilder.Bake(frontiers.parent);
            EditorSceneManager.SaveScene(scene);
        }

        internal static void BuildOnFactoryLayout(Transform frontiers, Zone factoryZone)
        {
            var layout = frontiers?.Find("Factory five-point layout");
            var location = layout?.Find("달안개 습지 예정") ?? layout?.Find("달안개 습지");
            if (location == null) throw new InvalidOperationException("Missing the wetland position in the five-point layout.");
            var factory = factoryZone.GetComponent<BoxCollider>().bounds.center;
            ImportAssets();
            Build(frontiers, location.position, factory);
            location.name = "달안개 습지";
        }

        static void ImportAssets()
        {
            AssetDatabase.Refresh();
            var names = FoodModels.Prepend(Map);
            BlenderModelMaterials.Apply(Art + "Moonmist Palette.json", Art + "Moonmist Palette.mat",
                names.Select(n => Art + n + ".fbx").ToArray());
            var map = AssetDatabase.LoadAssetAtPath<GameObject>(Art + Map + ".fbx");
            var lampMaterials = map.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Distinct()
                .Where(m => m != null && m.name is "Moonmist_Lamp" or "Moonmist_LampPearl");
            foreach (var mat in lampMaterials)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", mat.GetColor("_BaseColor") * 1.2f);
                EditorUtility.SetDirty(mat);
            }
            foreach (var name in FoodModels)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx");
                var root = new GameObject(name);
                try
                {
                    var placement = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                    placement.name = "Model";
                    PrefabUtility.SaveAsPrefabAsset(root, Kit + name + ".prefab");
                }
                finally { Object.DestroyImmediate(root); }
            }

            string waterPath = Art + "Moonmist Water.mat";
            var water = AssetDatabase.LoadAssetAtPath<Material>(waterPath);
            if (water == null)
            {
                var shader = Resources.Load<Shader>("Workshop/WorldWater");
                if (shader == null) throw new InvalidOperationException("Missing the existing water shader.");
                water = new Material(shader);
                AssetDatabase.CreateAsset(water, waterPath);
            }
            water.SetColor("_Tint", new Color(.29f,.57f,.63f));
            water.SetFloat("_Waves", .38f);
            water.SetFloat("_LocalOpacity", .83f);
            EditorUtility.SetDirty(water);
            AssetDatabase.SaveAssets();
        }

        static void Build(Transform frontiers, Vector3 center, Vector3 factory)
        {
            var clean = Node(frontiers, Root + " (baking)", center);
            try
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(Art + Map + ".fbx");
                var model = (GameObject)PrefabUtility.InstantiatePrefab(source, clean);
                model.name = "Wetland terrain and landmarks";
                var markers = model.GetComponentsInChildren<Transform>(true);
                Transform Find(string name) => markers.Single(t => t.name == name);
                var entry = Find("Anchor_Entrance");
                var inside = Find("Anchor_Interior");
                Vector3 flat = Vector3.ProjectOnPlane(inside.position - entry.position, Vector3.up).normalized;
                Vector3 outward = Vector3.ProjectOnPlane(center - factory, Vector3.up).normalized;
                clean.rotation = Quaternion.LookRotation(outward) * Quaternion.Inverse(Quaternion.LookRotation(flat));
                var water = AssetDatabase.LoadAssetAtPath<Material>(Art + "Moonmist Water.mat");
                foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
                {
                    if (OnTerrain(filter.name))
                    {
                        filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                    }
                    if (filter.name.StartsWith("Water_", StringComparison.Ordinal))
                        filter.GetComponent<Renderer>().sharedMaterial = water;
                    else
                        GameObjectUtility.SetStaticEditorFlags(filter.gameObject, StaticEditorFlags.BatchingStatic);
                }
                Physics.SyncTransforms();
                var region = Node(clean, "Wetland region", Find("Anchor_Region").position);
                region.localRotation = Quaternion.identity;
                var zone = region.gameObject.AddComponent<Zone>();
                zone.SetType(ZoneType.Wetland);
                var bounds = region.GetComponent<BoxCollider>();
                bounds.center = Vector3.up * 2.3f;
                bounds.size = new Vector3(100f, 10.4f, 80f);
                bounds.isTrigger = true;
                clean.gameObject.AddComponent<MoonmistAtmosphere>();

                AddApproach(clean, entry.position + outward * .88f, outward, model);
                var fixtures = Node(clean, "Wetland lantern lights", clean.position);
                foreach (var marker in markers.Where(t => t.name.StartsWith("Light_", StringComparison.Ordinal)))
                {
                    var lamp = Node(fixtures, marker.name, marker.position).gameObject.AddComponent<Light>();
                    lamp.type = LightType.Point;
                    lamp.color = new Color(1f,.72f,.43f);
                    lamp.range = marker.name is "Light_Reed" or "Light_Stone" or "Light_Moss" ? 7f : 4.5f;
                    lamp.intensity = marker.name is "Light_Reed" or "Light_Stone" or "Light_Moss" ? 2.3f : 1.4f;
                    lamp.shadows = LightShadows.None;
                }
                AddRails(clean, markers, outward);
                AddTreeColliders(clean, markers);
                AddHabitats(clean, model.transform, markers);
                var prior = frontiers.Find(Root);
                if (prior != null) Object.DestroyImmediate(prior.gameObject);
                clean.position += Vector3.back * FrontierRouteBuilder.SouthMargin;
                clean.name = Root;
            }
            catch
            {
                Object.DestroyImmediate(clean.gameObject);
                throw;
            }
        }

        static bool OnTerrain(string name) => name.StartsWith("Land_", StringComparison.Ordinal) ||
            name.StartsWith("Walk_", StringComparison.Ordinal);

        static void AddApproach(Transform root, Vector3 end, Vector3 forward, GameObject model)
        {
            var ground = root.parent.parent.Find("SR_Ground").GetComponent<BoxCollider>();
            Vector3 edge = ground.transform.TransformPoint(ground.center + new Vector3(0f, ground.size.y * .5f, -ground.size.z * .5f));
            Vector3 start = new Vector3(28f, edge.y - .035f, edge.z + 1.85f);
            var approach = Node(root, "Wetland approach boardwalk", start);
            approach.rotation = Quaternion.identity;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const int rows = 68;
            const float half = 2.63f;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows;
                Vector3 p = Vector3.Lerp(start, end, t) + side * (Mathf.Sin(2f * Mathf.PI * t) * Mathf.Sin(Mathf.PI * t) * 5.4f);
                p.y = Mathf.Lerp(start.y, end.y, Mathf.SmoothStep(0f,1f,t));
                if (i == rows / 3)
                {
                    var gate = Node(root, "Moonmist Wetland pass gate", p);
                    gate.rotation = Quaternion.LookRotation(forward);
                    gate.gameObject.AddComponent<RegionGate>().destination = ZoneType.Wetland;
                }
                foreach (var point in new[] {p-side*half,p+side*half,p+side*half-Vector3.up*.27f,p-side*half-Vector3.up*.27f})
                    vertices.Add(approach.InverseTransformPoint(point));
                if (i == 0) continue;
                for (int face = 0; face < 4; face++)
                {
                    int a = (i-1)*4+face, b = (i-1)*4+(face+1)%4, c = b+4, d = a+4;
                    triangles.AddRange(new[]{a,d,c,a,c,b});
                }
            }
            triangles.AddRange(new[] {0,1,2,0,2,3,rows*4,rows*4+3,rows*4+2,rows*4,rows*4+2,rows*4+1});
            var mesh = new Mesh { name = "Moonmist Approach" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string path = Art + "Moonmist Approach.asset";
            var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (stored != null)
            {
                EditorUtility.CopySerialized(mesh, stored);
                Object.DestroyImmediate(mesh);
                mesh = stored;
            }
            else AssetDatabase.CreateAsset(mesh, path);
            approach.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = approach.gameObject.AddComponent<MeshRenderer>();
            var wood = model.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).FirstOrDefault(m=>m!=null && m.name=="Moonmist_Deck");
            renderer.sharedMaterial = wood ?? AssetDatabase.LoadAssetAtPath<Material>(Art + "Moonmist Palette.mat");
            approach.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        static void AddRails(Transform root, Transform[] markers, Vector3 forward)
        {
            var rails = Node(root, "Boardwalk rail collisions", root.position);
            foreach (var a in markers.Where(t => t.name.StartsWith("Rail_", StringComparison.Ordinal) && t.name.EndsWith("_A", StringComparison.Ordinal)))
            {
                var b = markers.First(t => t.name == a.name[..^1] + "B");
                Vector3 direction = b.position - a.position;
                var rail = Node(rails, a.name[..^2], (a.position + b.position) * .5f);
                rail.rotation = Quaternion.LookRotation(direction.sqrMagnitude > .0001f ? direction : forward);
                rail.gameObject.AddComponent<BoxCollider>().size = new Vector3(.105f,.72f,direction.magnitude);
            }
        }

        static void AddTreeColliders(Transform root, Transform[] markers)
        {
            var trunks = Node(root, "Wetland cypress collisions", root.position);
            float markerScale = markers.Single(t => t.name == "Anchor_Region").lossyScale.y;
            foreach (var marker in markers.Where(t => t.name.StartsWith("Trunk_", StringComparison.Ordinal)))
            {
                float scale = marker.lossyScale.y / markerScale;
                var body = Node(trunks, marker.name, marker.position).gameObject.AddComponent<CapsuleCollider>();
                body.height = 2.4f * scale;
                body.radius = .34f * scale;
            }
        }

        internal static SlimeKind[] SpeciesForHabitat(string name) => name switch
        {
            "E1_OuterDeck" => new[] { SlimeKind.FireflyDust, SlimeKind.SignalLeaf },
            "E2_ReedIsland" => new[] { SlimeKind.MoonHollow, SlimeKind.KnotPennant },
            "E3_Station" => new[] { SlimeKind.ClayReturn, SlimeKind.PaperParcel },
            "E3_PondShelf" => new[] { SlimeKind.ClayReturn },
            "E4_MossShoal" => new[] { SlimeKind.MoonHollow, SlimeKind.BuoyPack },
            "E4_MossCrown" => new[] { SlimeKind.SignalLeaf, SlimeKind.BuoyPack },
            _ => new[] { SlimeKind.MoonHollow, SlimeKind.FireflyDust }
        };

        static void AddHabitats(Transform root, Transform model, Transform[] markers)
        {
            var habitats = Node(root, "Wetland habitats", root.position);
            var nodes = new Dictionary<string, Transform>();
            foreach (var marker in markers.Where(t => t.name.StartsWith("Habitat_", StringComparison.Ordinal)))
            {
                var key = marker.name["Habitat_".Length..];
                var habitat = Node(habitats, key, SurfacePoint(model, marker.position));
                habitat.localRotation = Quaternion.identity;
                nodes.Add(key, habitat);
                var half = key switch
                {
                    "E1_OuterDeck" => new Vector2(2.2f,.90f),
                    "E2_ReedIsland" => new Vector2(4.0f,3.5f),
                    "E3_Station" => new Vector2(2.25f,1.55f),
                    "E3_PondShelf" => new Vector2(3.65f,2.8f),
                    "E4_MossShoal" => new Vector2(2.65f,2.6f),
                    "E4_MossCrown" => new Vector2(2.6f,2.3f),
                    _ => new Vector2(2.9f,2.45f)
                };
                var area = habitat.gameObject.AddComponent<SpawnArea>();
                area.halfSize = new Vector3(half.x,.25f,half.y);
                var spawn = habitat.gameObject.AddComponent<SlimeSpawner>();
                spawn.species = SpeciesForHabitat(key);
                spawn.area = area;
                spawn.initialCount = 2;
                spawn.maxCount = 4;
                spawn.interval = 14f;
                var settings = new SerializedObject(spawn);
                settings.FindProperty("requiredPass").intValue = (int)ZoneType.Wetland;
                settings.FindProperty("surfaceSearchHeight").floatValue = .47f;
                settings.FindProperty("habitatHalfHeight").floatValue = .48f;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }

            var ponds = new Dictionary<string, FieldFoodPoint>();
            foreach (var marker in markers.Where(t => t.name.StartsWith("Food_", StringComparison.Ordinal)).OrderBy(t => t.name))
            {
                var parts = marker.name.Split('_', 4);
                var habitat = nodes[parts[3]];
                Vector3 seat = parts[2] == "Fish" ? marker.position : SurfacePoint(model, marker.position);
                var point = Node(habitat, marker.name, seat).gameObject.AddComponent<FieldFoodPoint>();
                point.transform.localRotation = Quaternion.identity;
                var settings = new SerializedObject(point);
                ItemId item = parts[2] switch
                {
                    "Fish" => ItemId.MoonScaleCrucian,
                    "Duck" => ItemId.ReedDuckMeat,
                    _ => ItemId.LanternLotus
                };
                settings.FindProperty("food").intValue = (int)item;
                settings.FindProperty("regrowSeconds").floatValue = 90f;
                if (item == ItemId.MoonScaleCrucian)
                {
                    if (ponds.TryGetValue(parts[3], out var pond)) settings.FindProperty("sharedPond").objectReferenceValue = pond;
                    else ponds.Add(parts[3],point);
                }
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static Vector3 SurfacePoint(Transform model, Vector3 position)
        {
            var hits = Physics.RaycastAll(position + Vector3.up * .50f, Vector3.down, 1.14f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits.OrderBy(h => Mathf.Abs(h.point.y-position.y)))
                if (hit.transform.IsChildOf(model) && OnTerrain(hit.transform.name) && hit.normal.y >= .55f)
                    return hit.point;
            return position;
        }

        static Transform Node(Transform owner, string name, Vector3 point)
        {
            var transform = new GameObject(name).transform;
            transform.SetParent(owner, false);
            transform.position = point;
            return transform;
        }
    }
}
