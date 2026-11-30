using UnityEngine;

namespace SlimeRancher
{
    internal static class WorkshopBuildings
    {
        static readonly Vector3[] QuarryMineralBeds =
        {
            new(0.23f, 0.295f, 0.26f), new(1.46f, 0.220f, 0.75f),
            new(-0.70f, 0.295f, -0.60f), new(-1.83f, 0.215f, 0.16f)
        };

        internal static void Quarry(Transform root)
        {
            WorkshopAssets.Place("QuarryTerrain", root);
            var ridge = WorkshopAssets.Place("QuarryRidge", root, new Vector3(0f, 0.044f, -2.18f));
            ridge.localScale = new Vector3(1f, 1f, 0.84f);
            WorkshopAssets.Place("QuarryHoist", root, new Vector3(0f, 0.257f, -1.00f));
            for (int i = 0; i < QuarryMineralBeds.Length; i++)
            {
                var mineral = WorkshopAssets.Place("MineralCluster", root, QuarryMineralBeds[i]);
                mineral.localScale = Vector3.one * (i == 0 ? 0.85f : 0.64f);
                mineral.localRotation = Quaternion.Euler(0f, i * 31f, 0f);
            }
            WorkshopAssets.Place("OreCart", root, new Vector3(-1.13f, 0.409f, 2.06f));
        }

        internal static void Smelter(Transform root)
        {
            WorkshopAssets.Place("SmelterApron", root);
            WorkshopAssets.Place("Firebox", root);
            WorkshopAssets.Place("Chimney", root, new Vector3(0f, 2.179f, -0.12f));
        }

        internal static void Laundry(Transform root, Transform[] drums, Transform[] water)
        {
            WorkshopAssets.Place("LaundryFoundation", root);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 1.93f;
                WorkshopAssets.Place("WasherCabinet", root, new Vector3(x, 0f, -0.45f));
                WorkshopAssets.ApplyGlass(WorkshopAssets.Place("WasherGlass", root, new Vector3(x, 0.92f, 0.218f)));
                drums[i] = WorkshopAssets.Place("WasherDrum", root, new Vector3(x, 0.92f, 0.104f));
                water[i] = WorkshopAssets.Place("WashWater", root, drums[i].localPosition);
                water[i].gameObject.SetActive(false);
            }
            WorkshopAssets.Place("LaundryBasket", root, new Vector3(-3.59f, 0f, 0.76f));
            WorkshopAssets.Place("LaundryRack", root, new Vector3(0f, 0.146f, -1.19f));
        }
    }
}
