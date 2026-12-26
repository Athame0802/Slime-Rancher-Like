using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SlimeRancher;
using Object = UnityEngine.Object;

// Bakes the Blender coast, colliders, and wild populations into the scene.
public static class ShellwayCoastBuilder
{
    const string Folder = "Assets/00.Main/02.Art/Models/ShellwayCoast/";
    const string ModelPath = Folder + "ShellwayCoast.fbx";
    const string PalettePath = Folder + "Shellway Coast Palette.mat";
    const string Demo = "Assets/00.Main/06.Scene/Demo.unity";
    const string CoastName = "Shellway Coast";
    internal static readonly Vector3 CoastOrigin = new(-45f, 0f, 6f);

    static readonly (string Tag, string Name, float Width, float Depth, int Capacity, SlimeKind[] Species)[] Habitats =
    {
        ("B1", "진주 암반대", 5.7f, 4.75f, 5, new[] { SlimeKind.Pink, SlimeKind.Clear, SlimeKind.Water }),
        ("B2", "산호 웅덩이", 5.6f, 3.45f, 6, new[] { SlimeKind.Clear, SlimeKind.Water }),
        ("B3", "해초 모래톱", 6.4f, 3.35f, 5, new[] { SlimeKind.Pink, SlimeKind.Clear, SlimeKind.Water }),
        ("B4", "조수 동굴 선반", 5.65f, 3.42f, 6, new[] { SlimeKind.Clear, SlimeKind.Rock, SlimeKind.Water }),
        ("B5", "조개 왕관 능선", 7f, 4.65f, 8, new[] { SlimeKind.Pink, SlimeKind.Clear, SlimeKind.Rock, SlimeKind.Water })
    };

    static readonly (string Name, string Color)[] Colors =
    {
        ("StoneBlue", "607FA0"), ("StoneMid", "7999AD"), ("StoneLight", "9FB9BA"), ("StoneDeep", "445873"),
        ("StoneRose", "8793B1"), ("Moss", "66A997"), ("MossLight", "9BC5A4"), ("DrySand", "DEC69D"),
        ("WetSand", "BFAE91"), ("Sea", "43ACC0"), ("Shallows", "78CEC1"), ("Foam", "BEECE2"),
        ("Coral", "D597A3"), ("SeaLeaf", "48A794"), ("LeafLight", "8AC0AE"), ("CreamShell", "EFDBC4")
    };

