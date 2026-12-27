using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SlimeRancher.HudController;
using static SlimeRancher.UiPalette;

namespace SlimeRancher
{
    public sealed class TitleScreen : MonoBehaviour
    {
        internal const string ScenePath = "Assets/00.Main/06.Scene/Title.unity";
        internal const string GameScene = "Assets/00.Main/06.Scene/Demo.unity";
        const float FadeInSeconds = .65f, FadeOutSeconds = .35f;
        static readonly Vector2 Center = new(.5f, .5f);
        static readonly Vector2 MenuSize = new(552, 388);
        static readonly Color FadeColor = new(.09f, .14f, .13f);

        [SerializeField] Camera sceneCamera;
        [SerializeField] SlimeRig[] actors = System.Array.Empty<SlimeRig>();
        [SerializeField] Texture2D titleLogo;

        RectTransform safeArea, menu;
        Button startButton, settingsButton;
        TMPro.TMP_Text saveNotice;
        PauseMenu settings;
        Image fade;
        Rect lastSafeArea;
        Vector2Int lastScreenSize;
        Vector3 cameraPosition;
        Quaternion cameraRotation;
        bool loading;

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            var canvas = new GameObject("Title UI", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 810);
            scaler.matchWidthOrHeight = .65f;
            if (EventSystem.current == null)
            {
                var input = new GameObject("Title UI input", typeof(EventSystem), typeof(StandaloneInputModule));
                input.transform.SetParent(transform, false);
            }

            safeArea = (RectTransform)new GameObject("Safe area", typeof(RectTransform)).transform;
            safeArea.SetParent(canvas.transform, false);
            menu = (RectTransform)new GameObject("Title menu", typeof(RectTransform)).transform;
            menu.SetParent(safeArea, false);
            menu.anchorMin = menu.anchorMax = new Vector2(0f, .5f);
            menu.sizeDelta = MenuSize;

            var logo = new GameObject("Slime Workshop logo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            logo.rectTransform.SetParent(menu, false);
            logo.rectTransform.anchorMin = logo.rectTransform.anchorMax = Center;
            logo.rectTransform.anchoredPosition = new(0, 143);
            logo.raycastTarget = false;
            logo.texture = titleLogo;
            logo.enabled = titleLogo != null;
            if (titleLogo != null)
                logo.rectTransform.sizeDelta = new Vector2(MenuSize.x, MenuSize.x * titleLogo.height / titleLogo.width);

            bool hasSave = GameSave.Exists;
            startButton = PauseMenu.AddButton(menu, hasSave ? "새 게임" : "게임 시작", new(0, 8), new(272, 50),
                hasSave ? Beige : Mint, StartGame);
            var loadButton = PauseMenu.AddButton(menu, "불러오기", new(0, 66), new(272, 50), Mint, ContinueGame);
            loadButton.interactable = hasSave;
            settingsButton = PauseMenu.AddButton(menu, "설정", new(0, -50), new(272, 50), Beige, OpenSettings);
            PauseMenu.AddButton(menu, "종료", new(0, -108), new(272, 50), Beige, QuitGame);
            saveNotice = Label(menu, "Save notice", new(0, -160), new(420, 38), 17, AlertInk, true);
            if (GameSave.ConsumeLoadFailure()) saveNotice.text = "저장한 진행 상황을 복원할 수 없습니다.";

            settings = new PauseMenu(safeArea, new GameplayBindings());
            fade = Box(canvas.transform, "Scene fade", Center, Vector2.zero, Vector2.zero);
            fade.rectTransform.anchorMin = Vector2.zero;
            fade.rectTransform.anchorMax = Vector2.one;
            fade.raycastTarget = true;
            fade.color = FadeColor;
            EventSystem.current.SetSelectedGameObject((hasSave ? loadButton : startButton).gameObject);
            RefreshLayout();

            if (sceneCamera != null)
            {
                cameraPosition = sceneCamera.transform.position;
                cameraRotation = sceneCamera.transform.rotation;
            }
            actors = actors.Where(actor => actor != null).ToArray();
            foreach (var actor in actors)
                actor.Play(SlimeMotion.Idle);
            StartCoroutine(FadeIn());
            if (actors.Length > 0) StartCoroutine(AnimateActors());
        }

