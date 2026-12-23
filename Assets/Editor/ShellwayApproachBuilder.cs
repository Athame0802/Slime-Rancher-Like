using System.Collections.Generic;
using System.Linq;
using SlimeRancher;
using UnityEditor;
using UnityEngine;

internal static class ShellwayApproachBuilder
{
    const float ApproachLength = 68f;
    const string MeshPath = "Assets/00.Main/02.Art/Models/ShellwayCoast/Shellway Causeway.asset";
    const string CausewayName = "Shellway Causeway";
    static readonly Vector3 PlainsShore = new(20f, 0f, 36f);
    static readonly Quaternion CoastHeading = Quaternion.Euler(0f, 120f, 0f);

    // Distance from the plains, lateral bend, height of the footpath, half-width of the rock.
    static readonly (float Distance, float Bend, float Height, float Width)[] Banks =
    {
        (-4f, 0f, -.14f, 3.75f), (1f, .05f, .07f, 4.20f), (7f, -.65f, .26f, 4.52f),
        (15f, -1.35f, .67f, 4.80f), (24f, -.68f, 1.02f, 4.32f), (33f, .42f, 1.13f, 4.94f),
        (42f, 1.29f, .89f, 4.58f), (51f, 1.37f, .58f, 4.77f), (59f, .71f, .23f, 3.95f),
        (64f, .20f, .11f, 3.54f), (ApproachLength + .67f, 0f, .015f, 3.14f)
    };

    internal static void Position(Transform beach)
    {
        var gate = beach.GetComponentInChildren<RegionGate>(true).transform;
        Vector3 end = PlainsShore + CoastHeading * (Vector3.left * ApproachLength);
        beach.SetLocalPositionAndRotation(end - CoastHeading * gate.localPosition, CoastHeading);
        FitGateCliff(beach.Find("Cliff north"), 13.35f);
        FitGateCliff(beach.Find("Cliff south"), -1.55f);
    }

    internal static void AddCauseway(Transform beach, string palettePath)
    {
        var gate = beach.GetComponentInChildren<RegionGate>(true).transform;
        var mesh = BuildMesh(gate.localPosition);
        var stored = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (stored == null)
        {
            stored = mesh;
            AssetDatabase.CreateAsset(stored, MeshPath);
        }
        else
        {
            EditorUtility.CopySerialized(mesh, stored);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(stored);
        }
        AssetDatabase.SaveAssetIfDirty(stored);

        var causeway = beach.Find(CausewayName)?.gameObject;
        if (causeway == null)
        {
            causeway = new GameObject(CausewayName, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            causeway.transform.SetParent(beach, false);
        }
        var materials = AssetDatabase.LoadAllAssetsAtPath(palettePath).OfType<Material>().ToDictionary(m => m.name);
        causeway.GetComponent<MeshFilter>().sharedMesh = stored;
        causeway.GetComponent<MeshRenderer>().sharedMaterials = new[] { materials["Shellway_DrySand"], materials["Shellway_StoneMid"],
            materials["Shellway_StoneDeep"], materials["Shellway_Moss"] };
        var collider = causeway.GetComponent<MeshCollider>();
        collider.sharedMesh = null;
        collider.sharedMesh = stored;
        GameObjectUtility.SetStaticEditorFlags(causeway, StaticEditorFlags.BatchingStatic);
    }

    static void FitGateCliff(Transform cliff, float center)
    {
        if (cliff == null) return;
        var position = cliff.localPosition;
        position.z = center;
        cliff.localPosition = position;
        var scale = cliff.localScale;
        scale.z = 8.5f;
        cliff.localScale = scale;
    }

    static Mesh BuildMesh(Vector3 gate)
    {
        const int ProfileSize = 7;
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var normals = new List<Vector3>();
        var triangles = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };

        Vector3[] Profile(int index)
        {
            var (distance, bend, height, width) = Banks[index];
            float x = gate.x + ApproachLength - distance;
            float z = gate.z + bend;
            float trackEdge = Mathf.Min(2.45f, width * .71f);
            const float Bottom = -6.4f;
            float edgeOffset = index == 0 || index == Banks.Length - 1 ? 0 : (index % 2 == 0 ? .47f : -.39f);
            return new[]
            {
                new Vector3(x + edgeOffset, height - .17f, z - width), new Vector3(x, height, z - trackEdge),
                new Vector3(x, height + .018f, z + trackEdge), new Vector3(x - edgeOffset, height - .21f, z + width),
                new Vector3(x - edgeOffset * .7f, -1.12f, z + width * 1.04f),
                new Vector3(x, Bottom, z + width * .84f), new Vector3(x, Bottom, z - width * .92f)
            };
        }

        void Triangle(Vector3 a, Vector3 b, Vector3 c, int material)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            foreach (Vector3 v in new[] { a, b, c })
            {
                triangles[material].Add(vertices.Count);
                vertices.Add(v);
                normals.Add(normal);
                uv.Add(new Vector2(v.x, v.z) * .22f);
            }
        }

        var profiles = Enumerable.Range(0, Banks.Length).Select(Profile).ToArray();
        for (int i = 0; i + 1 < profiles.Length; i++)
        for (int j = 0; j < ProfileSize; j++)
        {
            int next = (j + 1) % ProfileSize;
            int material = j switch { 1 => 0, 0 or 2 => 3, 3 => 1, 4 or 5 => 2, _ => i % 3 == 0 ? 2 : 1 };
            var a = profiles[i][j];
            var b = profiles[i + 1][j];
            var c = profiles[i][next];
            var d = profiles[i + 1][next];
            Triangle(a, b, c, material);
            Triangle(c, b, d, material);
        }
        foreach (bool end in new[] { false, true })
        {
            var profile = end ? profiles[^1] : profiles[0];
            Vector3 center = new(profile[1].x, -2.45f, gate.z);
            for (int j = 0; j < ProfileSize; j++)
            {
                var a = profile[j];
                var b = profile[(j + 1) % ProfileSize];
                if (end) Triangle(center, b, a, 2);
                else Triangle(center, a, b, 2);
            }
        }

        var mesh = new Mesh { name = CausewayName, subMeshCount = triangles.Length };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uv);
        for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i, false);
        mesh.RecalculateBounds();
        return mesh;
    }
}
