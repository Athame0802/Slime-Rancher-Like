using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    internal sealed class WorkOrderPath : MonoBehaviour
    {
        readonly List<Vector3> route = new List<Vector3>();
        readonly List<LineRenderer> arrows = new List<LineRenderer>();
        StockPoint from, to;
        LineRenderer line;
        SlimeAgent carrier;
        int layoutVersion;

        void LateUpdate()
        {
            var manager = GameManager.Instance;
            var slime = manager != null && manager.IsWorkMode ? manager.SelectedSlime : null;
            var source = slime != null ? slime.CargoSource : null;
            var destination = slime != null ? slime.CargoDestination : null;
            if (source == null || destination == null)
            {
                Hide();
                from = to = null;
                return;
            }
            // Preview paths ignore actors. Rebuild only after an order or geometry change.
            if (carrier == slime && from == source && to == destination && layoutVersion == SlimeNavigation.LayoutVersion) return;
            carrier = slime;
            from = source;
            to = destination;
            layoutVersion = SlimeNavigation.LayoutVersion;

            if (!slime.BuildTransportPath(route))
            {
                Hide();
                return;
            }

            if (line == null) line = MakeLine("Transport route", 0.085f);
            for (int i = 0; i < route.Count; i++) route[i] += Vector3.up * 0.13f;
            line.enabled = true;
            line.positionCount = route.Count;
            for (int i = 0; i < route.Count; i++) line.SetPosition(i, route[i]);

            int used = 0;
            float distanceToArrow = 0.75f;
            for (int i = 1; i < route.Count; i++)
            {
                Vector3 span = route[i] - route[i - 1];
                float length = span.magnitude;
                if (length < 0.05f) continue;
                Vector3 direction = span / length;
                while (distanceToArrow < length)
                {
                    Vector3 center = route[i - 1] + direction * distanceToArrow;
                    var arrow = used < arrows.Count ? arrows[used] : MakeLine("Direction", 0.080f);
                    if (used == arrows.Count) arrows.Add(arrow);
                    Vector3 side = Vector3.Cross(Vector3.up, direction) * 0.16f;
                    Vector3 tail = center - direction * 0.21f;
                    arrow.enabled = true;
                    arrow.positionCount = 3;
                    arrow.SetPosition(0, tail + side);
                    arrow.SetPosition(1, center);
                    arrow.SetPosition(2, tail - side);
                    used++;
                    distanceToArrow += 1.75f;
                }
                distanceToArrow -= length;
            }

            for (int i = used; i < arrows.Count; i++) arrows[i].enabled = false;
        }

        LineRenderer MakeLine(string name, float width)
        {
            var item = new GameObject(name);
            item.transform.SetParent(transform, false);
            var ribbon = item.AddComponent<LineRenderer>();
            ribbon.sharedMaterial = SuctionVortex.EffectMaterial;
            ribbon.shadowCastingMode = ShadowCastingMode.Off;
            ribbon.receiveShadows = false;
            ribbon.alignment = LineAlignment.View;
            ribbon.numCapVertices = 3;
            ribbon.numCornerVertices = 4;
            ribbon.widthMultiplier = width;
            ribbon.startColor = ribbon.endColor = new Color(0.57f, 1f, 0.79f, 0.96f);
            return ribbon;
        }

        void OnDisable() => Hide();

        void Hide()
        {
            if (line != null) line.enabled = false;
            foreach (var arrow in arrows) arrow.enabled = false;
        }
    }
}
