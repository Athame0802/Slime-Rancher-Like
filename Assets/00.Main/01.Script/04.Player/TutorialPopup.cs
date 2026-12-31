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


        static readonly Color JadeInk = new Color32(18, 66, 67, 255);

        readonly RectTransform safe, card;
        readonly TMP_Text title, control, instruction;
        readonly Image progress;

        internal TutorialPopup(RectTransform safe)
        {
            this.safe = safe;
            var right = new Vector2(1f, .5f);
            card = Plaque(safe, "Tutorial popup", right, Vector2.zero, Size);
            card.pivot = right;
            title = Label(card, "Tutorial title", new Vector2(-74f, 42f),
                new Vector2(146f, 33f), 23, JadeInk, true, false);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.fontSizeMin = 14f;
            var key = HudArt(card, "Tutorial keycap", Vector2.one * .5f, new(78,42), new(138,32), "Key", 5);
            key.color = new Color32(148, 241, 255, 255);
            control = Label(key.rectTransform, "Tutorial control", Vector2.zero, new Vector2(126f, 25f), 17, new Color32(12, 49, 55, 255), true);
            instruction = Label(card, "Tutorial instruction", new Vector2(0f, -3f),
                new Vector2(BarWidth, 58f), 19, TextInk, true, false);
            var track = HudArt(card, "Tutorial progress track", Vector2.one * .5f, new(0,-49), new(BarWidth,BarHeight), "Key", 20);
            track.color = new Color32(176, 188, 201, 255);
            progress = HudArt(track.transform, "Tutorial progress fill", Vector2.one * .5f, Vector2.zero, new(0,BarHeight), "LifeFill", 16);
            var fill = progress.rectTransform;
            fill.anchorMin = fill.anchorMax = Vector2.up * .5f;
            fill.pivot = fill.anchorMin;
            fill.anchoredPosition = Vector2.zero;
            card.gameObject.SetActive(false);
        }

        internal void Tick(TutorialQueue.Lesson lesson, bool hide, GameplayBindings bindings)
        {
            if (lesson == null || hide)
            {
                card.gameObject.SetActive(false);
                return;
            }
            string shortcut = lesson.Id switch
            {
                TutorialId.CaptureAnimal => $"{bindings.Display(PlayerCommand.Sprint)}+{bindings.Display(PlayerCommand.Interact)}",
                TutorialId.MistLantern => bindings.Display(PlayerCommand.Beacon),
                TutorialId.DoubleJump => $"{bindings.Display(PlayerCommand.Jump)} → {bindings.Display(PlayerCommand.Jump)}",
                _ => bindings.Display(PlayerCommand.Jump)
            };
            Show(lesson.Title, lesson.Instruction, shortcut, lesson.Fraction);
        }

        internal void Show(string heading, string message, string shortcut, float fraction)
        {
            card.gameObject.SetActive(true);
            if (title.text != heading) title.text = heading;
            if (instruction.text != message) instruction.text = message;
            if (control.text != shortcut) control.text = shortcut;
            float scale = Mathf.Clamp01(Mathf.Min((safe.rect.width - 2f * Margin) / Size.x,
                (safe.rect.height - 2f * Margin) / Size.y));
            card.localScale = Vector3.one * scale;
            float freeHeight = Mathf.Max(0f, (safe.rect.height - Size.y * scale) * .5f - Margin);
            card.anchoredPosition = new Vector2(-Margin, Mathf.Min(38f, freeHeight));
            progress.enabled = fraction > 0f;
            progress.rectTransform.sizeDelta = new Vector2(BarWidth * fraction, BarHeight);
        }
    }
}
