using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    public static class MagicRanchAssets
    {
        const string Art = "Assets/00.Main/02.Art/Models";
        const string RanchArt = Art + "/MagicRanch";
        const string ModelPath = RanchArt + "/Magic Ranch.fbx";
        const string PalettePath = RanchArt + "/Ranch Palette.mat";
        const string RabbitPath = Art + "/Resources/WorkshopKit/LeafEarRabbit.prefab";
        const string PrefabPath = "Assets/00.Main/04.Prefab/Resources/Buildings/MagicRanch.prefab";

        [MenuItem("Tools/Slime Workshop/Build Magic Ranch Assets")]
        public static void Generate()
        {
            BlenderModelMaterials.Apply(RanchArt + "/Ranch Palette.json", PalettePath, ModelPath);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var rabbit = LoadRabbit();
            var root = new GameObject("MagicRanch");
            try
            {
                var art = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                art.name = "Blender ranch model";
                var anchors = art.GetComponentsInChildren<Transform>(true)
                    .Where(t => t.name.StartsWith("Runtime_Anchor_", StringComparison.Ordinal)).ToDictionary(t => t.name);
                Transform Anchor(string name) => anchors["Runtime_Anchor_" + name];
                var intake = Anchor("Intake");
                var harvest = Anchor("Harvest");
                var lantern = Anchor("Lantern");
                var colliders = new GameObject("Ranch collision").transform;
                colliders.SetParent(root.transform, false);
                AddCollider(colliders, "Yard floor", new Vector3(0f, .065f, -.43f), new Vector3(5.38f, .22f, 3.98f));
                AddCollider(colliders, "Back rails", new Vector3(0f, .66f, -2.31f), new Vector3(4.59f, .77f, .18f));
                foreach (int side in new[] { -1, 1 })
                {
                    AddCollider(colliders, "Side rails", new Vector3(2.52f * side, .66f, -.22f), new Vector3(.18f, .77f, 3.16f));
                    AddCollider(colliders, "Front rails", new Vector3(1.52f * side, .66f, 1.38f), new Vector3(1.88f, .77f, .18f));
                }

                AddCollider(colliders, "Feed trough", intake.position - Vector3.up * .071f, new Vector3(1.48f, .14f, .96f));
                AddCollider(colliders, "Harvest tray", harvest.position - Vector3.up * .071f, new Vector3(1.48f, .14f, .96f));
                var magic = CreateMagic(lantern);

                var visuals = new SerializedObject(root.AddComponent<MagicRanchVisuals>());
                Ref(visuals, "rabbitModel", rabbit);
                Ref(visuals, "intake", intake);
                Ref(visuals, "harvest", harvest);
                Ref(visuals, "nursery", Anchor("Nursery"));
                Ref(visuals, "lantern", lantern);
                Ref(visuals, "magic", magic);
                var homes = visuals.FindProperty("homes");
                homes.arraySize = 3;
                for (int i = 0; i < homes.arraySize; i++)
                    homes.GetArrayElementAtIndex(i).objectReferenceValue = Anchor($"Home{i + 1}");
                visuals.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log($"Baked Magic Ranch with {art.GetComponentsInChildren<MeshRenderer>().Length} mesh groups " +
                    $"and tray anchors {intake.position} / {harvest.position}.");
            }
            finally { Object.DestroyImmediate(root); }
            AssetDatabase.SaveAssets();
        }

        static GameObject LoadRabbit()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(RabbitPath);
            if (existing != null) return existing;
            const string demo = "Assets/00.Main/06.Scene/Demo.unity";
            var scene = SceneManager.GetSceneByPath(demo);
            bool openScene = !scene.isLoaded;
            if (openScene) scene = EditorSceneManager.OpenScene(demo, OpenSceneMode.Additive);
            var root = new GameObject("LeafEarRabbit");
            try
            {
                var encounter = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<DewwindRabbit>(true)).First();
                var source = (GameObject)new SerializedObject(encounter).FindProperty("rabbit").objectReferenceValue;
                var clone = Object.Instantiate(source, root.transform, false);
                clone.SetActive(true);
                clone.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var renderers = clone.GetComponentsInChildren<MeshRenderer>(true);
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                clone.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                return PrefabUtility.SaveAsPrefabAsset(root, RabbitPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
                if (openScene) EditorSceneManager.CloseScene(scene, true);
            }
        }

        static ParticleSystem CreateMagic(Transform parent)
        {
            var emitter = new GameObject("Husbandry magic");
            emitter.transform.SetParent(parent, false);
            var particles = emitter.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.playOnAwake = false;
            main.startSpeed = .22f;
            main.startLifetime = .84f;
            main.startSize = new ParticleSystem.MinMaxCurve(.11f, .23f);
            main.startColor = new Color(.63f, 1f, .79f, .76f);
            main.maxParticles = 18;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .26f;
            var emission = particles.emission;
            emission.rateOverTime = 9f;
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var renderer = emitter.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(RanchArt + "/Ranch motes.mat");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return particles;
        }

        static void AddCollider(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.AddComponent<BoxCollider>().size = size;
        }

        static void Ref(SerializedObject data, string name, Object value) =>
            data.FindProperty(name).objectReferenceValue = value;
    }
}
