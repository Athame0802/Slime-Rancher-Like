using System;
using System.Linq;
using SlimePrototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    internal static class ShellwaySlimeVisuals
    {
        const string Art = "Assets/00.Main/02.Art/Models/ShellwaySlimes/";
        const string Palette = Art + "Shellway Slime Palette.mat";
        const string Meshes = Art + "Shellway Slime Meshes.asset";

        [Serializable] sealed class Collection { public Model[] models; }
        [Serializable] sealed class Model { public string name; public Part[] parts; }
        [Serializable] sealed class Part { public string name; public float[] vertices, normals; public Surface[] surfaces; }
        [Serializable] sealed class Surface { public string color; public int[] triangles; }

        internal static bool IsShellway(SlimeKind kind) => kind is >= SlimeKind.PebbleTowel and <= SlimeKind.FootprintInk;

        internal static void ApplyStats(SlimeAgent agent, SlimeKind kind)
        {
            (agent.magic, agent.water, agent.carrying, agent.crafting) = kind switch
            {
                SlimeKind.PebbleTowel => (0, 2, 1, 0),
                SlimeKind.CoralPincer or SlimeKind.SaltStar => (0, 1, 1, 1),
                SlimeKind.SoapCrest => (1, 2, 0, 0),
                SlimeKind.WaveDrum => (0, 3, 1, 0),
                SlimeKind.ShellHorn => (0, 1, 3, 0),
                SlimeKind.KelpKnot => (0, 2, 3, 0),
                SlimeKind.WaterClock => (1, 4, 1, 1),
                SlimeKind.FoamStamp => (1, 5, 3, 0),
                _ => (0, 0, 0, 0)
            };
            agent.wanderRadius = kind is SlimeKind.FoamStamp or SlimeKind.WaterClock ? 1.2f : 2.85f;
        }

        internal static void Style(SlimePrototypeBody body, SlimeKind kind)
        {
            var (width, height, color) = kind switch
            {
                SlimeKind.PebbleTowel => (.54f, .84f, "8AAAB9"),
                SlimeKind.CoralPincer => (.55f, .91f, "EAA287"),
                SlimeKind.SoapCrest => (.54f, .91f, "9BD5C9"),
                SlimeKind.SaltStar => (.55f, .87f, "A3C8E9"),
                SlimeKind.WaveDrum => (.59f, .86f, "70A7C8"),
                SlimeKind.ShellHorn => (.52f, .93f, "B7A1D6"),
                SlimeKind.KelpKnot => (.57f, .86f, "70B49F"),
                SlimeKind.WaterClock => (.54f, .99f, "9EDCE1"),
                SlimeKind.FoamStamp => (.57f, 1.01f, "65AFB0"),
                _ => (.52f, .88f, "7087A8")
            };
            body.bodyWidth = width;
            body.restHeight = height;
            body.silhouette = SlimeSilhouette.Classic;
            body.finish = kind == SlimeKind.WaterClock ? SlimeFinish.Clear : SlimeFinish.Jelly;
            ColorUtility.TryParseHtmlString("#" + color, out body.bodyColor);
            if (kind == SlimeKind.WaterClock) body.bodyColor.a = .69f;
        }

        internal static void Attach(SlimePrototypeBody body, Transform gel, SlimeKind species)
        {
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(Art + "ShellwaySlimeParts.json");
            if (text == null) throw new InvalidOperationException("The Blender coastal slime meshes are missing.");
            var model = JsonUtility.FromJson<Collection>(text.text).models.Single(m => m.name == species.ToString());
            var prior = gel.Find("Shellway appearance");
            if (prior != null) Object.DestroyImmediate(prior.gameObject);
            var art = Node(gel, "Shellway appearance");
            var meshes = AssetDatabase.LoadAllAssetsAtPath(Meshes).OfType<Mesh>().ToDictionary(v => v.name);
            var materials = AssetDatabase.LoadAllAssetsAtPath(Palette).OfType<Material>().ToDictionary(v => v.name);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Transform head = null, front = null, highFront = null, tail = null, liquid = null;
            foreach (var part in model.parts)
            {
                string name = part.name;
                Transform mount = art;
                if (name.StartsWith("Head_", StringComparison.Ordinal))
                    mount = head ??= Mount(art, body, SlimeAttachmentAnchor.Head, .98f);
                else if (name.StartsWith("Chest_", StringComparison.Ordinal))
                    mount = species == SlimeKind.FoamStamp
                        ? highFront ??= Mount(art, body, SlimeAttachmentAnchor.Surface, .78f)
                        : front ??= Mount(art, body, SlimeAttachmentAnchor.Surface, .37f);
                else if (name.StartsWith("Tail_", StringComparison.Ordinal))
                    mount = tail ??= TailPivot(art, body);
                else if (name.StartsWith("Water_", StringComparison.Ordinal))
                    mount = liquid ??= Node(art, "Rising water").gameObject.AddComponent<SlimeWaterLevel>().transform;

                string id = model.name + " " + name;
                bool exists = meshes.TryGetValue(id, out var stored);
                var mesh = new Mesh { name = id, vertices = Vectors(part.vertices), normals = Vectors(part.normals) };
                mesh.subMeshCount = part.surfaces.Length;
                for (int i = 0; i < part.surfaces.Length; i++) mesh.SetTriangles(part.surfaces[i].triangles, i);
                mesh.RecalculateBounds();
                if (exists)
                {
                    EditorUtility.CopySerialized(mesh, stored);
                    Object.DestroyImmediate(mesh);
                }
                else
                {
                    stored = mesh;
                    if (meshes.Count == 0) AssetDatabase.CreateAsset(mesh, Meshes);
                    else AssetDatabase.AddObjectToAsset(mesh, Meshes);
                    meshes.Add(id, mesh);
                }

                var piece = Node(art, name);
                if (species == SlimeKind.KelpKnot && mount == front) piece.localPosition = Vector3.down * .095f;
                if (mount != art) piece.SetParent(mount, true);
                piece.gameObject.AddComponent<MeshFilter>().sharedMesh = stored;
                var renderer = piece.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = part.surfaces.Select(surface =>
                {
                    if (materials.TryGetValue(surface.color, out var existing)) return existing;
                    var material = new Material(lit) { name = surface.color };
                    ColorUtility.TryParseHtmlString("#" + surface.color, out var tint);
                    material.SetColor("_BaseColor", tint);
                    material.SetFloat("_Smoothness", .55f);
                    if (materials.Count == 0) AssetDatabase.CreateAsset(material, Palette);
                    else AssetDatabase.AddObjectToAsset(material, Palette);
                    materials.Add(surface.color, material);
                    return material;
                }).ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static Vector3[] Vectors(float[] flat)
        {
            var points = new Vector3[flat.Length / 3];
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector3(flat[i * 3], flat[i * 3 + 1], flat[i * 3 + 2]);
            return points;
        }

        static Transform Mount(Transform parent, SlimePrototypeBody body, SlimeAttachmentAnchor anchor, float height)
        {
            var mount = Node(parent, anchor + " attachment");
            var attachment = mount.gameObject.AddComponent<SlimeAttachment>();
            attachment.body = body;
            attachment.anchor = anchor;
            attachment.height = height;
            attachment.Refresh();
            return mount;
        }

        static Transform TailPivot(Transform parent, SlimePrototypeBody body)
        {
            var mount = Mount(parent, body, SlimeAttachmentAnchor.Tail, .29f);
            var pivot = Node(mount, "Brush tail pivot");
            var sway = new SerializedObject(mount.gameObject.AddComponent<SlimeTailSway>());
            sway.FindProperty("body").objectReferenceValue = body;
            sway.FindProperty("joints").arraySize = 1;
            sway.FindProperty("joints").GetArrayElementAtIndex(0).objectReferenceValue = pivot;
            sway.FindProperty("swayAngle").floatValue = 11f;
            sway.ApplyModifiedPropertiesWithoutUndo();
            return pivot;
        }

        static Transform Node(Transform parent, string name)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            return node;
        }
    }
}