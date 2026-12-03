using UnityEngine;

namespace SlimeRancher
{
    [RequireComponent(typeof(ShopConstruction))]
    public sealed class Shop : StockPoint
    {
        static readonly string[] Products = { "체력 +25", "스태미너 +25", "더블 점프", "해변 통행증", "화염 지대 통행증", "빨랫감 ×3" };
        static readonly int[] Prices = { 45, 45, 65, 55, 80, 6 };

        public override string StockName => "상점";
        internal static int ProductCount => Products.Length;
        internal static string ProductName(int index) => Products[index];
        internal static int Price(int index) => Prices[index];
        protected override float GatheringRadius => 3.12f;
        internal override bool CanSend => false;
        public override bool CanStore(ItemStack item) => !item.Empty && IsReady && ItemCatalog.SalePrice(item.id) > 0;
        public override bool TryStore(ItemStack item) => TrySell(item);

        public static Shop Prefab => Resources.Load<GameObject>("Buildings/WorkshopShop")?.GetComponent<Shop>();
        public override bool IsReady => base.IsReady && (construction == null || !construction.IsBuilding);

        ShopConstruction construction;
        ShopIntake intake;
        internal ShopIntake Intake => intake != null ? intake : intake = GetComponentInChildren<ShopIntake>();

        void Awake()
        {
            construction = GetComponent<ShopConstruction>();
            if (GetComponent<ShopSaleMarker>() == null) gameObject.AddComponent<ShopSaleMarker>();
        }

        internal void StartConstruction() => construction.Begin();

        internal bool Owned(PlayerController player, int selected) => selected switch
        {
            2 => player.HasDoubleJump,
            3 => GameManager.HasPass(ZoneType.Beach),
            4 => GameManager.HasPass(ZoneType.Ember),
            _ => false
        };

        public void Buy(PlayerController player, int selected)
        {
            if (!IsReady || selected < 0 || selected >= ProductCount) return;
            if (Owned(player, selected)) { GameManager.ShowMessage("이미 구매한 상품입니다."); return; }
            var laundry = new ItemStack(ItemId.Laundry, 3);
            if (selected == 5 && !player.Inventory.CanAdd(laundry))
            {
                GameManager.ShowMessage("인벤토리에 빈 슬롯이 필요합니다.");
                return;
            }
            if (!GameManager.TrySpend(Prices[selected])) { GameManager.ShowMessage("보유금이 부족합니다."); return; }
            switch (selected)
            {
                case 0: player.IncreaseHealth(); break;
                case 1: player.IncreaseStamina(); break;
                case 2: player.EnableDoubleJump(); break;
                case 3: GameManager.Unlock(ZoneType.Beach); break;
                case 4: GameManager.Unlock(ZoneType.Ember); break;
                case 5: player.Inventory.Add(laundry); break;
            }

        }

        internal bool TrySell(ItemStack item)
        {
            int price = ItemCatalog.SalePrice(item.id);
            if (!IsReady || item.Empty || price <= 0 || GameManager.Instance == null) return false;
            int payment = price * item.count;
            GameManager.AddMoney(payment);

            return true;
        }
    }
}
