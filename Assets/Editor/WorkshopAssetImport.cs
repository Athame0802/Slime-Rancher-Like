using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SlimeRancher.EditorTools
{
    internal sealed class WorkshopAssetImport : AssetPostprocessor
    {
        const string Root = "Assets/00.Main/02.Art/Models/Resources/";
        const string Models = Root + "WorkshopKit/";
        const string Surfaces = Root + "WorkshopKitSurfaces/";

        void OnPreprocessTexture()
        {
            var texture = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(Surfaces) || assetPath.StartsWith(EmberglassWildlifeAssets.FoodSurfaces))
            {
                texture.npotScale = TextureImporterNPOTScale.None;
                texture.wrapMode = TextureWrapMode.Repeat;
                texture.mipmapEnabled = true;
                texture.filterMode = FilterMode.Trilinear;
                if (assetPath.EndsWith("_Normal.png"))
                {
                    texture.textureType = TextureImporterType.NormalMap;
                    texture.sRGBTexture = false;
                }
            }
            else if (assetPath.StartsWith("Assets/Runtime/Resources/WorkshopUI/"))
            {
                texture.npotScale = TextureImporterNPOTScale.None;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.mipmapEnabled = false;
                texture.alphaIsTransparency = true;
                texture.textureCompression = TextureImporterCompression.Uncompressed;
            }
            else if (assetPath.StartsWith("Assets/Runtime/Resources/Workshop/"))
            {
                texture.wrapMode = TextureWrapMode.Repeat;
                texture.mipmapEnabled = true;
                texture.filterMode = FilterMode.Trilinear;
            }
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Models)) return;
            var model = (ModelImporter)assetImporter;
            model.importAnimation = false;
            model.importCameras = false;
            model.importLights = false;
            model.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            model.importTangents = ModelImporterTangents.CalculateMikk;
        }

        void OnPostprocessModel(GameObject root)
        {
            if (assetPath != Models + "FactoryWall.fbx") return;
            // Each placed segment reuses these meshes, including walls built during expansion.
            var parts = root.GetComponentsInChildren<MeshRenderer>();
            if (parts.Any(r => r.sharedMaterials.Length != 1 || r.sharedMaterial == null ||
                !r.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null ||
                filter.sharedMesh.subMeshCount != 1)) return;
            foreach (var group in parts.GroupBy(r => r.sharedMaterial))
            {
                if (group.Count() < 2) continue;
                var geometry = group.Select(r => new CombineInstance
                {
                    mesh = r.GetComponent<MeshFilter>().sharedMesh,
                    transform = root.transform.worldToLocalMatrix * r.transform.localToWorldMatrix
                }).ToArray();
                var combined = new Mesh { name = "Wall " + group.Key.name };
                combined.CombineMeshes(geometry);
                context.AddObjectToAsset(combined.name,combined);
                var section = new GameObject(combined.name,typeof(MeshFilter),typeof(MeshRenderer));
                section.transform.SetParent(root.transform,false);
                section.GetComponent<MeshFilter>().sharedMesh = combined;
                section.GetComponent<MeshRenderer>().sharedMaterial = group.Key;
                foreach (var part in group)
                {
                    Object.DestroyImmediate(part.GetComponent<MeshFilter>());
                    Object.DestroyImmediate(part);
                }
            }
        }

        [MenuItem("Tools/Slime Rancher/Bind Workshop Materials")]
        public static void BindWorkshopMaterials()
        {
            const string materialPath = Surfaces + "Materials";
            if (!AssetDatabase.IsValidFolder(materialPath))
                AssetDatabase.CreateFolder(Surfaces.TrimEnd('/'), "Materials");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return;

            var palette = new Dictionary<string, Material>();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Surfaces.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png") || path.EndsWith("_Normal.png")) continue;
                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                string name = albedo.name;
                string destination = $"{materialPath}/{name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(destination);
                if (material == null)
                {
                    material = new Material(shader) { name = name };
                    AssetDatabase.CreateAsset(material, destination);
                }
                material.SetTexture("_BaseMap", albedo);
                material.SetColor("_BaseColor", Color.white);
                var bump = AssetDatabase.LoadAssetAtPath<Texture2D>(Surfaces + name + "_Normal.png");
                if (bump != null)
                {
                    material.SetTexture("_BumpMap", bump);
                    material.SetFloat("_BumpScale", name is "Cloth" or "Canvas" or "Towel" or "Rattan" ? 0.27f : 0.18f);
                    material.EnableKeyword("_NORMALMAP");
                }
                var (metal, smoothness) = name switch
                {
                    "Brass" or "Copper" => (0.48f, 0.68f),
                    "Steel" or "Iron" => (0.33f, 0.53f),
                    "Crystal" or "MintFacet" or "Lilac" or "VioletFacet" => (0.12f, 0.83f),
                    "Blue" or "Jade" or "Mint" or "Ivory" => (0.03f, 0.64f),
                    "Cloth" or "Canvas" or "Coral" or "Towel" or "Soil" => (0f, 0.20f),
                    _ => (0f, 0.44f)
                };
                material.SetFloat("_Metallic", metal);
                material.SetFloat("_Smoothness", smoothness);
                if (name == "Lamp")
                {
                    material.SetColor("_EmissionColor", new Color(0.49f, 0.34f, 0.12f));
                    material.EnableKeyword("_EMISSION");
                }
                EditorUtility.SetDirty(material);
                palette.Add(name, material);
            }

            var assets = AssetDatabase.FindAssets("t:Model", new[] { Models.TrimEnd('/') });
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in assets)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (model == null || AssetImporter.GetAtPath(path) is not ModelImporter importer) continue;
                    var names = model.GetComponentsInChildren<MeshRenderer>()
                        .SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name).Distinct();
                    foreach (string name in names)
                        if (palette.TryGetValue(name, out var material))
                            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), material);
                    AssetDatabase.WriteImportSettingsIfDirty(path);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
            }
        }
    }
}
