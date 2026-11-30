using UnityEngine;

namespace SlimeRancher
{
    public enum BuildKind { Farm, Quarry, Smelter, Laundry, Supply, Storage, Shop }

    public sealed class BuildSite : MonoBehaviour
    {
        [SerializeField] BuildKind selection = BuildKind.Quarry;
        GameObject marker;
        bool built;

        public BuildKind Selection => selection;
        public static int CostOf(BuildKind kind) => kind switch
        {
            BuildKind.Farm => 30, BuildKind.Quarry => 35, BuildKind.Smelter => 45,
            BuildKind.Laundry => 40, BuildKind.Supply => 15, BuildKind.Storage => 15, _ => 20
        };

        public static string NameOf(BuildKind kind) => kind switch
        {
            BuildKind.Supply => "배급소", BuildKind.Storage => "보관 상자",
            BuildKind.Shop => "상점", _ => WorkStation.NameOf((StationKind)kind)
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
            if (!GameManager.TrySpend(CostOf(selection))) { GameManager.ShowMessage("건축 비용이 부족합니다."); return false; }
            built = true;
            marker.SetActive(false);
            Destroy(marker);
            if (selection == BuildKind.Supply) gameObject.AddComponent<SupplyDepot>();
            else if (selection == BuildKind.Storage) gameObject.AddComponent<StorageChest>();
            else if (shopPrefab != null) Instantiate(shopPrefab, transform, false).StartConstruction();
            else gameObject.AddComponent<WorkStation>().Configure((StationKind)selection, selection == BuildKind.Farm);
            if (selection is not (BuildKind.Shop or BuildKind.Farm)) BuildingAssembly.Request(gameObject);
            Destroy(this);
            return true;
        }
    }
}
