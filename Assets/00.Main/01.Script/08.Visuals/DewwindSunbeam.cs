using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    internal sealed class DewwindSunbeam
    {
        static readonly int Reveal = Shader.PropertyToID("_Reveal");
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly MaterialPropertyBlock properties = new();

        internal DewwindSunbeam(Light sunlight, Transform target, Material material)
        {
            var effect = new GameObject("Dewwind chamber sunlight VFX", typeof(MeshFilter), typeof(MeshRenderer));
            effect.transform.SetParent(sunlight.transform, false);
            Vector3 start = sunlight.transform.position + sunlight.transform.forward * .45f;
            Vector3 end = target.position + Vector3.up * .08f;
            effect.transform.SetPositionAndRotation(start, Quaternion.LookRotation(end - start));
            mesh = CreateBeam(Vector3.Distance(start, end));
            effect.GetComponent<MeshFilter>().sharedMesh = mesh;
            renderer = effect.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        internal void SetReveal(float amount)
        {
            renderer.enabled = amount > 0f;
            properties.SetFloat(Reveal, amount);
            renderer.SetPropertyBlock(properties);
        }

        internal void Dispose()
        {
            Object.Destroy(renderer.gameObject);
            Object.Destroy(mesh);
        }

        static Mesh CreateBeam(float length)
        {
            const int Sides = 32;
            var vertices = new Vector3[(Sides + 1) * 2];
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[Sides * 6];
            const float StartRadius = .16f, EndRadius = .78f;
            for (int i = 0; i <= Sides; i++)
            {
                float turn = i / (float)Sides;
                float angle = turn * Mathf.PI * 2f;
                var radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
                int first = i * 2;
                vertices[first] = radial * StartRadius;
                vertices[first + 1] = radial * EndRadius + Vector3.forward * length;
                normals[first] = normals[first + 1] = (radial - Vector3.forward * ((EndRadius - StartRadius) / length)).normalized;
                uv[first] = new Vector2(turn, 0f);
                uv[first + 1] = new Vector2(turn, 1f);
                if (i == Sides) break;
                int index = i * 6;
                triangles[index] = first;
                triangles[index + 1] = first + 2;
                triangles[index + 2] = first + 1;
                triangles[index + 3] = first + 1;
                triangles[index + 4] = first + 2;
                triangles[index + 5] = first + 3;
            }
            var beam = new Mesh { name = "Dewwind chamber sunbeam", vertices = vertices, normals = normals, uv = uv, triangles = triangles };
            beam.RecalculateBounds();
            return beam;
        }
    }
}
