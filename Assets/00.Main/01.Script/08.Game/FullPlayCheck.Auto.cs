#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using static SlimeRancher.ItemId;

namespace SlimeRancher
{
    internal sealed partial class StorybookIntro
    {
        void AutoPointer()
        {
            if(elapsed<.4f || committed || beat is not (Beat.Cover or Beat.Pull or Beat.Lunch or Beat.Dial or Beat.Unroll or Beat.Stamp or Beat.Turn)) return;
            if(!held) Pointer(Target,true,false);
            else Pointer(Vector2.Lerp(start,Destination,(elapsed-.4f)/.6f),false,elapsed>=1);
        }
    }

    public sealed partial class WorkStation
    {
        // Run the same labor and hunger calculations with a larger time slice while waiting.
        internal void FastWork()
        {
            if(producingWorkers.Count>0) AdvanceProduction(4f,Time.time);
        }
    }

    public abstract partial class StockPoint
    {
        internal StockPile TestOutput=>stock;
    }

    public sealed partial class PlayerController
    {
        internal void AutoCollect(IFieldItem item)
        {
            suctionTarget=item;
            FinishSuction();
        }
        internal bool AutoWithdraw(StockPoint point,ItemId id)
        {
            var unit=new ItemStack(id,1);
            if(!Inventory.CanAdd(unit) || !point.TestOutput.Take(id)) return false;
            pulledPoint=point;
            pulledPile=point.TestOutput;
            try { return Inventory.Add(unit); }
            finally { pulledPoint=null; pulledPile=null; }
        }
        internal void AutoTalk()=>hud.Dialogue.Open(GetComponent<PlayerRigBuilder>().PostedForeman);
        internal void AutoPause()=>hud.Pause.Open();
        internal void AutoCompass(SlimeAgent guide)=>DiscoverSlime(guide.GetItem());
    }

