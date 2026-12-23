using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    internal sealed class ShellwayFoam
    {
        readonly ParticleSystem particles;
        readonly Material material;
        readonly Transform coast;
        float next;

        internal ShellwayFoam(Transform parent)
        {
            coast = parent;
            var shader = Resources.Load<Shader>("Workshop/SkillFlash");
            if (shader == null) return;
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            var root = new GameObject("Shellway incoming foam");
            root.transform.SetParent(parent, false);
            particles = root.AddComponent<ParticleSystem>();
            particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.maxParticles = 118;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.9f, .18f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            particles.Play(false);
        }

        internal void Move(float waterY, float crest, float now)
        {
            if (particles == null || now < next) return;
            next = now + .12f;
            float leadingEdge = Mathf.Lerp(-22.5f, -13.1f, crest);
            for (int i = 0; i < 10; i++)
            {
                float x = Mathf.Lerp(-67f, -37f, (i + Random.value) / 10f);
                Vector3 position = coast.TransformPoint(new Vector3(x, 0f, leadingEdge + Random.Range(-.64f, .64f)));
                position.y = waterY + .055f;
                particles.Emit(new ParticleSystem.EmitParams
                {
                    position = position,
                    velocity = coast.TransformDirection(new Vector3(Random.Range(-.38f, .38f), .03f, Random.Range(.55f, 1.35f))),
                    startColor = new Color(.81f, .96f, .96f, .72f),
                    startSize = Random.Range(.20f, .88f),
                    startLifetime = Random.Range(.66f, 1.35f)
                }, 1);
            }
        }

        internal void Dispose()
        {
            if (material != null) Object.Destroy(material);
        }
    }
}
