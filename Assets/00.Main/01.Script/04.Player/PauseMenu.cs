using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SlimeRancher.HudController;
using static SlimeRancher.UiPalette;

namespace SlimeRancher
{
    internal sealed partial class PauseMenu
    {
        const string ResolutionWidth = "Display.Width", ResolutionHeight = "Display.Height", DisplayMode = "Display.Mode";
        const float ConfirmSeconds = 12f;
        static readonly Vector2 Center = Vector2.one * .5f;
        enum Tab { Controls, Display, Audio, Accessibility }
        enum ExitAction { Title, Quit }

        readonly PlayerController player;
        readonly GameplayBindings gameplayBindings;
        readonly RectTransform safe, pause, settings, bindings, confirmation, exitConfirmation;
        readonly Image overlay;
        readonly CanvasGroup bindingButtons;
        readonly Image[] tabButtons = new Image[4];
        readonly GameObject[] tabPages = new GameObject[4];
        readonly TMP_Text[] keyLabels = new TMP_Text[GameplayBindings.Count];
        readonly TMP_Text controlNotice, confirmationText, exitQuestion, exitButtonText;
        readonly TMP_Text saveNotice;
        readonly Button returnToTitle, quitGame, confirmExit, cancelExit;
        RectTransform activePanel;
        TMP_Text resolutionLabel, displayModeLabel;
        Button applyResolution, previousResolution, nextResolution;
        Vector2Int[] resolutions;
        Vector2Int previousSize;
        FullScreenMode previousMode, selectedMode;
        int resolutionIndex;
        float previousTimeScale, confirmUntil;
        PlayerCommand? capturing;
        int captureFrame;
        ExitAction pendingExit;
        bool exiting;
        readonly RectTransform rest;

        internal bool IsOpen => overlay.gameObject.activeSelf;

        internal PauseMenu(RectTransform safe, PlayerController player) : this(safe, player.Bindings, player) { }

        internal PauseMenu(RectTransform safe, GameplayBindings gameplayBindings, PlayerController player = null)
        {
            this.safe = safe;
            this.player = player;
            this.gameplayBindings = gameplayBindings;
            // The dimmer covers the whole canvas, while its cards stay inside the safe area.
            overlay = Box(safe.parent, "Pause overlay", Center, Vector2.zero, Vector2.zero);
            overlay.rectTransform.anchorMin = Vector2.zero;
            overlay.rectTransform.anchorMax = Vector2.one;
            overlay.color = new Color(.18f, .13f, .10f, .62f);
            overlay.raycastTarget = true;

            if (player != null)
            {
                pause = Panel("일시 정지", new(406, 532));
                rest = Panel("휴식", new(406, 336));
                AddButton(rest, "아침까지 휴식", new(0, 28), new(310, 54), YellowSoft, () => Rest(true));
                AddButton(rest, "밤까지 휴식", new(0, -36), new(310, 54), Mint, () => Rest(false));
                AddButton(rest, "취소", new(0, -100), new(310, 54), Beige, () => Close());
                AddButton(pause, "계속하기", new(0, 112), new(310, 54), Mint, () => Close());
                AddButton(pause, "저장", new(0, 49), new(310, 54), YellowSoft, SaveGame);
                AddButton(pause, "설정", new(0, -14), new(310, 54), Beige, OpenSettings);
                returnToTitle = AddButton(pause, "타이틀로 나가기", new(0, -77), new(310, 54), Beige,
                    () => OpenExitConfirmation(ExitAction.Title));
                quitGame = AddButton(pause, "게임 종료", new(0, -140), new(310, 54), AlertFill,
                    () => OpenExitConfirmation(ExitAction.Quit));
                saveNotice = Text(pause, "", new(0, -199), new(320, 30), 17);
                Text(pause, "ESC · 계속하기", new(0, -229), new(280, 28), 16);
            }

            settings = Panel("설정", new(782, 630));
            var tabNames = new[] { "조작", "화면", "소리", "접근성" };
            for (int i = 0; i < tabNames.Length; i++)
            {
                var tab = (Tab)i;
                tabPages[i] = Page(settings, tabNames[i]);
                tabButtons[i] = AddButton(settings, tabNames[i], new(-270 + 180 * i, 192), new(172, 44), Beige,
                    () => ShowTab(tab)).image;
            }
            AddButton(settings, "뒤로 · ESC", new(279, -271), new(154, 44), Beige, Back);
            BuildOptions();

            bindings = Panel("조작키 변경", new(782, 630));
            bindingButtons = bindings.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < keyLabels.Length; i++)
            {
                var command = (PlayerCommand)i;
                int rows = (keyLabels.Length + 1) / 2;
                float x = i < rows ? -180f : 180f;
                float y = 171f - i % rows * 39f;
                var row = MenuArt.Inset(bindings, GameplayBindings.Label(command),
                    new(x, y), new(352, 36));
                Text(row.transform, GameplayBindings.Label(command), new(-65, 0), new(194, 28), 17, false);
                var button = AddButton(row.transform, "", new(105, 0), new(130, 30), YellowSoft,
                    () => BeginCapture(command));
                keyLabels[i] = button.GetComponentInChildren<TMP_Text>();
            }
            controlNotice = Text(bindings, "", new(0, -222), new(684, 34), 17);
            AddButton(bindings, "기본 키 복원", new(-278, -271), new(156, 44), Beige, ResetKeys);
            AddButton(bindings, "뒤로 · ESC", new(279, -271), new(154, 44), Beige, Back);

