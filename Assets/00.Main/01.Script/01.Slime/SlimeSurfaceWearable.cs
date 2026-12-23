using UnityEngine;

namespace SlimePrototype
{
    [DefaultExecutionOrder(210)]
    public sealed class SlimeSurfaceWearable : MonoBehaviour
    {
        [SerializeField] SlimePrototypeBody body;
        [SerializeField] MeshFilter[] parts;
        Mesh[] animated;
        Vector3[][] restVertices, deformedVertices;
        uint lastVersion = uint.MaxValue;

        public void Bind(SlimePrototypeBody source) => body = source;
        public void SetParts(MeshFilter[] source) => parts = source;

        void Awake()
        {
            if (body == null || parts == null) return;
            animated = new Mesh[parts.Length];
            restVertices = new Vector3[parts.Length][];
            deformedVertices = new Vector3[parts.Length][];
            for (int i = 0; i < parts.Length; i++)
            {
                var mesh = parts[i].sharedMesh;
                restVertices[i] = mesh.vertices;
                deformedVertices[i] = new Vector3[mesh.vertexCount];
                animated[i] = Instantiate(mesh);
                animated[i].MarkDynamic();
                parts[i].sharedMesh = animated[i];
            }
        }

        void LateUpdate()
        {
            if (animated == null || !body.VisualsActive || body.VisualVersion == lastVersion) return;
            for (int i = 0; i < parts.Length; i++)
            {
                Matrix4x4 restToBody = body.transform.worldToLocalMatrix * parts[i].transform.localToWorldMatrix;
                body.DeformRestAccessory(restVertices[i], deformedVertices[i], restToBody);
                animated[i].vertices = deformedVertices[i];
                animated[i].RecalculateNormals();
                animated[i].RecalculateBounds();
            }
            lastVersion = body.VisualVersion;
        }

        void OnDestroy()
        {
            if (animated == null) return;
            foreach (var mesh in animated) Destroy(mesh);
        }
    }
}