    internal sealed partial class FullPlayCheck
    {
        internal static bool Running {get;private set;}
        bool background;
        float deadline,runLimit;
        string action;
        Shop shop;
        SupplyDepot depot;
        StorageChest store;
        WorkStation farm,mine,smelter,washer,craft;
        GameManager GM=>GameManager.Instance;
        Inventory Bag=>player.Inventory;
        WorkshopProgress W=>GM.Workshop;
        static T[] All<T>() where T:UnityEngine.Object=>FindObjectsByType<T>(FindObjectsSortMode.None);
        void StartAuto()
        {
            Running=true;
            runLimit=Time.realtimeSinceStartup+1800;
            background=Application.runInBackground;
            Application.runInBackground=true;
            Step("시작");
            Write("자동 검사 제한 30분 · 도중 종료 또는 스크립트 재로드 시 미완료");
            StartCoroutine(Play());
        }
        void StopAuto()
        {
            if(!Running) return;
            Running=false;
            Application.runInBackground=background;
            Time.timeScale=1;
        }
        void Step(string s,float timeout=90)
        {
            action=s;
            deadline=Time.realtimeSinceStartup+timeout;
            Write("AUTO "+s);
        }
        void Update()
        {
            if(!Running) return;
            if(Time.realtimeSinceStartup>deadline || Time.realtimeSinceStartup>runLimit || errors>0 || failed || done)
            {
                if(!done || failed)
                {
                    failed=true;
                    Write("STOP "+action+" / "+hint);
                    Debug.LogWarning("[FullPlay] "+action+" "+report);
                }
                else Debug.Log("[FullPlay] PASS "+report);
                StopAllCoroutines();
                StopAuto();
                EditorApplication.ExitPlaymode();
                return;
            }
            if(GM && GM.Resting) return;
            if(Time.timeScale>0 && farm && player && GM && !player.WatchingParty && !W.PartyHeld) Time.timeScale=5;
            if(Time.timeScale==0)
            {
                Click("초대장 받기");
                Click("나중에");
            }
        }
        static bool Click(string name)
        {
            var b=GameObject.Find(name)?.GetComponent<Button>();
            if(!b || !b.IsInteractable()) return false;
            b.onClick.Invoke();
            return true;
        }
        static void Check(bool ok,string s)
        {
            if(!ok) throw new InvalidOperationException(s);
        }
        // Only the isolated editor session uses assisted travel. Never move the save's spawn point.
        void Visit(Vector3 p)
        {
            var cc=player.GetComponent<CharacterController>();
            cc.enabled=false;
            player.transform.position=p;
            cc.enabled=true;
            GM.UpdatePlayerZone(p);
        }
        void Home()
        {
            var yard=FactoryExpansion.Active.Yard;
            Visit(new Vector3(yard.center.x,farm.transform.position.y+.4f,yard.center.z));
        }
        IEnumerator Collect(IFieldItem item)
        {
            var id=item.GetItem().id;
            Check(Bag.CanAdd(item.GetItem()),"가방 가득 참 "+id);
            Visit(item.PickupCenter+Vector3.back*1.6f);
            var hand=item.PickupCenter+Vector3.back*.35f;
            while(!item.PullTowards(hand,18)) yield return null;
            player.AutoCollect(item);
            Check(Bag.Has(id),"흡입 실패 "+id);
        }
        IEnumerator Gather(ItemId id)
        {
            Step("채집 "+id);
            FoodItem target=null;
            while(!target)
            {
                target=All<FoodItem>().Where(f=>f.CanCollect && f.GetItem().id==id)
                    .OrderBy(f=>(f.transform.position-farm.transform.position).sqrMagnitude).FirstOrDefault();
                if(!target && id==FieldRabbitMeat)
                    foreach(var rabbit in All<DewwindRabbit>())
                    {
                        var body=Field<Transform>(rabbit,"body");
                        if(!body || !body.gameObject.activeInHierarchy) continue;
                        Visit(body.position);
                        if(rabbit.TryCatch(player.transform.position,Time.time)) break;
                    }
                if(!target) yield return new WaitForSeconds(.5f);
            }
            yield return Collect(target);
            Home();
        }
        IEnumerator Worker(WorkStation station)
        {
            Step("작업자 배치 "+station.Kind);
            SlimeAgent wild=null;
            int attempt=0;
            while(!wild)
            {
                if(attempt++%3==0 && station!=farm)
                {
                    var sites=All<SlimeSpawner>().Where(s=>s.species.Any(k=>station.Kind switch {
                        StationKind.Quarry=>k==SlimeKind.Rock || k==SlimeKind.SlateMap || k==SlimeKind.ChalkGrain,
                        StationKind.Smelter=>k==SlimeKind.Fire || k==SlimeKind.MoltenThermometer,
                        StationKind.Laundry=>k==SlimeKind.Water || k==SlimeKind.PebbleTowel,
                        _=>k==SlimeKind.FurrowPencil || k==SlimeKind.ApplePeel
                    })).ToArray();
                    if(sites.Length>0) Visit(sites[attempt/3%sites.Length].transform.position+Vector3.left*12);
                }
                wild=All<SlimeAgent>().Where(s=>s.CanCollect && !s.Station && !s.IsCarrying && station.HasRequiredSkill(s)
                    && s.hunger>25 && !GameManager.IsInsideFactory(s.transform.position))
                    .OrderByDescending(s=>s.Skill(station.RequiredSkill)*100+s.hunger).FirstOrDefault();
                if(!wild) yield return new WaitForSeconds(1);
            }
            yield return Collect(wild);
            Home();
            var item=Enumerable.Range(0,Bag.Count).Select(i=>Bag[i]).First(x=>x.id==Slime);
            Check(Bag.Take(Slime),"포획 확인");
            var worker=SlimeAgent.Create(station.Approach+Vector3.up*.6f,item);
            yield return null;
            Home();
            GM.SetWorkMode(true);
            Write($"ASSIGN {worker.Kind} {worker.Skill(station.RequiredSkill)} {GM.PlayerZone} {GM.IsWorkMode} {station.IsReady} {station.Assigned}");
            GameManager.SelectSlime(worker);
            GameManager.AssignSelected(station);
            GM.SetWorkMode(false);
            Check(worker.Station==station,"배치 실패 "+station.Kind);
            Write("WORK "+worker.Kind+" "+station.Kind);
        }
        IEnumerator Build(BuildKind kind)
        {
            yield return Earn(BuildSite.CostOf(kind));
            Step("건설 "+kind);
            var plot=FactoryExpansion.Active.plots.First(p=>p.owned && p.Empty);
            Visit(plot.center+Vector3.back*2);
            Check(plot.Empty.Build(kind),"건설 실패 "+kind);
            while(!plot.Stock || !plot.Stock.IsReady) yield return null;
            Home();
            switch(plot.Stock)
            {
                case SupplyDepot d: depot=d; break;
                case StorageChest s: store=s; break;
                case WorkStation w:
                    if(kind==BuildKind.Quarry) mine=w;
                    if(kind==BuildKind.Smelter) smelter=w;
                    if(kind==BuildKind.Crafting) craft=w;
                    if(kind==BuildKind.Laundry) washer=w;
                    yield return Worker(w);
                    break;
            }
        }
        void Send(StockPoint point,ItemId id)
        {
            Check(Bag.Take(id),"보유하지 않은 품목 "+id);
            if(id==Carrot)
            {
                var f=FoodItem.Create(point.Approach+Vector3.up,new ItemStack(id,1));
                f.LaunchedByPlayer=true;
                f.Launch(Vector3.forward);
                if(point==shop) shop.Intake.SendMessage("OnTriggerEnter",f.GetComponentInChildren<Collider>());
                else Check(point.TryReceive(f),"투입 실패 "+point.name);
            }
            else Check(point.TryStore(new ItemStack(id,1)),"투입 실패 "+point.name+" "+id);
        }
        IEnumerator Output(WorkStation work,ItemId id)
        {
            Step("생산 "+id);
            float info=Time.time;
            float limit=Time.realtimeSinceStartup+120;
            while(!work.HasOutput(id))
            {
                Check(Time.realtimeSinceStartup<limit,"생산 시간 초과 "+id);
                if (GM.FirstCarrotShipped) work.FastWork(); // First harvest must run through normal Update.
                if(work.AssignedWorker(0).hunger<25 && !work.AssignedWorker(0).IsEating)
                {
                    if(farm.HasOutput(Carrot)) Check(player.AutoWithdraw(farm,Carrot),"급식용 당근");
                    else yield return Gather(Carrot);
                    var hungry=work.AssignedWorker(0);
                    Check(Bag.Take(Carrot),"급식");
                    var meal=FoodItem.Create(hungry.PickupCenter,Carrot);
                    if(!meal.TryFeed(hungry)) meal.Launch(Vector3.up);
                    yield return new WaitForSeconds(1);
                }
                if(Time.time>=info)
                {
                    var worker=work.AssignedWorker(0);
                    Write($"LABOR {id} {work.ProductionProgress:F2} {worker.hunger:F0} {work.ProductionStopReason(worker)}");
                    info=Time.time+20;
                }
                yield return null;
            }
            Check(player.AutoWithdraw(work,id),"회수 실패 "+id);
        }
        IEnumerator Earn(int price)
        {
            while(GM.Money<price)
            {
                if(W.Deliveries>=WorkshopProgress.DeliveryGoal)
                {
                    var crops=All<FoodItem>().Where(f=>f.CanCollect && f.IsAtSource &&
                        f.GetItem().id is Turnip or Carrot).Skip(6).Take(16).ToList();
                    if(crops.Count>0)
                    {
                        Step("야생 작물 판매 "+GM.Money+" / "+price);
                        float until=Time.time+4;
                        while(crops.Count>0 && Time.time<until)
                        {
                            for(int k=crops.Count-1;k>=0;k--)
                            {
                                var crop=crops[k];
                                if(!crop || !crop.CanCollect){crops.RemoveAt(k);continue;}
                                Visit(crop.PickupCenter+Vector3.back);
                                if(!crop.PullTowards(crop.PickupCenter,18)) continue;
                                player.AutoCollect(crop);
                                crops.RemoveAt(k);
                            }
                            yield return null;
                        }
                        foreach(var f in crops) if(f) f.CancelPull();
                        Home();
                        foreach(var id in new[]{Turnip,Carrot})
                            while(Bag.Has(id)) Send(shop,id);
                        yield return null;
                        continue;
                    }
                }
                if(!farm.HasOutput(Carrot) && farm.MaterialCount==0)
                {
                    yield return Gather(Carrot);
                    Send(farm,Carrot);
                }
                yield return Output(farm,Carrot);
                int before=GM.Money;
                Send(shop,Carrot);
                Check(GM.Money>before,"판매 실패");
                if(depot && depot.Count<1 && farm.HasOutput(Carrot))
                {
                    yield return Output(farm,Carrot);
                    Send(depot,Carrot);
                }
                yield return null;
            }
        }

