using SlimePrototype;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    internal sealed class SlimeSkillFlash
    {
        const float Duration = .64f;
        const float BurstInterval = .28f;
        static Material material;

        readonly SlimePrototypeBody body;
        readonly ParticleSystem particles;
        float nextBurst;

        internal static void Emit(SlimePrototypeBody body, Transform owner, ref SlimeSkillFlash effect)
        {
            if (!Application.isPlaying || body == null) return;
            effect ??= new SlimeSkillFlash(body, owner);
            float radius = body.bodyWidth * Mathf.Max(Mathf.Abs(body.transform.lossyScale.x), Mathf.Abs(body.transform.lossyScale.z));
            effect.Burst(effect.BodyCenter, body.bodyColor, radius);
        }

        internal static void EmitAt(Transform owner, Vector3 center, Color color, float radius, ref SlimeSkillFlash effect)
        {
            if (!Application.isPlaying) return;
            effect ??= new SlimeSkillFlash(null, owner);
            effect.Burst(center, color, radius);
        }

        SlimeSkillFlash(SlimePrototypeBody body, Transform owner)
        {
            this.body = body;
            particles = Create(owner);
        }

        void Burst(Vector3 center, Color color, float radius)
        {
            if (Time.time < nextBurst) return;
            nextBurst = Time.time + BurstInterval;
            Color tint = Color.Lerp(color, Color.white, .34f);
            tint.a = .93f;
            if (body != null) body.ShowSkillGlow(tint, Duration);
            if (particles == null) return;

            particles.transform.position = center;
            if (!particles.isPlaying) particles.Play(false);
            particles.Emit(new ParticleSystem.EmitParams
            {
                position = Vector3.zero, velocity = Vector3.zero, startColor = tint, startSize = radius * 4.55f,
                startLifetime = Duration
            }, 1);

            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                var direction = new Vector3(Mathf.Cos(angle), .12f + .12f * (i % 3), Mathf.Sin(angle));
                particles.Emit(new ParticleSystem.EmitParams
                {
                    position = direction * (radius * .66f), velocity = direction * (radius * 2.55f),
                    startColor = tint, startSize = radius * (.32f + .09f * (i % 3)), startLifetime = .37f + i * .023f
                }, 1);
            }
        }

        Vector3 BodyCenter => body.transform.TransformPoint(body.LightingBounds.center);

        internal void FollowBody()
        {
            if (particles != null && particles.isPlaying) particles.transform.position = BodyCenter;
        }

        internal void Stop()
        {
            if (particles != null) particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            nextBurst = 0f;
        }

        static ParticleSystem Create(Transform parent)
        {
            if (material == null)
            {
                var shader = Resources.Load<Shader>("Workshop/SlimeSkillBurst");
                if (shader == null) return null;
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }

            var instance = new GameObject("Skill flash");
            instance.transform.SetParent(parent, false);
            instance.layer = parent.gameObject.layer;
            var effect = instance.AddComponent<ParticleSystem>();
            effect.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = effect.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = Duration + .08f;
            main.maxParticles = 27;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = effect.emission;
            emission.enabled = false;
            var shape = effect.shape;
            shape.enabled = false;
            var fade = effect.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(.2f, 0f), new GradientAlphaKey(1f, .12f), new GradientAlphaKey(.78f, .36f),
                    new GradientAlphaKey(.35f, .68f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var expansion = effect.sizeOverLifetime;
            expansion.enabled = true;
            expansion.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, .72f, 1f, 1.26f));
            var renderer = instance.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return effect;
        }
    }
}
