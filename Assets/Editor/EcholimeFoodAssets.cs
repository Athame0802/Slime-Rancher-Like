using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    public static class EcholimeFoodAssets
    {
        const string Art = "Assets/00.Main/02.Art/Models/EcholimeFoods/";
        const string Kit = "Assets/00.Main/02.Art/Models/Resources/WorkshopKit/";
        const string Palette = Art + "Echolime Food Palette.mat";
        static readonly string[] Models = { "EchoBerry", "GlassLoach", "WhiteVeinMushroom", "EchoBerryVine" };

        [Serializable] sealed class Collection { public Style[] colors; }
        [Serializable] sealed class Style { public string name; public float opacity; }

        [MenuItem("Tools/Slime Workshop/Build Echolime Food Assets")]
        public static void Generate()
        {
            const string definition = Art + "Echolime Food Palette.json";
            BlenderModelMaterials.Apply(definition, Palette, Models.Select(n => Art + n + ".fbx").ToArray());
            var styles = JsonUtility.FromJson<Collection>(AssetDatabase.LoadAssetAtPath<TextAsset>(definition).text);
            var importer = (ModelImporter)AssetImporter.GetAtPath(Art + "GlassLoach.fbx");
            var remaps = importer.GetExternalObjectMap();
            foreach (var style in styles.colors.Where(s => s.opacity is > 0f and < 1f))
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), style.name);
                var material = (Material)remaps[id];
                EmberglassWildlifeAssets.SetTransparent(material, style.opacity);
                EditorUtility.SetDirty(material);
            }

            foreach (string name in Models)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx");
                var root = new GameObject(name);
                try
                {
                    var art = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                    art.name = "Model";
                    PrefabUtility.SaveAsPrefabAsset(root, Kit + name + ".prefab");
                }
                finally { Object.DestroyImmediate(root); }
            }
            AssetDatabase.SaveAssets();
        }

        internal static GameObject VinePrefab => AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "EchoBerryVine.prefab");
    }
}
