using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    internal sealed class WindRibbonVfx
    {
        const int Segments = 8;
        readonly GameObject root;
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly List<Vector3> positions = new(864);
        readonly List<Vector2> coordinates = new(864);
        readonly List<Color32> colors = new(864);
        readonly List<int> indices = new(2304);
        Matrix4x4 worldToLocal;
        Vector3 eye;

        internal WindRibbonVfx(Transform parent, string name)
        {
            root = new GameObject(name) { hideFlags = HideFlags.DontSave, layer = parent.gameObject.layer };
            root.transform.SetParent(parent, false);
            mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("Workshop/WindRibbon");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            renderer.enabled = false;
        }

        internal void Begin(Camera camera)
        {
            worldToLocal = root.transform.worldToLocalMatrix;
            eye = camera.transform.position;
            positions.Clear();
            coordinates.Clear();
            colors.Clear();
            indices.Clear();
        }

        internal void Add(Vector3 tail, Vector3 head, Vector3 bend, float width, Color tint)
        {
            Vector3 axis = head - tail;
            Color32 vertexColor = tint;
            int first = positions.Count;
            for (int i = 0; i <= Segments; i++)
            {
                float t = i / (float)Segments;
                float angle = t * Mathf.PI;
                Vector3 center = tail + axis * t + bend * Mathf.Sin(angle);
                Vector3 tangent = axis + bend * (Mathf.PI * Mathf.Cos(angle));
                Vector3 side = Vector3.Cross(tangent, eye - center).normalized;
                float radius = width * .5f * Mathf.Lerp(.24f, 1f, Mathf.Sin(angle));

                positions.Add(worldToLocal.MultiplyPoint3x4(center - side * radius));
                positions.Add(worldToLocal.MultiplyPoint3x4(center + side * radius));
                coordinates.Add(new Vector2(t, 0f));
                coordinates.Add(new Vector2(t, 1f));
                colors.Add(vertexColor);
                colors.Add(vertexColor);

                if (i == Segments) continue;
                int v = first + i * 2;
                indices.Add(v);
                indices.Add(v + 1);
                indices.Add(v + 2);
                indices.Add(v + 1);
                indices.Add(v + 3);
                indices.Add(v + 2);
            }
        }

        internal void Draw()
        {
            renderer.enabled = indices.Count != 0;
            if (!renderer.enabled) return;
            mesh.Clear(false);
            mesh.SetVertices(positions);
            mesh.SetUVs(0, coordinates);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        internal void Hide() => renderer.enabled = false;

        internal void Dispose()
        {
            Object.Destroy(root);
            Object.Destroy(mesh);
        }
    }

    internal sealed class WindGlideVfx
    {
        WindRibbonVfx ribbons;
        float strength, elapsed;

        internal void Tick(Camera camera, bool gliding, float deltaTime)
        {
            if (camera == null || deltaTime <= 0f) return;
            strength = Mathf.MoveTowards(strength, gliding ? 1f : 0f, deltaTime * (gliding ? 6f : 4.5f));
            if (strength == 0f)
            {
                ribbons?.Hide();
                return;
            }

            ribbons ??= new WindRibbonVfx(camera.transform, "Wind Glide VFX");
            elapsed += deltaTime;
            ribbons.Begin(camera);
            for (int i = 0; i < 8; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = .5f + side * (.27f + .045f * (i / 2));
                float progress = Mathf.Repeat(elapsed * (1.05f + .11f * (i % 3)) + i * .381966f, 1f);
                float y = Mathf.Lerp(-.21f, 1.15f, progress);
                float depth = 1.05f + .18f * (i % 3);
                Vector3 tail = camera.ViewportToWorldPoint(new Vector3(x - side * .035f, y, depth));
                Vector3 head = camera.ViewportToWorldPoint(new Vector3(x, y + .24f + .03f * (i % 3), depth));
                Vector3 bend = -camera.transform.right * (side * .028f);
                float fade = Mathf.Sin(progress * Mathf.PI) * strength;
                ribbons.Add(tail, head, bend, .033f, new Color(.75f, 1f, .95f, fade * .68f));
            }
            ribbons.Draw();
        }

        internal void Reset()
        {
            strength = 0f;
            elapsed = 0f;
            ribbons?.Hide();
        }

        internal void Dispose() => ribbons?.Dispose();
    }
}
