using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    public static class EcholimeHabitats
    {
        static readonly Dictionary<string, (Vector2 HalfSize, float Height, SlimeKind[] Species)> Areas = new()
        {
            ["D1_Railhead"] = (new Vector2(2.35f, 2.3f), .34f, new[] { SlimeKind.SlateMap, SlimeKind.StepStone, SlimeKind.WheelGel }),
            ["D2_PurpleGallery"] = (new Vector2(2.85f, 4.55f), .34f, new[] { SlimeKind.ChalkGrain, SlimeKind.CrystalSieve }),
            ["D3_ShelterBench"] = (new Vector2(2.02f, 4.40f), .27f, new[] { SlimeKind.MagnetPendant, SlimeKind.CushionCotton }),
            ["D4_CentralChamber"] = (new Vector2(3.5f, 2.88f), .33f, new[] { SlimeKind.SlateMap, SlimeKind.ChalkGrain, SlimeKind.CrystalSieve }),
            ["D4_HammerShelf"] = (new Vector2(2.35f, 1.32f), .24f, new[] { SlimeKind.EchoHammer }),
            ["D5_WhiteVeinVault"] = (new Vector2(1.88f, 1.62f), .22f, new[] { SlimeKind.WhiteVeinBell })
        };

        internal static void CreateCompassNook(Transform habitats, Transform marker)
        {
            if (habitats == null || habitats.Find("D1_CompassNook") != null) return;
            var area = new GameObject("D1_CompassNook").AddComponent<SpawnArea>();
            area.transform.SetParent(habitats, false);
            area.transform.position = marker.position;
            area.halfSize = new Vector3(1.8f, .22f, 1.8f);
            foreach (float side in new[] { -1.45f, 1.45f })
            {
                var food = new GameObject("Nook mushroom").AddComponent<FieldFoodPoint>();
                food.transform.SetParent(area.transform, false);
                food.transform.localPosition = new Vector3(side, 0f, 0f);
                food.Configure(ItemId.WhiteVeinMushroom, 40f);
            }

            var prefab = SlimeAgent.PrefabFor(SlimeKind.CompassFlower);
            if (prefab == null || !SlimeNavigation.TryStand(marker.position, prefab.SpawnRadius,
                prefab.GetComponent<CharacterController>().height, out var floor)) return;
            var guide = Object.Instantiate(prefab, floor + Vector3.up * .04f, marker.rotation, area.transform);
            guide.moveSpeed = 0f;
            guide.wanderRadius = 0f;
        }

        public static void Configure(Transform habitats)
        {
            if (habitats == null) return;
            foreach (Transform habitat in habitats)
            {
                if (!Areas.TryGetValue(habitat.name, out var layout)) continue;
                if (!habitat.TryGetComponent<SpawnArea>(out var area)) area = habitat.gameObject.AddComponent<SpawnArea>();
                area.center = habitat.name == "D3_ShelterBench" ? Vector3.forward * 2f : Vector3.zero;
                area.halfSize = new Vector3(layout.HalfSize.x, layout.Height, layout.HalfSize.y);
                if (!habitat.TryGetComponent<SlimeSpawner>(out var spawner)) spawner = habitat.gameObject.AddComponent<SlimeSpawner>();
                spawner.area = area;
                spawner.species = layout.Species;
                bool encounter = layout.Species.Length == 1;
                spawner.maxCount = encounter ? 1 : 4;
                spawner.initialCount = encounter ? 1 : 2;
                spawner.interval = encounter ? 60f : 13f;
                spawner.ConfigureHabitat(ZoneType.Echolime, layout.Height, encounter);
            }
        }
    }
}
