using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    /// <summary>Shared material cache + simple primitive builder so visuals can be created in code.</summary>
    public static class FieldVisuals
    {
        static Shader s_shader;
        static Material s_foliage;
        static readonly Dictionary<Color, Material> s_materials = new Dictionary<Color, Material>();

        internal static Material Foliage
        {
            get
            {
                if (s_foliage == null)
                    s_foliage = Resources.Load<Material>("Field/Pastel Foliage");
                return s_foliage != null ? s_foliage : For(new Color(0.60f, 0.78f, 0.49f));
            }
        }

        public static Material For(Color color)
        {
            if (s_materials.TryGetValue(color, out Material cached) && cached != null) return cached;
            if (s_shader == null)
            {
                s_shader = Shader.Find("Universal Render Pipeline/Lit");
                if (s_shader == null) s_shader = Shader.Find("Standard");
                if (s_shader == null) s_shader = Shader.Find("Diffuse");
            }
            var material = new Material(s_shader)
            {
                name = string.Format("Field {0}_{1}_{2}", (int)(color.r * 255), (int)(color.g * 255), (int)(color.b * 255))
            };
            material.color = color;
            s_materials[color] = material;
            return material;
        }

        public static GameObject Primitive(
            string name, PrimitiveType type, Transform parent,
            Vector3 localScale, Vector3 localPosition, Color color)
        {
            return Primitive(name, type, parent, localScale, localPosition, color, Vector3.zero);
        }

        public static GameObject Primitive(
            string name, PrimitiveType type, Transform parent,
            Vector3 localScale, Vector3 localPosition, Color color,
            Vector3 localEuler, bool solid = false)
        {
            return Primitive(name, type, parent, localScale, localPosition, For(color), localEuler, solid);
        }

        internal static GameObject Primitive(
            string name, PrimitiveType type, Transform parent,
            Vector3 localScale, Vector3 localPosition, Material material,
            Vector3 localEuler, bool solid = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            go.transform.localPosition = localPosition;
            var collider = go.GetComponent<Collider>();
            if (collider != null && !solid)
            {
                collider.enabled = false;
                if (Application.isPlaying) Object.Destroy(collider);
                else Object.DestroyImmediate(collider);
            }
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = material;
            return go;
        }

        public static GameObject Ground(Transform parent, string name, Vector3 position, Vector3 size, string surface)
        {
            return Primitive(name, PrimitiveType.Cube, parent, size, position,
                WorkshopAssets.GroundMaterial(surface), Vector3.zero, true);
        }

        // Meadow tufts share one mesh so field dressing adds a single renderer.
        public static Mesh MeadowGrass(Transform zone, Bounds localBounds)
        {
            var random = new System.Random(941);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var cropBeds = Object.FindObjectsByType<CarrotFactory>(FindObjectsSortMode.None);
            for (int patch = 0; patch < 180; patch++)
            {
                float x = Mathf.Lerp(localBounds.min.x + 1f, localBounds.max.x - 1f, (float)random.NextDouble());
                float z = Mathf.Lerp(localBounds.min.z + 5f, localBounds.max.z - 1f, (float)random.NextDouble());
                Vector3 center = new Vector3(x, localBounds.min.y - 0.006f, z);
                float turn = (float)random.NextDouble() * 2f * Mathf.PI;
                for (int blade = 0; blade < 5; blade++)
                {
                    float angle = turn + blade * (Mathf.PI * 2f / 5f);
                    var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    var foot = center + outward * (0.026f + (float)random.NextDouble() * 0.038f);
                    float height = 0.125f + (float)random.NextDouble() * 0.115f;
                    Vector3 world = zone.TransformPoint(foot);
                    if (GameManager.IsInsideFactory(world) || System.Array.Exists(cropBeds, bed => bed.Covers(world))) continue;
                    AddRoundedBlade(vertices, triangles, foot, outward, height);
                }
            }
            var mesh = new Mesh { name = "Meadow grass" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            var grass = new GameObject("Grass", typeof(MeshFilter), typeof(MeshRenderer));
            grass.transform.SetParent(zone, false);
            grass.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = grass.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Foliage;
            mesh.UploadMeshData(true);
            return mesh;
        }

        static void AddRoundedBlade(List<Vector3> vertices, List<int> triangles, Vector3 foot, Vector3 outward, float height)
        {
            const int sides = 6, bands = 6;
            int first = vertices.Count;
            Vector3 across = Vector3.Cross(Vector3.up, outward);
            for (int band = 0; band < bands; band++)
            {
                float t = band == bands - 1 ? 0.95f : band * 0.20f;
                Vector3 center = foot + (Vector3.up * t + outward * (0.61f * t * t)) * height;
                float width = height * (0.14f + 0.23f * Mathf.Sin(t * Mathf.PI));
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * (2f * Mathf.PI / sides);
                    vertices.Add(center + width * (Mathf.Cos(angle) * across + Mathf.Sin(angle) * 0.43f * outward));
                    if (band == 0) continue;
                    int lower = first + (band - 1) * sides;
                    int next = (side + 1) % sides;
                    triangles.Add(lower + side); triangles.Add(lower + side + sides); triangles.Add(lower + next);
                    triangles.Add(lower + next); triangles.Add(lower + side + sides); triangles.Add(lower + next + sides);
                }
            }
            int tip = vertices.Count;
            vertices.Add(foot + (Vector3.up + 0.61f * outward) * height);
            int last = tip - sides;
            for (int side = 0; side < sides; side++)
            {
                triangles.Add(last + side); triangles.Add(tip); triangles.Add(last + (side + 1) % sides);
            }
        }

        public static Mesh DistantHills(Transform zone, Bounds region, Vector3 opening = default,
            Vector3 coastOpening = default)
        {
            const int segments = 64;
            var points = new Vector3[segments * 3];
            var meadow = new List<int>();
            var badlands = new List<int>();
            float distance = region.size.z * 1.5f;
            opening = Vector3.ProjectOnPlane(opening, Vector3.up).normalized;
            coastOpening = Vector3.ProjectOnPlane(coastOpening, Vector3.up).normalized;
            float openingDot = Mathf.Cos(32f * Mathf.Deg2Rad);
            for (int i = 0; i < segments; i++)
            {
                float a = 2f * Mathf.PI * i / segments;
                var outward = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                float ridge = 10f + 3.2f * Mathf.Sin(7f * a) + 2.4f * Mathf.Cos(11f * a) + 2f * Mathf.Sin(3f * a);
                var foot = new Vector3(region.center.x, region.min.y - 3.5f, region.center.z);
                points[i * 3] = foot + outward * (distance - 13f);
                points[i * 3 + 1] = foot + outward * distance + Vector3.up * (ridge * 0.62f);
                points[i * 3 + 2] = foot + outward * (distance + 5f) + Vector3.up * ridge;
                float middle = a + Mathf.PI / segments;
                var sector = new Vector3(Mathf.Sin(middle), 0f, Mathf.Cos(middle));
                if (Vector3.Dot(sector, opening) > openingDot || Vector3.Dot(sector, coastOpening) > openingDot) continue;
                var faces = outward.z < -0.35f ? badlands : meadow;
                int next = (i + 1) % segments * 3;
                for (int level = 0; level < 2; level++)
                {
                    int left = i * 3 + level;
                    int right = next + level;
                    faces.Add(left); faces.Add(left + 1); faces.Add(right);
                    faces.Add(right); faces.Add(left + 1); faces.Add(right + 1);
                }
            }
            var mesh = new Mesh { name = "Hills around the valley", vertices = points, subMeshCount = 2 };
            mesh.SetTriangles(meadow, 0);
            mesh.SetTriangles(badlands, 1);
            mesh.RecalculateNormals();
            var hills = new GameObject("Horizon", typeof(MeshFilter), typeof(MeshRenderer));
            hills.transform.SetParent(zone, false);
            hills.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = hills.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { For(new Color(0.48f, 0.68f, 0.57f)), For(new Color(0.74f, 0.59f, 0.53f)) };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
