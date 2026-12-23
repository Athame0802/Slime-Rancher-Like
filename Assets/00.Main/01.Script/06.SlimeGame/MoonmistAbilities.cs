namespace SlimeRancher
{
    internal static class MoonmistAbilities
    {
        internal static string Name(SlimeKind kind) => kind switch
        {
            SlimeKind.MoonHollow => "마지막 달",
            SlimeKind.FireflyDust => "빈 그릇 불빛",
            SlimeKind.SignalLeaf => "세 가지 잎",
            SlimeKind.ClayReturn => "한 번 내려놓기",
            SlimeKind.KnotPennant => "급식 매듭",
            SlimeKind.PaperParcel => "짝 포장",
            SlimeKind.BuoyPack => "부표 수거표",
            SlimeKind.TransferPod => "바통 운반",
            SlimeKind.DawnBell => "새벽 종 편성",
            SlimeKind.MistLantern => "작은 등대",
            _ => ""
        };

        internal static string Effect(SlimeKind kind) => kind switch
        {
            SlimeKind.MoonHollow => "포만도 35%에서 작업이 85% 이상 끝났다면 배식을 한 회 완료까지 최대 5초 미룬다.",
            SlimeKind.FireflyDust => "배정 중 먹이를 먹은 배급소가 비면 위에 빈 그릇을 표시한다.",
            SlimeKind.SignalLeaf => "초록 잎은 작업 중, 노랑은 대기, 빨강은 중단이다. 빨강일 때 겨누면 이유를 볼 수 있다.",
            SlimeKind.ClayReturn => "배고파졌을 때 이미 도착한 짐을 받을 수 있는 만큼 내린 뒤 먹으러 간다.",
            SlimeKind.KnotPennant => "배급소가 4개 미만이면 채우기 시작해 8개에서 멈춘다.",
            SlimeKind.PaperParcel => "같은 노선의 동료가 8초 안에 상차한 품목을 최대 두 개 싣는다. 짝 포장은 연쇄되지 않는다.",
            SlimeKind.BuoyPack => "도착 더미를 흡입할 때 같은 물품을 최대 네 개 담는다.",
            SlimeKind.TransferPod => "중간 보관함에 함께 도착한 다른 운반 슬라임에게 목적지가 받을 수 있는 짐을 직접 넘긴다.",
            SlimeKind.DawnBell => "지시 모드에서 Shift+클릭해 제공자, 받는 슬라임, 스탯을 차례로 고른다. 받는 쪽의 생산 스탯을 최대 3까지 보완한다.",
            SlimeKind.MistLantern => "교감 후 Q로 지면에 45초 동안 귀환 표식을 놓는다. 12초 후 다시 놓을 수 있다.",
            _ => ""
        };
    }
}
