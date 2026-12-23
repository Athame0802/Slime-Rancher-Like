using UnityEngine;

namespace SlimeRancher
{
    internal sealed class CraftingStatusIndicator : MonoBehaviour
    {
        const int Segments = 32;
        readonly Vector3[] ring = new Vector3[Segments + 1];
        WorkStation station;
        SpriteRenderer product, status;
        LineRenderer track, progress;
        Material ringMaterial;
        ItemId lastProduct;
        string lastStatus;

        internal void Initialize(WorkStation owner)
        {
            station = owner;
            product = AddIcon("Product", Vector3.zero, .58f);
            status = AddIcon("Status", new Vector3(.53f, -.34f, -.02f), .25f);
            ringMaterial = new Material(product.sharedMaterial);
            track = AddRing("Progress track", new Color(.15f, .10f, .18f, .85f), .086f);
            progress = AddRing("Progress", new Color(.42f, 1f, .73f), .063f);
            for (int i = 0; i <= Segments; i++) ring[i] = PointOnRing(i / (float)Segments);
            track.positionCount = ring.Length;
            track.SetPositions(ring);
        }

        SpriteRenderer AddIcon(string label, Vector3 offset, float size)
        {
            var icon = new GameObject(label).AddComponent<SpriteRenderer>();
            icon.transform.SetParent(transform, false);
            icon.transform.localPosition = offset;
            icon.transform.localScale = Vector3.one * size;
            return icon;
        }

        LineRenderer AddRing(string label, Color tint, float width)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.useWorldSpace = false;
            line.sharedMaterial = ringMaterial;
            line.startColor = line.endColor = tint;
            line.widthMultiplier = width;
            line.numCapVertices = 3;
            line.sortingOrder = label == "Progress" ? 1 : 0;
            return line;
        }

        static Vector3 PointOnRing(float portion)
        {
            float angle = portion * Mathf.PI * 2f;
            return new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), -.04f) * .56f;
        }

        void LateUpdate()
        {
            var view = Camera.main;
            bool visible = view != null && station != null && station.IsReady &&
                (view.transform.position - transform.position).sqrMagnitude <= 62f * 62f;
            product.enabled = track.enabled = visible;
            status.enabled = progress.enabled = false;
            if (!visible) return;

            transform.rotation = view.transform.rotation;
            if (lastProduct != station.Output)
            {
                lastProduct = station.Output;
                product.sprite = HudController.SpriteFor(HudController.ItemIcon(new ItemStack(lastProduct, 1)));
            }

            string state = station.CraftingStateIcon;
            status.enabled = state != null;
            if (state != lastStatus)
            {
                lastStatus = state;
                status.sprite = state != null ? HudController.SpriteFor(state) : null;
            }

            float portion = station.ProductionProgress;
            progress.enabled = portion > 0f;
            if (!progress.enabled) return;
            int count = Mathf.Max(2, Mathf.CeilToInt(portion * Segments) + 1);
            progress.positionCount = count;
            for (int i = 0; i < count; i++)
                progress.SetPosition(i, PointOnRing(portion * i / (count - 1)));
        }

        void OnDestroy()
        {
            if (ringMaterial != null) Destroy(ringMaterial);
        }
    }
}
