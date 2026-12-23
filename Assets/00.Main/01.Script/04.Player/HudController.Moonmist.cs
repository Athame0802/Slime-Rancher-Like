using UnityEngine;
using UnityEngine.UI;

namespace SlimeRancher
{
    public sealed partial class HudController
    {
        static readonly (WorkSkill, string)[] WorkLabels =
        {
            (WorkSkill.Magic, "마법"), (WorkSkill.Fire, "불"), (WorkSkill.Water, "물"),
            (WorkSkill.Mining, "채광"), (WorkSkill.Carrying, "운반"), (WorkSkill.Crafting, "제작")
        };
        Image mistIndicator;
        TMPro.TMP_Text mistArrow;

        void UpdateMistIndicator()
        {
            var view = player.ViewCamera;
            if (IsPanelOpen || view == null || !player.TryGetMistBeacon(out var point))
            {
                if (mistIndicator != null) mistIndicator.gameObject.SetActive(false);
                return;
            }
            if (mistIndicator == null)
            {
                mistIndicator = UiShapes.Shape(safe, "Mist Lantern direction", Vector2.zero, new Vector2(41, 41),
                    UiShapes.Disc, UiPalette.MintDeep);
                Box(mistIndicator.transform, "Waymark flame", Vector2.one * .5f, Vector2.zero, new Vector2(23, 23), "Flame");
                mistArrow = Label(mistIndicator.transform, "Waymark arrow", new Vector2(0f, 28f),
                    new Vector2(28f, 24f), 18, UiPalette.MintDeep, true);
                mistArrow.text = "▲";
            }
            mistIndicator.gameObject.SetActive(true);
            Vector3 pos = view.WorldToViewportPoint(point + Vector3.up * 1.15f);
            bool visible = pos.z > 0f && pos.x is > .08f and < .92f && pos.y is > .12f and < .88f;
            if (visible)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(safe,
                    view.WorldToScreenPoint(point + Vector3.up * 1.15f), null, out var local);
                mistIndicator.rectTransform.anchoredPosition = local;
                mistArrow.enabled = false;
                return;
            }
            Vector3 delta = view.transform.InverseTransformPoint(point);
            var direction = new Vector2(delta.x, delta.y * .48f);
            if (direction.sqrMagnitude < .0001f) direction = Vector2.down;
            float radiusX = Mathf.Max(32f, safe.rect.width * .44f);
            float radiusY = Mathf.Max(32f, safe.rect.height * .35f);
            float edge = Mathf.Max(Mathf.Abs(direction.x) / radiusX, Mathf.Abs(direction.y) / radiusY);
            mistIndicator.rectTransform.anchoredPosition = direction / edge;
            Vector2 normal = direction.normalized;
            mistArrow.enabled = true;
            mistArrow.rectTransform.anchoredPosition = normal * 28f;
            mistArrow.rectTransform.localRotation = Quaternion.Euler(0f,0f,Vector2.SignedAngle(Vector2.up, normal));
        }
    }
}
