using UnityEngine;
using UnityEngine.UI;

namespace SlimeRancher
{
    // Soft round UI shapes generated once at runtime: a disc (also used 9-sliced for pills and rounded
    // panels) and a ring. White, so every use tints them with Image.color.
    // Shared colours of the cream-and-teal UI style (purchase panel and HUD).
    internal static class UiPalette
    {
        internal static readonly Color Cream = new Color32(243, 233, 211, 255);
        internal static readonly Color CellFill = new Color32(222, 203, 171, 255);
        internal static readonly Color CellSelected = new Color32(203, 238, 241, 255);
        internal static readonly Color Dot = new Color32(214, 195, 162, 255);
        internal static readonly Color Teal = new Color32(36, 176, 192, 255);
        internal static readonly Color Pink = new Color32(226, 96, 138, 255);
        internal static readonly Color Paper = new Color32(255, 253, 247, 255);
        internal static readonly Color Muted = new Color32(190, 182, 168, 255);
        internal static readonly Color Short = new Color32(214, 84, 84, 255);
        internal static readonly Color Shadow = new Color32(70, 52, 30, 45);
    }

    internal static class UiShapes
    {
        const int Size = 128;
        const float Border = 63f;
        static Sprite disc, ring;

        internal static Sprite Disc => disc ??= Make(0f);
        internal static Sprite Ring => ring ??= Make(13f);

        static Sprite Make(float thickness)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = thickness > 0f ? "UI ring" : "UI disc"
            };
            var pixels = new Color32[Size * Size];
            float center = (Size - 1) * 0.5f, radius = Size * 0.5f;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                    float alpha = Mathf.Clamp01(radius - d);
                    if (thickness > 0f) alpha *= Mathf.Clamp01(d - (radius - thickness));
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one * 0.5f, 100f, 0,
                SpriteMeshType.FullRect, Vector4.one * Border);
        }

        // A rectangle with fully rounded corners of the given radius (a pill when radius = height / 2).
        internal static Image Rounded(Transform parent, string name, Vector2 offset, Vector2 size, Color color, float radius)
        {
            var image = Shape(parent, name, offset, size, Disc, color);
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
    }
}
