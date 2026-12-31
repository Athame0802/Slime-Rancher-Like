using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimeRancher
{
    internal sealed class PlayerScreenEffects
    {
        static readonly Color Red = new(.71f, .035f, .08f);
        readonly GameObject root;
        readonly Texture2D vignette;
        readonly RawImage damage;
        readonly Image blackout;
        readonly TMP_Text notice;
        float flash, shake;

        internal PlayerScreenEffects(Transform player)
        {
            root = new GameObject("Player screen effects", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(player, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 810);
            scaler.matchWidthOrHeight = .65f;

            damage = FullScreen("Damage vignette").gameObject.AddComponent<RawImage>();
            vignette = CreateVignette();
            damage.texture = vignette;
            damage.raycastTarget = false;
            damage.enabled = false;
            blackout = FullScreen("Recovery fade").gameObject.AddComponent<Image>();
            blackout.raycastTarget = false;
            notice = HudController.Label(root.transform, "Collapse notice", Vector2.zero, new Vector2(380, 102), 27,
                new Color(.99f, .95f, .88f), true);
            notice.text = "쓰러졌습니다\n소지품을 모두 잃었습니다.";
            SetRecovery(0f, 0f);
        }

        RectTransform FullScreen(string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(root.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        internal void Impact(float amount, float maxHealth)
        {
            float strength = Mathf.Sqrt(Mathf.Clamp01(amount / (maxHealth * .30f)));
            flash = Mathf.Max(flash, .20f + .60f * strength);
            shake = Mathf.Max(shake, 3.1f * strength);
        }

        internal Quaternion TickImpact(float deltaTime)
        {
            damage.enabled = flash > .002f;
            damage.color = new Color(Red.r, Red.g, Red.b, flash);
            float time = Time.unscaledTime * 23f;
            float strength = shake * GameOptions.ShakeStrength;
            var rotation = Quaternion.Euler(Mathf.Sin(time * 1.7f) * strength * .55f,
                Mathf.Sin(time * 1.21f + 1.3f) * strength * .45f, Mathf.Sin(time * 1.48f) * strength);
            flash = Mathf.MoveTowards(flash, 0f, deltaTime * 1.9f);
            shake = Mathf.MoveTowards(shake, 0f, deltaTime * 6.6f);
            return rotation;
        }

        internal void SetRecovery(float black, float textOpacity)
        {
            blackout.enabled = black > 0f;
            blackout.color = new Color(0f, 0f, 0f, black);
            notice.enabled = textOpacity > 0f;
            notice.alpha = textOpacity;
        }

        internal void Dispose()
        {
            Object.Destroy(root);
            Object.Destroy(vignette);
        }

        static Texture2D CreateVignette()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Damage edge mask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) * (2f / size) - 1f, v = (y + .5f) * (2f / size) - 1f;
                float radius = Mathf.Sqrt(u * u + v * v);
                float opacity = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.63f, 1.14f, radius));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(opacity * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
