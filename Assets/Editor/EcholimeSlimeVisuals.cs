using System;
using System.Linq;
using SlimePrototype;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    internal static class EcholimeSlimeVisuals
    {
        const string Art = "Assets/00.Main/02.Art/Models/EcholimeSlimes/";
        const string Model = Art + "EcholimeAccessories.fbx";

        internal static bool Contains(SlimeKind kind) => kind is >= SlimeKind.SlateMap and <= SlimeKind.CompassFlower;

        internal static void BakeMaterials() => BlenderModelMaterials.Apply(
            Art + "Echolime Slime Palette.json", Art + "Echolime Slime Palette.mat", Model);

        internal static void Configure(SlimeAgent agent, SlimePrototypeBody body, Transform gel, SlimeKind kind)
        {
            (agent.magic, agent.fire, agent.mining, agent.carrying, agent.crafting) = kind switch
            {
                SlimeKind.SlateMap => (1, 0, 1, 0, 1),
                SlimeKind.StepStone => (0, 0, 1, 1, 1),
                SlimeKind.ChalkGrain => (0, 1, 1, 0, 1),
                SlimeKind.WheelGel => (0, 0, 1, 2, 0),
                SlimeKind.CrystalSieve => (0, 0, 1, 1, 2),
                SlimeKind.MagnetPendant => (0, 0, 1, 2, 1),
                SlimeKind.CushionCotton => (0, 0, 0, 2, 3),
                SlimeKind.EchoHammer => (0, 1, 1, 1, 4),
                SlimeKind.WhiteVeinBell => (1, 0, 5, 2, 1),
                _ => (0, 0, 0, 0, 0)
            };
            agent.water = 0;
            var (width, height, tint, finish) = kind switch
            {
                SlimeKind.SlateMap => (.55f, .91f, "#657792", SlimeFinish.Jelly),
                SlimeKind.StepStone => (.61f, .75f, "#A393A3", SlimeFinish.Stone),
                SlimeKind.ChalkGrain => (.53f, .99f, "#BAA9BF", SlimeFinish.Jelly),
                SlimeKind.WheelGel => (.56f, .86f, "#C99482", SlimeFinish.Jelly),
                SlimeKind.CrystalSieve => (.55f, .91f, "#A68EC8", SlimeFinish.Jelly),
                SlimeKind.MagnetPendant => (.56f, .95f, "#8195AD", SlimeFinish.Jelly),
                SlimeKind.CushionCotton => (.59f, .84f, "#76C7A5", SlimeFinish.Jelly),
                SlimeKind.EchoHammer => (.57f, .98f, "#CF9562", SlimeFinish.Stone),
                SlimeKind.WhiteVeinBell => (.55f, 1.04f, "#9B91BD", SlimeFinish.Jelly),
                _ => (.54f, .96f, "#77B6B1", SlimeFinish.Jelly)
            };
            body.silhouette = SlimeSilhouette.Pudding;
            body.bodyWidth = width;
            body.restHeight = height;
            body.finish = finish;
            ColorUtility.TryParseHtmlString(tint, out body.bodyColor);
            var (marking, accent) = kind switch
            {
                SlimeKind.SlateMap => (SlimeBodyMarking.Strata, "#FFD079"),
                SlimeKind.ChalkGrain => (SlimeBodyMarking.ChalkCracks, "#FFF4E8"),
                SlimeKind.WhiteVeinBell => (SlimeBodyMarking.WhiteVeins, "#FFF9EE"),
                _ => (SlimeBodyMarking.None, "#FFFFFF")
            };
            body.marking = marking;
            ColorUtility.TryParseHtmlString(accent, out body.markingColor);
            var old = gel.Find("Echolime accessories");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            if (kind is SlimeKind.SlateMap or SlimeKind.ChalkGrain) return;

            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            if (source == null) throw new InvalidOperationException("Missing Echolime accessory model at " + Model);
            var art = Node(gel, "Echolime accessories");
            var gallery = Object.Instantiate(source, art, false);
            var species = gallery.GetComponentsInChildren<Transform>().Single(t => t.name == kind.ToString());
            species.SetParent(art, true);
            species.localPosition = Vector3.zero;
            Object.DestroyImmediate(gallery);
            foreach (var marker in species.GetComponentsInChildren<Transform>())
            {
                if (marker.name.StartsWith("Socket_", StringComparison.Ordinal)) Attach(marker, art, body);
            }

            foreach (var pivot in art.GetComponentsInChildren<Transform>())
            {
                if (pivot.name == "Motion_Pendant")
                    pivot.gameObject.AddComponent<SlimeAccessoryMotion>().Configure(body, Vector3.forward, 174f, 11f);
                else if (pivot.name == "Motion_Compass")
                    pivot.gameObject.AddComponent<SlimeAccessoryMotion>().Configure(body, Vector3.up, 79f, 0f);
            }
            Object.DestroyImmediate(species.gameObject);
        }

        static void Attach(Transform marker, Transform art, SlimePrototypeBody body)
        {
            string label = marker.name.Split('.')[0];
            var socket = Node(art, label);
            socket.SetPositionAndRotation(marker.position, body.transform.rotation);
            // Keep the FBX coordinate conversion on the model under the Unity socket.
            marker.SetParent(socket, true);
            marker.name = label.Substring("Socket_".Length) + " model";
            var attachment = socket.gameObject.AddComponent<SlimeAttachment>();
            attachment.body = body;
            attachment.alignment = SlimeAttachmentAlignment.Body;
            (attachment.anchor, attachment.height, attachment.angle, attachment.positionOffset.y) = label switch
            {
                "Socket_Base" => (SlimeAttachmentAnchor.Base, 0f, 0f, 0f),
                "Socket_Head" => (SlimeAttachmentAnchor.Head, 1f, 0f, -.041f),
                "Socket_Left" => (SlimeAttachmentAnchor.LeftWing, .44f, -6f, -.056f),
                "Socket_Right" => (SlimeAttachmentAnchor.RightWing, .44f, -6f, -.056f),
                "Socket_Pendant" => (SlimeAttachmentAnchor.Surface, .20f, -7f, .018f),
                _ => throw new InvalidOperationException("Unknown Echolime socket " + label)
            };
            attachment.Refresh();
        }

        static Transform Node(Transform parent, string name)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            return node;
        }
    }
}
