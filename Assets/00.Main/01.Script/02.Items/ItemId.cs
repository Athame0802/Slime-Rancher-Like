using UnityEngine;

namespace SlimeRancher
{
    /// <summary>Things that can occupy an inventory slot or sit in the field.</summary>
    public enum ItemId
    {
        None = 0,
        Carrot = 1,
        Slime = 2,
        CopperOre,
        IronOre,
        CopperIngot,
        IronIngot,
        Laundry,
        CleanLaundry,
        Turnip,
    }

    // Keep the original serialized IDs for the existing prefabs and inventory.
    public enum SlimeKind { Pink, Rock, Clear, Fire, Water }

    /// <summary>Item metadata: display name, stack limit, icon color.</summary>
    public static class ItemCatalog
    {
        public static string SlimeName(SlimeKind kind)
        {
            return kind switch
            {
                SlimeKind.Rock => "돌 슬라임",
                SlimeKind.Clear => "투명 슬라임",
                SlimeKind.Fire => "불 슬라임",
                SlimeKind.Water => "물 슬라임",
                _ => "핑크 슬라임"
            };
        }

        public static string DisplayName(ItemStack item)
        {
            return item.id == ItemId.Slime ? SlimeName(item.slimeKind) : DisplayName(item.id);
        }

        public static string DisplayName(ItemId id)
        {
            switch (id)
            {
                case ItemId.Carrot: return "당근";
                case ItemId.Turnip: return "순무";
                case ItemId.Slime: return "슬라임";
                case ItemId.CopperOre: return "구리 광석";
                case ItemId.IronOre: return "철 광석";
                case ItemId.CopperIngot: return "구리 주괴";
                case ItemId.IronIngot: return "철 주괴";
                case ItemId.Laundry: return "빨랫감";
                case ItemId.CleanLaundry: return "세탁물";
                default: return string.Empty;
            }
        }

        public static bool IsFood(ItemId id) => id is ItemId.Carrot or ItemId.Turnip;

        public static int MaxStack(ItemId id) => 99;

        public static int SalePrice(ItemId id) => id switch
        {
            ItemId.Carrot => 4,
            ItemId.Turnip => 4,
            ItemId.Slime => 12,
            ItemId.CopperOre => 7,
            ItemId.IronOre => 11,
            ItemId.CopperIngot => 20,
            ItemId.IronIngot => 32,
            ItemId.Laundry => 1,
            ItemId.CleanLaundry => 14,
            _ => 0
        };

        public static Color IconColor(ItemId id)
        {
            switch (id)
            {
                case ItemId.Carrot: return new Color(1.0f, 0.55f, 0.15f);
                case ItemId.Turnip: return new Color(0.78f, 0.54f, 0.79f);
                case ItemId.Slime: return new Color(1f, 0.52f, 0.68f);
                case ItemId.CopperOre:
                case ItemId.CopperIngot: return new Color(0.86f, 0.48f, 0.25f);
                case ItemId.IronOre:
                case ItemId.IronIngot: return new Color(0.67f, 0.77f, 0.86f);
                case ItemId.Laundry: return new Color(0.72f, 0.44f, 0.71f);
                case ItemId.CleanLaundry: return new Color(0.88f, 0.96f, 1f);
                default: return new Color(0.35f, 0.35f, 0.35f, 1f);
            }
        }
    }
}
