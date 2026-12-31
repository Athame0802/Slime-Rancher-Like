using System.Collections.Generic;
using UnityEngine;
using static SlimeRancher.HudController;
using static SlimeRancher.UiPalette;
using Plot = SlimeRancher.FactoryExpansion.Plot;

namespace SlimeRancher
{
    internal sealed partial class FactoryUI
    {
        Plot inspected;
        bool foodOpen;
        int detailPage;
        readonly Dictionary<WorkStation,WorkStation.Report> reports = new();
        const int Categories = (int)FoodCategory.Mushroom + 1;
        readonly float[] supply = new float[Categories], inputs = new float[Categories],
            appetite = new float[Categories], saved = new float[Categories];
        float produced, required, consumed, discount;
        float Balance => produced-required;
        string BalanceText => Balance < -.0001f ? $"{-Balance:0.0} 부족" : $"{Mathf.Max(0,Balance):0.0} 여유";
        Color BalanceTint => Balance < -.0001f ? AlertFill : Mint;

        void MeasureFood()
        {
            reports.Clear();
            System.Array.Clear(supply,0,Categories);
            System.Array.Clear(inputs,0,Categories);
            System.Array.Clear(appetite,0,Categories);
            produced = consumed = required = discount = 0;
            foreach (var plot in Plan.plots)
                if (plot.Stock is WorkStation w) reports[w] = w.Inspect(supply,inputs);
            foreach (var s in roster)
            {
                float share = s.Station != null && reports.TryGetValue(s.Station,out var data) ? data.share : 1f;
                float full = ItemCatalog.CarrotsToFill(s.Kind)*ItemCatalog.StandardFoodFullness;
                appetite[(int)s.PreferredFood] += s.ShiftDrain(share)*60f/100f*full/Mathf.Max(.001f,s.MealScale);
            }
            for (int i=0;i<Categories;i++)
            {
                // A point of matching food supplies 1.5 points of appetite, up to available output.
                float factor = SlimeAgent.PreferredFoodMultiplier;
                float matched = Mathf.Min(Mathf.Max(0,supply[i]-inputs[i]),appetite[i]/factor);
                saved[i] = i == 0 ? 0 : matched*(factor-1);
                produced += supply[i];
                consumed += inputs[i];
                discount += saved[i];
                required += appetite[i]+inputs[i]-saved[i];
            }
        }

        void DrawOverview()
        {
            MeasureFood();
            Text(page,"공장 관리",-569,326,132,27,true,Headline);
            Text(page,$"건물 {Plan.plots.FindAll(p=>p.owned && p.Empty==null).Count}   ·   슬라임 {roster.Count}   ·   미배정 {roster.FindAll(s=>!s.IsCarrying && !s.IsWorking).Count}",
                -358,325,278,16,true,Soft);
            Action(page,positions ? "배정 보기" : "현 위치 보기",-151,326,119,positions ? Mint : Beige,
                () => { positions = !positions; DrawDesk(); });
            if (GameManager.Instance.IsWorkMode) Action(page,"테이블 관리",-21,326,120,Beige,Actions);
            var summary = Tile(page,"Food balance",277,326,447,70,BalanceTint,20);
            Box(summary.transform,"Carrot",Mid,new(-195,0),new(36,36),"Carrot");
            Text(summary.transform,$"분당 식량   생산 {produced:0.0}   /   필요 {required:0.0}",-37,13,264,17,true);
            Text(summary.transform,$"배정 기준   ·   선호 식량 절감 {discount:0.0}",-37,-13,264,14,true);
            Text(summary.transform,BalanceText,151,11,136,18,false,Balance < -.0001f ? AlertInk : HudController.Ink);
            Text(summary.transform,"상세 보기  ›",151,-14,112,14);
            if (!routing) Click(summary,()=> { inspected = null; foodOpen = !foodOpen; DrawDesk(); });
            Action(page,"닫기 · ESC",577,326,126,Yellow,Close);
        }

        void BackToTasks()
        {
            inspected = null;
            foodOpen = false;
            DrawDesk();
        }

