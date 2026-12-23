using System.Collections.Generic;
using UnityEngine;

namespace SlimePrototype
{
    internal static class SlimeRenderResources
    {
        internal static readonly int ShapeId = Shader.PropertyToID("_SlimeShape");
        internal static readonly int ScaleId = Shader.PropertyToID("_SlimeScale");
        internal static readonly int BendId = Shader.PropertyToID("_SlimeBend");
        internal static readonly int PullId = Shader.PropertyToID("_SlimePull");
        internal static readonly int EyesId = Shader.PropertyToID("_SlimeEyes");
        internal static readonly int MouthId = Shader.PropertyToID("_SlimeMouth");
        internal static readonly int ExpressionId = Shader.PropertyToID("_SlimeExpression");
        internal static readonly int SurfaceId = Shader.PropertyToID("_SlimeSurface");
        internal static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        internal static readonly int BodyWorldToLocalId = Shader.PropertyToID("_SlimeBodyWorldToLocal");
        internal const int DetailedLightLimit = 8;
        const float DetailedLightDistance = 18f;
        static readonly Mesh[] meshes = new Mesh[3];
        static readonly Dictionary<Camera, Frustum> frustums = new Dictionary<Camera, Frustum>();
        static readonly List<SlimePrototypeBody> bodies = new List<SlimePrototypeBody>();
        static Camera mainCamera;
        static float nextCameraLookup;
        internal static Material Material { get; private set; }

        sealed class Frustum
        {
            internal readonly Plane[] planes = new Plane[6];
            internal readonly SlimePrototypeBody[] detailed = new SlimePrototypeBody[DetailedLightLimit];
            internal readonly float[] distances = new float[DetailedLightLimit];
            internal readonly RaycastHit[] blockers = new RaycastHit[12];
            internal int frame = -1;
            internal float nextLightingSelection;
        }

        internal static Camera MainCamera
        {
            get
            {
                if (Time.unscaledTime >= nextCameraLookup || mainCamera == null || !mainCamera.isActiveAndEnabled)
                {
                    // Cache even a failed lookup; do not search once per slime in a camera-less scene.
                    if (Time.unscaledTime >= nextCameraLookup)
                    {
                        mainCamera = Camera.main;
                        nextCameraLookup = Time.unscaledTime + 0.5f;
                    }
                }
                return mainCamera != null && mainCamera.isActiveAndEnabled ? mainCamera : null;
            }
        }

        internal static bool Acquire(SlimePrototypeBody body)
        {
            if (Material == null) Material = Resources.Load<Material>("SlimePrototype/SlimeCrowd");
            if (Material == null) return false;
            bodies.Add(body);
            return true;
        }

        internal static void Release(SlimePrototypeBody body)
        {
            bodies.Remove(body);
            if (bodies.Count > 0) return;
            for (int i = 0; i < meshes.Length; i++)
            {
                if (meshes[i] != null) Object.Destroy(meshes[i]);
                meshes[i] = null;
            }
            frustums.Clear();
            mainCamera = null;
            nextCameraLookup = 0;
        }

        internal static bool InView(Camera camera, Transform transform, Bounds localBounds, int layer)
        {
            if ((camera.cullingMask & (1 << layer)) == 0) return false;
            return TestBounds(GetFrustum(camera).planes, transform, localBounds);
        }

        static Frustum GetFrustum(Camera camera)
        {
            if (!frustums.TryGetValue(camera, out Frustum frustum))
            {
                frustum = new Frustum();
                frustums.Add(camera, frustum);
            }
            if (frustum.frame != Time.frameCount)
            {
                GeometryUtility.CalculateFrustumPlanes(camera, frustum.planes);
                frustum.frame = Time.frameCount;
            }
            return frustum;
        }

        internal static bool HasDetailedLighting(Camera camera, SlimePrototypeBody body)
        {
            var frustum = GetFrustum(camera);
            if (Time.unscaledTime >= frustum.nextLightingSelection)
            {
                frustum.nextLightingSelection = Time.unscaledTime + 0.10f;
                SelectLighting(camera, frustum);
            }
            return System.Array.IndexOf(frustum.detailed, body) >= 0;
        }

