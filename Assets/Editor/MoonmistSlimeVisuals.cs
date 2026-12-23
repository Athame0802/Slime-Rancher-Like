using System;
using System.Linq;
using SlimePrototype;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    internal static class MoonmistSlimeVisuals
    {
        const string Art = "Assets/00.Main/02.Art/Models/MoonmistSlimes/";
        const string Model = Art + "MoonmistSlimeAccessories.fbx";

        internal static bool Contains(SlimeKind kind) => kind is >= SlimeKind.MoonHollow and <= SlimeKind.MistLantern;

        internal static void BakeMaterials()
        {
            BlenderModelMaterials.Apply(Art + "Moonmist Slime Palette.json", Art + "Moonmist Slime Palette.mat", Model);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            foreach (var material in model.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Distinct())
            {
                if (material == null || material.name is not ("WetSlime_LampCore" or "WetSlime_LampGlow")) continue;
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", material.GetColor("_BaseColor") * 1.34f);
                EditorUtility.SetDirty(material);
            }
            AssetDatabase.SaveAssets();
        }

        internal static void Configure(SlimeAgent agent, SlimePrototypeBody body, Transform gel, SlimeKind kind)
        {
            (agent.magic, agent.water, agent.mining, agent.carrying, agent.crafting) = kind switch
            {
                SlimeKind.MoonHollow => (2, 1, 0, 0, 0),
                SlimeKind.FireflyDust => (1, 0, 0, 1, 1),
                SlimeKind.SignalLeaf => (1, 0, 2, 0, 0),
                SlimeKind.ClayReturn => (0, 2, 0, 1, 0),
                SlimeKind.KnotPennant => (1, 0, 0, 3, 0),
                SlimeKind.PaperParcel => (1, 0, 0, 1, 2),
                SlimeKind.BuoyPack => (0, 2, 0, 3, 0),
                SlimeKind.TransferPod => (1, 0, 0, 5, 1),
                SlimeKind.DawnBell => (2, 1, 0, 1, 5),
                _ => (0, 0, 0, 0, 0)
            };
            agent.fire = 0;
            var (width, height, color, surface, contour, pattern, accent) = kind switch
            {
                SlimeKind.MoonHollow => (.56f, .89f, "#608DC4", SlimeFinish.Jelly, SlimeSilhouette.Pudding, SlimeBodyMarking.Crescent, "#FFE4AA"),
                SlimeKind.FireflyDust => (.54f, .90f, "#394A76", SlimeFinish.Jelly, SlimeSilhouette.Pudding, SlimeBodyMarking.FireflyPoints, "#FFF3A2"),
                SlimeKind.SignalLeaf => (.55f, .92f, "#86BB83", SlimeFinish.Jelly, SlimeSilhouette.Pudding, SlimeBodyMarking.None, "#FFFFFF"),
                SlimeKind.ClayReturn => (.66f, .71f, "#CC947E", SlimeFinish.Stone, SlimeSilhouette.Pudding, SlimeBodyMarking.ClayRings, "#9F6474"),
                SlimeKind.KnotPennant => (.56f, .93f, "#A3BEB0", SlimeFinish.Jelly, SlimeSilhouette.Pudding, SlimeBodyMarking.None, "#FFFFFF"),
                SlimeKind.PaperParcel => (.55f, .90f, "#D0A779", SlimeFinish.Jelly, SlimeSilhouette.RoundedParcel, SlimeBodyMarking.ParcelTape, "#F0D8A3"),
                SlimeKind.BuoyPack => (.57f, .81f, "#78BCC3", SlimeFinish.Jelly, SlimeSilhouette.Pudding, SlimeBodyMarking.None, "#FFFFFF"),
                SlimeKind.TransferPod => (.53f, .93f, "#ACCB83", SlimeFinish.Jelly, SlimeSilhouette.Pudding, SlimeBodyMarking.None, "#FFFFFF"),
                SlimeKind.DawnBell => (.55f, .96f, "#8B91D8", SlimeFinish.Jelly, SlimeSilhouette.Pudding, SlimeBodyMarking.None, "#FFFFFF"),
                _ => (.54f, .94f, "#72C6A66B", SlimeFinish.Clear, SlimeSilhouette.Pudding, SlimeBodyMarking.None, "#FFFFFF")
            };
            body.bodyWidth = width;
            body.restHeight = height;
            body.finish = surface;
            body.silhouette = contour;
            body.marking = pattern;
            body.gloss = kind switch
            {
                SlimeKind.ClayReturn => .63f,
                SlimeKind.PaperParcel => .77f,
                SlimeKind.MistLantern => .95f,
                _ => .92f
            };
            ColorUtility.TryParseHtmlString(color, out body.bodyColor);
            ColorUtility.TryParseHtmlString(accent, out body.markingColor);

            var previous = gel.Find("Moonmist accessories");
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            if (kind is SlimeKind.MoonHollow or SlimeKind.FireflyDust or SlimeKind.ClayReturn) return;

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            if (asset == null) throw new InvalidOperationException("Missing Moonmist accessory model at " + Model);
            var art = Child(gel, "Moonmist accessories");
            var source = Object.Instantiate(asset, art, false);
            var variant = source.GetComponentsInChildren<Transform>().Single(t => t.name == kind.ToString());
            variant.SetParent(art, true);
            variant.localPosition = Vector3.zero;
            Object.DestroyImmediate(source);
            var sockets = variant.GetComponentsInChildren<Transform>()
                .Where(t => t.name.StartsWith("Socket_", StringComparison.Ordinal)).ToArray();
            foreach (var marker in sockets) Attach(marker, art, body);
            Object.DestroyImmediate(variant.gameObject);

            foreach (var pivot in art.GetComponentsInChildren<Transform>())
            {
                switch (pivot.name)
                {
                    case "Motion_GreenLeaf": Animate(pivot, body, Vector3.right, 152f, 12f, 0f); break;
                    case "Motion_AmberLeaf": Animate(pivot, body, Vector3.right, 152f, 15f, 120f); break;
                    case "Motion_CoralLeaf": Animate(pivot, body, Vector3.right, 152f, 13f, 240f); break;
                    case "Motion_Pennant": Animate(pivot, body, Vector3.right, 134f, 9f, 0f); break;
                    case "Motion_Bell": Animate(pivot, body, Vector3.forward, 168f, 7f, 25f); break;
                }
            }
        }

        static void Animate(Transform pivot, SlimePrototypeBody body, Vector3 axis, float rate, float swing, float phase) =>
            pivot.gameObject.AddComponent<SlimeAccessoryMotion>().Configure(body, axis, rate, swing, phase);

        static void Attach(Transform marker, Transform art, SlimePrototypeBody body)
        {
            string label = marker.name.Split('.')[0];
            var socket = Child(art, label);
            socket.SetPositionAndRotation(marker.position, body.transform.rotation);
            marker.SetParent(socket, true);
            marker.name = label.Substring("Socket_".Length) + " model";
            var mount = socket.gameObject.AddComponent<SlimeAttachment>();
            mount.body = body;
            mount.alignment = SlimeAttachmentAlignment.Body;
            (mount.anchor, mount.height, mount.angle, mount.positionOffset.y) = label switch
            {
                "Socket_Head" => (SlimeAttachmentAnchor.Head, 1f, 0f, -.036f),
                "Socket_Back" => (SlimeAttachmentAnchor.Back, .57f, 180f, -.055f),
                "Socket_BackHigh" => (SlimeAttachmentAnchor.Back, .62f, 180f, -.055f),
                "Socket_Left" => (SlimeAttachmentAnchor.LeftWing, .54f, -7f, -.071f),
                "Socket_Right" => (SlimeAttachmentAnchor.RightWing, .54f, -7f, -.071f),
                "Socket_Inside" => (SlimeAttachmentAnchor.Center, .56f, 0f, 0f),
                _ => throw new InvalidOperationException("Unknown Moonmist socket " + label)
            };
            mount.Refresh();
        }

        static Transform Child(Transform parent, string name)
        {
            var part = new GameObject(name).transform;
            part.SetParent(parent, false);
            return part;
        }
    }
}
