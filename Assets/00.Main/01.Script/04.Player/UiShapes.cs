using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace SlimeRancher
{
    internal sealed class HoverButton : Button
    {
        internal const float Zoom = 1.025f;
        internal bool ExternalScale { get; set; }
        internal bool Hovered => inside && IsInteractable();
        bool inside;
        float blend;
        Vector3 restScale;

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (inside || !IsInteractable()) return;
            inside = true;
            if (blend == 0f) restScale = transform.localScale;
            GameAudio.PlayUiHover();
        }

        public override void OnPointerExit(PointerEventData eventData)
        {
            base.OnPointerExit(eventData);
            inside = false;
        }

        void LateUpdate()
        {
            if (ExternalScale || (!inside && blend == 0f)) return;
            if (!IsInteractable()) inside = false;
            float target = inside ? 1f : 0f;
            if (blend == target) return;
            blend = Mathf.MoveTowards(blend, target, Time.unscaledDeltaTime / .09f);
            transform.localScale = restScale * Mathf.SmoothStep(1f, Zoom, blend);
        }

        protected override void OnDisable()
        {
            if (blend > 0f) transform.localScale = restScale;
            blend = 0f;
            inside = false;
            base.OnDisable();
        }
    }

    // Shared colours of the UI: near-white beige, bright mint and yellow, with pink and sky for emphasis.
    internal static class UiPalette
    {
        internal static readonly Color Ivory = new Color32(255, 252, 245, 255);     // cards and panels
        internal static readonly Color Beige = new Color32(248, 240, 225, 255);     // cells, boxes
        internal static readonly Color BeigeDeep = new Color32(236, 224, 202, 255); // tracks, dots, dividers
        internal static readonly Color Mint = new Color32(118, 228, 206, 255);
        internal static readonly Color MintDeep = new Color32(52, 190, 166, 255);
        internal static readonly Color Yellow = new Color32(255, 214, 92, 255);
        internal static readonly Color YellowSoft = new Color32(255, 245, 207, 255);
        internal static readonly Color Pink = new Color32(255, 132, 178, 255);
        internal static readonly Color Sky = new Color32(104, 194, 255, 255);
        internal static readonly Color Headline = new Color32(84, 56, 40, 255);   // dark brown: region, panel title, item names
        // Failure notices: pastel red card, deep red text.
        internal static readonly Color AlertFill = new Color32(255, 214, 214, 255);
        internal static readonly Color AlertBadge = new Color32(238, 104, 112, 255);
        internal static readonly Color AlertInk = new Color32(150, 44, 52, 255);
        internal static readonly Color Ink = new Color32(92, 74, 64, 255);
        internal static readonly Color InkSoft = new Color32(148, 128, 114, 255);
        internal static readonly Color Short = new Color32(232, 92, 110, 255);
        internal static readonly Color Shadow = new Color32(120, 86, 50, 70);
    }

    // Soft round UI shapes generated once at runtime: a disc (also 9-sliced for pills and rounded rectangles),
    // a ring (a rounded outline when 9-sliced) and a blurred disc for drop shadows. All white, tinted via color.
    internal static class UiShapes
    {
        const int Size = 128;
        const float Border = 63f;
        static Sprite disc, ring, blur;
        static Material emphasis;

        internal static Sprite Disc => disc ??= Make(0f, 0f);
        internal static Sprite Ring => ring ??= Make(13f, 0f);
        internal static Sprite Blur => blur ??= Make(0f, 26f);

        static Sprite Make(float thickness, float softness)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = softness > 0f ? "UI blur" : thickness > 0f ? "UI ring" : "UI disc"
            };
            var pixels = new Color32[Size * Size];
            float center = (Size - 1) * 0.5f, radius = Size * 0.5f;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                    float alpha;
                    if (softness > 0f)
                    {
                        float t = Mathf.Clamp01((radius - d) / softness);
                        alpha = t * t * (3f - 2f * t);
                    }
                    else
                    {
                        alpha = Mathf.Clamp01(radius - d);
                        if (thickness > 0f) alpha *= Mathf.Clamp01(d - (radius - thickness));
                    }
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one * 0.5f, 100f, 0,
                SpriteMeshType.FullRect, Vector4.one * Border);
        }

        // A rectangle with fully rounded corners of the given radius (a pill when radius = height / 2).
        internal static Image Rounded(Transform parent, string name, Vector2 offset, Vector2 size, Color color, float radius) =>
            Sliced(parent, name, offset, size, color, radius, Disc);

        // A rounded outline; its stroke is about a fifth of the radius.
        internal static Image Outline(Transform parent, string name, Vector2 offset, Vector2 size, Color color, float radius) =>
            Sliced(parent, name, offset, size, color, radius, Ring);

        // A soft drop shadow for a rounded shape of the given size, placed slightly below it.
        internal static Image DropShadow(Transform parent, string name, Vector2 offset, Vector2 size, float radius, float depth = 6f)
        {
            float spread = 10f + depth;
            return Sliced(parent, name, offset + new Vector2(0, -depth), size + Vector2.one * spread,
                UiPalette.Shadow, radius + spread * 0.5f, Blur);
        }

        static Image Sliced(Transform parent, string name, Vector2 offset, Vector2 size, Color color, float radius, Sprite sprite)
        {
            var image = Shape(parent, name, offset, size, sprite, color);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = Border / Mathf.Max(1f, radius);
            return image;
        }

        internal static Image Shape(Transform parent, string name, Vector2 offset, Vector2 size, Sprite sprite, Color color)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // Headline text: a solid accent colour with a soft shadow underneath.
        internal static TMP_Text Emphasize(TMP_Text label)
        {
            label.enableVertexGradient = false;
            label.color = UiPalette.Headline;
            if (emphasis == null && label.font != null)
            {
                emphasis = new Material(label.font.material) { name = "UI emphasis" };
                emphasis.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                emphasis.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.55f, 0.3f, 0.42f, 0.22f));
                emphasis.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.9f);
                emphasis.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.35f);
                emphasis.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.1f);
            }
            if (emphasis != null) label.fontSharedMaterial = emphasis;
            return label;
        }
    }
}
