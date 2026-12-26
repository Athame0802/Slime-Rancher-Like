using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    internal sealed class DewwindRiverOutlets
    {
        const int CurtainColumns = 12;
        const int FoamSegments = 28;
        const float LipDistance = 32.5f;

        // Advance past the lip, fraction of the drop, and fraction of the channel width.
        static readonly Vector3[] CurtainProfile =
        {
            new(-.27f, 0f, .99f), new(-.06f, 0f, 1f), new(.13f, .01f, 1f),
            new(.34f, .042f, .98f), new(.55f, .10f, .95f), new(.82f, .19f, .91f),
            new(1.06f, .32f, .88f), new(1.31f, .48f, .85f), new(1.55f, .65f, .83f),
            new(1.78f, .83f, .84f), new(2.02f, 1f, .91f),
        };

        readonly GameObject effect;
        readonly Mesh mesh;
        readonly Material material;

        internal static DewwindRiverOutlets Create(Transform meadow, float riverHeight, Color tint)
        {
            var shader = Resources.Load<Shader>("Workshop/DewwindWaterfall");
            return shader != null ? new DewwindRiverOutlets(meadow, riverHeight, tint, shader) : null;
        }

        DewwindRiverOutlets(Transform meadow, float riverHeight, Color tint, Shader shader)
        {
            float height = meadow.InverseTransformPoint(new Vector3(meadow.position.x, riverHeight, meadow.position.z)).y;
            float sea = meadow.InverseTransformPoint(
                new Vector3(meadow.position.x, WorldWaterSurface.OceanHeight + .026f, meadow.position.z)).y;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var modes = new List<Vector2>();
            var triangles = new List<int>();

            // Match the two edge spans of Water_GravelFord in the meadow terrain mesh.
            AddOutlet(-29.59f, -25.34f, -1f, height, sea, vertices, uv, modes, triangles);
            AddOutlet(-30.81f, -26.26f, 1f, height, sea, vertices, uv, modes, triangles);

            mesh = new Mesh { name = "Dewwind River Waterfall Curtains" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, modes);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);

            material = new Material(shader) { name = "Dewwind Waterfall and Foam" };
            material.SetColor("_Tint", tint);
            effect = new GameObject("Dewwind waterfall outlets", typeof(MeshFilter), typeof(MeshRenderer));
            effect.transform.SetParent(meadow, false);
            effect.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = effect.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.allowOcclusionWhenDynamic = false;
            GameAudio.PlaceAmbience(effect.transform, "WaterfallBed",
                meadow.TransformPoint(new Vector3(-27.47f, Mathf.Lerp(sea, height, .65f), -LipDistance - .9f)),
                29f, .43f, 65f);
            GameAudio.PlaceAmbience(effect.transform, "WaterfallBed",
                meadow.TransformPoint(new Vector3(-28.54f, Mathf.Lerp(sea, height, .65f), LipDistance + .9f)),
                29f, .43f, 65f);
        }

        static void AddOutlet(float left, float right, float direction, float height, float sea,
            List<Vector3> vertices, List<Vector2> uv, List<Vector2> modes, List<int> triangles)
        {
            int first = vertices.Count;
            float center = (left + right) * .5f;
            float width = right - left;
            int rowStride = CurtainColumns + 1;
            for (int row = 0; row < CurtainProfile.Length; row++)
            {
                var shape = CurtainProfile[row];
                float down = Mathf.Lerp(row / (float)(CurtainProfile.Length - 1), shape.y, .4f);
                for (int column = 0; column < rowStride; column++)
                {
                    float across = column / (float)CurtainColumns;
                    float uneven = Mathf.Sin(across * 11f + row * .32f) * Mathf.Sin(down * Mathf.PI);
                    vertices.Add(new Vector3(
                        center + (across - .5f) * width * shape.z + direction * down * .12f,
                        Mathf.Lerp(height, sea, shape.y) + uneven * .034f,
                        direction * (LipDistance + shape.x + uneven * .095f)));
                    uv.Add(new Vector2(across, down));
                    modes.Add(Vector2.zero);
                    if (row == 0 || column == 0) continue;
                    int i = first + row * rowStride + column;
                    triangles.Add(i - rowStride - 1);
                    triangles.Add(i - 1);
                    triangles.Add(i - rowStride);
                    triangles.Add(i - rowStride);
                    triangles.Add(i - 1);
                    triangles.Add(i);
                }
            }

            int foam = vertices.Count;
            Vector3 pool = new Vector3(center + direction * .12f, sea,
                direction * (LipDistance + CurtainProfile[^1].x + .38f));
            vertices.Add(pool);
            uv.Add(new Vector2(.5f, .5f));
            modes.Add(Vector2.right);
            for (int i = 0; i <= FoamSegments; i++)
            {
                float angle = i * (2f * Mathf.PI / FoamSegments);
                Vector2 radius = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                vertices.Add(pool + new Vector3(radius.x * width * .72f, 0f, radius.y * 1.56f * direction));
                uv.Add(Vector2.one * .5f + radius * .5f);
                modes.Add(Vector2.right);
                if (i == 0) continue;
                triangles.Add(foam);
                triangles.Add(foam + i);
                triangles.Add(foam + i + 1);
            }
        }

        internal void Dispose()
        {
            Object.Destroy(effect);
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}
