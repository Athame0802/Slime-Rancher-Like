using System;
using System.Linq;
using SlimePrototype;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    internal static class EmberglassSlimeVisuals
    {
        internal static bool Contains(SlimeKind kind) => kind is >= SlimeKind.MoltenThermometer and <= SlimeKind.RockEar;

        internal static void ApplyStats(SlimeAgent agent, SlimeKind kind)
        {
            (agent.magic, agent.fire, agent.mining, agent.carrying, agent.crafting) = kind switch
            {
                SlimeKind.MoltenThermometer => (0, 1, 0, 1, 1),
                SlimeKind.ChimneyFlute => (1, 2, 0, 0, 0),
                SlimeKind.FurnaceSpatula => (0, 2, 0, 1, 0),
                SlimeKind.AshInsulator => (0, 1, 1, 0, 1),
                SlimeKind.GlassFilm => (0, 3, 0, 1, 0),
                SlimeKind.CoinBox => (0, 1, 0, 2, 1),
                SlimeKind.ScaleBelly => (0, 2, 0, 3, 0),
                SlimeKind.HeatShieldGlass => (0, 4, 0, 2, 1),
                SlimeKind.SunsetWick => (0, 5, 1, 2, 1),
                _ => (0, 0, 0, 0, 0)
            };
            agent.water = 0;
            agent.wanderRadius = kind is SlimeKind.HeatShieldGlass or SlimeKind.SunsetWick ? .88f : 2.7f;
        }

        internal static void Attach(SlimePrototypeBody body, Transform gel, SlimeKind kind)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/00.Main/04.Prefab/EmberglassWildlife/{kind}.prefab");
            if (prefab == null) throw new InvalidOperationException($"Missing Emberglass accessories for {kind}.");
            var previous = gel.Find("Emberglass appearance");
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            var appearance = new GameObject("Emberglass appearance");
            appearance.transform.SetParent(gel, false);
            var art = (GameObject)PrefabUtility.InstantiatePrefab(prefab, appearance.transform);
            var (width, height, tint, shape, finish) = kind switch
            {
                SlimeKind.MoltenThermometer => (.545f, .97f, "#F57653", SlimeSilhouette.Pudding, SlimeFinish.Ember),
                SlimeKind.ChimneyFlute => (.55f, .86f, "#C78763", SlimeSilhouette.Pudding, SlimeFinish.Jelly),
                SlimeKind.FurnaceSpatula => (.58f, .705f, "#F59D51", SlimeSilhouette.Classic, SlimeFinish.Jelly),
                SlimeKind.AshInsulator => (.55f, .94f, "#756781", SlimeSilhouette.Pudding, SlimeFinish.Stone),
                SlimeKind.GlassFilm => (.515f, 1.02f, "#2868D6A6", SlimeSilhouette.Droplet, SlimeFinish.Clear),
                SlimeKind.CoinBox => (.50f, .863f, "#5F709F", SlimeSilhouette.Pudding, SlimeFinish.Jelly),
                SlimeKind.ScaleBelly => (.535f, .943f, "#AD80AE", SlimeSilhouette.Pudding, SlimeFinish.Jelly),
                SlimeKind.HeatShieldGlass => (.54f, .91f, "#D78571", SlimeSilhouette.Pudding, SlimeFinish.Jelly),
                SlimeKind.SunsetWick => (.55f, 1.02f, "#E96136", SlimeSilhouette.Pudding, SlimeFinish.Ember),
                _ => (.553f, .836f, "#8C7EA4", SlimeSilhouette.Pudding, SlimeFinish.Stone)
            };
            body.bodyWidth = width;
            body.restHeight = height;
            body.silhouette = shape;
            body.finish = finish;
            if (kind == SlimeKind.CoinBox) body.baseRoundness = .18f;
            ColorUtility.TryParseHtmlString(tint, out body.bodyColor);
            body.marking = kind == SlimeKind.AshInsulator ? SlimeBodyMarking.FacetedPatch
                : kind == SlimeKind.SunsetWick ? SlimeBodyMarking.CrownDip : SlimeBodyMarking.None;
            ColorUtility.TryParseHtmlString(kind == SlimeKind.SunsetWick ? "#FFD159" : "#FFCD64", out body.markingColor);
            body.eyeVerticalOffset = kind == SlimeKind.ScaleBelly ? .068f : 0f;
            body.mouthVerticalOffset = kind == SlimeKind.ScaleBelly ? .071f : kind == SlimeKind.GlassFilm ? .055f : 0f;
            body.GetComponent<MeshRenderer>().forceRenderingOff = false;

            foreach (var socket in art.GetComponentsInChildren<SlimeAttachment>())
            {
                socket.body = body;
                socket.Refresh();
                PrefabUtility.RecordPrefabInstancePropertyModifications(socket);
                PrefabUtility.RecordPrefabInstancePropertyModifications(socket.transform);
            }
            foreach (var wearable in art.GetComponentsInChildren<SlimeSurfaceWearable>())
            {
                wearable.Bind(body);
                PrefabUtility.RecordPrefabInstancePropertyModifications(wearable);
            }
            var needle = art.GetComponentsInChildren<Transform>()
                .FirstOrDefault(t => t.name.StartsWith("Gauge needle pivot", StringComparison.Ordinal));
            if (needle != null) appearance.AddComponent<EmberglassSlimeAppearance>().Configure(body, needle);
        }
    }
}
