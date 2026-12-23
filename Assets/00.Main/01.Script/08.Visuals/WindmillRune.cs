using UnityEngine;

namespace SlimeRancher
{
    internal sealed class WindmillRune : MonoBehaviour
    {
        static readonly int Progress = Shader.PropertyToID("_Progress");
        static readonly int Ready = Shader.PropertyToID("_Ready");
        Mesh mesh;
        Material material;

        internal static WindmillRune Create(Transform lever)
        {
            var shader = Resources.Load<Shader>("Workshop/WindmillRune");
            if (shader == null) return null;
            var rune = new GameObject("Windmill wind-vane rune", typeof(MeshFilter), typeof(MeshRenderer))
                .AddComponent<WindmillRune>();
            rune.transform.SetParent(lever, false);
            rune.transform.position = lever.position + Vector3.up * 1.8f;
            rune.mesh = new Mesh
            {
                name = "Windmill rune surface",
                vertices = new[] { new Vector3(-.64f, -.64f), new Vector3(-.64f, .64f),
                    new Vector3(.64f, .64f), new Vector3(.64f, -.64f) },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            rune.material = new Material(shader);
            rune.GetComponent<MeshFilter>().sharedMesh = rune.mesh;
            rune.GetComponent<MeshRenderer>().sharedMaterial = rune.material;
            return rune;
        }

        internal void SetProgress(int count, bool ready)
        {
            material.SetFloat(Progress, count);
            material.SetFloat(Ready, ready ? 1f : 0f);
        }

        void LateUpdate()
        {
            var camera = Camera.main;
            if (camera != null) transform.rotation = camera.transform.rotation;
        }

        void OnDestroy()
        {
            Destroy(mesh);
            Destroy(material);
        }
    }
}
