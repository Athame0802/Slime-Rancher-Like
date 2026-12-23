using UnityEngine;

namespace SlimeRancher
{
    internal sealed class EmptyDepotSignal : MonoBehaviour
    {
        static Sprite sprite;
        Transform view;
        public void Initialize()
        {
            if (sprite == null)
            {
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.hideFlags = HideFlags.DontSave;
                texture.filterMode = FilterMode.Bilinear;
                var pixels = new Color32[size * size];
                var cream = new Color32(255, 248, 218, 255);
                var teal = new Color32(35, 102, 98, 255);
                var red = new Color32(203, 102, 78, 255);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        Vector2 p = new Vector2(x - 31.5f, y - 31.5f) / 32f;
                        if (p.sqrMagnitude > .88f) continue;
                        Color32 color = p.sqrMagnitude > .78f ? teal : cream;
                        float concave = p.y + .26f * Mathf.Sqrt(Mathf.Clamp01(1f - p.x * p.x * 3.7f)) + .02f;
                        if (p.y < .10f && p.y > -.42f && Mathf.Abs(p.x) < .52f &&
                            (Mathf.Abs(concave) < .061f || Mathf.Abs(p.y - .075f) < .054f)) color = teal;
                        if (Mathf.Abs(p.x + p.y * .49f - .40f) < .055f && p.y > .22f && p.y < .52f) color = red;
                        pixels[y * size + x] = color;
                    }
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 72f);
                sprite.hideFlags = HideFlags.DontSave;
            }
            var icon = gameObject.AddComponent<SpriteRenderer>();
            icon.sprite = sprite;
            var player = FindAnyObjectByType<PlayerController>();
            if (player != null) view = player.CameraTransform;
        }

        void LateUpdate()
        {
            if (view != null) transform.rotation = view.rotation;
        }
    }
}