            confirmation = Panel("화면 설정 확인", new(478, 272));
            confirmationText = Text(confirmation, "", new(0, -3), new(406, 68), 20);
            AddButton(confirmation, "변경 유지", new(-102, -83), new(186, 48), Mint, KeepResolution);
            AddButton(confirmation, "되돌리기", new(102, -83), new(186, 48), Beige, RevertResolution);

            exitConfirmation = Panel("나가기 확인", new(478, 272));
            exitQuestion = Text(exitConfirmation, "", new(0, -3), new(406, 68), 20);
            cancelExit = AddButton(exitConfirmation, "취소", new(-102, -83), new(186, 48), Beige, CancelExit);
            confirmExit = AddButton(exitConfirmation, "종료", new(102, -83), new(186, 48), UiPalette.AlertFill, ConfirmExit);
            exitButtonText = confirmExit.GetComponentInChildren<TMP_Text>();
            overlay.gameObject.SetActive(false);
        }

        RectTransform Panel(string title, Vector2 size)
        {
            var panel = MenuArt.Frame(overlay.transform, title, Vector2.zero, size).rectTransform;
            if (title == "일시 정지")
                MenuArt.Art(panel, "Bell", new(0,size.y/2-2), new(172,69), "Bell");
            else if (title == "휴식")
                MenuArt.Art(panel, "Sleeping clear slime", new(0,size.y/2+10), new(151,151), "Sleep");
            Text(panel, title, new(0, size.y * .5f - 64), new(size.x - 56, 49), 35);
            return panel;
        }

        static GameObject Page(Transform parent, string name)
        {
            var page = new GameObject(name, typeof(RectTransform));
            page.transform.SetParent(parent, false);
            return page;
        }

        static TMP_Text Text(Transform parent, string text, Vector2 offset, Vector2 size, int fontSize, bool center = true)
        {
            var label = Label(parent, "Label", offset, size, fontSize, HudController.Ink, true, center);
            label.text = text;
            return MenuArt.Letter(label);
        }

