using UnityEngine;

namespace SlimeRancher
{
    [DefaultExecutionOrder(30)]
    public sealed class MoonmistAtmosphere : MonoBehaviour
    {
        bool applied, previousFog;
        FogMode previousMode;
        Color previousColor;
        float previousStart, previousEnd, enteredAt;
        static readonly Color MistColor = new Color(.48f, .62f, .67f);
        internal bool IsDense => GameManager.Night && applied && Mathf.Repeat(Time.time - enteredAt, 75f) >= 30f;

        void Awake()
        {
            if (transform.Find("Wetland terrain and landmarks") != null && GetComponent<MoonmistEncounters>() == null)
                gameObject.AddComponent<MoonmistEncounters>();
        }

        void Update()
        {
            if (!GameManager.Night || GameManager.Instance == null || GameManager.Instance.PlayerZone != ZoneType.Wetland)
            {
                Restore();
                return;
            }
            if (!applied)
            {
                applied = true;
                enteredAt = Time.time;
                previousFog = RenderSettings.fog;
                previousMode = RenderSettings.fogMode;
                previousColor = RenderSettings.fogColor;
                previousStart = RenderSettings.fogStartDistance;
                previousEnd = RenderSettings.fogEndDistance;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
            }
            float phase = Mathf.Repeat(Time.time - enteredAt, 75f);
            float build = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(25f, 30f, phase));
            float disperse = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(70f, 75f, phase));
            float mist = build * disperse;
            RenderSettings.fogColor = MistColor;
            RenderSettings.fogStartDistance = Mathf.Lerp(19f, 5.8f, mist);
            RenderSettings.fogEndDistance = Mathf.Lerp(105f, 34f, mist);
        }

        void OnDisable() => Restore();

        void Restore()
        {
            if (!applied) return;
            applied = false;
            RenderSettings.fog = previousFog;
            RenderSettings.fogMode = previousMode;
            RenderSettings.fogColor = previousColor;
            RenderSettings.fogStartDistance = previousStart;
            RenderSettings.fogEndDistance = previousEnd;
        }
    }
}
