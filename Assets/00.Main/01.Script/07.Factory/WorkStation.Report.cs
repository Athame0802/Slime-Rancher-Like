using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    public sealed partial class WorkStation
    {
        readonly Queue<(float time,int count)> completed = new();

        void TrimHistory()
        {
            while (completed.Count > 0 && completed.Peek().time <= Time.time - 60f) completed.Dequeue();
        }

        void RecordProduction(int count)
        {
            TrimHistory();
            completed.Enqueue((Time.time,count));
        }

        internal sealed class Report
        {
            internal readonly List<string> effects = new();
            internal int active, recent;
            internal float units, share = 1f, speed;
            internal string state;
        }

        // Project sustained work only. Discrete procs and bonus batches are counted in recent output.
        internal Report Inspect(float[] food, float[] ingredients)
        {
            var r = new Report();
            TrimHistory();
            foreach (var entry in completed) r.recent += entry.count;
            if (!IsReady) { r.state = "공사 중"; return r; }
            float assignedPower = 0;
            float power = 0, extra = 0, bestCoworker = 0;
            bool drum = false, heat = false;
            void Effect(string text) { if (!r.effects.Contains(text)) r.effects.Add(text); }
            foreach (var s in workers)
            {
                if (s.Kind == SlimeKind.AshInsulator && WaitingForProduction(s)) Effect("대기 포만도 소모 −30%");
                if (s.Kind == SlimeKind.LeafParasol) Effect("수령품 흡입 간격 −25%");
                if (s.Kind == SlimeKind.WaterClock && meadowWorkers.TryGetValue(s,out var clock) && clock.preparedLabor > 0)
                    Effect($"물시계 준비 작업량 {clock.preparedLabor:0.0}");
                assignedPower += WorkRate(s.BaseSkill(RequiredSkill))*Specialty(s);
                if (!IsProducing(s)) continue;
                r.active++;
                float rate = WorkRate(s);
                power += rate;
                if (s.Skill(RequiredSkill) > s.BaseSkill(RequiredSkill)) Effect("새벽종 연결 · "+RequiredSkillName+" 강화");
                if (Specialty(s) > 1f) Effect($"{ItemCatalog.SlimeName(s.Kind)} 작업 속도 +{(Specialty(s)-1)*100:0}%");
                if (!drum && s.Kind == SlimeKind.WaveDrum) drum = true;
                else bestCoworker = Mathf.Max(bestCoworker,rate);
                switch (s.Kind)
                {
                    case SlimeKind.HeatShieldGlass when !heat:
                        heat = true;
                        float change = ReadyBatches() >= 3 ? .30f : ReadyBatches() == 1 ? -.15f : 0;
                        extra += change*rate;
                        if (change != 0) Effect($"내열 유리 · 작업 속도 {change*100:+0;-0}%");
                        break;
                    case SlimeKind.CushionCotton when kind == StationKind.Crafting: Effect("제작 포만도 소모 −30%"); break;
                    case SlimeKind.WhiteVeinBell when kind == StationKind.Quarry: Effect($"추가 광물 · {s.VeinBatches}/3회"); break;
                    case SlimeKind.EchoHammer when kind == StationKind.Crafting: Effect($"추가 망치질 · {s.HammerSeconds:0.0}/6초"); break;
                    case SlimeKind.FlowerClock: Effect($"꽃시계 · {flowerClockSeconds:0}/20초"); break;
                    case SlimeKind.RainbowPod: Effect($"추가 생산 준비 · {rainbowBatches}/4회"); break;
                    case SlimeKind.SunsetWick: Effect($"노을 심지 · {sunsetBatches}/4회"); break;
                    case SlimeKind.Windseed when s.EchoStation != null: Effect("바람 분신 연결 · "+s.EchoStation.StockName); break;
                    case SlimeKind.ChimneyFlute: Effect("재가동 시 작업량 +8% · 재사용 20초"); break;
                    case SlimeKind.SoapCrest: Effect("운반 재료 투입 시 작업량 +8% · 재사용 20초"); break;
                    case SlimeKind.Dewseed: Effect("이슬씨앗 · 진행도 95%부터 마무리"); break;
                }
            }
            if (HasWindEcho) { extra += EchoPower; Effect("바람 분신 · 작업력 60%"); }
            if (strawOwner != null && strawFigure != null && power > 0)
            { extra += .25f*WorkRate(strawOwner); Effect("짚 인형 · 작업력 25%"); }
            if (drum && bestCoworker > 0) { extra += bestCoworker*.10f; Effect("파도 북 · 최고 동료 작업력의 10% 추가"); }
            if (ranchResidents > 1) Effect($"동물 {ranchResidents}마리 · 사육 속도 +{12.5f*(ranchResidents-1):0.#}%");
            if (HasWorker(SlimeKind.MoltenThermometer)) Effect("빈칸 눈금 · "+(ThermometerHint.Length>0 ? ThermometerHint : "정상"));
            if (HasWorker(SlimeKind.FurrowPencil)) Effect("외출 중 생산량 기록");
            if (ShelfExpanded) Effect("수령함 확장 · 최대 45개");
            if (GlassOutputCount > 0 || HasGlassWorker) Effect($"유리막 보관 {GlassOutputCount}/2");
            if (assignedPower > RateLimit) r.share = RateLimit/assignedPower;
            if (power+extra > RateLimit) Effect($"초당 작업량 상한 {RateLimit:0.##} 적용");
            r.speed = HasRecipe ? Mathf.Clamp(power+extra,0,RateLimit) : 0;
            r.state = !HasIngredients ? (kind switch
            {
                StationKind.Ranch when ranchResidents == 0 => "동물 대기",
                StationKind.FishTank => "생선 대기",
                _ => "재료 대기"
            }) :
                !HasRecipe ? "수령함 가득 참" : r.speed > 0 ? "가동 중" : Assigned == 0 ? "미배정" : "작업 대기";
            // Live throughput belongs to the building. The factory budget uses the configured
            // recipe and permanent staffing, not transient shelf, meal or movement state.
            if (r.speed > 0) r.units = 60f*r.speed*BatchOutputCount/BatchLabor;
            float planned = Mathf.Min(assignedPower,RateLimit);
            if (planned <= 0 || Output == ItemId.None) return r;
            float batches = 60f*planned/BatchLabor;
            void Add(float[] totals, ItemId id, float amount)
            {
                if (ItemCatalog.IsFood(id)) totals[(int)ItemCatalog.CategoryOf(id)] += ItemCatalog.FoodStats(id).fullness*amount;
            }
            if (kind == StationKind.Ranch)
            {
                float cycle = 0;
                for (int i=0;i<ranchResidents;i++) cycle += ItemCatalog.FoodStats(ItemCatalog.RanchProduct(ranchAnimals[i])).labor;
                float perSpeed = 60f*(1f+.125f*(ranchResidents-1))/cycle;
                float turns = planned*perSpeed;
                r.units = r.speed*perSpeed*ranchResidents;
                batches = turns*ranchResidents;
                for (int i=0;i<ranchResidents;i++) Add(food,ItemCatalog.RanchProduct(ranchAnimals[i]),turns);
            }
            else Add(food,Output,batches*BatchOutputCount);
            if (kind == StationKind.Crafting)
                foreach (var part in SelectedRecipe.Ingredients) Add(ingredients,part.id,batches*part.count);
            else Add(ingredients,kind == StationKind.Ranch && Input == ItemId.None ? ItemId.Carrot : Input,batches*BatchInputCount);
            return r;
        }
    }
}