    [MenuItem("Slime Rancher/Bake Shellway Coast into Demo")]
    public static void BakeDemo()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(Demo);
        var beach = GameObject.Find("SR_Frontiers")?.transform.Find("Beach");
        if (beach == null) throw new InvalidOperationException("The Beach frontier is missing from Demo.");
        Build(beach);
        SlimeRancher.EditorTools.FrontierRouteBuilder.Bake(beach.parent.parent);
        EditorSceneManager.SaveScene(scene);
    }

    [MenuItem("Slime Rancher/Bake Shellway Approach into Demo")]
    public static void BakeApproach()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(Demo);
        var beach = GameObject.Find("SR_Frontiers")?.transform.Find("Beach");
        if (beach == null) throw new InvalidOperationException("The Beach frontier is missing from Demo.");
        PositionBeach(beach);
        ShellwayApproachBuilder.AddCauseway(beach, PalettePath);
        SlimeRancher.EditorTools.FrontierRouteBuilder.Bake(beach.parent.parent);
        EditorSceneManager.SaveScene(scene);
    }

    public static void Build(Transform beach)
    {
        PositionBeach(beach);
        ConfigureModel();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (prefab == null) throw new InvalidOperationException($"Missing coastal art at {ModelPath}");

        var zone = beach.GetComponentInChildren<Zone>(true);
        var volume = zone.GetComponent<BoxCollider>();
        foreach (var food in zone.GetComponentsInChildren<FieldFoodPoint>(true))
            Object.DestroyImmediate(food.gameObject);
        foreach (Transform child in beach.Cast<Transform>().ToArray())
        {
            string name = child.name;
            if (name == "Frontier terrain" || name == "Habitat Beach" || name == "Sea" ||
                name == CoastName || name.StartsWith("Surf", StringComparison.Ordinal) ||
                name.StartsWith("Shell", StringComparison.Ordinal) || name.StartsWith("Weathered stone", StringComparison.Ordinal))
                Object.DestroyImmediate(child.gameObject);
        }

        zone.transform.localPosition = new Vector3(-102f, 6.5f, -3f);
        volume.size = new Vector3(114.9f, 24f, 69f);
        var coast = Node(beach, CoastName, beach.TransformPoint(CoastOrigin));
        foreach (var existingZone in Object.FindObjectsByType<Zone>(FindObjectsSortMode.None))
        {
            if (existingZone.ZoneType != ZoneType.Grassland) continue;
            var settings = new SerializedObject(existingZone);
            settings.FindProperty("coastHorizonOpening").objectReferenceValue = coast;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, coast);
        foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.name.StartsWith("Terrain_", StringComparison.Ordinal))
            {
                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                GameObjectUtility.SetStaticEditorFlags(filter.gameObject, StaticEditorFlags.BatchingStatic);
            }
            else if (filter.TryGetComponent(out MeshRenderer renderer))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        AddReflectedLight(coast, beach.TransformPoint(new Vector3(-91.4f, 5.45f, 11.3f)), new Color(.58f, .82f, .94f));
        AddReflectedLight(coast, beach.TransformPoint(new Vector3(-102.75f, 5.55f, 11.75f)), new Color(.61f, .91f, .89f));

        var anchors = model.GetComponentsInChildren<Transform>();
        foreach (var (tag, name, width, depth, capacity, species) in Habitats)
        {
            var anchor = anchors.Single(t => t.name == "Habitat_" + tag);
            var point = Node(coast, tag + " " + name, anchor.position);
            var area = point.gameObject.AddComponent<SpawnArea>();
            area.halfSize = new Vector3(width, .65f, depth);
            var spawner = point.gameObject.AddComponent<SlimeSpawner>();
            spawner.area = area;
            spawner.species = species;
            spawner.maxCount = capacity;
            spawner.initialCount = capacity >= 8 ? 4 : 3;
            spawner.interval = 13f;
            var settings = new SerializedObject(spawner);
            settings.FindProperty("requiredPass").enumValueIndex = (int)ZoneType.Beach;
            settings.FindProperty("surfaceSearchHeight").floatValue = .55f;
            settings.FindProperty("habitatHalfHeight").floatValue = .65f;
            settings.ApplyModifiedPropertiesWithoutUndo();

            foreach (Transform marker in anchor)
            {
                ItemId id = marker.name.StartsWith("Food_Fish", StringComparison.Ordinal) ? ItemId.SilverAnchovy :
                    marker.name.StartsWith("Food_Mushroom", StringComparison.Ordinal) ? ItemId.ShellcapMushroom : ItemId.WindPear;
                var food = Node(point, ItemCatalog.DisplayName(id), marker.position).gameObject.AddComponent<FieldFoodPoint>();
                var foodSettings = new SerializedObject(food);
                foodSettings.FindProperty("food").enumValueIndex = (int)id;
                foodSettings.FindProperty("regrowSeconds").floatValue = 90f;
                foodSettings.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/00.Main/04.Prefab/Resources/Slimes/FootprintInkSlime.prefab") != null)
            ShellwayTideBuilder.Install(coast);
        ShellwayApproachBuilder.AddCauseway(beach, PalettePath);
    }

    internal static void PositionBeach(Transform beach) => ShellwayApproachBuilder.Position(beach);

    static void AddReflectedLight(Transform coast, Vector3 position, Color color)
    {
        var light = Node(coast, "Grotto reflected light", position).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = 10f;
        light.intensity = 1.9f;
        light.shadows = LightShadows.None;
    }

    static Transform Node(Transform parent, string name, Vector3 worldPosition)
    {
        var node = new GameObject(name).transform;
        node.SetParent(parent, false);
        node.position = worldPosition;
        return node;
    }

    static void ConfigureModel()
    {
        if (AssetImporter.GetAtPath(ModelPath) is not ModelImporter importer)
            throw new InvalidOperationException($"Could not import {ModelPath}");

        var palette = AssetDatabase.LoadAllAssetsAtPath(PalettePath).OfType<Material>()
            .ToDictionary(material => material.name);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        Shader sand = Shader.Find("SlimeRancher/Meadow Dew Ground");
        if (lit == null || sand == null) throw new InvalidOperationException("Coast terrain shaders are missing.");
        Texture sandTexture = Resources.Load<Material>("Field/Ground/Sand")?.GetTexture("_BaseMap");
        var remaps = importer.GetExternalObjectMap();
        bool changed = false;
        foreach (var (name, hex) in Colors)
        {
            string label = "Shellway_" + name;
            if (!palette.TryGetValue(label, out var material))
            {
                bool isSand = name is "DrySand" or "WetSand";
                material = new Material(isSand ? sand : lit) { name = label };
                ColorUtility.TryParseHtmlString("#" + hex, out Color tint);
                material.SetColor("_BaseColor", tint);
                material.SetFloat("_Smoothness", name is "Sea" or "Shallows" ? .62f : .18f);
                if (isSand)
                {
                    if (sandTexture != null) material.SetTexture("_BaseMap", sandTexture);
                    material.SetFloat("_DewStrength", name == "DrySand" ? .84f : .42f);
                }
                if (palette.Count == 0) AssetDatabase.CreateAsset(material, PalettePath);
                else AssetDatabase.AddObjectToAsset(material, PalettePath);
                palette.Add(label, material);
            }
            var source = new AssetImporter.SourceAssetIdentifier(typeof(Material), label);
            if (remaps.TryGetValue(source, out var current) && current == material) continue;
            importer.AddRemap(source, material);
            changed = true;
        }
        AssetDatabase.SaveAssets();
        if (changed) importer.SaveAndReimport();
    }
}
