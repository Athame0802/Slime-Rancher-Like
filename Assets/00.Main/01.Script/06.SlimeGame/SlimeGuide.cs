using System.Collections.Generic;

namespace SlimeRancher
{
    internal static class SlimeGuide
    {
        internal static readonly IReadOnlyDictionary<SlimeKind, (string Description, string Skill)> Entries =
            new SortedDictionary<SlimeKind, (string Description, string Skill)>
            {
                [SlimeKind.Pink] = ("뾰족한 두 귀를 가진 분홍빛 슬라임.", "마법으로 작물을 기르고 물품을 운반한다."),
                [SlimeKind.Rock] = ("보랏빛 몸에 각진 바위 조각이 박힌 슬라임.", "채석장에서 광석을 캐며 농사와 운반도 맡을 수 있다."),
                [SlimeKind.Clear] = ("빛이 비치는 연한 하늘색 몸을 가진 슬라임.", "마법으로 작물을 기르고 물품을 운반한다."),
                [SlimeKind.Fire] = ("주황빛 몸 위로 불꽃이 일렁이는 슬라임.", "제련소에서 광석을 녹여 주괴를 만든다."),
                [SlimeKind.Water] = ("청록색 물방울에 작은 파도 장식이 달린 슬라임.", "세탁소에서 빨랫감을 세탁하고 물품도 운반한다."),
                [SlimeKind.RainbowPod] = ("반투명한 몸 안에서 두 빛깔 씨앗이 흔들린다.", "네 번 생산에 참여하면 다음 생산에서 재료와 자리가 있을 때 완제품을 하나 더 만든다."),
                [SlimeKind.Dewseed] = ("청록빛 몸 위에 작은 이슬방울을 얹고 다닌다.", "작업 중인 생산이 95%에 이르면 즉시 마무리한다. 재사용 20초."),
                [SlimeKind.LeafParasol] = ("넓은 잎 한 장을 우산처럼 쓰고 다닌다.", "배정된 작업장 결과물의 연속 흡입 간격을 25% 줄인다."),
                [SlimeKind.FurrowPencil] = ("말랑한 꼬리를 살랑이며 연필심으로 바닥에 흔적을 남긴다.", "외출 중 작업장의 생산량을 기록한다. 귀환 후 작업장을 겨누면 확인할 수 있다."),
                [SlimeKind.ApplePeel] = ("몸 둘레에 붉은 사과 껍질 띠를 두르고 있다.", "먹이 하나당 포만도를 15%p 더 회복한다."),
                [SlimeKind.FlowerClock] = ("시곗바늘 모양의 꽃잎이 달린 슬라임.", "실작업 20초마다 필요 작업량의 12%를 더한다. 진행률 95%까지만 채운다."),
                [SlimeKind.StrawPillow] = ("돌돌 말린 볏짚처럼 폭신한 주황빛 슬라임.", "밥을 먹으러 가면 짚 인형이 일하는 동료를 최대 6초 동안 돕는다."),
                [SlimeKind.SeedMirror] = ("머리 위 거울에 작업 대상의 빛깔이 비친다.", "물건을 싣기 전에 도착지의 빈자리를 실을 양만큼 예약한다."),
                [SlimeKind.Windseed] = ("민들레 갓처럼 하얀 솜털이 바람에 돈다.", "실작업 6초 후 보조 작업장에 분신을 보낸다. 분신은 60% 속도로 최대 12초 동안 한 회분까지 일한다."),
                [SlimeKind.PebbleTowel] = ("햇볕에 말린 조약돌을 두르고 다닌다.", "먹이 한 개를 씹는 시간이 30% 짧다."),
                [SlimeKind.CoralPincer] = ("조개껍데기를 주우면 산호 집게로 톡톡 두드린다.", "출발지에 같은 품목이 8개 이상 있으면 한 개를 더 싣는다."),
                [SlimeKind.SoapCrest] = ("기분이 좋을수록 가슴의 거품이 둥글어진다.", "운반으로 받은 재료를 써서 일할 때 작업량 8%를 더한다. 작업장당 20초에 한 번."),
                [SlimeKind.SaltStar] = ("몸 위의 별에서 짭짤한 바닷바람 냄새가 난다.", "고정 경로에서 운반할 품목을 출발지에 두 개 남긴다."),
                [SlimeKind.WaveDrum] = ("물방울이 북 테를 때리는 소리에 귀를 기울인다.", "함께 일하는 동료 중 기여량이 가장 높은 한 마리의 기본 작업량을 10% 높인다. 작업장당 한 번 적용."),
                [SlimeKind.ShellHorn] = ("조개관에 귀를 대면 먼 파도 소리가 들린다.", "도착지가 받는 품목 중 도착지에 가장 적게 쌓인 품목부터 싣는다."),
                [SlimeKind.KelpKnot] = ("떠내려온 해초를 하나씩 묶어 몸에 두른다.", "고정 경로에서 같은 품목을 최대 7개까지 싣는다."),
                [SlimeKind.WaterClock] = ("잠들면 몸속 물결이 잔잔해진다.", "자리에서 재료를 기다리며 최대 25%를 준비한다. 재료가 들어오면 실제 작업량에 더한다."),
                [SlimeKind.FoamStamp] = ("이마에 붙은 둥근 무늬는 파도에 씻겨도 남는다.", "30초에 한 번, 같은 품목을 최대 12개까지 싣는다."),
                [SlimeKind.FootprintInk] = ("붓 꼬리 끝의 먹물은 바닷물에도 잘 번지지 않는다.", "교감하면 최근 40초 동안 밟은 지면에 발자국이 최대 20개 남는다."),
                [SlimeKind.MoltenThermometer] = ("찬 바람에 눈금 사이가 살짝 오므라든다.", "배정된 작업장이 멈추면 재료 부족, 수령함 포화, 먹이 부족 중 한 가지를 표시한다."),
                [SlimeKind.ChimneyFlute] = ("졸릴 때마다 굴뚝에서 둥근 연기 한 모금이 나온다.", "가득 찬 수령함에 자리가 나서 직접 일을 재개하면 필요 작업량의 8%를 더한다. 작업장당 20초에 한 번."),
                [SlimeKind.FurnaceSpatula] = ("양쪽 주걱을 햇빛에 번갈아 비추는 것을 좋아한다.", "고정 운반 경로에서 도착 작업장의 빈 소모 재료부터 평소보다 한 개 더 싣는다."),
                [SlimeKind.AshInsulator] = ("차가운 재 껍질 밑은 늘 손난로처럼 따뜻하다.", "배정된 자리에서 재료나 수령 공간을 기다리는 동안 포만도 소모가 30% 줄어든다."),
                [SlimeKind.GlassFilm] = ("코발트빛 몸 속에 작은 불씨가 잠들어 있다.", "수령함이 가득 차면 자신이 만든 물건을 작업장 보조 칸에 최대 두 개 보관한다. 공간이 나면 먼저 만든 것부터 옮긴다."),
                [SlimeKind.CoinBox] = ("몸을 흔들면 빈 동전함처럼 맑은 소리가 난다.", "상점으로 나를 때 한 번에 같은 물품을 최대 두 개 던진다. 투입구에 들어간 수량만 판매된다."),
                [SlimeKind.ScaleBelly] = ("한쪽으로 눕기를 좋아해 눈금판이 늘 비스듬하다.", "상점 고정 경로에서 개당 판매가가 가장 높은 물품부터 싣는다."),
                [SlimeKind.HeatShieldGlass] = ("차양 안쪽에는 밤에도 구름이 비친다.", "재료가 3회분 이상이면 자기 작업량 +30%, 1회분이면 -15%. 재료를 소모하지 않으면 수령함의 빈자리를 기준으로 한다."),
                [SlimeKind.SunsetWick] = ("저물녘이면 심지 끝이 한층 붉어진다.", "정상 생산에 네 번 기여하면 다음 생산에 최대 두 회분을 추가한다. 실제 재료와 공간을 사용하며 재사용은 40초."),
                [SlimeKind.RockEar] = ("넓적한 귀로 바닥을 통해 오는 진동도 듣는다.", "한 번 교감하면 20초 동안 피해를 받지 않았을 때 다음 피해가 30% 줄어든다."),
                [SlimeKind.SlateMap] = ("몸의 노란 지층선이 오래된 동굴 지도처럼 굽어 있다.", "채석장에서 구리광석과 철광석을 캘 때 자신의 작업 속도가 20% 빨라진다."),
                [SlimeKind.StepStone] = ("겅중 뛰어도 배 밑의 돌판은 늘 따라온다.", "채석장에서 다음 채굴 지점으로 이동할 때 35% 빨라진다."),
                [SlimeKind.ChalkGrain] = ("석회 가루를 뒤집어쓴 듯 몸에 흰 금이 나 있다.", "모래와 점토를 채굴할 때 자신의 작업 속도가 25% 빨라진다."),
                [SlimeKind.WheelGel] = ("옛 수레 자국을 만나면 양옆의 바퀴부터 들이민다.", "짐을 가지러 빈몸으로 출발지에 돌아갈 때 이동 속도가 30% 빨라진다."),
                [SlimeKind.CrystalSieve] = ("보라색 왕관 사이로 빛이 드는 자리를 좋아한다.", "두 종류 이상의 재료를 쓰는 제작법에서 자신의 작업 속도가 25% 빨라진다."),
                [SlimeKind.MagnetPendant] = ("달릴 때마다 갈라진 자석 고리가 달그락거린다.", "구리광석, 철광석, 구리 주괴, 철 주괴를 한 번에 최대 2개 더 운반한다."),
                [SlimeKind.CushionCotton] = ("머리의 솜 돌기는 웅덩이 옆에서도 보송보송하다.", "제작소에서 실제 작업 중 소모하는 포만도가 30% 줄어든다."),
                [SlimeKind.EchoHammer] = ("고개를 갸웃할 때마다 토파즈의 다른 면이 빛난다.", "제작소에서 자신이 작업한 매 6초마다 2초만큼의 추가 작업을 한다."),
                [SlimeKind.WhiteVeinBell] = ("몸을 흔들면 흰 광맥이 빈 종처럼 맑게 울린다.", "채석 작업에 세 번 기여할 때마다 수령함에 여유가 있으면 광물 1개를 더 캔다."),
                [SlimeKind.CompassFlower] = ("동굴에 소리가 울리면 가느다란 꽃잎부터 움직인다.", "교감하면 울림석회 동굴에서 달릴 때 스태미너 소모가 절반으로 줄어든다."),
                [SlimeKind.MoonHollow] = ("제 배의 초승달을 물에 비춰 보는 데 한참을 보낸다.", ""),
                [SlimeKind.FireflyDust] = ("몸 안의 불빛이 어두운 갈대숲에서도 조용히 돌아다닌다.", ""),
                [SlimeKind.SignalLeaf] = ("바람이 잦아들면 잎 세 장을 한 장씩 펴 본다.", ""),
                [SlimeKind.ClayReturn] = ("빗방울이 몸에 남긴 동그라미를 오래 간직한다.", ""),
                [SlimeKind.KnotPennant] = ("바람이 불면 깃발보다 매듭부터 꼼지락거린다.", ""),
                [SlimeKind.PaperParcel] = ("테이프 끝이 들뜰 때마다 데크에 머리를 슬쩍 비빈다.", ""),
                [SlimeKind.BuoyPack] = ("주황색 부표에 물방울이 맺히면 가만히 흔들어 떨군다.", ""),
                [SlimeKind.TransferPod] = ("갈대 씨앗을 양옆 주머니에 하나씩 넣어 다닌다.", ""),
                [SlimeKind.DawnBell] = ("첫 햇살이 닿으면 머리의 구리 종이 가만히 흔들린다.", ""),
                [SlimeKind.MistLantern] = ("안개 속에서도 몸 안의 등불은 따뜻한 색을 잃지 않는다.", "")
            };

