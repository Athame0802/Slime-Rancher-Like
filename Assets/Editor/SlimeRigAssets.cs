using System;
using System.Collections.Generic;
using SlimePrototype;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    public static class SlimeRigAssets
    {
        const string Models = "Assets/00.Main/04.Prefab/Resources/Slimes";
        const string Assets = "Assets/00.Main/05.Animation/Slimes";
        const string Lift = "Lift";
        const string Gel = "Lift/Gel";
        const string Crown = "Lift/Gel/Crown";

        [MenuItem("Tools/Slime Workshop/Generate Generic Slime Assets")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Folder("Assets/00.Main", "05.Animation");
            Folder("Assets/00.Main/05.Animation", "Slimes");
            Folder(Assets, "Materials");
            var preview = SlimePrototypeBody.CreatePreviewMesh();
            preview.name = "Jelly Mesh";
            var mesh = StoreAsset(preview, Assets + "/Jelly Mesh.asset");

            var controller = BuildController();
            var temporary = new GameObject("Model");
            MakeBones(temporary.transform);
            var baked = AvatarBuilder.BuildGenericAvatar(temporary, "");
            Object.DestroyImmediate(temporary);
            if (!baked.isValid || baked.isHuman) throw new InvalidOperationException("Generic slime Avatar failed.");
            baked.name = "Slime Generic Avatar";
            var avatar = StoreAsset(baked, Assets + "/Slime Generic Avatar.asset");

            foreach (SlimeKind kind in Enum.GetValues(typeof(SlimeKind))) SaveFieldPrefab(kind, mesh, avatar, controller);
            SaveForeman(mesh, avatar, controller);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/Slime Workshop/Generate Shellway Slimes")]
        public static void GenerateShellway() => GenerateRegional(ShellwaySlimeVisuals.IsShellway);

        [MenuItem("Tools/Slime Workshop/Generate Emberglass Slimes")]
        public static void GenerateEmberglass()
        {
            EmberglassWildlifeAssets.GenerateSlimeAccessories();
            GenerateRegional(EmberglassSlimeVisuals.Contains);
        }

        [MenuItem("Tools/Slime Workshop/Generate Echolime Slimes")]
        public static void GenerateEcholime()
        {
            EcholimeSlimeVisuals.BakeMaterials();
            GenerateRegional(EcholimeSlimeVisuals.Contains);
        }

        [MenuItem("Tools/Slime Workshop/Generate Moonmist Slimes")]
        public static void GenerateMoonmist()
        {
            MoonmistSlimeVisuals.BakeMaterials();
            GenerateRegional(MoonmistSlimeVisuals.Contains);
        }

        static void GenerateRegional(Func<SlimeKind, bool> includes)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Assets + "/Jelly Mesh.asset");
            var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(Assets + "/Slime Generic Avatar.asset");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Assets + "/Slime Motion.controller");
            if (mesh == null || avatar == null || controller == null)
                throw new InvalidOperationException("The shared slime rig assets are missing.");
            foreach (SlimeKind kind in Enum.GetValues(typeof(SlimeKind)))
                if (includes(kind)) SaveFieldPrefab(kind, mesh, avatar, controller);
            AssetDatabase.SaveAssets();
        }

        static T StoreAsset<T>(T baked, string path) where T : Object
        {
            var stored = AssetDatabase.LoadAssetAtPath<T>(path);
            if (stored == null)
            {
                AssetDatabase.CreateAsset(baked, path);
                return baked;
            }
            EditorUtility.CopySerialized(baked, stored);
            Object.DestroyImmediate(baked);
            return stored;
        }

        static void Folder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        static void SaveFieldPrefab(SlimeKind kind, Mesh mesh, Avatar avatar, AnimatorController controller)
        {
            string name = kind + "Slime";
            string path = Models + "/" + name + ".prefab";
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            var root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(name);
            try
            {
                var agent = root.GetComponent<SlimeAgent>() ?? root.AddComponent<SlimeAgent>();
                var motor = root.GetComponent<CharacterController>();
                var body = root.GetComponentInChildren<SlimePrototypeBody>();
                var model = Child(root.transform, "Model");
                bool newRig = model.Find(Lift) == null;
                // Rock was authored as a Pink variant and inherits the new rig as soon as Pink is saved.
                bool setupSpecies = newRig || (kind == SlimeKind.Rock && model.Find(Crown + "/Stone 0") == null);
                if (setupSpecies)
                {
                    var serialized = new SerializedObject(agent);
                    serialized.FindProperty("kind").enumValueIndex = (int)kind;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    agent.magic = kind == SlimeKind.Fire || kind == SlimeKind.Water ? 0 : 1;
                    agent.fire = kind == SlimeKind.Fire ? 1 : 0;
                    agent.water = kind == SlimeKind.Water ? 1 : 0;
                    agent.mining = kind == SlimeKind.Rock ? 1 : 0;
                    agent.carrying = kind == SlimeKind.Fire ? 0 : 1;
                    agent.moveSpeed = kind == SlimeKind.Rock ? 1.18f : kind == SlimeKind.Water ? 1.52f : 1.38f;
                    if (kind == SlimeKind.RainbowPod)
                    {
                        agent.magic = 2;
                        agent.water = 2;
                        agent.wanderRadius = 1.2f;
                    }
                    if (kind is >= SlimeKind.Dewseed and <= SlimeKind.Windseed)
                    {
                        (agent.magic, agent.water, agent.carrying, agent.crafting) = kind switch
                        {
                            SlimeKind.Dewseed => (1, 1, 0, 0),
                            SlimeKind.LeafParasol => (1, 0, 1, 1),
                            SlimeKind.FurrowPencil => (1, 0, 0, 1),
                            SlimeKind.ApplePeel => (1, 0, 1, 1),
                            SlimeKind.FlowerClock => (2, 0, 1, 0),
                            SlimeKind.StrawPillow => (1, 1, 0, 1),
                            SlimeKind.SeedMirror => (1, 1, 1, 0),
                            _ => (4, 1, 2, 0)
                        };
                        if (kind == SlimeKind.Windseed) agent.wanderRadius = 1.15f;
                    }
                    if (ShellwaySlimeVisuals.IsShellway(kind)) ShellwaySlimeVisuals.ApplyStats(agent, kind);
                    motor.height = 1f;
                    motor.radius = 0.44f;
                    motor.center = new Vector3(0f, 0.5f, 0f);
                    motor.skinWidth = 0.025f;
                    motor.stepOffset = 0.18f;
                    motor.minMoveDistance = 0f;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(agent);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(motor);
                }

                if (EmberglassSlimeVisuals.Contains(kind)) EmberglassSlimeVisuals.ApplyStats(agent, kind);
                MakeBones(model);
                SetAnimator(model, avatar, controller);
                if (body == null) body = Child(model.Find(Gel), "Body").gameObject.AddComponent<SlimePrototypeBody>();
                body.transform.SetParent(model.Find(Gel), false);
                StyleBody(body, kind);
                FitBody(body, model.Find(Crown), kind);
                if (ShellwaySlimeVisuals.IsShellway(kind)) ShellwaySlimeVisuals.Style(body, kind);
                RemoveSideFins(model);
                MakeDetails(model, agent, body, kind);
                PrefabUtility.RecordPrefabInstancePropertyModifications(body);
                SetupBody(name, body, mesh, kind is SlimeKind.Clear or SlimeKind.RainbowPod or SlimeKind.WaterClock or SlimeKind.GlassFilm or SlimeKind.MistLantern);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }

        static void SaveForeman(Mesh mesh, Avatar avatar, AnimatorController controller)
        {
            const string path = Models + "/ForemanSlime.prefab";
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            var root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject("ForemanSlime");
            try
            {
                MakeBones(root.transform);
                SetAnimator(root.transform, avatar, controller);
                var body = root.GetComponentInChildren<SlimePrototypeBody>();
                if (body == null)
                    body = Child(root.transform.Find(Gel), "Body").gameObject.AddComponent<SlimePrototypeBody>();
                StyleBody(body, SlimeKind.Pink);
                var crown = root.transform.Find(Crown);
                FitBody(body, crown, null);
                body.bodyColor = new Color(0.56f, 0.81f, 0.25f);
                body.silhouette = SlimeSilhouette.Pudding;
                body.expression = SlimeExpression.Happy;
                body.useDistanceLOD = false;
                body.cullOutsideCamera = false;
                RemoveSideFins(root.transform);
                var cap = AssetMaterial("Helmet Gold", new Color(1f, 0.74f, 0.22f));
                var stripe = AssetMaterial("Helmet Rim", new Color(0.91f, 0.54f, 0.13f));
                Piece("Safety dome", PrimitiveType.Sphere, crown, new Vector3(0.82f, 0.33f, 0.79f),
                    new Vector3(0f, 0.053f, -0.028f), cap);
                Piece("Visor", PrimitiveType.Cylinder, crown, new Vector3(0.92f, 0.023f, 0.96f),
                    new Vector3(0f, -0.018f, 0.046f), stripe);
                Piece("Ridge", PrimitiveType.Sphere, crown, new Vector3(0.13f, 0.09f, 0.52f),
                    new Vector3(0f, 0.177f, -0.030f), cap);
                var badge = AssetMaterial("Helmet Badge", new Color(1f, 0.93f, 0.77f));
                Piece("Badge", PrimitiveType.Sphere, crown, new Vector3(0.15f, 0.085f, 0.043f),
                    new Vector3(0f, 0.069f, 0.360f), badge);
                SetupBody("ForemanSlime", body, mesh, false);
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }

        static void StyleBody(SlimePrototypeBody body, SlimeKind kind)
        {
            (body.bodyColor, body.finish, body.silhouette) = kind switch
            {
                SlimeKind.Clear => (new Color(0.39f, 0.74f, 0.98f, 0.60f), SlimeFinish.Clear, SlimeSilhouette.Pudding),
                SlimeKind.RainbowPod => (new Color(.714f, .541f, .906f, .47f), SlimeFinish.Clear, SlimeSilhouette.Pudding),
                SlimeKind.Dewseed => (new Color(.345f, .804f, .722f), SlimeFinish.Water, SlimeSilhouette.Classic),
                SlimeKind.LeafParasol => (new Color(.651f, .839f, .420f), SlimeFinish.Jelly, SlimeSilhouette.Pudding),
                SlimeKind.FurrowPencil => (new Color(.678f, .561f, .769f), SlimeFinish.Jelly, SlimeSilhouette.Pudding),
                SlimeKind.ApplePeel => (new Color(.980f, .773f, .486f), SlimeFinish.Jelly, SlimeSilhouette.Classic),
                SlimeKind.FlowerClock => (new Color(1f, .816f, .522f), SlimeFinish.Jelly, SlimeSilhouette.Classic),
                SlimeKind.StrawPillow => (new Color(.933f, .694f, .459f), SlimeFinish.Jelly, SlimeSilhouette.Pudding),
                SlimeKind.SeedMirror => (new Color(.580f, .718f, .808f), SlimeFinish.Jelly, SlimeSilhouette.Pudding),
                SlimeKind.Windseed => (new Color(.569f, .784f, .675f), SlimeFinish.Jelly, SlimeSilhouette.Classic),
                SlimeKind.Rock => (new Color(0.65f, 0.46f, 0.87f), SlimeFinish.Stone, SlimeSilhouette.Boulder),
                SlimeKind.Fire => (new Color(1f, 0.45f, 0.22f), SlimeFinish.Ember, SlimeSilhouette.Flame),
                SlimeKind.Water => (new Color(0.21f, 0.82f, 0.88f), SlimeFinish.Water, SlimeSilhouette.Droplet),
                _ => (new Color(0.98f, 0.43f, 0.64f), SlimeFinish.Jelly, SlimeSilhouette.Eared)
            };
            body.eyeSpacing = SlimePrototypeBody.DefaultEyeSpacing;
            body.gloss = kind == SlimeKind.Rock ? 0.75f : kind == SlimeKind.Clear ? 0.99f : 0.92f;
            body.expression = SlimeExpression.Pleased;
        }

        internal static void FitBody(SlimePrototypeBody body, Transform crown, SlimeKind? kind)
        {
            (body.bodyWidth, body.restHeight, body.topTaper) = kind switch
            {
                SlimeKind.Rock => (0.60f, 0.94f, 0.57f),
                SlimeKind.Water => (0.59f, 0.96f, 0.60f),
                SlimeKind.Clear => (0.59f, 0.92f, 0.58f),
                SlimeKind.Dewseed => (.57f, .99f, .64f),
                SlimeKind.LeafParasol => (.62f, .87f, .59f),
                SlimeKind.FurrowPencil => (.60f, .91f, .60f),
                SlimeKind.FlowerClock => (.56f, .94f, .62f),
                SlimeKind.StrawPillow => (.67f, .80f, .56f),
                SlimeKind.SeedMirror => (.57f, .98f, .66f),
                SlimeKind.RainbowPod => (.59f, 1.02f, .63f),
                SlimeKind.Windseed => (.56f, 1f, .66f),
                null => (0.56f, 0.90f, 0.58f),
                _ => (0.59f, 0.95f, 0.59f)
            };
            body.baseRoundness = 0.24f;
            crown.localPosition = kind switch
            {
                SlimeKind.Fire => new Vector3(-0.050f, body.restHeight - 0.13f, 0f),
                SlimeKind.Water => new Vector3(-0.030f, body.restHeight - 0.12f, 0f),
                SlimeKind.Rock => Vector3.up * (body.restHeight - 0.035f),
                null => Vector3.up * (body.restHeight - 0.075f),
                _ => Vector3.up * (body.restHeight - 0.05f)
            };
        }

        static void MakeBones(Transform model)
        {
            Transform gel = Child(Child(model, Lift), "Gel");
            Child(gel, "Crown").localPosition = Vector3.up * 0.785f;
            Child(gel, "Left").localPosition = new Vector3(-0.47f, 0.24f, 0.16f);
            Child(gel, "Right").localPosition = new Vector3(0.47f, 0.24f, 0.16f);
        }

        static Transform Child(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing;
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        static void SetAnimator(Transform model, Avatar avatar, AnimatorController controller)
        {
            var rig = model.GetComponent<SlimeRig>() ?? model.gameObject.AddComponent<SlimeRig>();
            var animator = rig.GetComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        static void SetupBody(string name, SlimePrototypeBody body, Mesh mesh, bool transparent)
        {
            string path = Assets + "/Materials/" + name + " Body.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("SlimePrototype/Crowd")) { enableInstancing = true };
                AssetDatabase.CreateAsset(material, path);
            }
            body.ConfigurePreviewMaterial(material);
            if (transparent)
            {
                material.SetOverrideTag("RenderType", "Transparent");
                material.renderQueue = (int)RenderQueue.Transparent;
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0);
                var serialized = new SerializedObject(body);
                serialized.FindProperty("materialOverride").objectReferenceValue = material;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            body.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = body.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (transparent) renderer.shadowCastingMode = ShadowCastingMode.On;
            EditorUtility.SetDirty(material);
        }

        static void RemoveSideFins(Transform model)
        {
            foreach (string side in new[] { "Left", "Right" })
            {
                var fin = model.Find(Gel + "/" + side + "/Fin");
                if (fin != null) Object.DestroyImmediate(fin.gameObject);
            }
        }

        static void MakeDetails(Transform model, SlimeAgent agent, SlimePrototypeBody body, SlimeKind kind)
        {
            if (MoonmistSlimeVisuals.Contains(kind))
            {
                MoonmistSlimeVisuals.Configure(agent, body, model.Find(Gel), kind);
                return;
            }
            if (EcholimeSlimeVisuals.Contains(kind))
            {
                EcholimeSlimeVisuals.Configure(agent, body, model.Find(Gel), kind);
                return;
            }
            if (EmberglassSlimeVisuals.Contains(kind))
            {
                EmberglassSlimeVisuals.Attach(body, model.Find(Gel), kind);
                return;
            }
            if (ShellwaySlimeVisuals.IsShellway(kind))
            {
                ShellwaySlimeVisuals.Attach(body, model.Find(Gel), kind);
                return;
            }
            if (kind >= SlimeKind.RainbowPod && kind <= SlimeKind.Windseed)
            {
                DewwindSlimeMeshes.Attach(agent, body, model.Find(Gel), kind);
                return;
            }
            Transform crown = model.Find(Crown);
            if (kind == SlimeKind.Rock)
            {
                var stone = AssetMaterial("Stone Gray", new Color(0.55f, 0.44f, 0.81f));
                var crystal = AssetMaterial("Stone Highlight", new Color(0.77f, 0.64f, 0.99f));
                var facets = SaveCrest("Gem Crown", 6, new[]
                {
                    new Vector4(0.00f,0,0.28f,0.30f), new Vector4(0.17f,0,0.49f,0.45f),
                    new Vector4(0.63f,0.06f,0.38f,0.39f), new Vector4(0.91f,0.12f,0.14f,0.19f)
                }, faceted: true);
                for (int i = -1; i <= 1; i++)
                    Piece("Stone " + i, PrimitiveType.Cube, crown, new Vector3(0.23f, i == 0 ? 0.24f : 0.18f, 0.21f),
                        new Vector3(i * 0.18f, -0.053f - Mathf.Abs(i) * 0.04f, -0.026f),
                        i == 0 ? crystal : stone, new Vector3(8f, 24f+i*18f, -i * 17f), facets);
            }
            if (kind == SlimeKind.Fire)
            {
                var flame = AssetMaterial("Flame Orange", new Color(1f, 0.62f, 0.16f));
                var tip = AssetMaterial("Flame Yellow", new Color(1f, 0.88f, 0.43f));
                var plume = SaveFlameCrest();
                Piece("Flame", PrimitiveType.Sphere, crown, new Vector3(0.41f, 0.37f, 0.29f),
                    new Vector3(-0.025f, 0.024f, -0.063f), flame, new Vector3(-10f, 0f, -8f), plume);
                Piece("Hot tip", PrimitiveType.Sphere, crown, new Vector3(0.25f, 0.26f, 0.17f),
                    new Vector3(0.008f, 0.040f, 0.021f), tip, new Vector3(-10f, 0f, -15f), plume);
            }
            if (kind == SlimeKind.Water)
            {
                var wave = AssetMaterial("Water Foam", new Color(0.64f, 0.94f, 1f));
                var drop = SaveCrest("Water Crest", 24, new[]
                {
                    new Vector4(0.00f,0,0.29f,0.31f), new Vector4(0.15f,0,0.49f,0.45f),
                    new Vector4(0.35f,0.02f,0.47f,0.41f), new Vector4(0.55f,0.07f,0.37f,0.32f),
                    new Vector4(0.76f,0.15f,0.24f,0.22f), new Vector4(0.94f,0.25f,0.07f,0.08f)
                });
                Piece("Wave crest", PrimitiveType.Sphere, crown, new Vector3(0.39f, 0.28f, 0.30f),
                    new Vector3(-0.071f, -0.01f, -0.037f), wave, new Vector3(11f, 0f, 13f), drop);
                Piece("Water bead", PrimitiveType.Sphere, crown, new Vector3(0.12f, 0.10f, 0.11f),
                    new Vector3(0.155f, 0.063f, 0.009f), wave);
            }
        }

        static Material AssetMaterial(string name, Color color)
        {
            var material = new Material(Shader.Find("SlimePrototype/Jelly Accent")) { name = name };
            material.SetColor("_JellyAccentTint", color);
            return StoreAsset(material, Assets + "/Materials/" + name + ".mat");
        }

        static void Piece(string name, PrimitiveType type, Transform parent, Vector3 size,
            Vector3 position, Material material, Vector3 rotation = default, Mesh customMesh = null)
        {
            var piece = parent.Find(name)?.gameObject;
            if (piece == null)
            {
                piece = GameObject.CreatePrimitive(type);
                piece.name = name;
                Object.DestroyImmediate(piece.GetComponent<Collider>());
                piece.transform.SetParent(parent, false);
            }
            piece.transform.localPosition = position;
            piece.transform.localScale = size;
            piece.transform.localRotation = Quaternion.Euler(rotation);
            var renderer = piece.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (customMesh != null)
            {
                var filter = piece.GetComponent<MeshFilter>();
                filter.sharedMesh = customMesh;
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(piece.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }

        internal static Mesh SaveFlameCrest()
        {
            var profile = new[]
            {
                new Vector4(0.00f, 0f, 0.28f, 0.31f),
                new Vector4(0.17f, -0.02f, 0.49f, 0.43f),
                new Vector4(0.36f, -0.09f, 0.45f, 0.38f),
                new Vector4(0.57f, -0.13f, 0.30f, 0.27f),
                new Vector4(0.76f, -0.08f, 0.18f, 0.17f),
                new Vector4(0.93f, 0.066f, 0.067f, 0.073f),
                new Vector4(1.00f, 0.100f, 0f, 0f)
            };
            var offset = CrestProfile(profile, p => p.y);
            // Interpolate squared radii so the surface rounds into the tip.
            var width = CrestProfile(profile, p => p.z * p.z);
            var depth = CrestProfile(profile, p => p.w * p.w);
            var rings = new Vector4[26];
            for (int i = 0; i < rings.Length; i++)
            {
                float t = i / (float)rings.Length;
                float height = t * (2f - t);
                rings[i] = new Vector4(height, offset.Evaluate(height), Mathf.Sqrt(Mathf.Max(0f, width.Evaluate(height))),
                    Mathf.Sqrt(Mathf.Max(0f, depth.Evaluate(height))));
            }
            return SaveCrest("Flame Crest", 40, rings, tipOffset: profile[^1].y);
        }

        static AnimationCurve CrestProfile(Vector4[] profile, Func<Vector4, float> channel)
        {
            var keys = Array.ConvertAll(profile, p => new Keyframe(p.x, channel(p)));
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) curve.SmoothTangents(i, 0.25f);
            return curve;
        }

        // Each ring describes height, lateral offset, and the two radii of an accent.
        static Mesh SaveCrest(string name, int sides, Vector4[] rings, bool faceted = false, float? tipOffset = null)
        {
            var vertices = new List<Vector3>(sides * rings.Length + 2);
            var triangles = new List<int>();
            foreach (var ring in rings)
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * (2f * Mathf.PI / sides);
                    vertices.Add(new Vector3(ring.y + Mathf.Cos(angle) * ring.z, ring.x, Mathf.Sin(angle) * ring.w));
                }

            int bottom = vertices.Count;
            vertices.Add(new Vector3(rings[0].y, rings[0].x, 0f));
            int top = vertices.Count;
            vertices.Add(new Vector3(tipOffset ?? (rings[^1].y + 0.033f), 1f, 0f));
            int last = (rings.Length - 1) * sides;
            for (int side = 0; side < sides; side++)
            {
                int next = (side + 1) % sides;
                AddTriangle(triangles, bottom, side, next);
                AddTriangle(triangles, top, last + next, last + side);
                for (int ring = 0; ring < rings.Length - 1; ring++)
                {
                    int a = ring * sides + side, b = ring * sides + next;
                    AddTriangle(triangles, a, a + sides, b);
                    AddTriangle(triangles, b, a + sides, b + sides);
                }
            }
            if (faceted)
            {
                var corners = new List<Vector3>(triangles.Count);
                foreach (int index in triangles) corners.Add(vertices[index]);
                vertices = corners;
                for (int i = 0; i < triangles.Count; i++) triangles[i] = i;
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return StoreAsset(mesh, Assets + "/" + name + ".asset");
        }

        static void AddTriangle(List<int> triangles, int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        static AnimatorController BuildController()
        {
            string path = Assets + "/Slime Motion.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path) ??
                AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            foreach (SlimeMotion motion in Enum.GetValues(typeof(SlimeMotion)))
            {
                var state = Array.Find(machine.states, child => child.state.name == motion.ToString()).state
                    ?? machine.AddState(motion.ToString());
                string clipPath = Assets + "/" + motion + ".anim";
                state.motion = StoreAsset(BuildClip(motion), clipPath);
                state.writeDefaultValues = true;
                if (motion == SlimeMotion.Idle) machine.defaultState = state;
                EditorUtility.SetDirty(state);
            }
            return controller;
        }

        // Each row describes time, height, vertical squash, side lean, forward tilt, and arm wave.
        readonly struct Pose
        {
            public readonly float Time, Height, Squash, Roll, Pitch, Wave;
            public Pose(float time, float height, float squash, float roll, float pitch, float wave)
            {
                Time = time; Height = height; Squash = squash; Roll = roll; Pitch = pitch; Wave = wave;
            }
        }

        internal static AnimationClip BuildClip(SlimeMotion motion)
        {
            var poses = motion switch
            {
                SlimeMotion.Wander => new[] { P(0, 0, 1), P(1f, 0, 1) },
                SlimeMotion.Farm => new[] { P(0, 0, 1), P(.24f, 0, .91f), P(.49f, .07f, 1.035f, 0, -2, 9), P(.72f, 0, .94f), P(1.1f, 0, 1) },
                SlimeMotion.Mine => new[] { P(0, 0, 1), P(.21f, 0, .93f, 0, -3), P(.4f, .085f, 1.04f, 0, -4, 11), P(.57f, 0, .88f, 0, 5), P(1f, 0, 1) },
                SlimeMotion.Smelt => new[] { P(0, 0, 1), P(.28f, 0, .94f, 0, -4), P(.51f, .055f, 1.055f, 0, 5, 9), P(.8f, 0, .93f, 0, 4), P(1.2f, 0, 1) },
                SlimeMotion.Wash => new[] { P(0, 0, 1), P(.34f, .04f, .95f, -6, 0, 9), P(.66f, .065f, 1.025f, 6, 0, -9), P(.91f, 0, .92f), P(1.25f, 0, 1) },
                SlimeMotion.Carry => new[] { P(0, 0, 1, 0, 0, 7), P(1f, 0, 1, 0, 0, 7) },
                SlimeMotion.Hungry => new[] { P(0, 0, .86f), P(.8f, 0, .88f), P(1.6f, 0, .86f) },
                SlimeMotion.Eat => new[] { P(0,0,1), P(.12f,0,1.035f), P(.22f,0,.94f), P(.32f,0,1.025f), P(.43f,0,.95f), P(.53f,0,1.025f), P(.63f,0,.96f), P(.78f,0,1) },
                SlimeMotion.Cheer => new[] { P(0, 0, 1), P(.12f, 0, .89f), P(.31f, .115f, 1.05f, 0, -3, 12), P(.52f, 0, .91f), P(.68f, 0, 1) },
                SlimeMotion.Order => new[] { P(0, 0, 1), P(.13f, 0, .87f), P(.31f, .18f, 1.08f, 3, -4, 15), P(.55f, 0, .90f, 0, 2), P(.8f, 0, 1) },
                _ => new[] { P(0, 0, 1), P(.9f, 0, .98f), P(1.8f, 0, 1) }
            };

            var clip = new AnimationClip { name = motion.ToString(), frameRate = 60f };
            Curve(clip, Lift, "m_LocalPosition.y", poses, p => p.Height);
            Curve(clip, Gel, "m_LocalScale.y", poses, p => p.Squash);
            Curve(clip, Gel, "m_LocalScale.x", poses, p => 1f / Mathf.Sqrt(p.Squash));
            Curve(clip, Gel, "m_LocalScale.z", poses, p => 1f / Mathf.Sqrt(p.Squash));
            Curve(clip, Gel, "localEulerAnglesRaw.z", poses, p => p.Roll);
            Curve(clip, Gel, "localEulerAnglesRaw.x", poses, p => p.Pitch);
            Curve(clip, Crown, "localEulerAnglesRaw.z", poses, p => -0.35f * p.Roll);
            Curve(clip, Gel + "/Left", "localEulerAnglesRaw.z", poses, p => -p.Wave);
            Curve(clip, Gel + "/Right", "localEulerAnglesRaw.z", poses, p => p.Wave);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = motion != SlimeMotion.Eat && motion != SlimeMotion.Cheer && motion != SlimeMotion.Order;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        static Pose P(float time, float height, float squash, float roll = 0, float pitch = 0, float wave = 0) =>
            new Pose(time, height, squash, roll, pitch, wave);

        static void Curve(AnimationClip clip, string path, string property, Pose[] poses, Func<Pose, float> value)
        {
            var keys = Array.ConvertAll(poses, p => new Keyframe(p.Time, value(p)));
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) curve.SmoothTangents(i, 0.28f);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), curve);
        }
    }
}
