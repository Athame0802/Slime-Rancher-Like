namespace SlimeRancher
{
    internal static class DewwindAbilities
    {
        internal static string Name(SlimeKind kind) => kind switch
        {
            SlimeKind.Dewseed => "마지막 한 방울",
            SlimeKind.LeafParasol => "잎사귀 받침",
            SlimeKind.FurrowPencil => "고랑 눈금",
            SlimeKind.ApplePeel => "한입 더",
            SlimeKind.FlowerClock => "시간 눈금",
            SlimeKind.StrawPillow => "짚 인형",
            SlimeKind.SeedMirror => "거울 자리표",
            SlimeKind.RainbowPod => "겹깍지",
            SlimeKind.Windseed => "바람 분신",
            SlimeKind.PebbleTowel => "수건 한입",
            SlimeKind.CoralPincer => "큰 집게",
            SlimeKind.SoapCrest => "비누 도장",
            SlimeKind.SaltStar => "남겨 두는 소금별",
            SlimeKind.WaveDrum => "박자 맞추기",
            SlimeKind.ShellHorn => "조개 나팔",
            SlimeKind.KelpKnot => "해초 꾸러미",
            SlimeKind.WaterClock => "물시계 밑작업",
            SlimeKind.FoamStamp => "거품 화물",
            SlimeKind.FootprintInk => "되짚는 발자국",
            SlimeKind.MoltenThermometer => "빈칸 눈금",
            SlimeKind.ChimneyFlute => "다시 붙는 불씨",
            SlimeKind.FurnaceSpatula => "먼저 채우기",
            SlimeKind.AshInsulator => "남은 재",
            SlimeKind.GlassFilm => "유리막",
            SlimeKind.CoinBox => "동전 한 꾸러미",
            SlimeKind.ScaleBelly => "저울값",
            SlimeKind.HeatShieldGlass => "겹유리 예열",
            SlimeKind.SunsetWick => "심지 일괄 생산",
            SlimeKind.RockEar => "첫 충격 완충",
            SlimeKind.SlateMap => "광맥 읽기",
            SlimeKind.StepStone => "징검돌",
            SlimeKind.ChalkGrain => "부드러운 지층",
            SlimeKind.WheelGel => "빈 수레",
            SlimeKind.CrystalSieve => "결정 선별",
            SlimeKind.MagnetPendant => "자석 고리",
            SlimeKind.CushionCotton => "솜 받침",
            SlimeKind.EchoHammer => "메아리 망치",
            SlimeKind.WhiteVeinBell => "백맥의 울림",
            SlimeKind.CompassFlower => "동굴 길잡이",
            _ => ""
        };
    }
}
