using UnityEngine;

namespace SlimeRancher
{
    public sealed class RegionGate : MonoBehaviour
    {
        public ZoneType destination;
        internal float Width { get; set; } = 6.25f;
        GameObject bars;
        public string Hint => GameManager.ZoneName(destination);

        void Start()
        {
            bars = new GameObject("Gate bars");
            bars.transform.SetParent(transform, false);
            var gateMesh = WorkshopAssets.Place("FrontierBars", bars.transform);
            if (gateMesh != null) gateMesh.localScale = new Vector3(Width / 6.25f, 1f, 1f);
            var box = bars.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.85f, 0f);
            box.size = new Vector3(Width, 3.7f, 0.44f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var post = WorkshopAssets.Place("FrontierPost", transform, new Vector3(sign * (Width * .5f + .215f), 0f, 0f));
                if (post == null) continue;
                var collider = post.gameObject.AddComponent<BoxCollider>();
                collider.center = new Vector3(0f, 1.76f, 0f);
                collider.size = new Vector3(0.81f, 3.53f, 0.85f);
            }
            Update();
        }

        void Update()
        {
            if (bars != null) bars.SetActive(!GameManager.HasPass(destination));
        }
    }
}
