using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SlimeRancher.UiPalette;

namespace SlimeRancher
{
    internal sealed partial class PauseMenu
    {
        void BuildOptions()
        {
            Transform controls = tabPages[(int)Tab.Controls].transform;
            AddSlider(controls, "마우스 감도", 123, 25, 250, GameOptions.Sensitivity * 100f, "%",
                value => GameOptions.SetSensitivity(value / 100f));
            AddToggle(controls, "상하 시점 반전", 45, "끔", "켬", GameOptions.InvertY, GameOptions.SetInvertY);
            AddToggle(controls, "달리기 방식", -33, "누르는 동안", "눌러 전환", GameOptions.ToggleSprint, GameOptions.SetToggleSprint);
            var controlsRow = OptionRow(controls, "키보드 · 마우스", -111);
            AddButton(controlsRow, "조작키 변경", new(164, 0), new(310, 42), Mint, OpenBindings);

            Transform display = tabPages[(int)Tab.Display].transform;
            var resolution = OptionRow(display, "해상도", 123);
            (resolutionLabel, previousResolution, nextResolution) = AddStepper(resolution, StepResolution);
            var mode = OptionRow(display, "표시 모드", 45);
            displayModeLabel = AddButton(mode, "", new(164, 0), new(310, 42), YellowSoft, ToggleDisplayMode)
                .GetComponentInChildren<TMP_Text>();

            var frameRow = OptionRow(display, "프레임 제한", -33);
            int frameIndex = Array.IndexOf(GameOptions.FrameRates, GameOptions.FrameLimit);
            (TMP_Text label, Button previous, Button next) frame = default;
            frame = AddStepper(frameRow, step =>
            {
                frameIndex = Mathf.Clamp(frameIndex + step, 0, GameOptions.FrameRates.Length - 1);
                GameOptions.SetFrameLimit(GameOptions.FrameRates[frameIndex]);
                UpdateFrameLimit();
            });
            UpdateFrameLimit();

            var view = player != null ? player.GetComponent<PlayerRigBuilder>().ViewCamera : null;
            AddSlider(display, "시야각", -111, 45, 100,
                GameOptions.FieldOfView > 0f ? GameOptions.FieldOfView : view != null ? view.fieldOfView : PlayerRigBuilder.DefaultFieldOfView,
                "°", value =>
                {
                    GameOptions.SetFieldOfView(value);
                    if (view != null) view.fieldOfView = value;
                });
            applyResolution = AddButton(display, "해상도 · 표시 모드 적용", new(-233, -271), new(246, 44),
                Mint, ApplyResolution);

            Transform audio = tabPages[(int)Tab.Audio].transform;
            AddPercent(audio, "전체 음량", 123, GameOptions.MasterVolume, GameOptions.SetMasterVolume);
            AddPercent(audio, "배경음악", 45, GameOptions.MusicVolume, GameOptions.SetMusicVolume);
            AddPercent(audio, "효과음", -33, GameOptions.EffectsVolume, GameOptions.SetEffectsVolume);

            Transform access = tabPages[(int)Tab.Accessibility].transform;
            AddPercent(access, "화면 흔들림 강도", 123, GameOptions.ShakeStrength, GameOptions.SetShakeStrength);
            AddSlider(access, "HUD 글자 크기", 45, 100, 130, GameOptions.HudTextScale * 100f, "%",
                value => GameOptions.SetHudTextScale(value / 100f));
            AddSlider(access, "조준점 크기", -33, 50, 200, GameOptions.ReticleScale * 100f, "%",
                value => GameOptions.SetReticleScale(value / 100f));

            void UpdateFrameLimit()
            {
                int limit = GameOptions.FrameRates[frameIndex];
                frame.label.text = limit < 0 ? "제한 없음" : $"{limit} FPS";
                frame.previous.interactable = frameIndex > 0;
                frame.next.interactable = frameIndex < GameOptions.FrameRates.Length - 1;
            }
        }

        static RectTransform OptionRow(Transform parent, string title, float y)
        {
            var row = UiShapes.Rounded(parent, title, new(0, y), new(712, 64), Beige, 18).rectTransform;
            Text(row, title, new(-165, 0), new(334, 36), 21, false);
            return row;
        }

        static (TMP_Text label, Button previous, Button next) AddStepper(RectTransform row, Action<int> step)
        {
            var center = UiShapes.Rounded(row, "Value", new(164, 0), new(198, 42), Ivory, 14);
            var label = Text(center.transform, "", Vector2.zero, new(184, 34), 20);
            var previous = AddButton(row, "‹", new(35, 0), new(52, 42), YellowSoft, () => step(-1));
            var next = AddButton(row, "›", new(293, 0), new(52, 42), YellowSoft, () => step(1));
            return (label, previous, next);
        }

        static void AddToggle(Transform parent, string title, float y, string off, string on, bool value, Action<bool> changed)
        {
            var row = OptionRow(parent, title, y);
            Button button = null;
            button = AddButton(row, value ? on : off, new(164, 0), new(310, 42), value ? Mint : YellowSoft, () =>
            {
                value = !value;
                button.GetComponentInChildren<TMP_Text>().text = value ? on : off;
                button.image.color = value ? Mint : YellowSoft;
                changed(value);
            });
        }

        static void AddPercent(Transform parent, string title, float y, float initial, Action<float> changed) =>
            AddSlider(parent, title, y, 0, 100, initial * 100f, "%", value => changed(value / 100f));

        static void AddSlider(Transform parent, string title, float y, int min, int max, float initial, string suffix,
            Action<float> changed)
        {
            var row = OptionRow(parent, title, y);
            var hit = HudController.Box(row, "Adjust " + title, Center, new(126, 0), new(236, 42));
            hit.color = Color.clear;
            hit.raycastTarget = true;
            var slider = hit.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = true;
            UiShapes.Rounded(hit.transform, "Track", Vector2.zero, new(216, 10), BeigeDeep, 5);
            var fillArea = (RectTransform)Page(hit.transform, "Fill area").transform;
            fillArea.sizeDelta = new Vector2(216, 10);
            var fill = UiShapes.Rounded(fillArea, "Fill", Vector2.zero, Vector2.zero, MintDeep, 5);
            slider.fillRect = fill.rectTransform;
            var handleArea = (RectTransform)Page(hit.transform, "Handle area").transform;
            // Slider stretches the handle along the cross axis, so its own height defines the thumb.
            handleArea.sizeDelta = new Vector2(216, 0);
            var handle = UiShapes.Shape(handleArea, "Handle", Vector2.zero, new(22, 22), UiShapes.Disc, Mint);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.SetValueWithoutNotify(initial);
            var value = Text(row, $"{slider.value:0}{suffix}", new(276, 0), new(82, 34), 19);
            slider.onValueChanged.AddListener(amount =>
            {
                value.text = $"{amount:0}{suffix}";
                changed(amount);
            });
        }
    }
}
