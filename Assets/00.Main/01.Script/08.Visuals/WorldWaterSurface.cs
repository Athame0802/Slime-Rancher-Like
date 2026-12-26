using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SlimeRancher
{
    internal sealed class WorldWaterSurface
    {
        internal const float OceanHeight = -5.45f;
        const float CoastRadius = 66f;
        const float FalloffRadius = 119f;
        static readonly int Tide = Shader.PropertyToID("_Tide");
        static readonly int Tint = Shader.PropertyToID("_Tint");
        static readonly int Waves = Shader.PropertyToID("_Waves");
        static readonly int RiverFlow = Shader.PropertyToID("_RiverFlow");
        static readonly List<WorldWaterSurface> active = new();
        readonly List<Renderer> tidalPools = new();
        readonly List<(Renderer Art, MeshCollider Surface)> localWater = new();
        readonly List<(Renderer Art, MeshCollider Surface)> shallowWater = new();
        readonly List<DewwindRiverOutlets> riverOutlets = new();
        readonly Mesh mesh;
        readonly Material material;
        readonly Vector3 coast;
        readonly Transform owner;
        float tideHeight;

        internal WorldWaterSurface(Transform owner, Vector3 coastCenter, bool hasTide)
        {
            this.owner = owner;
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
                if (name == "Water_GravelFord" && renderer.GetComponentInParent<DewwindMeadow>() is DewwindMeadow meadow)
                {
                    Vector3 forward = Vector3.ProjectOnPlane(meadow.transform.forward, Vector3.up).normalized;
                    properties.SetVector(RiverFlow, new Vector4(forward.x, forward.z,
                        Vector3.Dot(forward, renderer.bounds.center), 1f));
                    renderer.SetPropertyBlock(properties);
                    var outlets = DewwindRiverOutlets.Create(meadow.transform, renderer.bounds.center.y, tint);
                    if (outlets != null) riverOutlets.Add(outlets);
                    // The shallow ford is walkable and does not participate in hazardous water recovery.
                    RegisterProbe(renderer, shallowWater);
                    continue;
                }
                renderer.SetPropertyBlock(properties);
                if (hasTide && name.StartsWith("Water_Pearl_Pool_", System.StringComparison.Ordinal))
                    tidalPools.Add(renderer);

                RegisterProbe(renderer, localWater);
            }
            SetTide(OceanHeight);
            active.Add(this);
            Physics.SyncTransforms();
        }

        static void RegisterProbe(Renderer renderer, List<(Renderer Art, MeshCollider Surface)> list)
        {
            if (!renderer.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) return;
            var probe = new GameObject("Water surface probe", typeof(MeshCollider));
            probe.layer = LayerMask.NameToLayer("Ignore Raycast");
            probe.transform.SetParent(renderer.transform, false);
            var collider = probe.GetComponent<MeshCollider>();
            collider.excludeLayers = ~0;
            collider.sharedMesh = filter.sharedMesh;
            list.Add((renderer, collider));
        }

        internal void SetTide(float height)
        {
            if (material == null) return;
            tideHeight = height;
            material.SetVector(Tide, new Vector4(coast.x, coast.z, height - OceanHeight, 1f));
            foreach (var pool in tidalPools)
            {
                Vector3 center = pool.bounds.center;
                pool.enabled = center.y > SeaHeightAt(center) + .035f;
            }
        }

        float SeaHeightAt(Vector3 point)
        {
            float distance = Vector2.Distance(new Vector2(point.x, point.z), new Vector2(coast.x, coast.z));
            // Match the coast falloff used by the water vertex shader.
            float blend = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CoastRadius, FalloffRadius, distance));
            return Mathf.Lerp(OceanHeight, tideHeight, blend);
        }

        bool InScene(Scene scene) => owner != null && owner.gameObject.activeInHierarchy && owner.gameObject.scene == scene;

        internal static bool ExistsIn(Scene scene)
        {
            foreach (var water in active)
                if (water.InScene(scene)) return true;
            return false;
        }

        internal static bool TryGetContact(Scene scene, Vector3 feet, out float height)
        {
            height = float.NegativeInfinity;
            foreach (var water in active)
            {
                if (!water.InScene(scene)) continue;
                height = Mathf.Max(height, water.SeaHeightAt(feet));
                height = Mathf.Max(height, ProbeHeight(water.localWater, feet));
            }
            return feet.y <= height;
        }

        internal static bool IsWading(Scene scene, Vector3 feet)
        {
            foreach (var water in active)
            {
                if (!water.InScene(scene)) continue;
                float depth = ProbeHeight(water.shallowWater, feet) - feet.y;
                if (depth is > .035f and < 1.15f) return true;
            }
            return false;
        }

        static float ProbeHeight(List<(Renderer Art, MeshCollider Surface)> list, Vector3 feet)
        {
            float height = float.NegativeInfinity;
            foreach (var (art, surface) in list)
            {
                if (art == null || !art.enabled || surface == null || !surface.gameObject.activeInHierarchy) continue;
                var bounds = surface.bounds;
                if (feet.y > bounds.max.y || feet.x < bounds.min.x || feet.x > bounds.max.x ||
                    feet.z < bounds.min.z || feet.z > bounds.max.z) continue;
                var above = new Vector3(feet.x, bounds.max.y + .1f, feet.z);
                var below = new Vector3(feet.x, bounds.min.y - .1f, feet.z);
                float span = above.y - below.y;
                // Some of the two-sided water sheets face down in the imported mesh.
                if (surface.Raycast(new Ray(above, Vector3.down), out var hit, span) ||
                    surface.Raycast(new Ray(below, Vector3.up), out hit, span))
                    height = Mathf.Max(height, hit.point.y);
            }
            return height;
        }

        internal static void RequestDepth(Camera camera)
        {
            if (camera != null && camera.TryGetComponent<UniversalAdditionalCameraData>(out var urp))
                urp.requiresDepthTexture = true;
        }

        internal void Dispose()
        {
            active.Remove(this);
            foreach (var (_, surface) in localWater)
                if (surface != null) Object.Destroy(surface.gameObject);
            foreach (var (_, surface) in shallowWater)
                if (surface != null) Object.Destroy(surface.gameObject);
            foreach (var outlets in riverOutlets)
                outlets.Dispose();
            if (mesh != null) Object.Destroy(mesh);
            if (material != null) Object.Destroy(material);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSurfaces() => active.Clear();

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