        void Details(string heading)
        {
            Tile(page,"Details",415,-28,450,626,Beige,25);
            Text(page,heading,350,246,265,22,true,Headline);
            Action(page,"작업 배정",558,246,120,Ivory,BackToTasks,36);
        }

        void DrawFoodReport()
        {
            Details("식량 수지");
            var card = Tile(page,"Food totals",415,131,414,144,Ivory,18).transform;
            Text(card,"분당 포만도 예상", -96,45,172,18,true);
            Text(card,BalanceText,104,45,150,18,false,Balance < -.0001f ? AlertInk : Headline);
            Text(card,$"생산 {produced:0.0}     필요 {required:0.0}     선호 절감 {discount:0.0}",0,9,370,17,true);
            Text(card,$"슬라임 기본 필요 {required-consumed+discount:0.0}   +   재료 투입 {consumed:0.0}",0,-28,370,16,true,Soft);
            Text(page,"분류",253,30,65,15);
            Text(page,"생산",332,30,80,15);
            Text(page,"재료",410,30,70,15);
            Text(page,"기본 필요",492,30,96,15);
            Text(page,"선호 절감",578,30,88,15);
            for (int row=0;row<Categories;row++)
            {
                int i=(row+1)%Categories;
                float y=-4-row*36;
                Tile(page,"Category",415,y,412,33,Ivory,10);
                Text(page,i==0?"무선호":ItemCatalog.FoodCategoryName((FoodCategory)i),253,y,78,15);
                Text(page,$"{supply[i]:0.0}",332,y,80,15);
                Text(page,$"{inputs[i]:0.0}",410,y,70,15);
                Text(page,$"{appetite[i]:0.0}",492,y,85,15);
                Text(page,$"{saved[i]:0.0}",578,y,80,15,false,Headline);
            }
            Text(page,"기본 필요량은 슬라임의 선호 분류별로 집계합니다.\n선호 식량은 포만도를 1.5배 회복합니다.\n현재 배정으로 계속 작업하고 우선 배급할 때의 예상치입니다.\n일시 정지·재고·운반 지연·일시 효과는 제외합니다.",415,-266,398,14,true,Soft,122);
        }

