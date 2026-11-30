using UnityEngine;

namespace SlimeRancher
{
    public sealed class RegionGate : MonoBehaviour
    {
        public ZoneType destination;
        GameObject bars;
        public string Hint => GameManager.HasPass(destination) ? GameManager.ZoneName(destination)
            : GameManager.ZoneName(destination) + " · 상점에서 통행증 구매";

        void Start()
        {
            var mesh = WorkshopAssets.Place("FrontierBars", transform);
            if (mesh == null) return;
            bars = mesh.gameObject;
            var box = bars.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.85f, 0f);
            box.size = new Vector3(6.25f, 3.7f, 0.44f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var post = WorkshopAssets.Place("FrontierPost", transform, new Vector3(sign * 3.34f, 0f, 0f));
                var collider = post.gameObject.AddComponent<BoxCollider>();
                collider.center = new Vector3(0f, 1.76f, 0f);
                collider.size = new Vector3(0.81f, 3.53f, 0.85f);
            }
        }

        void Update()
        {
            if (bars != null) bars.SetActive(!GameManager.HasPass(destination));
        }
    }
}
