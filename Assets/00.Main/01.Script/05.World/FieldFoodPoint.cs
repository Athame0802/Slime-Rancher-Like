using System;
using UnityEngine;

namespace SlimeRancher
{
    public sealed class FieldFoodPoint : MonoBehaviour
    {
        [SerializeField] ItemId food;
        [SerializeField, Min(1f)] float regrowSeconds = 120f;
        [SerializeField] Transform substrate;
        [SerializeField] FieldFoodPoint sharedPond;
        [SerializeField, Range(0f, .9f)] float swimLaneScale;

        static Material pondMaterial;
        FoodItem pickup;
        Transform attachment;
        Renderer water;
        PlayerController player;
        float nextSpawn, phase;
        string key;
        double startAt; // The timestamp belongs to this spawn slot, not the collected object.
        float Age => (float)(GameManager.Instance.WorldSeconds - startAt);
        bool stocked;

        internal void Configure(ItemId item, float refillSeconds)
        {
            food = item;
            regrowSeconds = refillSeconds;
        }

        System.Collections.IEnumerator Start()
        {
            yield return null;
            if (!GameManager.Instance) yield break;
            if (!ItemCatalog.IsFood(food))
            {
                enabled = false;
                yield break;
            }

            Vector3 p = transform.position;
            phase = Mathf.Repeat(Mathf.Sin(p.x * 2.714f + p.z * 1.738f) * 1782.32f, 1f);
            switch (ItemCatalog.CategoryOf(food))
            {
                case FoodCategory.Fish:
                    SetUpPond();
                    break;
                case FoodCategory.Meat:
                    player = FindAnyObjectByType<PlayerController>();
                    break;
                default:
                    SetUpPlant();
                    break;
            }
            key = FormattableString.Invariant($"field:{name}:{food}:{p.x:F3}:{p.y:F3}:{p.z:F3}:{swimLaneScale:F3}");
            var gm = GameManager.Instance;
            if (!gm.WildStarts.TryGetValue(key, out startAt))
                gm.WildStarts[key] = startAt = gm.WorldSeconds - FoodItem.WildGrowth * Mathf.Lerp(.32f,.92f,phase);
            if (Age >= 0) Replenish(true);
        }

        void Update()
        {
            if (key == null) return;
            if (stocked)
            {
                if (pickup != null && pickup.isActiveAndEnabled && pickup.IsAtSource) return;
                stocked = false;
                var gm = GameManager.Instance;
                startAt = gm.WildStarts[key];
                if (startAt <= gm.WorldSeconds)
                    gm.WildStarts[key] = startAt = gm.WorldSeconds + FoodItem.WildDelay;
            }
            if (Age >= 0 && Time.time >= nextSpawn) Replenish(false);
        }

        void Replenish(bool initial)
        {
            switch (ItemCatalog.CategoryOf(food))
            {
                case FoodCategory.Meat:
                    SpawnAnimal();
                    return;
                case FoodCategory.Fish:
                    if (water == null) return;
                    Bounds bounds = water.bounds;
                    Vector3 center = bounds.center - Vector3.up * (sharedPond == null ? .30f : .28f);
                    float lane = swimLaneScale;
                    if (lane <= 0f) lane = sharedPond == null ? .54f : .30f;
                    CreatePickup(center);
                    pickup.SwimAt(center, new Vector2(bounds.extents.x, bounds.extents.z) * lane,
                        initial ? phase * (2f * Mathf.PI) : 0f);
                    return;
                default:
                    if (attachment == null) return;
                    var mount = PlantMount(food);
                    Quaternion rotation = transform.rotation;
                    if (mount == FoodItem.Attachment.Stump) rotation *= Quaternion.Euler(42f, 0f, 0f);
                    float grow = FoodItem.WildGrowth;
                    float start = Time.time - Age;
                    CreatePickup(attachment.position);
                    pickup.Grow(attachment.position, rotation, mount, start, grow, Mathf.Lerp(28f, 44f, phase));
                    pickup.TrackSource(key, Age);
                    return;
            }
        }

        void CreatePickup(Vector3 position, string liveModel = null)
        {
            pickup = FoodItem.Create(position, food, liveModel);
            pickup.transform.SetParent(transform, true);
            if (ItemCatalog.CategoryOf(food) is FoodCategory.Fish or FoodCategory.Meat) pickup.TrackSource(key, Age);
            stocked = true;
        }

