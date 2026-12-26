using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    public static class EmberglassCanyonBuilder
    {
        const string Art = "Assets/00.Main/02.Art/Models/EmberglassCanyon/";
        const string Model = Art + "EmberglassCanyon.fbx";
        const string Palette = Art + "Emberglass Palette.mat";
        const string Demo = "Assets/00.Main/06.Scene/Demo.unity";
        const string CanyonName = "Emberglass Canyon";
        static readonly Vector3 GatePosition = new(44.5f, 0f, 6f);
        static readonly Vector3 Origin = GatePosition + Vector3.right * .9f;

        // The five planar habitat interiors alone participate in wild spawning.
        static readonly (string Tag, string Name, float Width, float Depth, int Capacity, SlimeKind[] Species)[] Habitats =
        {
            ("C1", "검은 모래 입구", 5.8f, 4.9f, 5, new[] { SlimeKind.MoltenThermometer, SlimeKind.AshInsulator }),
            ("C2", "붉은 돌다리 분지", 5.45f, 4.2f, 5, new[] { SlimeKind.ChimneyFlute, SlimeKind.FurnaceSpatula }),
            ("C3", "유리 선반", 7f, 3.65f, 6, new[] { SlimeKind.AshInsulator, SlimeKind.GlassFilm, SlimeKind.CoinBox }),
            ("C4", "끝 전망대", 5.1f, 4.05f, 5, new[] { SlimeKind.FurnaceSpatula, SlimeKind.ScaleBelly }),
            ("C5", "냉각굴", 3.95f, 3.65f, 4, new[] { SlimeKind.AshInsulator, SlimeKind.GlassFilm }),
        };

        [MenuItem("Slime Rancher/Bake Emberglass Canyon into Demo")]
        public static void BakeDemo()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(Demo);
            var ember = GameObject.Find("SR_Frontiers")?.transform.Find("Ember");
            if (ember == null) throw new InvalidOperationException("The Ember frontier is missing from Demo.");
            var canyon = ember.Find(CanyonName);
            if (canyon == null) Build(ember);
            else
            {
                ApplyMaterials();
                ReplaceLegacyRegion(ember);
                canyon.position = ember.TransformPoint(Origin);
            }
            FrontierRouteBuilder.Bake(ember.parent.parent);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("Slime Rancher/Bake Emberglass Encounters into Demo")]
        public static void BakeEncounters()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(Demo);
            var canyon = GameObject.Find("SR_Frontiers")?.transform.Find("Ember/" + CanyonName);
            if (canyon == null) throw new InvalidOperationException("The canyon geometry must be baked first.");
            foreach (var (tag, name, _, _, _, species) in Habitats)
            {
                var habitat = canyon.Find("Slime habitats/" + tag + " " + name);
                var spawner = habitat.GetComponent<SlimeSpawner>();
                spawner.species = species;
                EditorUtility.SetDirty(spawner);
                foreach (var food in habitat.GetComponentsInChildren<FieldFoodPoint>())
                    ConfigureFood(food, FoodFor(tag, food.name is "조개갓버섯" or "불씨갓버섯" or "돌등메추리고기"));
            }
            EmberglassEncounterBuilder.Install(canyon);
            EditorSceneManager.SaveScene(scene);
        }

        internal static void Build(Transform ember)
        {
            ember.localPosition = Vector3.right * FrontierRouteBuilder.EastMargin;
            ApplyMaterials();
            ReplaceLegacyRegion(ember);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            if (prefab == null) throw new InvalidOperationException("Missing canyon geometry at " + Model);
            var oldCanyon = ember.Find(CanyonName);
            if (oldCanyon != null) Object.DestroyImmediate(oldCanyon.gameObject);

            var canyon = Node(ember, CanyonName, ember.TransformPoint(Origin));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canyon);
            var bounds = Node(canyon, "Canyon region", canyon.TransformPoint(new Vector3(55f, 2f, 0f)));
            var volume = bounds.gameObject.AddComponent<BoxCollider>();
            volume.size = new Vector3(113f, 26f, 53f);
            volume.isTrigger = true;
            bounds.gameObject.AddComponent<Zone>().SetType(ZoneType.Ember);

            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.name.StartsWith("Terrain_", StringComparison.Ordinal))
                    filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                else if (filter.TryGetComponent(out MeshRenderer renderer))
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(filter.gameObject, StaticEditorFlags.BatchingStatic);
            }

            var markers = model.GetComponentsInChildren<Transform>();
            Transform Marker(string name) => markers.Single(t => t.name == name);
            var habitats = Node(canyon, "Slime habitats", canyon.position);
            foreach (var (tag, name, width, depth, capacity, species) in Habitats)
                AddHabitat(habitats, Marker("Habitat_" + tag), tag, name, width, depth, capacity, species);

            AddLight(canyon, Marker("Light_CobaltShelf"), new Color(.42f, .87f, 1f), 6f, .9f);
            AddLight(canyon, Marker("Light_CoolingCave"), new Color(.45f, .92f, 1f), 11f, 2.2f);
            AddLight(canyon, Marker("Light_CoolingReturn"), new Color(.58f, .81f, .96f), 7f, 1.1f);
            EmberglassEncounterBuilder.Install(canyon);
        }

        static void ReplaceLegacyRegion(Transform ember)
        {
            foreach (var child in ember.Cast<Transform>().ToArray())
            {
                if (child.name is "Frontier terrain" or "SR_Zone_Ember" or "Habitat Ember" or "Heat Vent" or "Weathered stone")
                    Object.DestroyImmediate(child.gameObject);
            }

            if (ember.Find("Pass Gate") == null)
            {
                var gate = Node(ember, "Pass Gate", ember.TransformPoint(GatePosition));
                gate.rotation = Quaternion.Euler(0f, 90f, 0f);
                gate.gameObject.AddComponent<RegionGate>().destination = ZoneType.Ember;
            }
            var cliff = new Color(.53f, .26f, .21f);
            if (ember.Find("Cliff north") == null)
                FieldVisuals.Primitive("Cliff north", PrimitiveType.Cube, ember, new Vector3(1.1f, 4f, 27.8f),
                    new Vector3(GatePosition.x, 2f, 23f), cliff, Vector3.zero, true);
            if (ember.Find("Cliff south") == null)
                FieldVisuals.Primitive("Cliff south", PrimitiveType.Cube, ember, new Vector3(1.1f, 4f, 54.7f),
                    new Vector3(GatePosition.x, 2f, -24.65f), cliff, Vector3.zero, true);
        }

        static void ApplyMaterials()
        {
            BlenderModelMaterials.Apply(Art + "Emberglass Palette.json", Palette, Model);
            var detail = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Emberglass Rock.png");
            if (detail == null) throw new InvalidOperationException("Missing canyon rock texture.");
            var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            foreach (var entry in importer.GetExternalObjectMap())
            {
                if (entry.Key.name is not ("Emberglass_Ash" or "Emberglass_Cinder" or "Emberglass_Basalt" or
                    "Emberglass_Deep" or "Emberglass_Tuff" or "Emberglass_Scarlet" or "Emberglass_Ochre" or "Emberglass_Slag")) continue;
                var rock = (Material)entry.Value;
                rock.SetTexture("_BaseMap", detail);
                EditorUtility.SetDirty(rock);
            }
            SetEmission("Seam", 1.32f);
            SetEmission("Frost", .20f);
            AssetDatabase.SaveAssets();
        }

        static void AddHabitat(Transform parent, Transform anchor, string tag, string title,
            float width, float depth, int capacity, SlimeKind[] species)
        {
            var habitat = Node(parent, tag + " " + title, anchor.position);
            var area = habitat.gameObject.AddComponent<SpawnArea>();
            area.halfSize = new Vector3(width, .48f, depth);
            var spawner = habitat.gameObject.AddComponent<SlimeSpawner>();
            spawner.area = area;
            spawner.species = species;
            spawner.maxCount = capacity;
            spawner.initialCount = 2;
            spawner.interval = 14f;
            var settings = new SerializedObject(spawner);
            settings.FindProperty("requiredPass").enumValueIndex = (int)ZoneType.Ember;
            settings.FindProperty("surfaceSearchHeight").floatValue = .43f;
            settings.FindProperty("habitatHalfHeight").floatValue = .55f;
            settings.ApplyModifiedPropertiesWithoutUndo();

            foreach (Transform foodMarker in anchor)
            {
                ItemId id = FoodFor(tag, foodMarker.name.Contains("_Mushroom", StringComparison.Ordinal));
                var food = Node(habitat, ItemCatalog.DisplayName(id), foodMarker.position).gameObject.AddComponent<FieldFoodPoint>();
                ConfigureFood(food, id);
            }
        }

        static ItemId FoodFor(string tag, bool secondary) => secondary
            ? tag == "C3" ? ItemId.StonebackQuailMeat : ItemId.EmbercapMushroom
            : ItemId.AshRoot;

        static void ConfigureFood(FieldFoodPoint food, ItemId id)
        {
            food.name = ItemCatalog.DisplayName(id);
            var settings = new SerializedObject(food);
            settings.FindProperty("food").enumValueIndex = (int)id;
            settings.FindProperty("regrowSeconds").floatValue = 90f;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetEmission(string name, float strength)
        {
            var material = AssetDatabase.LoadAllAssetsAtPath(Palette).OfType<Material>()
                .Single(m => m.name == "Emberglass_" + name);
            Color emission = material.GetColor("_BaseColor") * strength;
            emission.a = 1f;
            material.SetColor("_EmissionColor", emission);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            material.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(material);
        }

        static void AddLight(Transform parent, Transform marker, Color color, float range, float intensity)
        {
            var light = Node(parent, marker.name, marker.position).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        static Transform Node(Transform parent, string name, Vector3 position)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.position = position;
            return node;
        }
    }
}
