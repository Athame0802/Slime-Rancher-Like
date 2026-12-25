using UnityEngine;
using static SlimeRancher.WorkshopVisuals;

namespace SlimeRancher
{
    public sealed class ManagementTable : MonoBehaviour
    {
        void Start()
        {
            // A miniature planning board, with brass plot pins and an angled ledger.
            foreach (int side in new[] { -1, 1 })
            {
                Box(transform, "Oak trestle", new(side * 1.16f, .62f, 0), new(.26f, 1.24f, 1.42f), 0xAE7047);
                Box(transform, "Foot", new(side * 1.16f, .13f, 0), new(.44f, .26f, 1.64f), 0x427979);
                Box(transform, "Brass band", new(side * 1.16f, .94f, 0), new(.32f, .12f, 1.46f), 0xEDB95C);
            }
            Box(transform, "Crossbar", new(0, .45f, 0), new(2.44f, .21f, .22f), 0x814831);
            Box(transform, "Desk", new(0, 1.22f, 0), new(3.48f, .22f, 1.86f), 0xD79357);
            Box(transform, "Map border", new(0, 1.35f, 0), new(3.27f, .1f, 1.72f), 0xFFE2A5);
            Box(transform, "Map", new(0, 1.41f, 0), new(3.14f, .05f, 1.58f), 0x437979);
            for (int x = -2; x <= 2; x++)
                for (int z = -1; z <= 1; z++)
                {
                    var p = new Vector3(x * .55f, 1.45f, z * .48f);
                    Box(transform, "Plot", p, new(.49f,.04f,.41f), 0x99D6B6);
                    if ((x + z) % 2 != 0) continue;
                    Box(transform, "Miniature", p + Vector3.up * .13f, new(.23f,.23f,.22f), 0xFFEDC5);
                    Box(transform, "Roof", p + Vector3.up * .28f, new(.28f,.1f,.27f), x == 0 ? 0xE87155u : 0xF7BC54u);
                }
            foreach (int side in new[] { -1, 1 })
                Disc(transform, "Scroll", new(side * 1.51f,1.48f,0), new(.18f,1.65f,.18f), 0xFFF0C9, rotation: new(90,0,0));
            var collider = gameObject.AddComponent<BoxCollider>();
            collider.center = Vector3.up * .87f;
            collider.size = new Vector3(3.48f,1.74f,1.86f);
        }
    }
}