        IEnumerator Buy(int offer)
        {
            int cost=Shop.Price(player,offer);
            yield return Earn(cost);
            Step("구매 "+Shop.ProductName(player,offer));
            int before=GM.Money;
            shop.Buy(player,offer);
            Check(GM.Money==before-cost,"구매 실패");
            yield return null;
        }
        static T Field<T>(object owner,string name)=>(T)owner.GetType().GetField(name,
            System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic).GetValue(owner);

        IEnumerator Explore(ZoneType zone,int offer)
        {
            if(offer>=0) yield return Buy(offer);
            if (zone == ZoneType.Wetland || zone == ZoneType.Dewwind)
            {
                Home();
                Step("공장 휴식", 240);
                while (!GM.CanRest || Time.timeScale == 0) yield return null;
                bool morning = zone == ZoneType.Dewwind;
                if (GameManager.Night == morning)
                {
                    double target = GM.WorldSeconds + GameManager.SecondsUntil(GM.DayTime, morning);
                    GM.BeginRest(morning);
                    while (GM.Resting) yield return null;
                    Check(System.Math.Abs(GM.WorldSeconds-target)<.5, "휴식 시간");
                }
                else Check(GM.SaveProgress(), "탐험 전 저장");
                Check(GameManager.Night == (zone == ZoneType.Wetland), "시간 전환");
                Check(GameSave.TryRead(out var afterRest) && afterRest.firstCarrotShipped &&
                    afterRest.wild?.Length > 0 && afterRest.plots.Any(p => p.facilityNumber > 0), "휴식 저장");
                Write("PASS 휴식 및 저장 " + afterRest.worldSeconds);
            }
            Step("탐색 "+zone);
            var region=All<Zone>().FirstOrDefault(z=>z.ZoneType==zone);
            if(region) Visit(region.GetComponent<BoxCollider>().bounds.center);
            if(zone==ZoneType.Dewwind)
            {
                var interaction=All<DewwindInteraction>().First(x=>Field<DewwindInteraction.Action>(x,"action")==DewwindInteraction.Action.AirPouch);
                Visit(interaction.transform.position);
                interaction.Use(player);
                interaction.Use(player);
            }
            if(zone==ZoneType.Beach)
            {
                var tide=FindFirstObjectByType<ShellwayTide>();
                foreach(var marker in Field<Transform[]>(tide,"shellTrail"))
                {
                    Visit(marker.position);
                    tide.ObserveFeet(marker.position);
                }
                Visit(Field<Transform>(tide,"inkEncounter").position);
                tide.Bond(player);
                tide.Bond(player);
            }
            if(zone==ZoneType.Ember)
            {
                var canyon=FindFirstObjectByType<EmberglassCanyon>();
                var vent=Field<Array>(canyon,"vents").GetValue(0);
                var center=Field<Transform>(vent,"opening").position;
                var observe=canyon.GetType().GetMethod("ObserveTraining",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                while(!canyon.CanUse(EmberglassControl.Action.Bond,player,Time.time))
                {
                    foreach(float offset in new[]{-1.5f,0,1.5f})
                    {
                        var feet=center+Vector3.right*offset;
                        Visit(feet);
                        observe.Invoke(canyon,new object[]{vent,feet,true,Time.time});
                    }
                    yield return null;
                }
                Visit(Field<Transform>(canyon,"bond").position);
                canyon.Use(EmberglassControl.Action.Bond,player,Time.time);
                canyon.Use(EmberglassControl.Action.Bond,player,Time.time);
            }
            if(zone==ZoneType.Wetland)
            {
                var mist=FindFirstObjectByType<MoonmistEncounters>();
                for(int i=0;i<2;i++)
                {
                    var lamp=All<MoonmistLandmark>().First(x=>Field<int>(x,"index")==i);
                    while(!mist.CanUse(i)) { Visit(lamp.transform.position); yield return null; }
                    Visit(lamp.transform.position);
                    lamp.Use(player);
                }
                var guide=All<MoonmistLandmark>().First(x=>Field<int>(x,"index")==6);
                Visit(guide.transform.position);
                guide.Use(player);
                guide.Use(player);
            }
            if(zone==ZoneType.Echolime)
            {
                var guide=All<SlimeAgent>().First(s=>s.Kind==SlimeKind.CompassFlower);
                Visit(guide.transform.position);
                player.AutoCompass(guide);
                player.GiveInvitation(zone);
            }
            Check(W.Invited(zone),"초대 실패 "+zone);
            Home();
        }
        // Intermediate products are buffered in a real chest between recipe changes.
        IEnumerator Ensure(ItemId id,int amount)
        {
            while(store.CountOf(id)<amount)
            {
                if(id==Laundry)
                {
                    yield return Buy(Shop.LaundryOffer);
                    while(Bag.Has(id)) Send(store,id);
                    continue;
                }
                WorkStation station=null;
                if(id is CopperOre or IronOre or Sand or Clay or RockSalt)
                {
                    station=mine;
                    station.SetOre(id);
                    Check(station.Output==id,"채광 불가 "+id);
                }
                else if(id is CopperIngot or IronIngot or Glass or FiredClay or CleanLaundry)
                {
                    var input=id switch {CopperIngot=>CopperOre,IronIngot=>IronOre,Glass=>Sand,FiredClay=>Clay,_=>Laundry};
                    var count=input==Sand?3:input==Clay?2:1;
                    yield return Ensure(input,count);
                    station=id==CleanLaundry?washer:smelter;
                    Transfer(input,count,station);
                }
                else if(CraftingRecipe.IsProduct(id))
                {
                    int index=Enumerable.Range(0,CraftingRecipe.Count).First(i=>CraftingRecipe.At(i).Output.id==id);
                    var ingredients=CraftingRecipe.At(index).Ingredients.ToArray();
                    foreach(var part in ingredients) yield return Ensure(part.id,part.count);
                    station=craft;
                    craft.SetCraftRecipe(index);
                    foreach(var part in ingredients) Transfer(part.id,part.count,craft);
                }
                else
                {
                    yield return Gather(id);
                    Send(store,id);
                    continue;
                }
                yield return Output(station,id);
                Send(store,id);
                while(station.HasOutput(id))
                {
                    yield return Output(station,id);
                    Send(store,id);
                }
            }
        }
        void Transfer(ItemId id,int amount,StockPoint destination)
        {
            for(int i=0;i<amount;i++)
            {
                Check(player.AutoWithdraw(store,id),"창고 출고 "+id);
                if(destination) Send(destination,id);
            }
        }
        static bool ReadyTitle(string button)
        {
            var fade=GameObject.Find("Scene fade");
            return fade && !fade.GetComponent<Image>().enabled && Click(button);
        }

        IEnumerator Play()
        {
            while(!ReadyTitle("게임 시작")) yield return null;
            Step("인트로",240);
            while(!player || !GM || GM.IsRestoring) yield return null;
            Time.timeScale=4;
            farm=All<WorkStation>().First(x=>x.Kind==StationKind.Farm);
            shop=FindFirstObjectByType<Shop>();
            yield return Gather(Carrot);
            Send(farm,Carrot);
            yield return Worker(farm);
            double started = GM.WorldSeconds;
            yield return Output(farm,Carrot);
            Check(GM.FirstCarrotShipped && farm.CountOf(Carrot) >= 2, "첫 출하");
            Write("PASS 첫 작업자 배치부터 출하 " + (GM.WorldSeconds-started));
            Send(shop,Carrot);
            int afterSale = GM.Money;
            Check(shop.Intake.Closed && !shop.TrySell(new ItemStack(Carrot,1)) &&
                !shop.CanStore(new ItemStack(Turnip,1)) && GM.Money == afterSale, "첫 판매 후 추가 투입 차단");
            Check(JsonUtility.FromJson<WorkshopProgress>(JsonUtility.ToJson(W)).SalesPaused,
                "첫 판매 후 잠금 복원");
            yield return Build(BuildKind.Supply);
            Check(shop.Intake.Closed, "배급 전 판매 잠금 유지");
            yield return Output(farm,Carrot);
            Send(depot,Carrot);
            Check(!shop.Intake.Closed && shop.CanStore(new ItemStack(Carrot,1)), "기본 교육 후 판매 재개");
            Step("초대장 인수");
            while(!W.PartyUnlocked || W.NeedsHandover || Time.timeScale==0) yield return null;
            yield return Buy(2);
            yield return Explore(ZoneType.Dewwind,-1);
            yield return Explore(ZoneType.Beach,3);
            yield return Explore(ZoneType.Ember,4);
            yield return Explore(ZoneType.Echolime,5);
            yield return Explore(ZoneType.Wetland,8);
            yield return Build(BuildKind.Storage);
            yield return Build(BuildKind.Quarry);
            yield return Build(BuildKind.Smelter);
            yield return Build(BuildKind.Laundry);
            yield return Build(BuildKind.Crafting);
            foreach(var food in WorkshopProgress.PartyFoods)
            {
                yield return Ensure(food,1);
                Transfer(food,1,null);
                Check(W.TryDonateFood(food,Bag),"음식 기부 "+food);
            }
            foreach(var part in WorkshopProgress.TableParts)
                while(W.PartsNeeded(part.id)>0)
                {
                    yield return Ensure(part.id,1);
                    Transfer(part.id,1,null);
                    Check(W.TryDonatePart(part.id,Bag),"부품 기부 "+part.id);
                }
            yield return Earn(WorkshopProgress.TopPrice);
            Check(W.TryBuyTop() && W.CanStartParty,"상판 구매");
            Write("상판 결제 후 잔액 "+GM.Money);
            Step("파티 개최",150);
            Time.timeScale=1;
            Home();
            yield return new WaitForSeconds(.5f);
            player.AutoTalk();
            Check(Click("파티 시작하기") && Click("네, 시작해요!"),"파티 대화");
            while(!W.PartyHeld || player.WatchingParty) yield return null;
            Step("불러오기");
            yield return new WaitForSeconds(1);
            player.AutoPause();
            Check(Click("타이틀로 나가기") && Click("종료"),"타이틀 복귀");
            while(!returned) yield return null;
            while(!ReadyTitle("불러오기")) yield return null;
        }
    }
}
#endif
