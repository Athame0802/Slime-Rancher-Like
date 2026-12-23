using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    public static class CraftingWorkshopAssets
    {
        const string Workshop = "Assets/00.Main/02.Art/Models/CraftingWorkshop/";
        const string BuildingPath = Workshop + "Crafting Workshop.fbx";
        const string ItemsPath = Workshop + "Crafted Items.fbx";
        const string PaletteDefinition = Workshop + "Crafting Palette.json";
        const string MaterialLibrary = Workshop + "Crafting Palette.mat";
        const string PrefabPath = "Assets/00.Main/04.Prefab/Resources/Buildings/CraftingWorkshop.prefab";
        const string ItemPrefabs = "Assets/00.Main/02.Art/Models/Resources/WorkshopKit/";
        const string ItemMeshPrefix = "CraftingItemMesh_";

        [MenuItem("Tools/Slime Workshop/Build Crafting Workshop Assets")]
        public static void Generate()
        {
            BlenderModelMaterials.Apply(PaletteDefinition, MaterialLibrary, BuildingPath, ItemsPath);
            BuildStationPrefab();
            BuildItemPrefabs();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/Slime Workshop/Build Crafted Item Assets")]
        public static void GenerateProducts()
        {
            BlenderModelMaterials.Apply(PaletteDefinition, MaterialLibrary, ItemsPath);
            BuildItemPrefabs();
            AssetDatabase.SaveAssets();
        }

        static void BuildStationPrefab()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(BuildingPath);
            var root = new GameObject("CraftingWorkshop");
            try
            {
                var art = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                art.name = "Blender workshop model";
                var order = art.GetComponentsInChildren<MeshRenderer>()
                    .OrderBy(renderer => renderer.name, StringComparer.Ordinal).Select(r => r.transform).ToArray();
                var markers = art.GetComponentsInChildren<Transform>(true);
                var intake = markers.Single(t => t.name == "Runtime_Anchor_Intake");
                var harvest = markers.Single(t => t.name == "Runtime_Anchor_Harvest");

                var colliders = new GameObject("Workshop collision").transform;
                colliders.SetParent(root.transform, false);
                AddBox(colliders, "Raised foundation", new Vector3(0, .05f, 0), new Vector3(5.1f, .17f, 3.93f));
                AddBox(colliders, "Workbench", new Vector3(0, .685f, .36f), new Vector3(4.17f, 1.12f, 1.63f));
                AddBox(colliders, "Rear workshop wall", new Vector3(0, 1.27f, -1.365f), new Vector3(4.26f, 2.29f, .29f));
                AddBox(colliders, "Material bin", intake.position - Vector3.up * .31f, new Vector3(.83f, .63f, .71f));
                AddBox(colliders, "Product tray", harvest.position - Vector3.up * .065f, new Vector3(1.36f, .12f, .86f));

                var settings = new SerializedObject(root.AddComponent<CraftingWorkshopVisuals>());
                settings.FindProperty("intake").objectReferenceValue = intake;
                settings.FindProperty("harvest").objectReferenceValue = harvest;
                var parts = settings.FindProperty("assemblyOrder");
                parts.arraySize = order.Length;
                for (int i = 0; i < order.Length; i++)
                    parts.GetArrayElementAtIndex(i).objectReferenceValue = order[i];
                settings.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log($"Crafting workshop baked with {order.Length} sequenced parts, intake {intake.position}, output {harvest.position}.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void BuildItemPrefabs()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ItemsPath);
            foreach (var source in model.GetComponentsInChildren<MeshFilter>())
            {
                string id = source.name.Substring(ItemMeshPrefix.Length);
                var root = new GameObject(id);
                try
                {
                    // Exported meshes share the product origin and can be used for
                    // pickup actors, carrier bundles and stock previews.
                    var mesh = new GameObject("Crafted item mesh").transform;
                    mesh.SetParent(root.transform, false);
                    mesh.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                    mesh.localScale = source.transform.lossyScale;
                    mesh.gameObject.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                    mesh.gameObject.AddComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
                    PrefabUtility.SaveAsPrefabAsset(root, ItemPrefabs + id + ".prefab");
                }
                finally { Object.DestroyImmediate(root); }
            }
        }

        static void AddBox(Transform parent, string name, Vector3 location, Vector3 size)
        {
            var box = new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(parent, false);
            box.transform.localPosition = location;
            box.size = size;
        }
    }
}
