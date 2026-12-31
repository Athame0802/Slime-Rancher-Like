using UnityEngine;

namespace SlimeRancher
{
    public enum BuildKind { Farm, Quarry, Smelter, Laundry, Supply, Storage, Shop, Ranch, Crafting, Management, FishTank }

    public sealed class BuildSite : MonoBehaviour
    {
        [SerializeField] BuildKind selection = BuildKind.Quarry;
        GameObject marker;
        bool built;

        public BuildKind Selection => selection;
        public static int CostOf(BuildKind kind) => kind switch
        {
            BuildKind.Farm => 30, BuildKind.Quarry => 35, BuildKind.Smelter => 45,
            BuildKind.Laundry => 40, BuildKind.Supply => FirstDepotCost(), BuildKind.Storage => 15, BuildKind.Ranch => 45,
            BuildKind.Management => 150, BuildKind.Crafting or BuildKind.FishTank => 50, _ => 20
        };

        static int FirstDepotCost()
        {
            // The player cannot earn the missing coins while the tutorial chute is shut.
            var gm = GameManager.Instance;
            return gm && gm.Workshop.SalesPaused && !gm.Workshop.HasDone(FactoryLesson.BuildDepot)
                ? Mathf.Min(15, gm.Money) : 15;
        }

        public static string NameOf(BuildKind kind) => kind switch
        {
            BuildKind.Supply => "배급소", BuildKind.Storage => "보관 상자",
            BuildKind.Management => "관리 테이블", BuildKind.Shop => "상점", BuildKind.Ranch => WorkStation.NameOf(StationKind.Ranch),
            BuildKind.Crafting => WorkStation.NameOf(StationKind.Crafting),
            BuildKind.FishTank => WorkStation.NameOf(StationKind.FishTank),
            _ => WorkStation.NameOf((StationKind)kind)
        };

        void Start()
        {
            marker = new GameObject("Construction marker");
            marker.transform.SetParent(transform, false);
            WorkshopAssets.Place("ConstructionPlot", marker.transform);
            var sign = marker.AddComponent<BoxCollider>();
            sign.center = new Vector3(0f, 1.4f, 0f);
            sign.size = new Vector3(1.39f, 0.66f, 0.26f);
            var post = marker.AddComponent<BoxCollider>();
            post.center = new Vector3(0f, 0.72f, 0f);
            post.size = new Vector3(0.30f, 1.44f, 0.31f);
        }

        public bool Build(BuildKind choice)
        {
            if (marker == null || built) return false;
            if (choice != BuildKind.Shop && GameManager.Instance.Workshop.ShopFunded) return false;
            selection = choice;
            Shop shopPrefab = null;
            if (selection == BuildKind.Shop)
            {
                shopPrefab = Shop.Prefab;
                if (shopPrefab == null)
                {
                    GameManager.ShowMessage("상점 모델을 불러올 수 없습니다.");
                    return false;
                }
            }
            if (selection == BuildKind.Farm && MagicFarmVisuals.Prefab == null)
            {
                GameManager.ShowMessage("마법 농장 모델을 불러올 수 없습니다.");
                return false;
            }
            if (selection == BuildKind.Ranch && MagicRanchVisuals.Prefab == null)
            {
                GameManager.ShowMessage("마법 목장 모델을 불러올 수 없습니다.");
                return false;
            }
            if (selection == BuildKind.Crafting && CraftingWorkshopVisuals.Prefab == null)
            {
                GameManager.ShowMessage("제작소 모델을 불러올 수 없습니다.");
                return false;
            }
            if (selection == BuildKind.FishTank && WorkStation.FishTankModel == null)
            {
                GameManager.ShowMessage("수조 모델을 불러올 수 없습니다.");
                return false;
            }
            if (!GameManager.TrySpend(CostOf(selection))) { GameManager.ShowMessage("건축 비용이 부족합니다."); return false; }
            SlimeNavigation.LayoutChanged();
            Construct(selection, shopPrefab, animate: true);
            if (selection == BuildKind.Shop) GameManager.Instance.Workshop.ShopBuilt();
            if (selection == BuildKind.Supply) GameManager.Instance.Workshop.Complete(FactoryLesson.BuildDepot);
            return true;
        }

        internal void RestoreBuilding(BuildKind choice) =>
            Construct(choice, choice == BuildKind.Shop ? Shop.Prefab : null, animate: false);

        void Construct(BuildKind choice, Shop shopPrefab, bool animate)
        {
            built = true;
            enabled = false;
            if (marker != null)
            {
                marker.SetActive(false);
                Destroy(marker);
            }
            if (choice == BuildKind.Management) gameObject.AddComponent<ManagementTable>();
            else if (choice == BuildKind.Supply) gameObject.AddComponent<SupplyDepot>();
            else if (choice == BuildKind.Storage) gameObject.AddComponent<StorageChest>();
            else if (choice == BuildKind.Shop)
            {
                var shop = Instantiate(shopPrefab, transform, false);
                if (animate) shop.StartConstruction();
            }
            else gameObject.AddComponent<WorkStation>().Configure(choice switch
            {
                BuildKind.Ranch => StationKind.Ranch,
                BuildKind.Crafting => StationKind.Crafting,
                BuildKind.FishTank => StationKind.FishTank,
                _ => (StationKind)choice
            }, animate && choice == BuildKind.Farm);
            if (animate && choice is not (BuildKind.Shop or BuildKind.Farm))
                BuildingAssembly.Request(gameObject);
            Destroy(this);
        }
    }
}
