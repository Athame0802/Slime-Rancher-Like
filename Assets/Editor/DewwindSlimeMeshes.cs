using System.Linq;
using SlimePrototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    internal static class DewwindSlimeMeshes
    {
        internal const string Folder = "Assets/00.Main/02.Art/Models/DewwindSlimes/";

        internal static GameObject Model(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + ".fbx");

        internal static void Attach(SlimeAgent agent, SlimePrototypeBody body, Transform gel, SlimeKind kind)
        {
            var source = Model(kind.ToString());
            if (source == null) throw new System.InvalidOperationException("Missing modeled slime " + kind);

            var old = gel.Find("Dewwind appearance");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = NewNode("Dewwind appearance", gel);
            if (kind == SlimeKind.FurrowPencil)
            {
                AttachPencilTail(source, body, root);
                return;
            }
            bool headMounted = kind is SlimeKind.Dewseed or SlimeKind.LeafParasol or SlimeKind.FlowerClock
                or SlimeKind.StrawPillow or SlimeKind.SeedMirror or SlimeKind.Windseed;
            Transform mount = root;
            if (headMounted)
            {
                mount = NewNode("Head attachment", root);
                var anchor = mount.gameObject.AddComponent<SlimeAttachment>();
                anchor.body = body;
                anchor.rotationOffset = new Vector3(0f, 180f, 0f);
                anchor.Refresh();
            }

            Transform tuft = null;
            MeshRenderer mirror = null;
            MeshFilter peel = null;
            foreach (var part in source.GetComponentsInChildren<MeshFilter>(true))
            {
                Transform target = mount;
                string partName = part.sharedMesh.name;
                if (partName == "WindTuft")
                {
                    tuft = NewNode("Turning silk", mount);
                    target = tuft;
                }
                var imported = CopyPart(part, target);
                if (partName == "MirrorGlass") mirror = imported.GetComponent<MeshRenderer>();
                if (partName == "Ribbon") peel = imported;
            }

            if (tuft == null && mirror == null && peel == null) return;
            var appearance = new SerializedObject(root.gameObject.AddComponent<DewwindSlimeAppearance>());
            appearance.FindProperty("slime").objectReferenceValue = agent;
            appearance.FindProperty("body").objectReferenceValue = body;
            appearance.FindProperty("windTuft").objectReferenceValue = tuft;
            appearance.FindProperty("mirror").objectReferenceValue = mirror;
            appearance.FindProperty("peel").objectReferenceValue = peel;
            appearance.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AttachPencilTail(GameObject source, SlimePrototypeBody body, Transform root)
        {
            var mount = NewNode("Tail attachment", root);
            var anchor = mount.gameObject.AddComponent<SlimeAttachment>();
            anchor.body = body;
            anchor.anchor = SlimeAttachmentAnchor.Tail;
            anchor.height = 0.27f;
            anchor.positionOffset = new Vector3(0f, -0.065f, 0f);
            anchor.Refresh();

            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, mount);
            model.name = "Pencil tail model";
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (skin == null) throw new System.InvalidOperationException("The pencil tail model has no skinned mesh.");
            var jellySlot = System.Array.FindIndex(skin.sharedMaterials, material => material != null && material.name == "Pencil Tail Jelly");
            if (jellySlot < 0) throw new System.InvalidOperationException("The pencil tail model has no jelly material slot.");
            mount.gameObject.AddComponent<SlimeJellyMesh>().Bind(body, skin, jellySlot);
            var joints = skin.bones.Where(bone => bone.name.StartsWith("Tail_") && bone.name != "Tail_00")
                .OrderBy(bone => bone.name, System.StringComparer.Ordinal).ToArray();
            if (joints.Length == 0) throw new System.InvalidOperationException("The pencil tail model has no bend joints.");
            var sway = new SerializedObject(mount.gameObject.AddComponent<SlimeTailSway>());
            sway.FindProperty("body").objectReferenceValue = body;
            sway.FindProperty("swayAngle").floatValue = 13f;
            sway.FindProperty("movementBend").floatValue = 10f;
            var chain = sway.FindProperty("joints");
            chain.arraySize = joints.Length;
            for (int i = 0; i < joints.Length; i++)
                chain.GetArrayElementAtIndex(i).objectReferenceValue = joints[i];
            sway.ApplyModifiedPropertiesWithoutUndo();

            // Cover the swept volume so a tip near the edge of the camera does not disappear.
            var bounds = skin.localBounds;
            bounds.Expand(bounds.size * 0.35f);
            skin.localBounds = bounds;
            skin.shadowCastingMode = ShadowCastingMode.Off;
        }

        internal static MeshFilter CopyPart(MeshFilter source, Transform target)
        {
            var node = NewNode(source.sharedMesh.name, target);
            // ModelImporter keeps the FBX unit and axis conversion on the model transform.
            var matrix = source.transform.localToWorldMatrix;
            node.localPosition = matrix.GetColumn(3);
            node.localRotation = matrix.rotation;
            node.localScale = matrix.lossyScale;
            var filter = node.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = source.sharedMesh;
            var renderer = node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return filter;
        }

        static Transform NewNode(string name, Transform parent)
        {
            var result = new GameObject(name).transform;
            result.SetParent(parent, false);
            return result;
        }
    }
}
