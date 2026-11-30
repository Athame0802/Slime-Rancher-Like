using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlimePrototype
{
    internal static class SlimeCallWaves
    {
        internal const float Interval = 0.18f;

        static Material material;
        static Mesh quad;

        internal static ParticleSystem Create(Transform parent)
        {
            if (material == null) material = Resources.Load<Material>("SlimePrototype/SlimeCallWave");
            if (material == null) return null;
            if (quad == null) quad = CreateQuad();

            var child = new GameObject("Call Wave Particles");
            child.SetActive(false);
            child.layer = parent.gameObject.layer;
            child.transform.SetParent(parent, false);
            var particles = child.AddComponent<ParticleSystem>();

            var main = particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 0.55f;
            main.startSize = 0.96f;
            main.startSpeed = 0f;
            main.maxParticles = 8;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;

            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.28f, 1f, 1f),
                new Keyframe(0.63f, 0.85f, 0.70f, 0.70f),
                new Keyframe(1f, 1f, 0.28f, 0.28f)));

            var color = particles.colorOverLifetime;
            color.enabled = true;
            var opacity = new Gradient();
            opacity.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.10f),
                    new GradientAlphaKey(0.70f, 0.52f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(opacity);

            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = quad;
            renderer.alignment = ParticleSystemRenderSpace.Local;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV
            });
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return particles;
        }

        internal static void Emit(ParticleSystem particles)
        {
            var pulse = new ParticleSystem.EmitParams
            {
                position = Vector3.forward * 0.16f,
                velocity = new Vector3(0.03f, 0.14f, 1.72f)
            };
            particles.Emit(pulse, 1);
        }

        static Mesh CreateQuad()
        {
            var mesh = new Mesh { name = "Slime Call Wave Quad" };
            mesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0),
                new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            return mesh;
        }
    }
}
