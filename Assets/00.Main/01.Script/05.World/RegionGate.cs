using UnityEngine;

namespace SlimeRancher
{
    public sealed class RegionGate : MonoBehaviour
    {
        public ZoneType destination;
        [SerializeField] GameObject bars;
        bool observed;
        public string Hint => GameManager.ZoneName(destination);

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
