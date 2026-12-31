using TMPro;
using UnityEngine;

namespace SlimeRancher
{
    // Makes the shop's sales chute read as the place to sell: a duct joins the chute to the back wall, and a
    // bobbing arrow with a "판매" label points into the opening.
    [RequireComponent(typeof(Shop))]
    public sealed class ShopSaleMarker : MonoBehaviour
    {
        // Shop-local measurements of the chute and the back wall in the WorkshopShop prefab.
        static readonly Vector3 ChuteCenter = new Vector3(0f, 2.0f, 0.6f);
        const float ChuteBack = 0.27f, WallFront = -1.18f;
        const float DuctWidth = 1.86f, DuctHeight = 1.18f, DuctWall = 0.13f;

        static Material brass, teal, arrowFill, arrowRim;
        internal static Material Lining => teal ??= Make("Sale duct lining", new Color(0.14f, 0.40f, 0.48f), 0.2f);
        Shop shop;
        Transform marker, duct, arrow;
        float baseY;

        void Awake() => shop = GetComponent<Shop>();

        void Start()
        {
            var ductMaterial = brass ??= Make("Sale duct brass", new Color(0.95f, 0.74f, 0.30f), 0.35f);
            var innerMaterial = Lining;
            duct = new GameObject("Sale duct").transform;
            duct.SetParent(transform, false);
            float depth = ChuteBack - WallFront;
            float z = (ChuteBack + WallFront) * 0.5f;
            // Four walls of a box tube, brass outside, so the chute visibly runs into the shop wall.
            Slab("Duct top", new Vector3(0f, ChuteCenter.y + DuctHeight * 0.5f - DuctWall * 0.5f, z), new Vector3(DuctWidth, DuctWall, depth), ductMaterial);
            Slab("Duct bottom", new Vector3(0f, ChuteCenter.y - DuctHeight * 0.5f + DuctWall * 0.5f, z), new Vector3(DuctWidth, DuctWall, depth), ductMaterial);
            Slab("Duct left", new Vector3(-DuctWidth * 0.5f + DuctWall * 0.5f, ChuteCenter.y, z), new Vector3(DuctWall, DuctHeight, depth), ductMaterial);
            Slab("Duct right", new Vector3(DuctWidth * 0.5f - DuctWall * 0.5f, ChuteCenter.y, z), new Vector3(DuctWall, DuctHeight, depth), ductMaterial);
            Slab("Duct lining", new Vector3(0f, ChuteCenter.y, WallFront + 0.03f),
                new Vector3(DuctWidth - DuctWall * 2f, DuctHeight - DuctWall * 2f, 0.04f), innerMaterial);

            marker = new GameObject("Sale arrow").transform;
            marker.SetParent(transform, false);
            marker.localPosition = new Vector3(0f, ChuteCenter.y + 0.98f, ChuteCenter.z + 0.32f);
            baseY = marker.localPosition.y;
            arrow = new GameObject("Arrow").transform;
            arrow.SetParent(marker, false);
            // Partly self-lit so it stays a clear yellow even when the shop shades it.
            var fill = arrowFill ??= Make("Sale arrow", new Color(1f, 0.80f, 0.22f), 0.1f, new Color(0.62f, 0.45f, 0.08f));
            var rim = arrowRim ??= Make("Sale arrow rim", new Color(0.20f, 0.24f, 0.36f), 0.2f);
            AddMesh(arrow, "Arrow rim", ArrowMesh(1.16f, 0.09f), rim, new Vector3(0f, 0f, -0.012f));
            AddMesh(arrow, "Arrow body", ArrowMesh(1f, 0.12f), fill, Vector3.zero);

            var label = new GameObject("Sale label", typeof(RectTransform)).AddComponent<TextMeshPro>();
            label.transform.SetParent(marker, false);
            label.rectTransform.sizeDelta = new Vector2(2f, 0.6f);
            label.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            // TextMeshPro reads from -Z; the player looks at the shop from +Z.
            label.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            label.font = TMP_Settings.defaultFontAsset;
            label.text = "판매";
            label.fontSize = 3.2f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(1f, 0.98f, 0.92f);
            label.outlineColor = new Color32(52, 62, 92, 255);
            label.outlineWidth = 0.28f;
            Refresh();
        }

        void Update() => Refresh();

        void Refresh()
        {
            bool ready = shop.IsReady;
            if (duct.gameObject.activeSelf != ready) duct.gameObject.SetActive(ready);
            bool showArrow = ready && !shop.SalesPaused;
            if (marker.gameObject.activeSelf != showArrow) marker.gameObject.SetActive(showArrow);
            if (!showArrow) return;
            // Bob toward the opening and squash slightly at the bottom of each dip.
            float wave = Mathf.Sin(Time.time * 3.4f);
            var p = marker.localPosition;
            p.y = baseY + wave * 0.09f;
            marker.localPosition = p;
            float squash = 1f + Mathf.Max(0f, -wave) * 0.08f;
            arrow.localScale = new Vector3(squash, 1f / squash, 1f);
        }

        void Slab(string name, Vector3 center, Vector3 size, Material material)
        {
            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = name;
            Destroy(slab.GetComponent<Collider>());
            slab.transform.SetParent(duct, false);
            slab.transform.localPosition = center;
            slab.transform.localScale = size;
            slab.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        static void AddMesh(Transform parent, string name, Mesh mesh, Material material, Vector3 offset)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // A thick downward arrow (shaft + head) facing +Z, about 0.6 m tall at scale 1.
        static Mesh ArrowMesh(float scale, float thickness)
        {
            Vector2[] outline =
            {
                new(-0.11f, 0.30f), new(0.11f, 0.30f), new(0.11f, 0.02f), new(0.27f, 0.02f),
                new(0f, -0.30f), new(-0.27f, 0.02f), new(-0.11f, 0.02f)
            };
            int n = outline.Length;
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            float half = thickness * 0.5f;
            // Front and back caps (shaft quad + head triangle, both convex pieces).
            int[][] pieces = { new[] { 0, 1, 2, 6 }, new[] { 3, 4, 5 } };
            foreach (float side in new[] { half, -half })
                foreach (var piece in pieces)
                {
                    int start = vertices.Count;
                    foreach (int i in piece) vertices.Add(new Vector3(outline[i].x * scale, outline[i].y * scale, side));
                    for (int k = 1; k < piece.Length - 1; k++)
                    {
                        // The outline runs clockwise in x/y, so the +Z cap is wound the other way to face outward.
                        if (side > 0f) { triangles.Add(start); triangles.Add(start + k + 1); triangles.Add(start + k); }
                        else { triangles.Add(start); triangles.Add(start + k); triangles.Add(start + k + 1); }
                    }
                }
            // Sides.
            for (int i = 0; i < n; i++)
            {
                Vector2 a = outline[i] * scale, b = outline[(i + 1) % n] * scale;
                int start = vertices.Count;
                vertices.Add(new Vector3(a.x, a.y, half));
                vertices.Add(new Vector3(b.x, b.y, half));
                vertices.Add(new Vector3(b.x, b.y, -half));
                vertices.Add(new Vector3(a.x, a.y, -half));
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
            var mesh = new Mesh { name = "Sale arrow" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Material Make(string name, Color color, float smoothness, Color emission = default)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            if (emission != default)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission);
            }
            return material;
        }
    }
}
