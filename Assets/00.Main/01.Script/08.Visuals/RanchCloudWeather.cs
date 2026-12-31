using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    // The active sky material is the source for the sky, the ground and the sunbeam pass.
    static class RanchCloudWeather
    {
        const float PatternSizeMetres = 3600f;
        static readonly int Coverage = Shader.PropertyToID("_CloudCoverage");
        static readonly int Frequency = Shader.PropertyToID("_CloudFrequency");
        static readonly int WindSpeed = Shader.PropertyToID("_WindSpeed");
        static readonly int WindDirection = Shader.PropertyToID("_WindDirection");
        static readonly int GlareFadeAngle = Shader.PropertyToID("_GlareFadeAngle");
        static readonly int GlareFadeRadians = Shader.PropertyToID("_RanchGlareFadeRadians");
        static readonly int DewCool = Shader.PropertyToID("_DewCool");
        static readonly int DewWarm = Shader.PropertyToID("_DewWarm");
        static readonly int CloudState = Shader.PropertyToID("_RanchCloudState");
        static readonly int CoolGlint = Shader.PropertyToID("_RanchDewCool");
        static readonly int WarmGlint = Shader.PropertyToID("_RanchDewWarm");

        static Material activeSky;
        static bool wasPlaying;
        static double lastTime, offsetX, offsetZ;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        #if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        #endif
        static void Register()
        {
            activeSky = null;
            Shader.SetGlobalVector(CloudState, Vector4.zero);
            Shader.SetGlobalFloat(GlareFadeRadians, 0f);
            RenderPipelineManager.beginContextRendering -= UpdateWeather;
            RenderPipelineManager.beginContextRendering += UpdateWeather;
        }

        // Day two of each three-day cycle is clear. Change the sky during the preceding dawn.
        static float CloudAmount(double seconds)
        {
            int day = (int)(seconds / GameManager.Cycle % 3);
            float phase = (float)(seconds % GameManager.Cycle);
            float dawn = Mathf.InverseLerp(GameManager.Cycle - 60, GameManager.Cycle, phase);
            return Mathf.SmoothStep(day == 1 ? 0f : 1f, day == 0 ? 0f : 1f, dawn);
        }

        static void UpdateWeather(ScriptableRenderContext context, List<Camera> cameras)
        {
            var sky = RenderSettings.skybox;
            if (sky == null || !sky.HasProperty(WindDirection) || !sky.HasProperty(DewCool))
            {
                if (!ReferenceEquals(activeSky, null))
                {
                    Shader.SetGlobalVector(CloudState, Vector4.zero);
                    Shader.SetGlobalFloat(GlareFadeRadians, 0f);
                }
                activeSky = null;
                return;
            }

            bool playing = Application.isPlaying;
            double now = playing ? Time.timeAsDouble : Time.realtimeSinceStartupAsDouble;
            float frequency = sky.GetFloat(Frequency);
            if (sky != activeSky || playing != wasPlaying || now < lastTime)
            {
                offsetX = offsetZ = 0.0;
            }
            else
            {
                // Integrating travel makes a zero wind speed freeze the clouds at their current position.
                double travel = (now - lastTime) * sky.GetFloat(WindSpeed) * 1.8 * frequency / PatternSizeMetres;
                double angle = sky.GetFloat(WindDirection) * Mathf.Deg2Rad;
                offsetX = (offsetX - Math.Cos(angle) * travel) % 100.0;
                offsetZ = (offsetZ - Math.Sin(angle) * travel) % 100.0;
            }
            activeSky = sky;
            wasPlaying = playing;
            lastTime = now;

            float coverage = sky.GetFloat(Coverage);
            if (playing && GameManager.Instance)
                coverage *= CloudAmount(GameManager.Instance.WorldSeconds);
            Shader.SetGlobalVector(CloudState, new Vector4((float)offsetX, (float)offsetZ,
                coverage, frequency / PatternSizeMetres));
            Shader.SetGlobalFloat(GlareFadeRadians, sky.GetFloat(GlareFadeAngle) * Mathf.Deg2Rad);
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Color cool = sky.GetColor(DewCool), warm = sky.GetColor(DewWarm);
            Shader.SetGlobalVector(CoolGlint, (linear ? cool.linear : cool) * 1.68f);
            Shader.SetGlobalVector(WarmGlint, (linear ? warm.linear : warm) * 1.65f);
        }
    }
}
