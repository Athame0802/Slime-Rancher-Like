using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SlimeRancher
{
    internal sealed class WorldWaterSurface
    {
        const float OceanHeight = -5.45f;
        const float CoastRadius = 66f;
        const float FalloffRadius = 119f;
        static readonly int Tide = Shader.PropertyToID("_Tide");
        static readonly int Tint = Shader.PropertyToID("_Tint");
        static readonly int Waves = Shader.PropertyToID("_Waves");
        readonly List<Renderer> tidalPools = new();
        readonly Mesh mesh;
        readonly Material material;
        readonly Vector3 coast;

        internal WorldWaterSurface(Transform owner, Vector3 coastCenter, bool hasTide)
        {
            var shader = Resources.Load<Shader>("Workshop/WorldWater");
            if (shader == null) return;
            coast = coastCenter;
            material = new Material(shader);
            var ocean = new GameObject("Continuous sea surface", typeof(MeshFilter), typeof(MeshRenderer));
            ocean.transform.SetParent(owner, false);
            ocean.transform.SetPositionAndRotation(new Vector3(coast.x, OceanHeight, coast.z), Quaternion.identity);
            mesh = CreateGrid();
            ocean.GetComponent<MeshFilter>().sharedMesh = mesh;
            var surface = ocean.GetComponent<MeshRenderer>();
            surface.sharedMaterial = material;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;

            var properties = new MaterialPropertyBlock();
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (renderer.gameObject.scene != owner.gameObject.scene || renderer == surface) continue;
                string name = renderer.name;
                if (name is "Sea_Horizon" or "Sea_CoastalWash" or "Sea_BrokenFoam" or "Water_Shellway_Bay")
                {
                    renderer.enabled = false;
                    continue;
                }
                if (!name.StartsWith("Water_", System.StringComparison.Ordinal) && name != "Summit_DewPool") continue;
                Color tint = new Color(.23f, .62f, .71f);
                if (renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty("_BaseColor"))
                    tint = renderer.sharedMaterial.GetColor("_BaseColor");
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++) slots[i] = material;
                renderer.sharedMaterials = slots;
                properties.Clear();
                properties.SetColor(Tint, tint);
                properties.SetVector(Tide, Vector4.zero);
                properties.SetFloat(Waves, .24f);
                renderer.SetPropertyBlock(properties);
                if (hasTide && name.StartsWith("Water_Pearl_Pool_", System.StringComparison.Ordinal))
                    tidalPools.Add(renderer);
            }
            SetTide(OceanHeight);
        }

        internal void SetTide(float height)
        {
            if (material == null) return;
            material.SetVector(Tide, new Vector4(coast.x, coast.z, height - OceanHeight, 1f));
            foreach (var pool in tidalPools)
            {
                Vector3 center = pool.bounds.center;
                float distance = Vector2.Distance(new Vector2(center.x, center.z), new Vector2(coast.x, coast.z));
                float coastBlend = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CoastRadius, FalloffRadius, distance));
                pool.enabled = center.y > Mathf.Lerp(OceanHeight, height, coastBlend) + .035f;
            }
        }

        internal static void RequestDepth(Camera camera)
        {
            if (camera != null && camera.TryGetComponent<UniversalAdditionalCameraData>(out var urp))
                urp.requiresDepthTexture = true;
        }

        internal void Dispose()
        {
            if (mesh != null) Object.Destroy(mesh);
            if (material != null) Object.Destroy(material);
        }

        static Mesh CreateGrid()
        {
            const int fineSteps = 64;
            const int count = fineSteps + 5;
            var coordinates = new float[count];
            coordinates[0] = -2350f;
            coordinates[1] = -440f;
            for (int i = 0; i <= fineSteps; i++) coordinates[i + 2] = Mathf.Lerp(-148f, 148f, i / (float)fineSteps);
            coordinates[^2] = 440f;
            coordinates[^1] = 2350f;
            var vertices = new Vector3[count * count];
            var indices = new int[(count - 1) * (count - 1) * 6];
            int next = 0;
            for (int z = 0; z < count; z++)
            for (int x = 0; x < count; x++)
            {
                int v = z * count + x;
                vertices[v] = new Vector3(coordinates[x], 0f, coordinates[z]);
                if (x == count - 1 || z == count - 1) continue;
                indices[next++] = v;
                indices[next++] = v + count;
                indices[next++] = v + 1;
                indices[next++] = v + 1;
                indices[next++] = v + count;
                indices[next++] = v + count + 1;
            }
            return new Mesh
            {
                name = "Continuous sea grid",
                vertices = vertices,
                triangles = indices,
                bounds = new Bounds(Vector3.up * 2f, new Vector3(4700f, 12f, 4700f))
            };
        }
    }
}