        internal static Button AddButton(Transform parent, string text, Vector2 offset, Vector2 size, Color color, UnityAction action)
        {
            var image = MenuArt.ButtonFace(parent, text, offset, size, color);
            image.raycastTarget = true;
            Text(image.transform, text, Vector2.zero, size - new Vector2(Mathf.Min(size.x * .28f, size.y * .85f), 10), size.y >= 48 ? 21 : size.y >= 42 ? 18 : 16);
            var button = image.gameObject.AddComponent<HoverButton>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                GameAudio.PlayUiSlot();
                action();
            });
            return button;
        }

        internal void Open()
        {
            if (IsOpen) return;
            if (player == null)
            {
                ShowOverlay();
                OpenSettings();
                return;
            }
            OpenPanel(pause);
        }

        internal bool OpenRest()
        {
            if (IsOpen || !GameManager.Instance.CanRest) return false;
            OpenPanel(rest);
            return true;
        }

        void OpenPanel(RectTransform panel)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            player.FreeCursor();
            saveNotice.text = "";
            ShowOverlay();
            Show(panel);
        }

        void ShowOverlay()
        {
            overlay.transform.SetAsLastSibling();
            overlay.gameObject.SetActive(true);
        }

        internal void Close(bool resume = true)
        {
            if (!IsOpen) return;
            if (confirmUntil > 0f) Screen.SetResolution(previousSize.x, previousSize.y, previousMode);
            confirmUntil = 0f;
            capturing = null;
            exiting = false;
            bindingButtons.interactable = true;
            GameOptions.Save();
            EventSystem.current?.SetSelectedGameObject(null);
            overlay.gameObject.SetActive(false);
            if (player != null)
            {
                Time.timeScale = previousTimeScale;
                if (resume) player.ResumeWorldInput();
            }
        }

        internal void Tick(bool escape)
        {
            if (exiting) return;
            if (escape)
            {
                Back();
                return;
            }
            if (capturing.HasValue)
            {
                if (Time.frameCount == captureFrame) return;
                int key = GameplayBindings.ReadPressedKey();
                if (key == 0) return;
                if (gameplayBindings.TrySet(capturing.Value, key, out string error))
                    FinishCapture("조작키를 변경했습니다.");
                else controlNotice.text = error;
            }
            else if (confirmUntil > 0f)
            {
                if (Time.unscaledTime >= confirmUntil) RevertResolution();
                else UpdateConfirmation();
            }
            else if (!bindingButtons.interactable && Time.frameCount > captureFrame)
                bindingButtons.interactable = true;
        }

        internal void Fit()
        {
            if (!IsOpen || activePanel == null) return;
            RectTransform panel = activePanel;
            float scale = Mathf.Clamp01(Mathf.Min((safe.rect.width - 36f) / panel.sizeDelta.x,
                (safe.rect.height - 36f) / panel.sizeDelta.y));
            panel.localScale = Vector3.one * scale;
            panel.position = safe.TransformPoint(safe.rect.center);
        }

        void Show(RectTransform panel)
        {
            EventSystem.current?.SetSelectedGameObject(null);
            activePanel = panel;
            if (rest != null) rest.gameObject.SetActive(panel == rest);
            if (pause != null) pause.gameObject.SetActive(panel == pause);
            settings.gameObject.SetActive(panel == settings);
            bindings.gameObject.SetActive(panel == bindings);
            confirmation.gameObject.SetActive(panel == confirmation);
            exitConfirmation.gameObject.SetActive(panel == exitConfirmation);
            Fit();
        }

        void Back()
        {
            if (capturing.HasValue) FinishCapture("조작키 변경을 취소했습니다.");
            else if (confirmUntil > 0f) RevertResolution();
            else if (activePanel == exitConfirmation) CancelExit();
            else if (bindings.gameObject.activeSelf) Show(settings);
            else if (settings.gameObject.activeSelf && pause != null)
            {
                GameOptions.Save();
                Show(pause);
            }
            else Close();
        }

        void OpenExitConfirmation(ExitAction action)
        {
            pendingExit = action;
            string question = action == ExitAction.Title ? "타이틀로 돌아갈까요?" : "게임을 종료할까요?";
            exitQuestion.text = player != null ? question + "\n진행 상황이 자동으로 저장됩니다." : question;
            exitButtonText.text = action == ExitAction.Title ? "나가기" : "종료";
            cancelExit.interactable = confirmExit.interactable = true;
            Show(exitConfirmation);
            EventSystem.current?.SetSelectedGameObject(cancelExit.gameObject);
        }

        void Rest(bool morning)
        {
            if (!GameManager.Instance.CanRest) return;
            Close();
            GameManager.Instance.BeginRest(morning);
        }

        void SaveGame()
        {
            bool saved = GameManager.Instance?.SaveProgress() == true;
            saveNotice.text = saved ? "저장했습니다." : "진행 상황을 저장할 수 없습니다.";
            saveNotice.color = saved ? Headline : AlertInk;
        }

        void CancelExit()
        {
            if (exiting) return;
            Show(pause);
            Button previous = pendingExit == ExitAction.Title ? returnToTitle : quitGame;
            EventSystem.current?.SetSelectedGameObject(previous.gameObject);
        }

        void ConfirmExit()
        {
            if (exiting || activePanel != exitConfirmation) return;
            if (player != null && GameManager.Instance?.SaveProgress() != true)
            {
                exitQuestion.text = "저장에 실패했습니다. 다시 시도할까요?";
                exitButtonText.text = "재시도";
                return;
            }
            if (pendingExit == ExitAction.Title)
            {
                int sceneIndex = SceneUtility.GetBuildIndexByScenePath(TitleScreen.ScenePath);
                if (sceneIndex < 0)
                {
                    exitQuestion.text = "타이틀 화면을 불러올 수 없습니다.";
                    return;
                }
                BeginExit();
                LoadingScreen.Load(sceneIndex);
                return;
            }
            BeginExit();
            TitleScreen.QuitGame();
        }

        void BeginExit()
        {
            GameOptions.Save();
            exiting = true;
            cancelExit.interactable = confirmExit.interactable = false;
            EventSystem.current?.SetSelectedGameObject(null);
        }

        void OpenSettings()
        {
            LoadResolutions(ScreenSize, Screen.fullScreenMode);
            ShowTab(Tab.Controls);
            Show(settings);
        }

        void ShowTab(Tab tab)
        {
            for (int i = 0; i < tabPages.Length; i++)
            {
                bool selected = i == (int)tab;
                tabButtons[i].sprite = MenuArt.Get(selected ? "Mint" : "Cream");
                tabPages[i].SetActive(selected);
            }
        }

        void OpenBindings()
        {
            RefreshKeys();
            controlNotice.text = "변경할 조작키를 선택하세요.";
            Show(bindings);
        }

        void BeginCapture(PlayerCommand command)
        {
            capturing = command;
            captureFrame = Time.frameCount;
            EventSystem.current?.SetSelectedGameObject(null);
            bindingButtons.interactable = false;
            keyLabels[(int)command].text = "입력 대기";
            controlNotice.text = "새 키 또는 마우스 버튼을 누르세요.  ·  ESC 취소";
        }

        void FinishCapture(string message)
        {
            capturing = null;
            captureFrame = Time.frameCount;
            RefreshKeys();
            controlNotice.text = message;
        }

        void ResetKeys()
        {
            gameplayBindings.Reset();
            RefreshKeys();
            controlNotice.text = "기본 조작키를 복원했습니다.";
        }

        void RefreshKeys()
        {
            for (int i = 0; i < keyLabels.Length; i++)
                keyLabels[i].text = gameplayBindings.DisplayAll((PlayerCommand)i);
        }

        static Vector2Int ScreenSize => new(Screen.width, Screen.height);

        void LoadResolutions(Vector2Int current, FullScreenMode mode)
        {
            resolutions = Screen.resolutions.Select(mode => new Vector2Int(mode.width, mode.height))
                .Append(current).Distinct().OrderBy(size => size.x).ThenBy(size => size.y).ToArray();
            resolutionIndex = Array.IndexOf(resolutions, current);
            selectedMode = mode;
            UpdateResolution(current, mode);
        }

        void StepResolution(int step)
        {
            resolutionIndex = Mathf.Clamp(resolutionIndex + step, 0, resolutions.Length - 1);
            UpdateResolution(ScreenSize, Screen.fullScreenMode);
        }

        void ToggleDisplayMode()
        {
            selectedMode = selectedMode == FullScreenMode.Windowed
                ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            UpdateResolution(ScreenSize, Screen.fullScreenMode);
        }

        void UpdateResolution(Vector2Int current, FullScreenMode mode)
        {
            Vector2Int selected = resolutions[resolutionIndex];
            resolutionLabel.text = $"{selected.x} × {selected.y}";
            displayModeLabel.text = selectedMode == FullScreenMode.Windowed ? "창 모드" : "전체 화면";
            applyResolution.interactable = selected != current || selectedMode != mode;
            previousResolution.interactable = resolutionIndex > 0;
            nextResolution.interactable = resolutionIndex < resolutions.Length - 1;
        }

        void ApplyResolution()
        {
            previousSize = ScreenSize;
            previousMode = Screen.fullScreenMode;
            Vector2Int selected = resolutions[resolutionIndex];
            Screen.SetResolution(selected.x, selected.y, selectedMode);
            confirmUntil = Time.unscaledTime + ConfirmSeconds;
            UpdateConfirmation();
            Show(confirmation);
        }

        void UpdateConfirmation()
        {
            int remaining = Mathf.CeilToInt(confirmUntil - Time.unscaledTime);
            string text = $"이 화면 설정을 유지할까요?\n{remaining}초 후 이전 설정으로 돌아갑니다.";
            if (confirmationText.text != text) confirmationText.text = text;
        }

        void KeepResolution()
        {
            // Use the actual dimensions in case the platform selected a nearby mode.
            Vector2Int current = ScreenSize;
            PlayerPrefs.SetInt(ResolutionWidth, current.x);
            PlayerPrefs.SetInt(ResolutionHeight, current.y);
            PlayerPrefs.SetInt(DisplayMode, (int)Screen.fullScreenMode);
            PlayerPrefs.Save();
            confirmUntil = 0f;
            LoadResolutions(current, Screen.fullScreenMode);
            Show(settings);
        }

        void RevertResolution()
        {
            Screen.SetResolution(previousSize.x, previousSize.y, previousMode);
            confirmUntil = 0f;
            LoadResolutions(previousSize, previousMode);
            Show(settings);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RestoreResolution()
        {
            if (Application.isEditor) return;
            int width = PlayerPrefs.GetInt(ResolutionWidth);
            int height = PlayerPrefs.GetInt(ResolutionHeight);
            var mode = (FullScreenMode)PlayerPrefs.GetInt(DisplayMode, (int)Screen.fullScreenMode);
            if (!Enum.IsDefined(typeof(FullScreenMode), mode)) mode = Screen.fullScreenMode;
            if (width > 0 && height > 0 && (mode == FullScreenMode.Windowed ||
                Screen.resolutions.Any(size => size.width == width && size.height == height)))
                Screen.SetResolution(width, height, mode);
            else if (PlayerPrefs.HasKey(DisplayMode))
                Screen.fullScreenMode = mode;
        }
    }
}
