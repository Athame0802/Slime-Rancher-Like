using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    public sealed partial class WorkStation
    {
        internal static GameObject FishTankModel => Resources.Load<GameObject>("WorkshopKit/FishTank");

        static Material fishTankWater;
        GameObject fishTank;
        readonly Transform[] tankFish = new Transform[1];
        ItemId displayedFish;

        void StartFishTank()
        {
            var model = FishTankModel;
            if (model == null)
            {
                Debug.LogError("Fish tank model is missing.", this);
                return;
            }

            fishTank = Instantiate(model, transform, false);
            Vector3 harvest = new(2.37f, .77f, .62f);
            foreach (var renderer in fishTank.GetComponentsInChildren<MeshRenderer>())
            {
                Color color;
                switch (renderer.name)
                {
                    case "Glass":
                        WorkshopAssets.ApplyGlass(renderer.transform);
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                        continue;
                    case "Water":
                        if (fishTankWater == null)
                            fishTankWater = new Material(Resources.Load<Shader>("Workshop/FishTankWater"));
                        renderer.sharedMaterial = fishTankWater;
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                        continue;
                    case "Slate": color = new(.19f, .31f, .34f); break;
                    case "Teal": color = new(.17f, .55f, .53f); break;
                    case "Brass": color = new(.81f, .53f, .30f); break;
                    case "Sand": color = new(.76f, .65f, .44f); break;
                    case "Leaf": color = new(.22f, .52f, .32f); break;
                    case "Harvest":
                        harvest = transform.InverseTransformPoint(renderer.bounds.center);
                        harvest.y = .77f;
                        color = new(.81f, .87f, .73f);
                        break;
                    default: color = new(.81f, .87f, .73f); break;
                }
                renderer.sharedMaterial = FieldVisuals.For(color);
            }

            MakeCollider(new(4.43f, .76f, 2.55f), new(0f, .38f, 0f));
            MakeCollider(new(.82f, .15f, .80f), harvest - Vector3.up * .08f);
            DisplayStockAt(harvest);
            DisplayMaterialsPlanted(() => tankFish);
            BuildingAssembly.ApplyIfRequested(this);
        }

        void UpdateFishTank()
        {
            if (fishTank == null) return;
            ItemId fish = Output;
            if (displayedFish != fish)
            {
                if (tankFish[0] != null)
                {
                    tankFish[0].gameObject.SetActive(false);
                    Destroy(tankFish[0].gameObject);
                }
                tankFish[0] = fish == ItemId.None ? null : WorkshopAssets.Place(fish.ToString(), transform);
                displayedFish = fish;
                if (tankFish[0] != null)
                {
                    var visual = tankFish[0].GetChild(0);
                    visual.localRotation *= fish == ItemId.MoonScaleCrucian
                        ? Quaternion.identity : Quaternion.Euler(0f, -90f, 0f);
                    var pick = tankFish[0].gameObject.AddComponent<BoxCollider>();
                    pick.size = new Vector3(.42f, .28f, .65f);
                }
            }

            if (tankFish[0] == null || AvailableMaterial(fish) == 0) return;
            float phase = Time.time * 1.5f;
            float x = Mathf.Cos(phase);
            float z = Mathf.Sin(phase);
            tankFish[0].localPosition = new Vector3(1.12f * x, 1.15f + .07f * Mathf.Sin(phase * 2f), .56f * z);
            var forward = new Vector3(-1.12f * z, 0f, .56f * x);
            tankFish[0].localRotation = Quaternion.LookRotation(forward) *
                Quaternion.Euler(0f, 9f * Mathf.Sin(phase * 10f), 4f * z);
        }
    }
}
