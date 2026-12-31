using UnityEngine;

namespace SlimeRancher
{
    public sealed class RegionGate : MonoBehaviour
    {
        public ZoneType destination;
        [SerializeField] GameObject bars;
        bool observed;
        public string Hint => GameManager.ZoneName(destination);

        Mesh veil;
        Material prism;

        void Start()
        {
            if (!bars || !bars.TryGetComponent<BoxCollider>(out var gate)) return;
            var surface = new GameObject("Prismatic seal");
            surface.transform.SetParent(bars.transform, false);
            float w = gate.size.x * .5f + 1.8f;
            float h = gate.size.y + 9f;
            surface.transform.localPosition = gate.center - Vector3.up * (gate.size.y*.5f + .25f);
            var blocker = surface.AddComponent<BoxCollider>();
            blocker.center = Vector3.up * (h*.5f);
            blocker.size = new Vector3(w*2, h, gate.size.z);
            veil = new Mesh { name = "Gate veil",
                vertices = new Vector3[] { new(-w,0,0),new(w,0,0),new(-w,h,0),new(w,h,0) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
                triangles = new[] {0,2,1,1,2,3} };
            surface.AddComponent<MeshFilter>().sharedMesh = veil;
            prism = new Material(Resources.Load<Shader>("Workshop/PrismGate"));
            var renderer = surface.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial = prism;
        }

        void OnDestroy()
        {
            if (veil) Destroy(veil);
            if (prism) Destroy(prism);
        }

        void Update()
        {
            bool locked = !GameManager.HasPass(destination);
            if (bars != null && bars.activeSelf != locked)
            {
                bars.SetActive(locked);
                if (observed && !locked) GameManager.PlayWorldSound(GameSound.Gate, transform.position, .68f);
            }
            observed = true;
        }
    }
}
