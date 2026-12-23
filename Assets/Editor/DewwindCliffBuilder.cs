using System;
using System.Linq;
using SlimeRancher;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class DewwindCliffBuilder
{
    const string Art = "Assets/00.Main/02.Art/Models/DewwindMeadow/";
    const string SceneFolder = "Assets/00.Main/06.Scene/";
    const string CliffName = "A5 Windseed cliff";
    static readonly string[] OlderProps =
    {
        "Solid_LeverNook", "LeverNook", "LeverMount", "Lever_ActuationPivot", "Lever_Rod", "Lever_Ball",
        "Solid_RewardsPedestal", "Pedestal_Inset", "LegendaryWindseedSlime", "FoldOutBridge_Pivot"
    };

    [MenuItem("Slime Rancher/Bake Dewwind Windmill Cliff")]
    public static void BakeScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        foreach (string sceneName in new[] { "DewwindMeadow", "Demo" })
        {
            var scene = EditorSceneManager.OpenScene(SceneFolder + sceneName + ".unity");
            var meadow = Object.FindFirstObjectByType<DewwindMeadow>(FindObjectsInactive.Include);
            if (meadow == null) throw new InvalidOperationException("Dewwind Meadow is missing in " + sceneName);
            Install(meadow);
            EditorSceneManager.SaveScene(scene);
        }
    }

    public static void Install(DewwindMeadow meadow)
    {
        var model = ConfigureModel();
        var beamMaterial = SunbeamMaterial();
        var terrain = meadow.GetComponentInChildren<DewwindTerrain>(true);
        var meadowSettings = new SerializedObject(meadow);
        var terrainSettings = new SerializedObject(terrain);
        var spawn = (Transform)meadowSettings.FindProperty("legendSpawn").objectReferenceValue;
        var elements = meadow.GetComponentsInChildren<Transform>(true);
        var lever = elements.Single(t => t.name == "A5 Windmill lever");
        var former = elements.Single(t => t.name == "A5_WindmillLanding");
        var previous = elements.FirstOrDefault(t => t.name == CliffName);
        if (previous != null)
        {
            lever.SetParent(terrain.transform, true);
            spawn.SetParent(terrain.transform, true);
            Object.DestroyImmediate(previous.gameObject);
        }
        foreach (var prop in former.GetComponentsInChildren<Transform>(true))
        {
            if (!OlderProps.Any(prefix => prop.name.StartsWith(prefix, StringComparison.Ordinal))) continue;
            if (!prop.gameObject.activeSelf) continue;
            prop.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(prop.gameObject);
        }

        var cliff = Node(terrain.transform, CliffName, new Vector3(-82.22f, 12.49f, 6.65f));
        var art = (GameObject)PrefabUtility.InstantiatePrefab(model, cliff);
        var parts = art.GetComponentsInChildren<Transform>(true).ToDictionary(t => t.name);
        var rock = parts["CliffFace"].gameObject;
        var rockCollider = rock.AddComponent<MeshCollider>();
        rockCollider.sharedMesh = rock.GetComponent<MeshFilter>().sharedMesh;
        GameObjectUtility.SetStaticEditorFlags(rock, StaticEditorFlags.BatchingStatic);

        var handle = parts["LeverPivot"];
        lever.SetParent(cliff, false);
        lever.localPosition = new Vector3(.58f, 1.32f, -2.11f);
        lever.GetComponent<BoxCollider>().size = new Vector3(.66f, 1.03f, .78f);
        spawn.SetParent(cliff, false);
        spawn.localPosition = new Vector3(-3.08f, .19f, .08f);
        spawn.localRotation = Quaternion.Euler(0f, 90f, 0f);

        var entrance = Box(cliff, "Closed cliff entrance", new Vector3(.06f, 1.31f, 0f), new Vector3(.36f, 2.57f, 2.91f));
        var chamber = Box(cliff, "Chamber safety volume", new Vector3(-1.97f, 1.31f, 0f), new Vector3(5.32f, 2.72f, 2.92f));
        chamber.isTrigger = true;
        var sun = Node(cliff, "Warm sunlight through the doorway", new Vector3(.92f, 2.51f, -.63f)).gameObject.AddComponent<Light>();
        sun.transform.rotation = Quaternion.LookRotation(spawn.position + Vector3.up * .50f - sun.transform.position);
        sun.type = LightType.Spot;
        sun.color = new Color(1f, .77f, .45f);
        sun.intensity = 5.1f;
        sun.range = 6.8f;
        sun.spotAngle = 39f;
        sun.innerSpotAngle = 24f;
        sun.shadows = LightShadows.Soft;
        sun.enabled = false;

        var door = cliff.gameObject.AddComponent<DewwindCliffDoor>();
        var doorSettings = new SerializedObject(door);
        doorSettings.FindProperty("leftSlab").objectReferenceValue = parts["DoorSlabNear"];
        doorSettings.FindProperty("rightSlab").objectReferenceValue = parts["DoorSlabFar"];
        doorSettings.FindProperty("handle").objectReferenceValue = handle;
        doorSettings.FindProperty("entrance").objectReferenceValue = entrance;
        doorSettings.FindProperty("chamber").objectReferenceValue = chamber;
        doorSettings.FindProperty("chamberLight").objectReferenceValue = sun;
        doorSettings.FindProperty("sunbeamMaterial").objectReferenceValue = beamMaterial;
        doorSettings.FindProperty("sunbeamTarget").objectReferenceValue = spawn;
        doorSettings.ApplyModifiedPropertiesWithoutUndo();
        meadowSettings.FindProperty("legendDoor").objectReferenceValue = door;
        var legacySignals = meadowSettings.FindProperty("vaneLights");
        foreach (Transform indicator in elements.Where(t => t != null && t.name.StartsWith("Aligned vane ", StringComparison.Ordinal)))
            Object.DestroyImmediate(indicator.gameObject);
        legacySignals.ClearArray();
        meadowSettings.ApplyModifiedPropertiesWithoutUndo();

        var shelter = elements.Single(t => t.name == "Windmill lever shelter" || t.name == "Windseed chamber shelter");
        shelter.name = "Windseed chamber shelter";
        shelter.position = cliff.TransformPoint(new Vector3(-2.34f, 1.34f, 0f));
        shelter.GetComponent<BoxCollider>().size = new Vector3(4.45f, 2.67f, 2.90f);

        var windbreaks = terrainSettings.FindProperty("windbreaks");
        for (int i = windbreaks.arraySize - 1; i >= 0; i--)
        {
            var item = windbreaks.GetArrayElementAtIndex(i);
            if (item.objectReferenceValue is Collider collider && collider.gameObject.activeInHierarchy) continue;
            item.objectReferenceValue = null;
            windbreaks.DeleteArrayElementAtIndex(i);
        }
        foreach (var blocker in new Collider[] { rockCollider, entrance })
            windbreaks.GetArrayElementAtIndex(windbreaks.arraySize++).objectReferenceValue = blocker;
        terrainSettings.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject ConfigureModel()
    {
        const string modelPath = Art + "WindmillCliff.fbx";
        if (AssetImporter.GetAtPath(modelPath) is not ModelImporter importer)
            throw new InvalidOperationException("Windmill cliff model is missing at " + modelPath);
        var palette = AssetDatabase.LoadAllAssetsAtPath(Art + "MeadowA.mat").OfType<Material>().ToDictionary(m => m.name);
        var remaps = importer.GetExternalObjectMap();
        bool changed = importer.importAnimation || importer.importCameras || importer.importLights;
        importer.importAnimation = importer.importCameras = importer.importLights = false;
        foreach (string name in new[] { "RockLilac", "RockBlue", "RockWarm", "StoneTrim", "Grass", "GrassLight", "GrassShade", "Brass", "SageDark", "Ivory" })
        {
            var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), name);
            if (remaps.TryGetValue(id, out var old) && old == palette[name]) continue;
            importer.AddRemap(id, palette[name]);
            changed = true;
        }
        if (changed) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
    }

    static Material SunbeamMaterial()
    {
        const string path = Art + "Windseed Chamber Sunbeam.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        var shader = Shader.Find("SlimeRancher/Meadow Sunbeam");
        if (shader == null) throw new InvalidOperationException("The meadow sunbeam shader is missing.");
        material = new Material(shader) { name = "Windseed Chamber Sunbeam" };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static Transform Node(Transform parent, string name, Vector3 position)
    {
        var node = new GameObject(name).transform;
        node.SetParent(parent, false);
        node.localPosition = position;
        return node;
    }

    static BoxCollider Box(Transform parent, string name, Vector3 position, Vector3 size)
    {
        var result = Node(parent, name, position).gameObject.AddComponent<BoxCollider>();
        result.size = size;
        return result;
    }
}