        static void SelectLighting(Camera camera, Frustum frustum)
        {
            System.Array.Clear(frustum.detailed, 0, DetailedLightLimit);
            for (int i = 0; i < DetailedLightLimit; i++)
                frustum.distances[i] = DetailedLightDistance * DetailedLightDistance;

            Vector3 eye = camera.transform.position;
            foreach (var candidate in bodies)
            {
                if (candidate.viewCamera != null && candidate.viewCamera != camera) continue;
                if ((camera.cullingMask & (1 << candidate.gameObject.layer)) == 0) continue;
                float distance = (candidate.transform.position - eye).sqrMagnitude;
                if (distance >= frustum.distances[DetailedLightLimit - 1] ||
                    !TestBounds(frustum.planes, candidate.transform, candidate.LightingBounds) ||
                    !CanSeeBody(eye, candidate, frustum.blockers)) continue;

                int slot = DetailedLightLimit - 1;
                while (slot > 0 && distance < frustum.distances[slot - 1])
                {
                    frustum.distances[slot] = frustum.distances[slot - 1];
                    frustum.detailed[slot] = frustum.detailed[slot - 1];
                    slot--;
                }
                frustum.distances[slot] = distance;
                frustum.detailed[slot] = candidate;
            }
        }

        static bool CanSeeBody(Vector3 eye, SlimePrototypeBody candidate, RaycastHit[] blockers)
        {
            Bounds bounds = candidate.LightingBounds;
            Vector3 center = candidate.transform.TransformPoint(bounds.center);
            if (HasClearSight(eye, center, blockers)) return true;
            Vector3 upperBody = candidate.transform.TransformPoint(bounds.center + Vector3.up * (bounds.extents.y * 0.63f));
            return HasClearSight(eye, upperBody, blockers);
        }

        static bool HasClearSight(Vector3 eye, Vector3 target, RaycastHit[] blockers)
        {
            Vector3 delta = target - eye;
            float distance = delta.magnitude;
            int count = Physics.RaycastNonAlloc(eye, delta.normalized, blockers, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var collider = blockers[i].collider;
                // Other slimes and loose items can be translucent. Only solid scenery blocks the lighting budget.
                if (!(collider is CharacterController) && collider.attachedRigidbody == null) return false;
            }
            return true;
        }

        static bool TestBounds(Plane[] planes, Transform transform, Bounds localBounds)
        {
            Matrix4x4 matrix = transform.localToWorldMatrix;
            Vector3 extents = localBounds.extents;
            Vector3 x = matrix.MultiplyVector(new Vector3(extents.x, 0, 0));
            Vector3 y = matrix.MultiplyVector(new Vector3(0, extents.y, 0));
            Vector3 z = matrix.MultiplyVector(new Vector3(0, 0, extents.z));
            Vector3 worldExtents = new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
            return GeometryUtility.TestPlanesAABB(planes, new Bounds(matrix.MultiplyPoint3x4(localBounds.center), worldExtents * 2));
        }

        internal static Mesh GetMesh(int lod)
        {
            if (meshes[lod] != null) return meshes[lod];
            var mesh = CreateMesh(lod);
            mesh.UploadMeshData(true);
            return meshes[lod] = mesh;
        }

        internal static Mesh CreateMesh(int lod)
        {
            int columns = lod == 0 ? 48 : lod == 1 ? 24 : 12;
            int rows = lod == 0 ? 42 : lod == 1 ? 18 : 10;
            var vertices = new Vector3[2 + columns * (rows - 1)];
            var indices = new List<int>(6 * columns * (rows - 1));
            vertices[0] = Vector3.up;
            for (int row = 1; row < rows; row++)
                for (int col = 0; col < columns; col++)
                {
                    float angle = 2f * Mathf.PI * col / columns;
                    vertices[1 + (row - 1) * columns + col] = new Vector3(Mathf.Cos(angle),
                        0.5f + 0.5f * Mathf.Cos(Mathf.PI * row / rows), Mathf.Sin(angle));
                }
            int bottom = vertices.Length - 1;
            for (int col = 0; col < columns; col++)
            {
                int next = (col + 1) % columns;
                Tri(indices, 0, 1 + next, 1 + col);
                for (int row = 0; row < rows - 2; row++)
                {
                    int a = 1 + row * columns + col, b = 1 + row * columns + next;
                    Tri(indices, a, b, a + columns);
                    Tri(indices, b, b + columns, a + columns);
                }
                int last = 1 + (rows - 2) * columns;
                Tri(indices, bottom, last + col, last + next);
            }
            var mesh = new Mesh { name = "Shared Slime LOD " + lod };
            mesh.vertices = vertices;
            mesh.SetTriangles(indices, 0);
            mesh.bounds = new Bounds(new Vector3(0, 1.3f, 0), new Vector3(4.8f, 2.7f, 4.8f));
            return mesh;
        }

        static void Tri(List<int> indices, int a, int b, int c)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
        }
    }
}
