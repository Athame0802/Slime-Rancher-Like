using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimeRancher
{
    public sealed partial class HudController
    {
        internal static readonly Color TextInk = new Color32(48, 32, 28, 255);
        Material displayInk, bodyInk, gaugeInk;
        RectTransform tray;
        Sprite plainSlot, selectedSlot;
        Image itemCaption;
        TMP_Text captionText;
        float captionUntil;

        // Imported illustrations. Slice only the parts whose length changes during play.
        internal static Image HudArt(Transform parent, string name, Vector2 anchor, Vector2 position,
            Vector2 size, string sprite, float sliceScale = 0)
        {
            var image = Rect(parent, name, anchor, position, size).gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>("FieldHud/" + sprite);
            image.raycastTarget = false;
            if (sliceScale > 0)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = sliceScale;
            }
            return image;
        }

        internal static RectTransform Plaque(Transform parent, string name, Vector2 anchor, Vector2 at,
            Vector2 size) => HudArt(parent, name, anchor, at, size, "Slot", 5).rectTransform;

        void MakeFieldHud(RectTransform status)
        {
            displayInk = new Material(TMP_Settings.defaultFontAsset.material) { name = "HUD lettering" };
            displayInk.SetFloat(ShaderUtilities.ID_FaceDilate, .32f);
            bodyInk = new Material(displayInk) { name = "HUD body lettering" };
            bodyInk.SetFloat(ShaderUtilities.ID_FaceDilate, .19f);
            gaugeInk = new Material(TMP_Settings.defaultFontAsset.material) { name = "HUD gauge lettering" };
            gaugeInk.SetFloat(ShaderUtilities.ID_FaceDilate, .15f);
            gaugeInk.EnableKeyword("OUTLINE_ON");
            gaugeInk.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(255,248,227,255));
            gaugeInk.SetFloat(ShaderUtilities.ID_OutlineWidth, .22f);

            var sign = HudArt(status, "Region card", Vector2.up, new(123,-72), new(210,126), "Region");
            region = Label(sign.transform, "Region", new(0,-23), new(146,49), 37, TextInk, true);
            var wallet = HudArt(status, "Wallet", Vector2.one, new(-136,-64), new(236,94), "Wallet");
            money = Label(wallet.transform, "Balance", new(38,-1), new(132,52), 37, TextInk, true);
            region.fontSharedMaterial = money.fontSharedMaterial = displayInk;

            (healthFill, health) = Gauge(status, "Heart", "LifeFill", 92, 24, 211);
            (staminaFill, stamina) = Gauge(status, "Energy", "EnergyFill", 39, 19, 221);

            tray = HudArt(status, "Inventory tray", Bottom, new(0,SlotBaseY), new(520,132), "Tray", 2.65f).rectTransform;
            plainSlot = Resources.Load<Sprite>("FieldHud/Slot");
            selectedSlot = Resources.Load<Sprite>("FieldHud/Selected");
            for (int i=0; i<slots.Length; i++)
            {
                var card = slotCards[i] = Rect(status, "Slot " + (i+1), Bottom, Vector2.zero, SlotSize);
                slots[i] = HudArt(card, "Tile", Center, Vector2.zero, SlotSize, "Slot");
                icons[i] = Box(card, "Item icon", Center, Vector2.zero, new(68,68));
                var key = HudArt(card, "Key", Center, new(0,53), new(49,35), "Count");
                slotKeys[i] = Label(key.transform, "Key name", Vector2.zero, new(36,26), 22, TextInk, true);
                counts[i] = HudArt(card, "Quantity", Center, new(29,-29), new(46,35), "Count");
                quantities[i] = Label(counts[i].transform, "Count text", Vector2.zero, new(34,25), 21, TextInk, true);
                slotKeys[i].fontSharedMaterial = quantities[i].fontSharedMaterial = displayInk;
            }
            itemCaption = HudArt(status, "Selected item", Bottom, new(0,197), new(204,44), "Key", 5);
            captionText = Label(itemCaption.transform, "Name", Vector2.zero, new(170,30), 17, TextInk, true);
            itemCaption.gameObject.SetActive(false);
        }

        (Image, TMP_Text) Gauge(Transform parent, string frame, string art, float y, float centerX, float width)
        {
            var rail = HudArt(parent, frame, Vector2.zero, new(157,y), new(284,60), frame);
            var track = Rect(rail.transform, "Track", Center, new(centerX,0), new(width,21));
            var fill = HudArt(track, "Fill", new(0,.5f), Vector2.zero, new(width,21), art, 6);
            fill.rectTransform.pivot = new(0,.5f);
            var value = Label(track, "Amount", Vector2.zero, new(154,21), 15, TextInk, true);
            value.fontSharedMaterial = gaugeInk;
            return (fill, value);
        }
    }
}
