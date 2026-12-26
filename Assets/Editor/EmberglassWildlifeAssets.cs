using System;
using System.Linq;
using SlimePrototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    public static class EmberglassWildlifeAssets
    {
        const string Art = "Assets/00.Main/02.Art/Models/EmberglassWildlife/";
        // Unity uses the file name as the main material's name on reimport.
        const string Palette = Art + "EmberglassWildlife_Jelly.mat";
        const string Definition = Art + "Emberglass Wildlife Palette.json";
        internal const string FoodSurfaces = Art + "FoodSurfaces/";
        const string SlimeVisuals = "Assets/00.Main/04.Prefab/EmberglassWildlife";
        const string WorkshopKit = "Assets/00.Main/02.Art/Models/Resources/WorkshopKit/";
        const string SmokeMaterialName = "Emberglass chimney vapour";

        [Serializable] sealed class Collection
        {
            public Style[] colors;
            public Model[] models;
        }

        [Serializable] sealed class Style
        {
            public string name, texture;
            public float opacity, emission;
            public bool foodOnly;
        }

        [Serializable] sealed class Model
        {
            public string name;
            public bool food;
        }

        [MenuItem("Tools/Slime Workshop/Build Emberglass Wildlife Assets")]
        public static void Generate() => Generate(true);

        internal static void GenerateSlimeAccessories() => Generate(false);

        static void Generate(bool includeFood)
        {
            var definition = AssetDatabase.LoadAssetAtPath<TextAsset>(Definition);
            if (definition == null) throw new InvalidOperationException("The Emberglass wildlife palette is missing.");
            var data = JsonUtility.FromJson<Collection>(definition.text);
            var models = data.models.Where(m => includeFood || !m.food).ToArray();
            var colors = data.colors.Where(s => includeFood || !s.foodOnly).ToArray();
            var names = colors.Select(s => s.name).ToHashSet();
            BlenderModelMaterials.Apply(Definition, Palette, names.Contains, models.Select(m => Art + m.name + ".fbx").ToArray());
            var smoke = FinishMaterials(colors);
            if (!AssetDatabase.IsValidFolder(SlimeVisuals))
                AssetDatabase.CreateFolder("Assets/00.Main/04.Prefab", "EmberglassWildlife");
            foreach (var model in models) BuildPrefab(model, smoke);
            AssetDatabase.SaveAssets();
        }

        static Material FinishMaterials(Style[] colors)
        {
            var materials = AssetDatabase.LoadAllAssetsAtPath(Palette).OfType<Material>().ToDictionary(m => m.name);
            foreach (var style in colors)
            {
                var material = materials[style.name];
                if (style.opacity is > 0f and < 1f) SetTransparent(material, style.opacity);
                if (!string.IsNullOrEmpty(style.texture))
                {
                    var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(FoodSurfaces + style.texture + ".png");
                    var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(FoodSurfaces + style.texture + "_Normal.png");
                    if (albedo == null || normal == null)
                        throw new InvalidOperationException("Missing Emberglass food texture pair " + style.texture);
                    material.SetTexture("_BaseMap", albedo);
                    material.SetTexture("_BumpMap", normal);
                    material.SetFloat("_BumpScale", .45f);
                    material.EnableKeyword("_NORMALMAP");
                }
                if (style.emission > 0f)
                {
                    var glow = material.GetColor("_BaseColor") * style.emission;
                    glow.a = 1f;
                    material.SetColor("_EmissionColor", glow);
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                    material.EnableKeyword("_EMISSION");
                }
                EditorUtility.SetDirty(material);
            }

            if (materials.TryGetValue(SmokeMaterialName, out var smoke)) return smoke;
            var smokeShader = Resources.Load<Shader>("Workshop/ConstructionDust");
            if (smokeShader == null) throw new InvalidOperationException("The soft particle shader is missing.");
            smoke = new Material(smokeShader) { name = SmokeMaterialName };
            AssetDatabase.AddObjectToAsset(smoke, Palette);
            return smoke;
        }

        internal static void SetTransparent(Material material, float opacity)
        {
            var color = material.GetColor("_BaseColor");
            color.a = opacity;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_BlendModePreserveSpecular", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetOverrideTag("RenderType", "Transparent");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetShaderPassEnabled("DepthOnly", false);
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        static void BuildPrefab(Model model, Material smoke)
        {
            string path = Art + model.name + ".fbx";
            if (model.name == "HeatShieldGlass" && AssetImporter.GetAtPath(path) is ModelImporter importer && !importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (fbx == null) throw new InvalidOperationException("Missing imported model " + model.name);
            var root = new GameObject(model.name);
            try
            {
                var art = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
                art.name = "Model";
                if (!model.food)
                {
                    PrefabUtility.UnpackPrefabInstance(art, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                    foreach (Transform part in art.GetComponentsInChildren<Transform>())
                    {
                        if (part.name == "VFX_Smoke") AddChimneySmoke(part, smoke);
                        else if (part.name == "Wearable_Visor")
                            part.gameObject.AddComponent<SlimeSurfaceWearable>().SetParts(part.GetComponentsInChildren<MeshFilter>());
                        else if (part.name.StartsWith("Mount_", StringComparison.Ordinal)) ConfigureMount(root.transform, part);
                    }
                }
                var folder = model.food ? WorkshopKit : SlimeVisuals + "/";
                PrefabUtility.SaveAsPrefabAsset(root, folder + model.name + ".prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void ConfigureMount(Transform parent, Transform modelPivot)
        {
            var mount = new GameObject(modelPivot.name).transform;
            mount.SetParent(parent, false);
            mount.position = modelPivot.position;
            // Keep the FBX axis conversion on the imported model below the Unity socket.
            modelPivot.name = modelPivot.name.Substring("Mount_".Length) + " model";
            modelPivot.SetParent(mount, true);
            var settings = mount.gameObject.AddComponent<SlimeAttachment>();
            settings.alignment = SlimeAttachmentAlignment.Body;
            string name = mount.name.Split('.')[0];
            (settings.anchor, settings.height, settings.angle, settings.positionOffset.y, settings.wingSway) = name switch
            {
                "Mount_MarkTop" => (SlimeAttachmentAnchor.Surface, .77f, -25f, -.010f, 0f),
                "Mount_MarkMiddle" => (SlimeAttachmentAnchor.Surface, .68f, -30f, -.010f, 0f),
                "Mount_MarkLower" => (SlimeAttachmentAnchor.Surface, .59f, -34f, -.010f, 0f),
                "Mount_Chimney" => (SlimeAttachmentAnchor.Head, 1f, 0f, -.025f, 0f),
                "Mount_LeftPaddle" => (SlimeAttachmentAnchor.LeftWing, .50f, -12f, -.08f, 7f),
                "Mount_RightPaddle" => (SlimeAttachmentAnchor.RightWing, .50f, -12f, -.08f, 7f),
                "Mount_LeftAsh" => (SlimeAttachmentAnchor.Surface, .46f, -47f, -.025f, 0f),
                "Mount_RightAsh" => (SlimeAttachmentAnchor.Surface, .42f, 50f, -.025f, 0f),
                "Mount_Ember" => (SlimeAttachmentAnchor.Surface, .21f, 1f, -.058f, 0f),
                "Mount_Slot" => (SlimeAttachmentAnchor.Surface, .66f, 0f, -.016f, 0f),
                "Mount_Dial" => (SlimeAttachmentAnchor.Surface, .239f, 0f, -.024f, 0f),
                "Mount_Wick" => (SlimeAttachmentAnchor.Head, 1f, 0f, -.020f, 0f),
                "Mount_LeftEar" => (SlimeAttachmentAnchor.Surface, .71f, -81f, -.072f, 0f),
                "Mount_RightEar" => (SlimeAttachmentAnchor.Surface, .71f, 81f, -.072f, 0f),
                _ => throw new InvalidOperationException("Unknown slime accessory mount " + mount.name)
            };
            if (name.StartsWith("Mount_Mark", StringComparison.Ordinal)) settings.rotationOffset.y = settings.angle;
        }

        static void AddChimneySmoke(Transform outlet, Material material)
        {
            var actor = new GameObject("Chimney smoke");
            actor.transform.SetParent(outlet, false);
            var particles = actor.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.76f, 1.13f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.20f, .32f);
            main.startSize = new ParticleSystem.MinMaxCurve(.083f, .122f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(.75f, .69f, .78f, .71f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 8;

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = .023f;
            shape.angle = 17f;
            shape.rotation = Vector3.left * 90f;
            var emission = particles.emission;
            emission.rateOverTime = 5f;
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, .72f, 1f, 2.10f));

            var color = particles.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.9f, .16f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            var renderer = actor.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
