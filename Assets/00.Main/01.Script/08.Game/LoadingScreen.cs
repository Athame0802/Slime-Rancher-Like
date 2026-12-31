using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlimeRancher
{
    internal sealed class LoadingScreen : MonoBehaviour
    {
        static LoadingScreen current;
        Canvas canvas;
        RectTransform slime;

        internal static void Load(int scene, Action readFailed = null)
        {
            // A failed restore redirects to the title without uncovering the broken scene.
            if (current != null) Destroy(current.gameObject);
            var root = new GameObject("Loading screen", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(root);
            current = root.AddComponent<LoadingScreen>();
            current.StartCoroutine(current.Transition(scene, readFailed));
        }

        void Awake()
        {
            canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new(1440, 810);
            scaler.matchWidthOrHeight = .65f;

            var cover = HudController.Box(transform, "Blackout", Vector2.zero, Vector2.zero, Vector2.zero);
            cover.rectTransform.anchorMax = Vector2.one;
            cover.color = Color.black;
            cover.raycastTarget = true;
            slime = HudController.Box(transform, "Loading slime", Vector2.right, Vector2.zero,
                new(46, 41), "SaveSlime").rectTransform;
            slime.pivot = new(.5f, 0f);
            Update();
        }

        void Update()
        {
            float hop = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
            var safe = Screen.safeArea;
            float scale = canvas.scaleFactor;
            slime.anchoredPosition = new(-60f - (Screen.width - safe.xMax) / scale, 34f + safe.yMin / scale + 21f * hop);
            slime.localScale = new(1.16f - .24f * hop, .8f + .3f * hop, 1f);
        }

        IEnumerator Transition(int scene, Action readFailed)
        {
            try
            {
                if (readFailed != null)
                {
                    // Render the cover before synchronous save validation touches Unity assets.
                    yield return null;
                    if (!GameSave.TryRead(out var saved))
                    {
                        readFailed();
                        yield break;
                    }
                    GameSave.QueueLoad(saved);
                }
                yield return SceneManager.LoadSceneAsync(scene);
                // Start creates the factory and begins the multi-frame restore.
                yield return null;
                while (GameManager.Instance != null && GameManager.Instance.IsRestoring)
                    yield return null;
            }
            finally
            {
                if (current == this)
                {
                    current = null;
                    Destroy(gameObject);
                }
            }
        }
    }
}
