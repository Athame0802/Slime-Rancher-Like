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