        void SpawnAnimal()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            bool duck = food == ItemId.ReedDuckMeat;
            float radius = duck ? 1.85f : 2.9f;
            float visibilityDistance = duck ? 65f : float.PositiveInfinity;
            if (player == null || !WildAnimalRoam.TrySpawn(player.ViewCamera, transform.position, radius, out var start, visibilityDistance))
            {
                nextSpawn = Time.time + .45f;
                return;
            }

            CreatePickup(start, duck ? "ReedDuck" : "StonebackQuail");
            pickup.Roam(new WildAnimalRoam(transform.position, radius, duck ? .82f : 1.28f, .064f, start));
        }

        static FoodItem.Attachment PlantMount(ItemId item) => item == ItemId.WallBean
            ? FoodItem.Attachment.Branch : ItemCatalog.CategoryOf(item) switch
        {
            FoodCategory.Fruit => FoodItem.Attachment.Branch,
            FoodCategory.Mushroom => FoodItem.Attachment.Stump,
            _ => FoodItem.Attachment.Soil
        };

        void SetUpPlant()
        {
            bool meadow = GetComponentInParent<DewwindMeadow>() != null;
            string model = food switch
            {
                ItemId.Carrot or ItemId.Turnip => "MeadowWildLoam",
                ItemId.AshRoot => "EmberglassAshLoam",
                ItemId.LanternLotus => "WetlandLotusBed",
                ItemId.EchoBerry => "EcholimeBerryTree",
                ItemId.WindPear => meadow ? "MeadowPearTree" : "ShellwayPearTree",
                ItemId.WallBean => "StonewallBeanPlant",
                ItemId.ShellcapMushroom => meadow ? "MeadowMossStump" : "ShellwayDriftwoodStump",
                ItemId.WhiteVeinMushroom => "EcholimeMineralStump",
                ItemId.EmbercapMushroom => "EmberglassCharredStump",
                _ => "MeadowWildLoam"
            };
            if (substrate == null) substrate = WorkshopAssets.Place(model, transform);
            if (substrate == null) return;
            foreach (Transform child in substrate.GetComponentsInChildren<Transform>(true))
            {
                if (child.name != "Harvest" && !child.name.StartsWith("Harvest.", StringComparison.Ordinal)) continue;
                attachment = child;
                break;
            }
            if (attachment == null) return;
            if (food is ItemId.WindPear or ItemId.EchoBerry)
            {
                var trunk = substrate.gameObject.AddComponent<CapsuleCollider>();
                trunk.radius = .24f;
                trunk.height = food == ItemId.EchoBerry ? 1.55f : 1.95f;
                trunk.center = Vector3.up * (trunk.height * .5f);
            }
        }

        void SetUpPond()
        {
            if (water != null) return;
            if (sharedPond != null)
            {
                sharedPond.SetUpPond();
                water = sharedPond.water;
                return;
            }

            if (substrate == null)
                substrate = WorkshopAssets.Place(food == ItemId.MoonScaleCrucian ? "WetlandFishPond" : "FishPond", transform);
            if (substrate == null) return;
            foreach (var part in substrate.GetComponentsInChildren<MeshFilter>())
            {
                if (part.name.StartsWith("Water surface", StringComparison.OrdinalIgnoreCase))
                {
                    water = part.GetComponent<Renderer>();
                    continue;
                }
                if (!part.name.StartsWith("Stone basin", StringComparison.OrdinalIgnoreCase)) continue;
                part.gameObject.AddComponent<MeshCollider>().sharedMesh = part.sharedMesh;
            }
            if (water == null) return;
            if (pondMaterial == null)
            {
                var shader = Resources.Load<Shader>("Workshop/WorldWater");
                if (shader == null) return;
                pondMaterial = new Material(shader) { name = "Shallow fish pond" };
                pondMaterial.SetColor("_Tint", new Color(.34f, .68f, .70f));
                pondMaterial.SetFloat("_Waves", .22f);
                pondMaterial.SetFloat("_LocalOpacity", .62f);
            }
            water.sharedMaterial = pondMaterial;
        }
    }
}
