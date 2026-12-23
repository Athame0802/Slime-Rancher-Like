using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    internal sealed class EmberglassCrater : MonoBehaviour
    {
        internal const float HazardRadius = 1.22f;
        const int Segments = 24;
        Mesh rim, basin;

        internal static Renderer Install(Transform opening, Renderer fracture, int seed)
        {
            if (opening == null || fracture == null) return fracture;
            string prefix = fracture.name.Replace("_fracture", "_crust");
            foreach (var prop in fracture.transform.parent.GetComponentsInChildren<Renderer>())
                if (prop.name.StartsWith(prefix, System.StringComparison.Ordinal)) prop.enabled = false;
            fracture.enabled = false;

            var crater = opening.gameObject.AddComponent<EmberglassCrater>();
            crater.rim = Build("Weathered basalt rim", new[] { .60f, .85f, 1.03f, HazardRadius, 1.34f },
                new[] { .018f, .17f, .24f, .13f, -.045f }, seed);
            crater.basin = Build("Crater hot basin", new[] { .005f, .70f }, new[] { .023f, .023f }, seed);
            var rock = Part(opening, crater.rim, WorkshopAssets.GroundMaterial("Basalt") ??
                FieldVisuals.For(new Color(.22f, .16f, .18f)));
            rock.gameObject.AddComponent<MeshCollider>().sharedMesh = crater.rim;
            var materials = fracture.sharedMaterials;
            return Part(opening, crater.basin, materials.Length > 0 ? materials[^1] :
                FieldVisuals.For(new Color(.72f, .24f, .08f)));
        }

        static MeshRenderer Part(Transform parent, Mesh mesh, Material material)
        {
            var part = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        static Mesh Build(string label, float[] radii, float[] heights, int seed)
        {
            var vertices = new List<Vector3>(radii.Length * Segments + 1);
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (int band = 0; band < radii.Length; band++)
            for (int i = 0; i < Segments; i++)
            {
                float phase = i * Mathf.PI * 2f / Segments;
                float r = radii[band] * (1f + .07f * Mathf.Sin(phase * 5f + seed));
                float lift = band == 0 || band == radii.Length - 1 ? 0f : .067f * Mathf.Sin(phase * 7f + seed);
                var point = new Vector3(Mathf.Cos(phase) * r, heights[band] + lift, Mathf.Sin(phase) * r);
                vertices.Add(point);
                uv.Add(new Vector2(point.x, point.z) * .5f);
                if (band == 0) continue;
                int outer = band * Segments + i, outerNext = band * Segments + (i + 1) % Segments;
                triangles.Add(outer - Segments);
                triangles.Add(outerNext - Segments);
                triangles.Add(outer);
                triangles.Add(outer);
                triangles.Add(outerNext - Segments);
                triangles.Add(outerNext);
            }
            if (radii[0] < .01f)
            {
                int center = vertices.Count;
                vertices.Add(Vector3.up * heights[0]);
                uv.Add(Vector2.zero);
                for (int i = 0; i < Segments; i++)
                {
                    triangles.Add(center);
                    triangles.Add((i + 1) % Segments);
                    triangles.Add(i);
                }
            }
            var mesh = new Mesh { name = label };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        void OnDestroy()
        {
            if (rim != null) Destroy(rim);
            if (basin != null) Destroy(basin);
        }
    }
}
