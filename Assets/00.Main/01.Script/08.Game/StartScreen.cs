using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlimeRancher
{
    public sealed class StartScreen : MonoBehaviour
    {
        const string DemoScene = "Assets/00.Main/06.Scene/Demo.unity";
        const float FadeSeconds = .3f;
        AudioSource music;
        TMP_Text title, actionLabel;
        Button action;
        EventSystem events;
        bool opening, transitioning;

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            var camera = gameObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = UiPalette.Beige;
            camera.cullingMask = 0;
            gameObject.AddComponent<AudioListener>();
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.priority = 30;

            BuildInterface();
            opening = true;
            PlayMusic("Opening", false);
            if (music.clip == null) ShowTitle();
        }

        void BuildInterface()
        {
            var ui = new GameObject("Start screen UI", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            ui.transform.SetParent(transform, false);
            ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = ui.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 810);

            HudController.Box(ui.transform, "Slime", Vector2.one * .5f, new Vector2(0f, 95f),
                new Vector2(196f, 196f), "SlimePink");
            title = UiShapes.Emphasize(HudController.Label(ui.transform, "Game title", new Vector2(0f, -41f),
                new Vector2(640f, 74f), 58, UiPalette.Headline, true));
            title.text = Application.productName;
            title.gameObject.SetActive(false);

            var button = UiShapes.Rounded(ui.transform, "Continue", new Vector2(0f, -134f),
                new Vector2(216f, 54f), UiPalette.Mint, 27f);
            button.raycastTarget = true;
            action = button.gameObject.AddComponent<Button>();
            action.targetGraphic = button;
            action.onClick.AddListener(Continue);
            actionLabel = HudController.Label(button.transform, "Action", Vector2.zero, new Vector2(190f, 46f),
                24, UiPalette.Headline, true);
            actionLabel.text = "건너뛰기";

            var input = new GameObject("Start screen input", typeof(EventSystem), typeof(StandaloneInputModule));
            input.transform.SetParent(transform, false);
            events = input.GetComponent<EventSystem>();
            events.firstSelectedGameObject = action.gameObject;
            events.SetSelectedGameObject(action.gameObject);
        }

        void Update()
        {
            if (opening && !transitioning && !music.isPlaying) ShowTitle();
        }

        void PlayMusic(string track, bool loop)
        {
            music.Stop();
            music.clip = Resources.Load<AudioClip>(GameAudio.MusicPath + track);
            music.loop = loop;
            music.volume = GameAudio.MusicVolume;
            if (music.clip != null) music.Play();
        }

        void ShowTitle()
        {
            opening = false;
            transitioning = false;
            title.gameObject.SetActive(true);
            action.interactable = true;
            actionLabel.text = "게임 시작";
            events.SetSelectedGameObject(action.gameObject);
            PlayMusic("TitleScreen", true);
        }

        void Continue()
        {
            if (!transitioning) StartCoroutine(FadeAndContinue());
        }

        IEnumerator FadeAndContinue()
        {
            transitioning = true;
            action.interactable = false;
            while (music.isPlaying && music.volume > 0f)
            {
                music.volume = Mathf.MoveTowards(music.volume, 0f, GameAudio.MusicVolume * Time.unscaledDeltaTime / FadeSeconds);
                yield return null;
            }

            if (opening)
                ShowTitle();
            else
            {
                music.Stop();
                SceneManager.LoadSceneAsync(DemoScene);
            }
        }
    }
}
