using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SlimeRancher.EditorTools
{
    internal static class BlenderModelMaterials
    {
        [Serializable] sealed class Palette
        {
            public ColorEntry[] colors;
        }

        [Serializable] sealed class ColorEntry
        {
            public string name, hex;
            public float metallic, roughness;
        }

        internal static void Apply(string definition, string library, params string[] models) => Apply(definition, library, null, models);

        internal static void Apply(string definition, string library, Func<string, bool> includes, params string[] models)
        {
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(definition);
            if (source == null) throw new InvalidOperationException("Missing Blender palette at " + definition);
            var styles = JsonUtility.FromJson<Palette>(source.text).colors
                .Where(style => includes == null || includes(style.name)).ToArray();
            var stored = AssetDatabase.LoadAllAssetsAtPath(library).OfType<Material>().ToDictionary(m => m.name);
            var importers = models.Select(path => AssetImporter.GetAtPath(path) as ModelImporter
                ?? throw new InvalidOperationException("Missing Blender model at " + path)).ToArray();
            var bindings = importers.Select(importer => importer.GetExternalObjectMap()).ToArray();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var style in styles)
            {
                if (!stored.TryGetValue(style.name, out var material))
                {
                    // Unity gives the main material the library's filename on import.
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), style.name);
                    material = bindings.Select(map => map.TryGetValue(id, out var asset) ? asset as Material : null)
                        .FirstOrDefault(bound => bound != null && AssetDatabase.GetAssetPath(bound) == library);
                    if (material == null)
                    {
                        material = new Material(shader) { name = style.name };
                        if (stored.Count == 0) AssetDatabase.CreateAsset(material, library);
                        else AssetDatabase.AddObjectToAsset(material, library);
                    }
                    stored.Add(style.name, material);
                }
                if (!ColorUtility.TryParseHtmlString("#" + style.hex.TrimStart('#'), out var tint))
                    throw new InvalidOperationException($"Invalid color {style.hex} for {style.name} in {definition}");
                material.SetColor("_BaseColor", tint);
                material.SetFloat("_Smoothness", 1f - style.roughness);
                material.SetFloat("_Metallic", style.metallic);
                EditorUtility.SetDirty(material);
            }
            AssetDatabase.SaveAssets();

            for (int i = 0; i < importers.Length; i++)
            {
                var importer = importers[i];
                var remaps = bindings[i];
                bool changed = importer.importAnimation;
                importer.importAnimation = false;
                foreach (var style in styles)
                {
                    var material = stored[style.name];
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), style.name);
                    if (remaps.TryGetValue(id, out var existing) && existing == material) continue;
                    importer.AddRemap(id, material);
                    changed = true;
                }
                if (changed) importer.SaveAndReimport();
            }
        }
    }
}