        void Update()
        {
            if (settings == null || menu.gameObject.activeSelf) return;
            if (settings.IsOpen) settings.Tick(GameplayBindings.EscapePressed);
            if (settings.IsOpen) return;
            menu.gameObject.SetActive(true);
            EventSystem.current.SetSelectedGameObject(settingsButton.gameObject);
        }

        void LateUpdate()
        {
            if (safeArea == null) return;
            RefreshLayout();
            settings.Fit();
            if (sceneCamera == null) return;
            float phase = Time.unscaledTime * .21f;
            Vector3 drift = new(Mathf.Sin(phase) * .27f, Mathf.Sin(phase * .83f) * .08f, 0);
            sceneCamera.transform.SetPositionAndRotation(cameraPosition + cameraRotation * drift,
                cameraRotation * Quaternion.Euler(0, Mathf.Sin(phase) * .65f, 0));
        }

        void OnDisable() => settings?.Close(resume: false);

        void RefreshLayout()
        {
            Rect area = Screen.safeArea;
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            if (area != lastSafeArea || screenSize != lastScreenSize)
            {
                lastSafeArea = area;
                lastScreenSize = screenSize;
                safeArea.anchorMin = new(area.xMin / Screen.width, area.yMin / Screen.height);
                safeArea.anchorMax = new(area.xMax / Screen.width, area.yMax / Screen.height);
                safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
            }
            float scale = Mathf.Clamp01(Mathf.Min((safeArea.rect.height - 56f) / MenuSize.y,
                (safeArea.rect.width - 48f) / (MenuSize.x + 120f)));
            float margin = Mathf.Clamp(safeArea.rect.width * .062f, 24f, 112f);
            menu.localScale = Vector3.one * scale;
            menu.anchoredPosition = new(margin + MenuSize.x * .5f * scale, -12);
        }

        void OpenSettings()
        {
            if (loading || fade.enabled) return;
            menu.gameObject.SetActive(false);
            settings.Open();
        }

        void StartGame() => StartGame(null);

        void ContinueGame()
        {
            if (loading || fade.enabled) return;
            if (!GameSave.TryRead(out var saved))
            {
                saveNotice.text = "저장 파일을 불러올 수 없습니다.";
                return;
            }
            StartGame(saved);
        }

        void StartGame(GameSaveData saved)
        {
            if (loading || fade.enabled) return;
            int sceneIndex = SceneUtility.GetBuildIndexByScenePath(GameScene);
            if (sceneIndex < 0)
            {
                Debug.LogError($"Gameplay scene is missing from the build list: {GameScene}");
                return;
            }
            GameSave.QueueLoad(saved);
            loading = true;
            StartCoroutine(EnterGame(sceneIndex));
        }

        IEnumerator FadeIn()
        {
            yield return Fade(1f, 0f, FadeInSeconds);
            fade.raycastTarget = false;
            fade.enabled = false;
        }

        IEnumerator EnterGame(int sceneIndex)
        {
            EventSystem.current.SetSelectedGameObject(null);
            fade.transform.SetAsLastSibling();
            fade.raycastTarget = true;
            fade.enabled = true;
            yield return Fade(fade.color.a, 1f, FadeOutSeconds);
            yield return SceneManager.LoadSceneAsync(sceneIndex);
        }

        IEnumerator Fade(float from, float to, float duration)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                SetFade(Mathf.SmoothStep(from, to, elapsed / duration));
                yield return null;
            }
            SetFade(to);
        }

        void SetFade(float alpha) => fade.color = new Color(FadeColor.r, FadeColor.g, FadeColor.b, alpha);

        IEnumerator AnimateActors()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            for (int index = 0; ; index = (index + 1) % actors.Length)
            {
                var actor = actors[index];
                actor.Play(SlimeMotion.Cheer, restart: true);
                yield return new WaitForSecondsRealtime(.95f);
                actor.Play(SlimeMotion.Idle);
                yield return new WaitForSecondsRealtime(2.25f);
            }
        }

        internal static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
