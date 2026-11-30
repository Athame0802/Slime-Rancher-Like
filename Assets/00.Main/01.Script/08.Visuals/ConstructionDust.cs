using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    internal static class ConstructionDust
    {
        internal const float Lifetime = 0.38f;
        static Material material;

        internal static ParticleSystem Create(Transform parent)
        {
            var actor = new GameObject("Assembly impact dust");
            actor.transform.SetParent(parent, false);
            var particles = actor.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.04f;
            main.maxParticles = 96;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            var color = particles.colorOverLifetime;
            color.enabled = true;
            var opacity = new Gradient();
            opacity.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0.78f, 0.24f), new GradientAlphaKey(0f, 1f) });
            color.color = opacity;
            var resize = particles.sizeOverLifetime;
            resize.enabled = true;
            resize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.52f, 1f, 1f));
            var renderer = actor.GetComponent<ParticleSystemRenderer>();
            var shader = Resources.Load<Shader>("Workshop/ConstructionDust");
            if (material == null && shader != null) material = new Material(shader) { name = "Workshop impact dust" };
            renderer.sharedMaterial = material != null ? material : SuctionVortex.EffectMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            particles.Play();
            return particles;
        }

        internal static void Emit(ParticleSystem dust, Vector3 center, float radius)
        {
            if (dust == null || radius <= 0f) return;
            int amount = radius > 0.55f ? 7 : 4;
            for (int i = 0; i < amount; i++)
            {
                float angle = (i + 0.37f) * (2f * Mathf.PI / amount);
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                dust.Emit(new ParticleSystem.EmitParams
                {
                    position = center + outward * radius + Vector3.up * 0.045f,
                    velocity = outward * (0.36f + radius * 0.54f) + Vector3.up * (0.32f + 0.05f * (i % 3)),
                    startColor = Color.Lerp(new Color(0.83f, 0.60f, 0.44f), new Color(1f, 0.87f, 0.67f), 0.4f + i * 0.05f),
                    startSize = Mathf.Clamp(radius * 0.48f, 0.10f, 0.41f),
                    startLifetime = Lifetime - 0.014f * (i % 3)
                }, 1);
            }
        }
    }
}
