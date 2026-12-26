using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    internal static class LayeredCliffAssets
    {
        const string Models = "Assets/00.Main/02.Art/Models";
        const string Folder = Models + "/LayeredCliffs";
        const int Shades = 4;
        static readonly string[] Names = { "Round Shelf", "Split Bluff", "Sloping Pillar", "Basalt Bluff" };
        static readonly float[] Bands = { 0f, .075f, .22f, .37f, .56f, .75f, 1f };
        static readonly float[] Profile = { 0f, .02f, .035f, .082f, .035f, -.005f, -.10f };
        static readonly string[] Colors =
        {
            "C68C77", "CF947F", "B98070", "D09884", "DEB19A", "DCAB96", "CD9D8D", "E0B6A2",
            "CD9A8E", "C89494", "BA8788", "D4A297", "A48496", "A98A9C", "94778E", "B18F9F",
            "93758E", "A18096", "886C87", "A9889C", "AB8B9D", "AE91A2", "9A7B93", "B596A7",
            "A06256", "AC6D59", "975752", "BC7860", "C38970", "BE816A", "B07461", "CD947A",
            "9E6567", "AA6B66", "925B64", "B57771", "77596E", "7D5D72", "674F66", "886779",
            "694F68", "71566C", "5D495F", "7B5E70", "796177", "80677C", "71596D", "8A6E81"
        };

        internal static (GameObject[] Prefabs, Material Strata) Bake()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Models, "LayeredCliffs");
            const string swatchPath = Folder + "/Cliff Strata.asset";
            var swatches = AssetDatabase.LoadAssetAtPath<Texture2D>(swatchPath);
            if (swatches == null)
            {
                swatches = new Texture2D(Shades, Colors.Length / Shades, TextureFormat.RGBA32, false)
                {
                    name = "Cliff Strata", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                AssetDatabase.CreateAsset(swatches, swatchPath);
            }
            var colors = new Color[Colors.Length];
            for (int i = 0; i < colors.Length; i++) ColorUtility.TryParseHtmlString("#" + Colors[i], out colors[i]);
            swatches.SetPixels(colors);
            swatches.Apply();
            EditorUtility.SetDirty(swatches);

            const string materialPath = Folder + "/Layered Cliff.mat";
            var strata = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (strata == null)
            {
                strata = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Layered Cliff" };
                AssetDatabase.CreateAsset(strata, materialPath);
            }
            strata.SetTexture("_BaseMap", swatches);
            strata.SetFloat("_Smoothness", .04f);
            EditorUtility.SetDirty(strata);

            var prefabs = new GameObject[Names.Length];
            for (int i = 0; i < prefabs.Length; i++)
            {
                string label = Names[i];
                var mesh = SaveMesh(Folder + "/" + label + ".asset", RoundMesh(label, i));
                var root = new GameObject(label);
                try
                {
                    Attach(root.transform, mesh, Ground("Grass"), strata);
                    prefabs[i] = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/" + label + ".prefab");
                }
                finally { Object.DestroyImmediate(root); }
            }
            AssetDatabase.SaveAssets();
            return (prefabs, strata);
        }

        internal static Material Ground(string name) => Resources.Load<Material>("Field/Ground/" + name);

        static Mesh RoundMesh(string name, int variant)
        {
            int sides = variant == 2 ? 15 : 20;
            var vertices = new List<Vector3> { new(0f, .004f, 0f) };
            var top = new List<int>();
            var rim = new int[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                float radius = 1f + .06f * Mathf.Sin(angle * 3f + variant * 1.9f)
                    + .036f * Mathf.Cos(angle * 7f - variant);
                rim[i] = vertices.Count;
                vertices.Add(new Vector3(Mathf.Cos(angle) * radius, -.004f + .003f * Mathf.Sin(i * 1.72f),
                    Mathf.Sin(angle) * radius));
                top.AddRange(new[] { 0, 1 + (i + 1) % sides, 1 + i });
            }
            return Build(name, vertices, top, rim, 1f, variant == 2 ? .44f : .81f, variant, variant == 3, true);
        }

        internal static Mesh Build(string name, List<Vector3> vertices, List<int> top, IReadOnlyList<int> rim,
            float depth, float relief, int variant, bool basalt, bool closeBottom)
        {
            var uv = new List<Vector2>(vertices.Count);
            foreach (var point in vertices) uv.Add(new Vector2(point.x, point.z) * .23f);
            var sides = new List<int>();
            int count = rim.Count;
            var rings = new Vector3[Bands.Length, count];
            Vector3 center = Vector3.zero;
            foreach (int index in rim) center += vertices[index];
            center /= count;
            for (int row = 0; row < Bands.Length; row++)
            for (int i = 0; i < count; i++)
            {
                Vector3 point = vertices[rim[i]];
                Vector3 radial = Vector3.ProjectOnPlane(point - center, Vector3.up).normalized;
                float variation = .017f * Mathf.Sin(i * 1.91f + row * .86f + variant);
                float profile = row == 0 ? 0f : Profile[row] + variation;
                float shear = row == 0 ? 0f : .023f * Mathf.Sin(i * .54f + row * .81f + variant);
                Vector3 tangent = Vector3.Cross(Vector3.up, radial);
                float y = row == 0 ? 0f : .021f * Mathf.Sin(i * .61f + row * .48f + variant);
                rings[row, i] = point + relief * (radial * profile + tangent * shear)
                    - Vector3.up * (Bands[row] + y) * depth;
            }

            for (int row = 0; row < Bands.Length - 1; row++)
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                int shade = (i * 11 + i / 4 + variant) % (Shades - 1);
                int band = (basalt ? Bands.Length - 1 : 0) + row;
                Triangle(rings[row, i], rings[row, next], rings[row + 1, next], shade, band);
                Triangle(rings[row, i], rings[row + 1, next], rings[row + 1, i],
                    (i + row + variant) % 3 == 0 ? Shades - 1 : shade, band);
            }
            if (closeBottom)
            {
                int row = Bands.Length - 1;
                Vector3 bottom = center - Vector3.up * depth;
                for (int i = 0; i < count; i++)
                    Triangle(bottom, rings[row, i], rings[row, (i + 1) % count], 1, (basalt ? 2 : 1) * row - 1);
            }

            var mesh = new Mesh { name = name, subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(top, 0);
            mesh.SetTriangles(sides, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;

            void Triangle(Vector3 a, Vector3 b, Vector3 c, int shade, int band)
            {
                Vector2 texel = new((shade + .5f) / Shades, (band + .5f) / (Colors.Length / Shades));
                int first = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                uv.Add(texel);
                uv.Add(texel);
                uv.Add(texel);
                sides.Add(first);
                sides.Add(first + 1);
                sides.Add(first + 2);
            }
        }

        internal static Mesh SaveMesh(string path, Mesh mesh)
        {
            var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (stored == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, stored);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(stored);
            AssetDatabase.SaveAssetIfDirty(stored);
            return stored;
        }

        internal static MeshCollider Attach(Transform root, Mesh mesh, Material surface, Material strata)
        {
            var part = new GameObject("Cliff mesh", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            part.transform.SetParent(root, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterials = new[] { surface, strata };
            GameObjectUtility.SetStaticEditorFlags(part, StaticEditorFlags.BatchingStatic);
            var collider = part.GetComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            return collider;
        }
    }
}
