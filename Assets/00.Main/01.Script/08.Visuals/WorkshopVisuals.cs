using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    public static class WorkshopVisuals
    {
        internal enum Finish { Clay, Glaze, Lamp }

        internal const uint Ink = 0x2D4053, Cream = 0xFFE8C5, Gold = 0xE5AC4D, Teal = 0x468579;
        internal const uint FactoryMint = 0xAAD7B7, FactoryOak = 0xD6A977, FactoryCoral = 0xF2A188;
        static readonly Dictionary<(uint, Finish), Material> materials = new Dictionary<(uint, Finish), Material>();
        static Material template;
        static Mesh roundedBlock;

        static Material Paint(uint hex, Finish finish)
        {
            var key = (hex, finish);
            if (materials.TryGetValue(key, out var material) && material != null) return material;
            if (finish == Finish.Clay)
            {
                string surface = hex switch
                {
                    Cream => "Ivory", Gold => "Brass", Teal => "Jade", FactoryMint => "Mint",
                    FactoryOak => "Wood", FactoryCoral => "Coral", _ => null
                };
                if (surface != null)
                {
                    material = Resources.Load<Material>("WorkshopKitSurfaces/Materials/" + surface);
                    if (material != null) return materials[key] = material;
                }
            }
            Color color = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
            if (template == null) template = Resources.Load<Material>("Workshop/Workshop Satin");
            if (template == null) return FieldVisuals.For(color);
            material = new Material(template) { name = $"Workshop {hex:X6} {finish}" };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Satin", finish == Finish.Clay ? 0.23f : 0.78f);
            material.SetFloat("_Glow", finish == Finish.Lamp ? 0.82f : 0f);
            materials[key] = material;
            return material;
        }

        internal static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size,
            uint tint, Finish finish = Finish.Clay, bool solid = false, Vector3 rotation = default)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(rotation));
            part.transform.localScale = size;
            if (roundedBlock == null) roundedBlock = MakeRoundedBlock();
            part.GetComponent<MeshFilter>().sharedMesh = roundedBlock;
            part.GetComponent<MeshRenderer>().sharedMaterial = Paint(tint, finish);
            if (solid) part.AddComponent<BoxCollider>();
            return part;
        }

        internal static GameObject Disc(Transform parent, string name, Vector3 position, Vector3 size,
            uint tint, Finish finish = Finish.Clay, Vector3 rotation = default)
        {
            size.y *= 0.5f;
            return Primitive(parent, name, PrimitiveType.Cylinder, position, size, tint, finish, rotation);
        }

        internal static GameObject Bead(Transform parent, string name, Vector3 position, Vector3 size,
            uint tint, Finish finish = Finish.Clay, Vector3 rotation = default) =>
            Primitive(parent, name, PrimitiveType.Sphere, position, size, tint, finish, rotation);

        static GameObject Primitive(Transform parent, string name, PrimitiveType shape, Vector3 position,
            Vector3 size, uint tint, Finish finish, Vector3 rotation = default, bool solid = false)
        {
            var part = FieldVisuals.Primitive(name, shape, parent, size, position, Color.white, rotation, solid);
            part.GetComponent<MeshRenderer>().sharedMaterial = Paint(tint, finish);
            return part;
        }

        public static void BuildYard(Transform yard, float width, float depth, float centerZ, float entranceWidth)
        {
            FieldVisuals.Ground(yard, "Passing yard", new(0f,-0.16f,centerZ), new(width + 4f,0.34f,depth + 3f), "Yard");
            FieldVisuals.Ground(yard, "Workshop paving", new(0f,0.018f,centerZ), new(width,0.10f,depth), "Paving");
            float front = centerZ + depth / 2f;
            float back = centerZ - depth / 2f;
            float sideX = width / 2f;
            const uint wall = 0xE2BA8C, cap = 0x47837E;
            Box(yard, "Back wall", new(0f,1.24f,back), new(width,2.45f,0.54f), wall, solid: true);
            Box(yard, "Back coping", new(0f,2.46f,back), new(width,0.28f,0.72f), cap);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(yard, "Side wall", new(side * sideX,1.24f,centerZ), new(0.54f,2.45f,depth), wall, solid: true);
                Box(yard, "Side coping", new(side * sideX,2.46f,centerZ), new(0.72f,0.28f,depth), cap);
                float wing = (width - entranceWidth) / 2f;
                float wingX = side * (entranceWidth + wing) / 2f;
                Box(yard, "Gate wing wall", new(wingX,0.94f,front), new(wing,1.82f,0.55f), wall, solid: true);
                Box(yard, "Gate wing coping", new(wingX,1.88f,front), new(wing,0.25f,0.73f), cap);
                float postX = side * entranceWidth / 2f;
                Box(yard, "Entrance pillar", new(postX,1.37f,front), new(0.95f,2.65f,0.94f), Teal, solid: true);
                Box(yard, "Entrance crown", new(postX,2.65f,front), new(1.17f,0.32f,1.13f), Ink);
                Bead(yard, "Entrance lamp", new(postX,3.00f,front), new(0.57f,0.55f,0.57f), 0xFFE29C, Finish.Lamp);
                for (int i = 1; i <= 3; i++)
                {
                    float z = back + i * depth / 4f;
                    Box(yard, "Wall pilaster", new(side * (sideX - 0.17f),1.32f,z), new(0.75f,2.70f,0.69f), cap);
                    Bead(yard, "Wall lamp", new(side * (sideX - 0.48f),2.05f,z), new(0.28f,0.42f,0.35f), Cream, Finish.Lamp);
                }
            }
            for (int i = 0; i < 10; i++)
            {
                float x = (i - 4.5f) * 0.94f;
                var stripe = Box(yard, "Entry pavement stripe", new(x,0.074f,front - 0.47f), new(0.56f,0.018f,1.25f), Cream);
                stripe.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            for (int row = -1; row <= 1; row += 2)
            {
                float z = centerZ + row * 5.4f;
                for (int col = -4; col <= 4; col++)
                {
                    var seam = Box(yard, "Paving seam", new(col * 4.6f,0.075f,z), new(4.35f,0.018f,0.19f), 0xB68E76);
                    seam.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            for (int i = 0; i < 2; i++)
            {
                float x = sideX - 1.6f - i * 1.43f;
                float height = 6.3f - i * 1.25f;
                Disc(yard, "Workshop chimney", new(x,height / 2f,back + 0.83f), new(1.1f,height,1.1f), 0xB67664);
                Disc(yard, "Chimney cap", new(x,height,back + 0.83f), new(1.42f,0.43f,1.42f), Teal);
                Disc(yard, "Chimney opening", new(x,height + 0.22f,back + 0.83f), new(1.00f,0.04f,1.00f), Ink);
            }
        }

        static Mesh MakeRoundedBlock()
        {
            float[] grid = { -0.50f, -0.48f, -0.44f, -0.40f, 0.40f, 0.44f, 0.48f, 0.50f };
            Vector3[] faces = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right, Vector3.up, Vector3.down };
            int side = grid.Length;
            var vertices = new List<Vector3>(6 * side * side);
            var normals = new List<Vector3>(vertices.Capacity);
            var triangles = new List<int>(36 * (side - 1) * (side - 1));
            foreach (Vector3 face in faces)
            {
                var rotation = Quaternion.LookRotation(face, face.y == 0f ? Vector3.up : Vector3.forward);
                int first = vertices.Count;
                for (int y = 0; y < side; y++)
                    for (int x = 0; x < side; x++)
                    {
                        var square = rotation * new Vector3(grid[x], grid[y], 0.5f);
                        var core = new Vector3(Mathf.Clamp(square.x,-0.39f,0.39f),
                            Mathf.Clamp(square.y,-0.39f,0.39f), Mathf.Clamp(square.z,-0.39f,0.39f));
                        var normal = (square - core).normalized;
                        vertices.Add(core + normal * 0.11f);
                        normals.Add(normal);
                        if (x >= side - 1 || y >= side - 1) continue;
                        int a = first + y * side + x;
                        triangles.Add(a); triangles.Add(a + 1); triangles.Add(a + side);
                        triangles.Add(a + 1); triangles.Add(a + side + 1); triangles.Add(a + side);
                    }
            }
            var mesh = new Mesh { name = "Rounded workshop block" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }
    }
}
