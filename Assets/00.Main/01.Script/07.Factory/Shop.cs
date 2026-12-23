using UnityEngine;

namespace SlimeRancher
{
    [RequireComponent(typeof(ShopConstruction))]
    public sealed class Shop : StockPoint
    {
        static readonly int[] HealthPrices = { 105, 155, 215 };
        static readonly int[] StaminaPrices = { 115, 165, 225 };
        static readonly ZoneType[] PassZones = { ZoneType.Beach, ZoneType.Ember, ZoneType.Dewwind, ZoneType.Echolime, ZoneType.Wetland };
        static readonly string[] ProductIcons =
            { "Heart", "Energy", "Jump", "PassShellway", "PassEmberglass", "PassDewwind", "PassEcholime", "Laundry", "Crate", "PassWetland" };

        internal const int LaundryOffer = 7;
        internal const int InventoryOffer = 8;
        const int WetlandOffer = 9;
        const int FirstPassOffer = 3;
        const int DoubleJumpOffer = 2;
        static readonly ItemStack LaundryBundle = new(ItemId.Laundry, 3);

        public override string StockName => "상점";
        internal static int ProductCount => GameManager.HasRegion(ZoneType.Wetland) ? 10 : 9;
        internal static string ProductIcon(int index) => ProductIcons[index];
        internal static string ProductName(PlayerController player, int index) => index switch
        {
            0 => $"체력 +25 ({Mathf.Min(player.HealthUpgradeLevel + 1, 3)}/3)",
            1 => $"스태미너 +25 ({Mathf.Min(player.StaminaUpgradeLevel + 1, 3)}/3)",
            DoubleJumpOffer => "더블 점프",
            LaundryOffer => "빨랫감 ×3",
            InventoryOffer => "인벤토리 1칸 확장",
            _ => GameManager.ZoneName(PassZone(index)) + " 통행증"
        };

        internal static string ProductInfo(int index) => index switch
        {
            0 => "최대 체력이 25 늘어난다.",
            1 => "최대 스태미너가 25 늘어난다.",
            DoubleJumpOffer => "공중에서 한 번 더 뛴다.",
            LaundryOffer => "세탁소에서 쓰는 빨랫감 3개.",
            InventoryOffer => "인벤토리를 4칸에서 5칸으로 확장한다.",
            5 => "이슬바람 초지 경계를 연다. 더블 점프로 절벽 잠금을 해제한다.",
            _ => GameManager.ZoneName(PassZone(index)) + " 입구를 연다."
        };

        static ZoneType PassZone(int index) => PassZones[index == WetlandOffer ? PassZones.Length - 1 : index - FirstPassOffer];
        static int PassPrice(ZoneType zone) => zone switch
        {
            ZoneType.Dewwind => 700,
            ZoneType.Beach => 775,
            ZoneType.Ember => 850,
            ZoneType.Echolime => 925,
            ZoneType.Wetland => 1000,
            _ => throw new System.ArgumentOutOfRangeException(nameof(zone))
        };

        internal static int Price(PlayerController player, int index) => index switch
        {
            0 => HealthPrices[Mathf.Min(player.HealthUpgradeLevel, HealthPrices.Length - 1)],
            1 => StaminaPrices[Mathf.Min(player.StaminaUpgradeLevel, StaminaPrices.Length - 1)],
            DoubleJumpOffer => 105,
            LaundryOffer => 9,
            InventoryOffer => 240,
            _ => PassPrice(PassZone(index))
        };
        protected override float GatheringRadius => 3.12f;
        internal override bool CanSend => false;
        internal static bool CanSell(ItemStack item) =>
            !item.Empty && item.id != ItemId.Slime && ItemCatalog.SalePrice(item.id) > 0;

        public override bool CanStore(ItemStack item) => IsReady && CanSell(item);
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
            0 => player.HealthUpgradeLevel >= HealthPrices.Length,
            1 => player.StaminaUpgradeLevel >= StaminaPrices.Length,
            DoubleJumpOffer => player.HasDoubleJump,
            LaundryOffer => false,
            InventoryOffer => player.Inventory.Count == Inventory.MaximumSlots,
            _ => GameManager.HasPass(PassZone(selected))
        };

        public void Buy(PlayerController player, int selected)
        {
            if (!IsReady || selected < 0 || selected >= ProductCount) return;
            if (Owned(player, selected)) { GameManager.ShowMessage("이미 구매한 상품입니다."); return; }
            if (selected == LaundryOffer && !player.Inventory.CanAdd(LaundryBundle))
            {
                GameManager.ShowMessage("인벤토리에 빈 슬롯이 필요합니다.");
                return;
            }
            if (!GameManager.TrySpend(Price(player, selected))) { GameManager.ShowMessage("보유금이 부족합니다."); return; }
            switch (selected)
            {
                case 0: player.IncreaseHealth(); break;
                case 1: player.IncreaseStamina(); break;
                case DoubleJumpOffer: player.EnableDoubleJump(); break;
                case LaundryOffer: player.Inventory.Add(LaundryBundle); break;
                case InventoryOffer: player.Inventory.Expand(); break;
                default: GameManager.Unlock(PassZone(selected)); break;
            }

        }

        internal bool TrySell(ItemStack item)
        {
            if (!CanStore(item) || GameManager.Instance == null) return false;
            int payment = ItemCatalog.SalePrice(item.id) * item.count;
            GameManager.AddMoney(payment);

            return true;
        }
    }
}
