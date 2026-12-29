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
        WindPear,
        WallBean,
        FieldRabbitMeat,
        SilverAnchovy,
        ShellcapMushroom,
        LiveFieldRabbit,
        CopperIronAlloy,
        CopperWire,
        IronFastener,
        WovenWire,
        ReinforcedPart,
        AssemblyKit,
        IronPlate,
        AlloyTerminal,
        DriveModule,
        PrecisionToolSet,
        AshRoot,
        StonebackQuailMeat,
        EmbercapMushroom,
        EchoBerry,
        GlassLoach,
        WhiteVeinMushroom,
        Sand,
        Clay,
        RockSalt,
        Glass,
        FiredClay,
        GlassBottle,
        FruitJam,
        PickledMushrooms,
        DriedMeat,
        ExpeditionPack,
        LanternLotus,
        ReedDuckMeat,
        MoonScaleCrucian,
        LiveStonebackQuail,
        LiveReedDuck,
    }

    public enum FoodCategory { None, Fruit, Vegetable, Meat, Fish, Mushroom }
    internal enum SlimeRarity { Common, Uncommon, Rare, Exceptional, Legendary, Unique }

    // Keep the original serialized IDs for the existing prefabs and inventory.
    public enum SlimeKind
    {
        Pink, Rock, Clear, Fire, Water, RainbowPod,
        Dewseed, LeafParasol, FurrowPencil, ApplePeel, FlowerClock, StrawPillow, SeedMirror, Windseed,
        PebbleTowel, CoralPincer, SoapCrest, SaltStar, WaveDrum, ShellHorn, KelpKnot, WaterClock, FoamStamp, FootprintInk,
        MoltenThermometer, ChimneyFlute, FurnaceSpatula, AshInsulator, GlassFilm, CoinBox, ScaleBelly,
        HeatShieldGlass, SunsetWick, RockEar,
        SlateMap, StepStone, ChalkGrain, WheelGel, CrystalSieve, MagnetPendant, CushionCotton, EchoHammer, WhiteVeinBell, CompassFlower,
        MoonHollow, FireflyDust, SignalLeaf, ClayReturn, KnotPennant, PaperParcel, BuoyPack, TransferPod, DawnBell, MistLantern
    }

    /// <summary>Item metadata: display name, stack limit, icon color.</summary>
    public static class ItemCatalog
    {
        internal const float StandardFoodFullness = 40f;

        public static string SlimeName(SlimeKind kind)
        {
            return kind switch
            {
                SlimeKind.Rock => "돌 슬라임",
                SlimeKind.Clear => "투명 슬라임",
                SlimeKind.Fire => "불 슬라임",
                SlimeKind.Water => "물 슬라임",
                SlimeKind.RainbowPod => "무지개깍지 슬라임",
                SlimeKind.Dewseed => "이슬씨 슬라임",
                SlimeKind.LeafParasol => "잎우산 슬라임",
                SlimeKind.FurrowPencil => "고랑연필 슬라임",
                SlimeKind.ApplePeel => "사과껍질 슬라임",
                SlimeKind.FlowerClock => "꽃시계 슬라임",
                SlimeKind.StrawPillow => "볏짚베개 슬라임",
                SlimeKind.SeedMirror => "종자거울 슬라임",
                SlimeKind.Windseed => "바람씨앗 슬라임",
                SlimeKind.PebbleTowel => "조약돌수건 슬라임",
                SlimeKind.CoralPincer => "산호집게 슬라임",
                SlimeKind.SoapCrest => "비누문장 슬라임",
                SlimeKind.SaltStar => "소금별 슬라임",
                SlimeKind.WaveDrum => "파도북 슬라임",
                SlimeKind.ShellHorn => "조개나팔 슬라임",
                SlimeKind.KelpKnot => "해초매듭 슬라임",
                SlimeKind.WaterClock => "물시계 슬라임",
                SlimeKind.FoamStamp => "포말도장 슬라임",
                SlimeKind.FootprintInk => "발자국먹물 슬라임",
                SlimeKind.MoltenThermometer => "쇳물온도계 슬라임",
                SlimeKind.ChimneyFlute => "굴뚝피리 슬라임",
                SlimeKind.FurnaceSpatula => "용광주걱 슬라임",
                SlimeKind.AshInsulator => "잿빛절연 슬라임",
                SlimeKind.GlassFilm => "유리막 슬라임",
                SlimeKind.CoinBox => "동전함 슬라임",
                SlimeKind.ScaleBelly => "저울배 슬라임",
                SlimeKind.HeatShieldGlass => "열막유리 슬라임",
                SlimeKind.SunsetWick => "노을심지 슬라임",
                SlimeKind.RockEar => "바위귀 슬라임",
                SlimeKind.SlateMap => "석맥지도 슬라임",
                SlimeKind.StepStone => "발판돌 슬라임",
                SlimeKind.ChalkGrain => "분필결 슬라임",
                SlimeKind.WheelGel => "바퀴젤 슬라임",
                SlimeKind.CrystalSieve => "광채체 슬라임",
                SlimeKind.MagnetPendant => "자석목걸이 슬라임",
                SlimeKind.CushionCotton => "완충솜 슬라임",
                SlimeKind.EchoHammer => "메아리망치 슬라임",
                SlimeKind.WhiteVeinBell => "백맥종 슬라임",
                SlimeKind.CompassFlower => "나침꽃 슬라임",
                SlimeKind.MoonHollow => "우묵달 슬라임",
                SlimeKind.FireflyDust => "반딧가루 슬라임",
                SlimeKind.SignalLeaf => "세잎신호 슬라임",
                SlimeKind.ClayReturn => "찰흙귀환 슬라임",
                SlimeKind.KnotPennant => "매듭표지 슬라임",
                SlimeKind.PaperParcel => "종이상자 슬라임",
                SlimeKind.BuoyPack => "등짐부표 슬라임",
                SlimeKind.TransferPod => "환적콩 슬라임",
                SlimeKind.DawnBell => "새벽종 슬라임",
                SlimeKind.MistLantern => "안개등 슬라임",
                _ => "핑크 슬라임"
            };
        }

        public static string DisplayName(ItemStack item)
        {
            return item.id == ItemId.Slime ? SlimeName(item.slimeKind) : DisplayName(item.id);
        }

        internal static SlimeRarity RarityOf(SlimeKind kind) => kind switch
        {
            SlimeKind.KnotPennant or SlimeKind.PaperParcel => SlimeRarity.Uncommon,
            SlimeKind.BuoyPack => SlimeRarity.Rare,
            SlimeKind.TransferPod => SlimeRarity.Exceptional,
            SlimeKind.DawnBell => SlimeRarity.Legendary,
            SlimeKind.MistLantern => SlimeRarity.Unique,
            SlimeKind.CrystalSieve or SlimeKind.MagnetPendant => SlimeRarity.Uncommon,
            SlimeKind.CushionCotton => SlimeRarity.Rare,
            SlimeKind.EchoHammer => SlimeRarity.Exceptional,
            SlimeKind.WhiteVeinBell => SlimeRarity.Legendary,
            SlimeKind.CompassFlower => SlimeRarity.Unique,
            SlimeKind.Rock or SlimeKind.Water or SlimeKind.FlowerClock or SlimeKind.StrawPillow or
                SlimeKind.WaveDrum or SlimeKind.ShellHorn or SlimeKind.GlassFilm or SlimeKind.CoinBox => SlimeRarity.Uncommon,
            SlimeKind.Fire or SlimeKind.SeedMirror or SlimeKind.KelpKnot or SlimeKind.ScaleBelly => SlimeRarity.Rare,
            SlimeKind.RainbowPod or SlimeKind.WaterClock or SlimeKind.HeatShieldGlass => SlimeRarity.Exceptional,
            SlimeKind.Windseed or SlimeKind.FoamStamp or SlimeKind.SunsetWick => SlimeRarity.Legendary,
            SlimeKind.FootprintInk or SlimeKind.RockEar => SlimeRarity.Unique,
            _ => SlimeRarity.Common
        };

        internal static string RarityName(SlimeRarity rarity) => rarity switch
        {
            SlimeRarity.Uncommon => "고급",
            SlimeRarity.Rare => "희귀",
            SlimeRarity.Exceptional => "특급",
            SlimeRarity.Legendary => "전설",
            SlimeRarity.Unique => "고유",
            _ => "일반"
        };

        public static string DisplayName(ItemId id)
        {
            switch (id)
            {
                case ItemId.Carrot: return "당근";
                case ItemId.Turnip: return "순무";
                case ItemId.WindPear: return "바람배";
                case ItemId.WallBean: return "돌담콩";
                case ItemId.FieldRabbitMeat: return "풀귀토끼고기";
                case ItemId.LiveStonebackQuail: return "돌등메추리";
                case ItemId.LiveReedDuck: return "갈대오리";
                case ItemId.LiveFieldRabbit: return "풀귀토끼";
                case ItemId.CopperIronAlloy: return "구리철 합금";
                case ItemId.CopperWire: return "구리 철사";
                case ItemId.IronFastener: return "철제 체결구";
                case ItemId.WovenWire: return "피복 전선";
                case ItemId.ReinforcedPart: return "강화 부품";
                case ItemId.AssemblyKit: return "조립 키트";
                case ItemId.IronPlate: return "철판";
                case ItemId.AlloyTerminal: return "합금 단자";
                case ItemId.DriveModule: return "구동 모듈";
                case ItemId.PrecisionToolSet: return "정밀 공구 세트";
                case ItemId.SilverAnchovy: return "은띠멸";
                case ItemId.ShellcapMushroom: return "조개갓버섯";
                case ItemId.AshRoot: return "잿빛뿌리";
                case ItemId.StonebackQuailMeat: return "돌등메추리고기";
                case ItemId.EmbercapMushroom: return "불씨갓버섯";
                case ItemId.EchoBerry: return "울림열매";
                case ItemId.GlassLoach: return "유리미꾸리";
                case ItemId.WhiteVeinMushroom: return "흰맥버섯";
                case ItemId.LanternLotus: return "등불연근";
                case ItemId.ReedDuckMeat: return "갈대오리고기";
                case ItemId.MoonScaleCrucian: return "달비늘붕어";
                case ItemId.Sand: return "모래";
                case ItemId.Clay: return "점토";
                case ItemId.RockSalt: return "암염";
                case ItemId.Glass: return "유리";
                case ItemId.FiredClay: return "구운 점토";
                case ItemId.GlassBottle: return "유리병";
                case ItemId.FruitJam: return "과일 잼";
                case ItemId.PickledMushrooms: return "버섯 절임병";
                case ItemId.DriedMeat: return "말린 고기";
                case ItemId.ExpeditionPack: return "탐험 꾸러미";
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

        public static FoodCategory CategoryOf(ItemId id) => id switch
        {
            ItemId.WindPear or ItemId.EchoBerry => FoodCategory.Fruit,
            ItemId.Carrot or ItemId.Turnip or ItemId.WallBean or ItemId.AshRoot or ItemId.LanternLotus => FoodCategory.Vegetable,
            ItemId.FieldRabbitMeat or ItemId.StonebackQuailMeat or ItemId.ReedDuckMeat => FoodCategory.Meat,
            ItemId.SilverAnchovy or ItemId.GlassLoach or ItemId.MoonScaleCrucian => FoodCategory.Fish,
            ItemId.ShellcapMushroom or ItemId.EmbercapMushroom or ItemId.WhiteVeinMushroom => FoodCategory.Mushroom,
            _ => FoodCategory.None
        };

        public static FoodCategory PreferredFoodOf(SlimeKind kind) => kind switch
        {
            SlimeKind.MoonHollow or SlimeKind.BuoyPack => FoodCategory.Fish,
            SlimeKind.FireflyDust or SlimeKind.SignalLeaf => FoodCategory.Mushroom,
            SlimeKind.ClayReturn or SlimeKind.TransferPod => FoodCategory.Meat,
            SlimeKind.KnotPennant => FoodCategory.Fruit,
            SlimeKind.PaperParcel or SlimeKind.DawnBell or SlimeKind.MistLantern => FoodCategory.Vegetable,
            SlimeKind.SlateMap or SlimeKind.WhiteVeinBell or SlimeKind.CompassFlower => FoodCategory.Mushroom,
            SlimeKind.StepStone => FoodCategory.Vegetable,
            SlimeKind.ChalkGrain or SlimeKind.MagnetPendant => FoodCategory.Fruit,
            SlimeKind.WheelGel or SlimeKind.CushionCotton => FoodCategory.Meat,
            SlimeKind.CrystalSieve or SlimeKind.EchoHammer => FoodCategory.Fish,
            SlimeKind.MoltenThermometer or SlimeKind.GlassFilm => FoodCategory.Mushroom,
            SlimeKind.ChimneyFlute or SlimeKind.CoinBox => FoodCategory.Fruit,
            SlimeKind.FurnaceSpatula or SlimeKind.ScaleBelly => FoodCategory.Vegetable,
            SlimeKind.AshInsulator => FoodCategory.Fish,
            SlimeKind.HeatShieldGlass or SlimeKind.SunsetWick or SlimeKind.RockEar => FoodCategory.Meat,
            SlimeKind.Clear or SlimeKind.ApplePeel or SlimeKind.Windseed or SlimeKind.CoralPincer or SlimeKind.SaltStar => FoodCategory.Fruit,
            SlimeKind.Pink or SlimeKind.Dewseed or SlimeKind.FlowerClock or SlimeKind.PebbleTowel or SlimeKind.KelpKnot => FoodCategory.Vegetable,
            SlimeKind.Fire or SlimeKind.StrawPillow or SlimeKind.RainbowPod or SlimeKind.ShellHorn => FoodCategory.Meat,
            SlimeKind.Water or SlimeKind.LeafParasol or SlimeKind.SeedMirror or SlimeKind.WaveDrum or SlimeKind.FoamStamp or SlimeKind.FootprintInk => FoodCategory.Fish,
            SlimeKind.Rock or SlimeKind.FurrowPencil or SlimeKind.SoapCrest or SlimeKind.WaterClock => FoodCategory.Mushroom,
            _ => FoodCategory.None
        };

        public static string FoodCategoryName(FoodCategory category) => category switch
        {
            FoodCategory.Fruit => "과일",
            FoodCategory.Vegetable => "채소",
            FoodCategory.Meat => "고기",
            FoodCategory.Fish => "생선",
            FoodCategory.Mushroom => "버섯",
            _ => ""
        };

        public static bool IsFood(ItemId id) => CategoryOf(id) != FoodCategory.None;
        internal static bool IsFarmCrop(ItemId id) => CategoryOf(id) is FoodCategory.Fruit or FoodCategory.Vegetable or FoodCategory.Mushroom;
        internal static bool IsRanchFeed(ItemId id) => CategoryOf(id) == FoodCategory.Vegetable;

        internal static ItemId RanchProduct(ItemId animal) => animal switch
        {
            ItemId.LiveFieldRabbit => ItemId.FieldRabbitMeat,
            ItemId.LiveStonebackQuail => ItemId.StonebackQuailMeat,
            ItemId.LiveReedDuck => ItemId.ReedDuckMeat,
            _ => ItemId.None
        };

        internal static string AnimalModel(ItemId animal) => animal switch
        {
            ItemId.LiveFieldRabbit => "LeafEarRabbit",
            ItemId.LiveStonebackQuail => "StonebackQuail",
            ItemId.LiveReedDuck => "ReedDuck",
            _ => null
        };

        // Base appetite in standard carrots. Hunger on the agent and in inventory stays a percentage.
        internal static int CarrotsToFill(SlimeKind kind) => RarityOf(kind) switch
        {
            SlimeRarity.Uncommon => 4,
            SlimeRarity.Rare => 5,
            SlimeRarity.Exceptional => 7,
            SlimeRarity.Legendary => 8,
            SlimeRarity.Unique => 10,
            _ => 3
        };

        internal static (SlimeRarity grade, float labor, float fullness) FoodStats(ItemId id) => id switch
        {
            ItemId.Carrot => (SlimeRarity.Common, 67.5f, StandardFoodFullness),
            ItemId.Turnip => (SlimeRarity.Common, 70f, 42f),
            ItemId.WallBean => (SlimeRarity.Uncommon, 75f, 48f),
            ItemId.AshRoot => (SlimeRarity.Uncommon, 77f, 49f),
            ItemId.LanternLotus => (SlimeRarity.Uncommon, 79f, 51f),
            ItemId.FieldRabbitMeat => (SlimeRarity.Uncommon, 24f, 52f),
            ItemId.WindPear => (SlimeRarity.Rare, 84f, 58f),
            ItemId.EchoBerry => (SlimeRarity.Rare, 86f, 60f),
            ItemId.StonebackQuailMeat => (SlimeRarity.Rare, 28f, 62f),
            ItemId.ShellcapMushroom => (SlimeRarity.Exceptional, 92f, 68f),
            ItemId.EmbercapMushroom => (SlimeRarity.Exceptional, 94f, 70f),
            ItemId.WhiteVeinMushroom => (SlimeRarity.Exceptional, 96f, 72f),
            ItemId.ReedDuckMeat => (SlimeRarity.Exceptional, 32f, 74f),
            ItemId.SilverAnchovy => (SlimeRarity.Legendary, 102f, 80f),
            ItemId.GlassLoach => (SlimeRarity.Legendary, 105f, 83f),
            ItemId.MoonScaleCrucian => (SlimeRarity.Legendary, 108f, 86f),
            _ => (SlimeRarity.Common, 1f, 0f)
        };

        public static int MaxStack(ItemId id) => 99;

        public static int SalePrice(ItemId id)
        {
            const int salePriceIncrease = 15;
            int basePrice = id switch
            {
                ItemId.Carrot or ItemId.Turnip => 6,
                ItemId.WindPear or ItemId.WallBean or ItemId.FieldRabbitMeat or
                    ItemId.SilverAnchovy or ItemId.ShellcapMushroom or ItemId.AshRoot or ItemId.EmbercapMushroom or
                    ItemId.StonebackQuailMeat or ItemId.EchoBerry or ItemId.GlassLoach or ItemId.WhiteVeinMushroom or
                    ItemId.LanternLotus or ItemId.ReedDuckMeat or ItemId.MoonScaleCrucian => 5,
                ItemId.CopperOre => 9,
                ItemId.IronOre => 12,
                ItemId.CopperIngot => 13,
                ItemId.IronIngot => 21,
                ItemId.Laundry => 1,
                ItemId.CleanLaundry => 10,
                ItemId.CopperIronAlloy => 36,
                ItemId.CopperWire => 6,
                ItemId.IronFastener => 13,
                ItemId.WovenWire => 15,
                ItemId.ReinforcedPart => 82,
                ItemId.AssemblyKit => 135,
                ItemId.IronPlate => 18,
                ItemId.AlloyTerminal => 20,
                ItemId.DriveModule => 96,
                ItemId.PrecisionToolSet => 275,
                ItemId.Sand => 3,
                ItemId.Clay => 4,
                ItemId.RockSalt => 6,
                ItemId.Glass or ItemId.FiredClay => 5,
                ItemId.GlassBottle => 8,
                ItemId.FruitJam => 28,
                ItemId.PickledMushrooms => 32,
                ItemId.DriedMeat => 23,
                ItemId.ExpeditionPack => 75,
                _ => 0
            };
            return basePrice == 0 ? 0 : basePrice + Mathf.Max(1, (basePrice * salePriceIncrease + 50) / 100);
        }

        public static Color IconColor(ItemId id)
        {
            switch (id)
            {
                case ItemId.Carrot: return new Color(1.0f, 0.55f, 0.15f);
                case ItemId.Turnip: return new Color(0.78f, 0.54f, 0.79f);
                case ItemId.WindPear: return new Color(.72f, .83f, .42f);
                case ItemId.WallBean: return new Color(.33f, .56f, .39f);
                case ItemId.FieldRabbitMeat: return new Color(.93f, .60f, .47f);
                case ItemId.SilverAnchovy: return new Color(.61f, .77f, .84f);
                case ItemId.ShellcapMushroom: return new Color(.89f, .61f, .64f);
                case ItemId.EchoBerry: return new Color(.67f, .38f, .71f);
                case ItemId.GlassLoach: return new Color(.46f, .77f, .88f);
                case ItemId.WhiteVeinMushroom: return new Color(.68f, .62f, .78f);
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
