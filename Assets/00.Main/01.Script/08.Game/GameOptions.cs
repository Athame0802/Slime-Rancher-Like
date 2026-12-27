using System;
using UnityEngine;

namespace SlimeRancher
{
    internal static class GameOptions
    {
        internal static readonly int[] FrameRates = { -1, 30, 60, 90, 120, 144, 165, 240 };
        internal static float Sensitivity { get; private set; } = 1f;
        internal static bool InvertY { get; private set; }
        internal static bool ToggleSprint { get; private set; }
        internal static float FieldOfView { get; private set; }
        internal static int FrameLimit { get; private set; } = -1;
        internal static float MasterVolume { get; private set; } = 1f;
        internal static float MusicVolume { get; private set; } = 1f;
        internal static float EffectsVolume { get; private set; } = 1f;
        internal static float ShakeStrength { get; private set; } = 1f;
        internal static float HudTextScale { get; private set; } = 1f;
        internal static float ReticleScale { get; private set; } = 1f;
        internal static event Action EffectsVolumeChanged;

        static bool dirty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Load()
        {
            Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("Controls.Sensitivity", 1f), .25f, 2.5f);
            InvertY = PlayerPrefs.GetInt("Controls.InvertY") != 0;
            ToggleSprint = PlayerPrefs.GetInt("Controls.ToggleSprint") != 0;
            float fov = PlayerPrefs.GetFloat("Display.FieldOfView");
            FieldOfView = fov > 0f ? Mathf.Clamp(fov, 45f, 100f) : 0f;
            FrameLimit = PlayerPrefs.GetInt("Display.FrameLimit", -1);
            if (Array.IndexOf(FrameRates, FrameLimit) < 0) FrameLimit = -1;
            if (PlayerPrefs.HasKey("Display.FrameLimit")) ApplyFrameLimit();
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Audio.Master", 1f));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Audio.Music", 1f));
            EffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Audio.Effects", 1f));
            AudioListener.volume = MasterVolume;
            ShakeStrength = Mathf.Clamp01(PlayerPrefs.GetFloat("Access.Shake", 1f));
            HudTextScale = Mathf.Clamp(PlayerPrefs.GetFloat("Access.HudText", 1f), 1f, 1.3f);
            ReticleScale = Mathf.Clamp(PlayerPrefs.GetFloat("Access.Reticle", 1f), .5f, 2f);
            dirty = false;
        }

        internal static void SetSensitivity(float value) => Sensitivity = Store("Controls.Sensitivity", value);
        internal static void SetInvertY(bool value) => InvertY = Store("Controls.InvertY", value);
        internal static void SetToggleSprint(bool value) => ToggleSprint = Store("Controls.ToggleSprint", value);
        internal static void SetFieldOfView(float value) => FieldOfView = Store("Display.FieldOfView", value);
        internal static void SetMusicVolume(float value) => MusicVolume = Store("Audio.Music", value);
        internal static void SetShakeStrength(float value) => ShakeStrength = Store("Access.Shake", value);
        internal static void SetHudTextScale(float value) => HudTextScale = Store("Access.HudText", value);
        internal static void SetReticleScale(float value) => ReticleScale = Store("Access.Reticle", value);

        internal static void SetMasterVolume(float value)
        {
            MasterVolume = Store("Audio.Master", value);
            AudioListener.volume = MasterVolume;
        }

        internal static void SetEffectsVolume(float value)
        {
            EffectsVolume = Store("Audio.Effects", value);
            EffectsVolumeChanged?.Invoke();
        }

        internal static void SetFrameLimit(int value)
        {
            FrameLimit = value;
            PlayerPrefs.SetInt("Display.FrameLimit", value);
            dirty = true;
            ApplyFrameLimit();
        }

        static void ApplyFrameLimit()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = FrameLimit;
        }

        static float Store(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            dirty = true;
            return value;
        }

        static bool Store(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            dirty = true;
            return value;
        }

        internal static void Save()
        {
            if (!dirty) return;
            PlayerPrefs.Save();
            dirty = false;
        }
    }
}
