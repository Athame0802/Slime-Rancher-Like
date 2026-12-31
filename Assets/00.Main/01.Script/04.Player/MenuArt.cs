using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SlimeRancher.UiPalette;

namespace SlimeRancher
{
    // The menu controllers own layout and input. Only artwork and text treatment live here.
    internal static class MenuArt
    {
        static readonly Dictionary<string, Sprite> sprites = new();
        static Material ink;

        internal static Sprite Get(string asset)
        {
            if (!sprites.TryGetValue(asset, out var sprite) || !sprite)
                sprites[asset] = sprite = Resources.Load<Sprite>("MenuArt/" + asset);
            return sprite;
        }

        internal static Image Art(Transform parent, string name, Vector2 position, Vector2 size,
            string asset, float slice = 0)
        {
            var image = UiShapes.Shape(parent, name, position, size, Get(asset), Color.white);
            if (slice > 0)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = slice;
            }
            return image;
        }

        internal static Image Frame(Transform parent, string name, Vector2 position, Vector2 size)
            => Art(parent, name, position, size, "Frame", 2.65f);

        internal static Image Inset(Transform parent, string name, Vector2 position, Vector2 size)
            => Art(parent, name, position, size, "Inset", Mathf.Max(3.5f, 244f / size.y));

        internal static string Finish(Color color) =>
            color == Mint || color == MintDeep ? "Mint" :
            color == Yellow || color == YellowSoft ? "Honey" :
            color == AlertFill || color == Pink ? "Rose" : "Cream";

        internal static Image ButtonFace(Transform parent, string name, Vector2 position, Vector2 size, Color color)
            => Art(parent, name, position, size, Finish(color), 155f / size.y);

        internal static TMP_Text Letter(TMP_Text text)
        {
            if (!ink)
            {
                ink = new Material(TMP_Settings.defaultFontAsset.material) { name = "Menu lettering" };
                ink.SetFloat(ShaderUtilities.ID_FaceDilate, .18f);
            }
            text.color = HudController.TextInk;
            text.fontSharedMaterial = ink;
            return text;
        }
    }
}
