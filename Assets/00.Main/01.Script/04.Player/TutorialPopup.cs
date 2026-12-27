using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SlimeRancher.HudController;

namespace SlimeRancher
{
    internal sealed class TutorialPopup
    {
        static readonly Vector2 Size = new(342f, 148f);
        const float Margin = 24f, BarWidth = 294f, BarHeight = 8f;

        readonly RectTransform safe, card;
        readonly TMP_Text title, control, instruction;
        readonly Image progress;
        TutorialQueue.Lesson displayed;

        internal TutorialPopup(RectTransform safe)
        {
            this.safe = safe;
            var right = new Vector2(1f, .5f);
            card = Card(safe, "Tutorial popup", right, Vector2.zero, Size, UiPalette.Ivory, 26).rectTransform;
            card.pivot = right;
            UiShapes.Rounded(card, "Title accent", new Vector2(-145f, 42f),
                new Vector2(6f, 24f), UiPalette.MintDeep, 3f);
            title = UiShapes.Emphasize(Label(card, "Tutorial title", new Vector2(-48f, 42f),
                new Vector2(168f, 33f), 23, Ink, true, false));
            var key = UiShapes.Rounded(card, "Tutorial keycap", new Vector2(78f, 42f),
                new Vector2(138f, 32f), UiPalette.Yellow, 12f);
            control = Label(key.rectTransform, "Tutorial control", Vector2.zero, new Vector2(126f, 24f), 16, Ink, true);
            instruction = Label(card, "Tutorial instruction", new Vector2(0f, -3f),
                new Vector2(BarWidth, 52f), 18, Ink, false, false);
            var track = UiShapes.Rounded(card, "Tutorial progress track", new Vector2(0f, -49f),
                new Vector2(BarWidth, BarHeight), UiPalette.BeigeDeep, BarHeight * .5f);
            progress = UiShapes.Rounded(track.rectTransform, "Tutorial progress fill", Vector2.zero,
                new Vector2(0f, BarHeight), UiPalette.MintDeep, BarHeight * .5f);
            var fill = progress.rectTransform;
            fill.anchorMin = fill.anchorMax = Vector2.up * .5f;
            fill.pivot = fill.anchorMin;
            fill.anchoredPosition = Vector2.zero;
            card.gameObject.SetActive(false);
        }

        internal void Tick(TutorialQueue.Lesson lesson, bool hide, GameplayBindings bindings)
        {
            bool visible = lesson != null && !hide;
            card.gameObject.SetActive(visible);
            if (!visible) return;
            if (displayed != lesson)
            {
                displayed = lesson;
                title.text = lesson.Title;
                instruction.text = lesson.Instruction;
            }
            string shortcut = lesson.Id switch
            {
                TutorialId.CaptureAnimal => $"{bindings.Display(PlayerCommand.Sprint)}+{bindings.Display(PlayerCommand.Interact)}",
                TutorialId.MistLantern => bindings.Display(PlayerCommand.Beacon),
                TutorialId.DoubleJump => $"{bindings.Display(PlayerCommand.Jump)} → {bindings.Display(PlayerCommand.Jump)}",
                _ => bindings.Display(PlayerCommand.Jump)
            };
            if (control.text != shortcut) control.text = shortcut;
            float scale = Mathf.Clamp01(Mathf.Min((safe.rect.width - 2f * Margin) / Size.x,
                (safe.rect.height - 2f * Margin) / Size.y));
            card.localScale = Vector3.one * scale;
            float freeHeight = Mathf.Max(0f, (safe.rect.height - Size.y * scale) * .5f - Margin);
            card.anchoredPosition = new Vector2(-Margin, Mathf.Min(38f, freeHeight));
            progress.enabled = lesson.Progress > 0f;
            progress.rectTransform.sizeDelta = new Vector2(BarWidth * lesson.Fraction, BarHeight);
        }
    }
}
