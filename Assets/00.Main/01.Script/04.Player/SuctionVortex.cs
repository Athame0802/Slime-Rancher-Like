using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    internal sealed class SuctionVortex
    {
        const int Samples = 59;
        readonly LineRenderer[] ribbons = new LineRenderer[4];
        readonly Vector3[] points = new Vector3[Samples];
        readonly RaycastHit[] hits = new RaycastHit[16];
        readonly Camera camera;
        static Material effectMaterial;

        internal static Material EffectMaterial
        {
            get
            {
                if (effectMaterial == null && Resources.Load<Shader>("Workshop/SuctionRibbon") is Shader shader)
                    effectMaterial = new Material(shader) { name = "Workshop effects" };
                return effectMaterial;
            }
        }

        internal SuctionVortex(Camera view) => camera = view;

        internal void Show(float range, float angle)
        {
            if (ribbons[0] == null) Build();
            if (ribbons[0] == null) return;
            float slope = Mathf.Tan(angle * Mathf.Deg2Rad);
            for (int ribbon = 0; ribbon < ribbons.Length; ribbon++)
            {
                var line = ribbons[ribbon];
                line.enabled = true;
                for (int i = 0; i < Samples; i++)
                {
                    float t = (float)i / (Samples - 1);
                    float halfAngle = angle * Mathf.Deg2Rad;
                    float distance = Mathf.Lerp(0.72f, range, t);
                    float turn = t * 9.7f + ribbon * Mathf.PI * 0.5f + Time.time * 8.7f;
                    float radius = Mathf.Min(distance * Mathf.Sin(halfAngle), distance * slope * t);
                    float depth = Mathf.Sqrt(Mathf.Max(0f, distance * distance - radius * radius));
                    Vector3 point = new Vector3(radius * Mathf.Cos(turn), radius * Mathf.Sin(turn), depth);
                    Vector3 direction = camera.transform.TransformDirection(point.normalized);
                    int count = Physics.RaycastNonAlloc(camera.transform.position, direction, hits, distance,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    float visible = distance;
                    for (int h = 0; h < count; h++)
                    {
                        var hit = hits[h];
                        if (hit.collider.GetComponentInParent<IFieldItem>() != null ||
                            hit.collider.GetComponentInParent<PlayerController>() != null) continue;
                        visible = Mathf.Min(visible, hit.distance - 0.11f);
                    }
                    points[i] = point.normalized * Mathf.Max(0.62f, visible);
                }
                line.SetPositions(points);
            }
        }

        void Build()
        {
            var material = EffectMaterial;
            if (material == null) return;
            for (int i = 0; i < ribbons.Length; i++)
            {
                var root = new GameObject("Suction spiral");
                root.transform.SetParent(camera.transform, false);
                var line = root.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.positionCount = Samples;
                line.sharedMaterial = material;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.009f), new Keyframe(0.46f, 0.036f),
                    new Keyframe(1f, 0.012f));
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(new Color(0.83f, 1f, 1f), 0f),
                    new GradientColorKey(new Color(0.44f, 0.94f, 0.87f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.59f, 0.27f),
                        new GradientAlphaKey(0.38f, 0.76f), new GradientAlphaKey(0f, 1f) });
                line.colorGradient = gradient;
                ribbons[i] = line;
            }
        }

        internal void Hide()
        {
            foreach (var ribbon in ribbons)
                if (ribbon != null) ribbon.enabled = false;
        }
    }
}