        void DrawBuilding()
        {
            var stock = inspected.Stock;
            Details(inspected.Name+" "+Number(inspected));
            var card = Tile(page,"Output report",415,130,414,150,Ivory,18).transform;
            Box(card,"Building",Mid,new(-162,35),new(60,60),inspected.Icon);
            var workers = new List<SlimeAgent>();
            var notes = new List<string>();
            string key = player.InteractionKey;
            if (stock != null && !stock.IsReady)
            {
                Text(card,"공사 중",32,46,280,19,true);
                Text(card,$"진행 {stock.ConstructionProgress:0%}",32,14,280,16,true,Soft);
            }
            else if (stock is WorkStation w)
            {
                var r = reports[w];
                Text(card,w.ProductionJob,32,48,285,18,true);
                Text(card,$"예상 {r.units:0.00}개/분   ·   최근 60초 {r.recent}개",32,16,285,16,true);
                Text(card,$"{w.ProductionWork}   ·   {r.speed:0.##}/초",0,-16,378,16,true,Soft);
                Text(card,$"재료 {w.MaterialCount}   ·   수령함 {w.Count}/{w.Capacity}   ·   입고 예약 {w.ReservedIncoming}개",0,-46,378,15,true,Soft);
                for (int i=0;i<w.Assigned;i++) workers.Add(w.AssignedWorker(i));
                notes.Add($"{r.state}  ·  {w.RequiredSkillName} 필요  ·  가동 {r.active}/{w.Assigned}마리");
                if (w.Kind == StationKind.Farm)
                {
                    string balance = w.FarmBalance;
                    notes.Add(balance.Length > 0 ? balance : "재배할 식량을 농장에 던지세요.");
                }
                else if (w.Kind == StationKind.Ranch) notes.Add(w.RanchStockSummary);
                w.AddOutingReport(notes);
                notes.AddRange(r.effects);
                if (key.Length > 0) notes.Add($"일반 모드 · [{key}] {player.Workshop.InteractionLabel(w.transform)}");
            }
            else
            {
                Text(card,stock == null ? "공장 작업 관리" : "가동 중",32,46,280,19,true);
                Text(card,"생산 기능 없음",32,14,280,16,true,Soft);
                if (stock == null)
                {
                    Text(card,$"관리 중인 슬라임 {roster.Count}마리",0,-37,370,17,true);
                    if (key.Length > 0) notes.Add($"일반 모드 · 관리 테이블을 조준하고 [{key}] 작업 관리");
                }
                else if (stock is Shop)
                {
                    ItemStack item = player.Inventory.SelectedItem;
                    if (Shop.CanSell(item))
                        Text(card,$"{ItemCatalog.DisplayName(item)} · 개당 {ItemCatalog.SalePrice(item.id)}코인",0,-37,370,17,true);
                    else if (item.id == ItemId.Slime)
                        notes.Add("슬라임을 놓아줄 바닥을 조준하세요.");
                    if (key.Length > 0) notes.Add($"일반 모드 · [{key}] 상점 열기");
                }
                else
                    Text(card,$"보관 {stock.Count}/{stock.Capacity}    입고 예약 {stock.ReservedIncoming}개",0,-37,370,17,true);
                if (stock is SupplyDepot depot)
                {
                    string food = depot.AvailableFoodSummary();
                    notes.Add(food.Length > 0 ? "배급 가능 · " + food : "배급할 식량이 없습니다.");
                }
            }
            if (key.Length > 0 && (stock == null || stock.IsReady)) notes.Add($"작업 모드 · [{key}] 건물 관리");
            int incoming=0,outgoing=0;
            foreach (var s in roster)
            {
                if (!s.IsCarrying || stock == null) continue;
                if (s.CargoSource == stock) outgoing++;
                else if (s.CargoDestination == stock) incoming++;
                else continue;
                if (stock is not WorkStation) workers.Add(s);
            }
            string workerCount = stock is WorkStation station
                ? $"배정 슬라임  {workers.Count}/{station.WorkerCapacity}" : $"운반 슬라임  {workers.Count}";
            Text(page,workerCount,310,23,185,18,true);
            Text(page,$"입고 {incoming}   ·   출고 {outgoing}",527,23,177,15,false,Soft);
            var strip = Tile(page,"Building workers",415,-29,414,61,Ivory,16);
            if (workers.Count==0) Text(strip.transform,"배정된 슬라임이 없습니다.",0,0,370,16,false,Soft);
            int start = detailPage*7 < workers.Count ? detailPage*7 : 0;
            for (int i=start;i<Mathf.Min(workers.Count,start+7);i++)
                Token(strip.transform,workers[i],new(-168+(i-start)*56,0),43);
            Text(page,stock is WorkStation?"적용 효과와 가동 정보":"운영 정보",320,-91,210,18,true);
            if (stock != null)
                foreach (var entry in deliveries)
                    if (entry.Value.members.Count>0 && (entry.Key.from==stock || entry.Key.to==stock))
                        notes.Add(Delivery(entry.Value.members[0])+"  ·  "+entry.Value.members.Count+"마리");
            if (stock != null && stock.Count+stock.MaterialCount>0)
                foreach (ItemId id in System.Enum.GetValues(typeof(ItemId)))
                {
                    int count = stock.CountOf(id);
                    if (count > 0) notes.Add($"보유  ·  {ItemCatalog.DisplayName(id)}  {count}개");
                }
            if (notes.Count==0) notes.Add("연결된 운반 작업이 없습니다.");
            int pages = Mathf.Max((notes.Count+3)/4,(workers.Count+6)/7);
            if (pages>1) Pager(542,-90,detailPage,pages,1,i=>{detailPage=i; DrawDesk();});
            for (int i=0;i<4 && detailPage*4+i<notes.Count;i++)
            {
                float y=-136-i*39;
                Tile(page,"Effect",415,y,414,35,Ivory,11);
                Text(page,notes[detailPage*4+i],415,y,383,15,true);
            }
            if (stock is WorkStation) Text(page,"건물은 현재 가동 속도, 식량 수지는 배정 기준입니다.\n일회성 보너스는 최근 60초 실적에 포함됩니다.",415,-302,397,14,true,Soft,54);
        }
    }
}
