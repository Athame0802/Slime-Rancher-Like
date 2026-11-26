using System.Collections.Generic;
using UnityEngine;

namespace SlimePrototype
{
    internal static class SlimeRenderResources
    {
        internal static readonly int ShapeId = Shader.PropertyToID("_SlimeShape");
        internal static readonly int ScaleId = Shader.PropertyToID("_SlimeScale");
        internal static readonly int BendId = Shader.PropertyToID("_SlimeBend");
        internal static readonly int EyesId = Shader.PropertyToID("_SlimeEyes");
        internal static readonly int MouthId = Shader.PropertyToID("_SlimeMouth");
        internal static readonly int FaceEyesId = Shader.PropertyToID("_SlimeFaceEyes");
        internal static readonly int FaceMouthId = Shader.PropertyToID("_SlimeFaceMouth");
        internal static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        static readonly Mesh[] meshes = new Mesh[3];
        static readonly Dictionary<Camera, Frustum> frustums = new Dictionary<Camera, Frustum>();
        static int users;
        static Camera mainCamera;
        static float nextCameraLookup;
        internal static Material Material { get; private set; }

        sealed class Frustum
        {
            internal readonly Plane[] planes = new Plane[6];
            internal int frame = -1;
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

        internal static bool Acquire()
        {
            if (Material == null) Material = Resources.Load<Material>("SlimePrototype/SlimeCrowd");
            if (Material == null) return false;
            users++;
            return true;
        }

        internal static void Release()
        {
            if (--users > 0) return;
            users = 0;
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
            Matrix4x4 matrix = transform.localToWorldMatrix;
            Vector3 extents = localBounds.extents;
            Vector3 x = matrix.MultiplyVector(new Vector3(extents.x, 0, 0));
            Vector3 y = matrix.MultiplyVector(new Vector3(0, extents.y, 0));
            Vector3 z = matrix.MultiplyVector(new Vector3(0, 0, extents.z));
            Vector3 worldExtents = new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
            return GeometryUtility.TestPlanesAABB(frustum.planes, new Bounds(matrix.MultiplyPoint3x4(localBounds.center), worldExtents * 2));
        }

        internal static Mesh GetMesh(int lod)
        {
            if (meshes[lod] != null) return meshes[lod];
            int columns = lod == 0 ? 32 : lod == 1 ? 20 : 12;
            int rows = lod == 0 ? 24 : lod == 1 ? 16 : 10;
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
            mesh.UploadMeshData(true);
            return meshes[lod] = mesh;
        }

        static void Tri(List<int> indices, int a, int b, int c)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
        }
    }
}