        internal static string SkillText(SlimeKind kind)
        {
            if (MoonmistAbilities.Name(kind) is { Length: > 0 } moonmist) return moonmist + " · " + MoonmistAbilities.Effect(kind);
            string name = DewwindAbilities.Name(kind);
            string effect = Entries[kind].Skill;
            return name.Length == 0 ? effect : $"{name} · {effect}";
        }

        internal static string SpecializedHabitat(SlimeKind kind) => kind switch
        {
            SlimeKind.PebbleTowel or SlimeKind.SaltStar => "산호 웅덩이·모래톱·왕관 능선",
            SlimeKind.CoralPincer => "산호 웅덩이",
            SlimeKind.SoapCrest or SlimeKind.WaveDrum => "산호 웅덩이·조수 동굴",
            SlimeKind.ShellHorn => "진주 암반대·왕관 능선",
            SlimeKind.KelpKnot or SlimeKind.FootprintInk => "해초 모래톱",
            SlimeKind.WaterClock => "조수 동굴 선반",
            SlimeKind.FoamStamp => "침수 해변 끝 수문 동굴의 조개 방",
            SlimeKind.MoltenThermometer or SlimeKind.AshInsulator => "잔불유리 협곡 · 검은 모래 입구",
            SlimeKind.ChimneyFlute or SlimeKind.FurnaceSpatula => "잔불유리 협곡 · 붉은 돌다리 분지",
            SlimeKind.GlassFilm or SlimeKind.CoinBox => "잔불유리 협곡 · 유리 선반",
            SlimeKind.ScaleBelly => "잔불유리 협곡 · 끝 전망대",
            SlimeKind.HeatShieldGlass => "잔불유리 협곡 · 더블 점프 절벽 선반",
            SlimeKind.SunsetWick => "잔불유리 협곡 · 양쪽 밸브 뒤 냉각굴",
            SlimeKind.RockEar => "잔불유리 협곡 · 연습 분출구 교감",
            SlimeKind.SlateMap or SlimeKind.StepStone or SlimeKind.WheelGel => "울림석회 동굴 · 폐운반로 입구",
            SlimeKind.ChalkGrain or SlimeKind.CrystalSieve => "울림석회 동굴 · 상층 석회길",
            SlimeKind.MagnetPendant or SlimeKind.CushionCotton => "울림석회 동굴 · 하층 수레길",
            SlimeKind.EchoHammer => "울림석회 동굴 · 중앙 공동 선반",
            SlimeKind.WhiteVeinBell => "울림석회 동굴 · 흰 광맥실",
            SlimeKind.CompassFlower => "울림석회 동굴 · 입구 옆 공동",
            SlimeKind.MoonHollow or SlimeKind.KnotPennant => "달안개 습지 · 갈대 등불섬",
            SlimeKind.FireflyDust or SlimeKind.SignalLeaf => "달안개 습지 · 입구 높은 데크",
            SlimeKind.ClayReturn or SlimeKind.PaperParcel => "달안개 습지 · 돌계단 등불섬",
            SlimeKind.BuoyPack => "달안개 습지 · 이끼 발판 수로",
            SlimeKind.TransferPod => "달안개 습지 · 중앙 등불섬 뒤 데크",
            SlimeKind.DawnBell => "달안개 습지 · 수상 정자",
            SlimeKind.MistLantern => "달안개 습지 · 입구 낮은 등불",
            _ => string.Empty
        };
    }
}
