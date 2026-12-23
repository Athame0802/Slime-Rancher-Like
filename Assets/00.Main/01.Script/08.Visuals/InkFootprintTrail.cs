using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    internal sealed class InkFootprintTrail
    {
        const int Maximum = 20;
        const float Lifetime = 40f;
        readonly (Vector3 Center, Vector3 Right, Vector3 Forward, float Time)[] footprints =
            new (Vector3, Vector3, Vector3, float)[Maximum];
        readonly List<Vector3> vertices = new(Maximum * 4);
        readonly List<Vector2> uv = new(Maximum * 4);
        readonly List<Color32> colors = new(Maximum * 4);
        readonly List<int> indices = new(Maximum * 6);
        readonly GameObject root;
        readonly MeshRenderer renderer;
        readonly Mesh mesh;
        readonly Material material;
        int next, count;
        Vector3 lastPosition;

        internal InkFootprintTrail()
        {
            root = new GameObject("Ink footprints") { hideFlags = HideFlags.DontSave };
            mesh = new Mesh { name = "Ink footprints", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = root.AddComponent<MeshRenderer>();
            var shader = Resources.Load<Shader>("Workshop/InkFootprints");
            if (shader != null)
            {
                material = new Material(shader) { hideFlags = HideFlags.DontSave };
                renderer.sharedMaterial = material;
            }
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
        }

        internal void Record(Vector3 feet, Vector3 direction, float now)
        {
            if (count > 0 && (lastPosition - feet).sqrMagnitude < 1.4f * 1.4f) return;
            if (!Physics.Raycast(feet + Vector3.up * .27f, Vector3.down, out var hit, .60f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
            if (hit.normal.y < .68f || hit.collider is CharacterController) return;
            var forward = Vector3.ProjectOnPlane(direction, hit.normal).normalized;
            var right = Vector3.Cross(hit.normal, forward).normalized;
            footprints[next] = (hit.point + hit.normal * .022f + right * (next % 2 == 0 ? -.14f : .14f), right, forward, now);
            next = (next + 1) % Maximum;
            count = Mathf.Min(Maximum, count + 1);
            lastPosition = feet;
        }

        internal void Draw(float now)
        {
            if (material == null || count == 0) return;
            vertices.Clear();
            uv.Clear();
            colors.Clear();
            indices.Clear();
            for (int i = 0; i < count; i++)
            {
                var step = footprints[(next - count + i + Maximum) % Maximum];
                float age = now - step.Time;
                if (age >= Lifetime) continue;
                int a = vertices.Count;
                Vector3 x = step.Right * .22f;
                Vector3 z = step.Forward * .33f;
                vertices.Add(step.Center - x - z); vertices.Add(step.Center - x + z);
                vertices.Add(step.Center + x + z); vertices.Add(step.Center + x - z);
                uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.one); uv.Add(Vector2.right);
                byte alpha = (byte)(202f * Mathf.Clamp01((Lifetime - age) / 8f));
                for (int k = 0; k < 4; k++) colors.Add(new Color32(45, 62, 100, alpha));
                indices.Add(a); indices.Add(a + 1); indices.Add(a + 2);
                indices.Add(a); indices.Add(a + 2); indices.Add(a + 3);
            }
            renderer.enabled = indices.Count > 0;
            if (!renderer.enabled) return;
            mesh.Clear(false);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        internal void Reset()
        {
            next = count = 0;
            renderer.enabled = false;
        }

        internal void Dispose()
        {
            Object.Destroy(root);
            Object.Destroy(mesh);
            if (material != null) Object.Destroy(material);
        }
    }
}
