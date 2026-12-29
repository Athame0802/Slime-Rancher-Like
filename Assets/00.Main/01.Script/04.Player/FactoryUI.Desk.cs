using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static SlimeRancher.HudController;
using static SlimeRancher.UiPalette;
using Plot = SlimeRancher.FactoryExpansion.Plot;

namespace SlimeRancher
{
    internal sealed partial class FactoryUI
    {
        const int Rows = 5, RosterSize = 12;
        float MapScale = 10.4f;
        readonly List<SlimeAgent> roster = new();
        readonly List<Vector3> path = new();
        readonly List<(Plot plot, DeliveryGroup group)> tasks = new();
        readonly Dictionary<StockPoint, string> names = new();
        SlimeAgent selected, dragged;
        StockPoint pickup;
        Image dragImage;
        bool routing, positions;
        int taskPage, rosterPage;
        RectTransform map;
        static readonly string[] Skills = { "마법", "불", "물", "채광", "운반", "제작" };
        static readonly Color[] SkillColors =
        {
            new Color32(174,128,230,255), new Color32(240,111,68,255), new Color32(60,159,232,255),
            new Color32(170,116,75,255), new Color32(39,177,145,255), new Color32(235,156,32,255)
        };

        void OpenDesk()
        {
            inspected = null;
            foodOpen = false;
            roster.Clear();
            foreach (var s in Object.FindObjectsByType<SlimeAgent>(FindObjectsSortMode.InstanceID))
                if (s.CanCollect || s.IsEating)
                    if (s.IsWorking || s.IsCarrying || GameManager.IsInsideFactory(s.PickupCenter)) roster.Add(s);
            roster.Sort((a,b) =>
            {
                int byKind = a.Kind.CompareTo(b.Kind);
                return byKind == 0 ? a.GetInstanceID().CompareTo(b.GetInstanceID()) : byKind;
            });
            MapScale = Plan.plots.Exists(p => p.column > 1 && p.owned) ? 360f/Plan.OuterEdge : 10.4f;
            CaptureMap();
            names.Clear();
            foreach (var plot in Plan.plots)
                if (plot.Stock != null) names[plot.Stock] = plot.Name + " " + Number(plot);
            selected = null;
            pickup = null;
            positions = routing = false;
            taskPage = rosterPage = 0;
            DrawDesk();
        }

        string Number(Plot plot) => (Plan.plots.IndexOf(plot) + 1).ToString("00");
        string SiteName(StockPoint point) => point == null ? "" : names.TryGetValue(point,out var name) ? name : point.StockName;
        string Delivery(SlimeAgent slime) => SiteName(slime.CargoSource)+" → "+SiteName(slime.CargoDestination);
        string Job(SlimeAgent slime) => slime.IsCarrying ? Delivery(slime) :
            slime.IsWorking ? SiteName(slime.Station) : "미배정";
        static Color Rim(SlimeAgent s) => s.IsCarrying ? SkillColors[(int)WorkSkill.Carrying] :
            s.Station != null ? SkillColors[(int)s.Station.RequiredSkill] : new Color32(181,169,148,255);

        void DrawDesk()
        {
            EndDrag();
            Page(ScreenMode.Desk,1340,744);
            GroupTasks();
            taskPage = Mathf.Clamp(taskPage,0,Mathf.Max(0,(tasks.Count-1)/Rows));
            DrawOverview();
            DrawMap();
            DrawRoster();
            if (foodOpen) DrawFoodReport();
            else if (inspected != null) DrawBuilding();
            else DrawTasks();
            string prompt = routing ? pickup == null ? "지도에서 운반 출발지를 선택하세요." :
                SiteName(pickup)+" 출발  ·  지도에서 도착지를 선택하세요." :
                selected == null ? "건물을 클릭해 현황을 보거나 슬라임을 드래그해 배정하세요." :
                ItemCatalog.SlimeName(selected.Kind)+"   ·   "+Job(selected)+$"   ·   포만도 {selected.hunger:0}%";
            notice = Text(page,prompt,-299,-314,660,17,true,HudController.Ink,48);
            if (routing) Action(page,"운반 취소",93,-314,125,AlertFill,CancelRoute);
            else if (selected != null && (selected.IsWorking || selected.IsCarrying))
                Action(page,"배정 해제",93,-314,125,AlertFill,() => { selected.ReleaseAssignment(); DrawDesk(); });
        }

        Vector2 MapPoint(Vector3 world)
        {
            var d = world - Plan.Yard.center;
            return new Vector2(Mathf.Clamp(d.x*MapScale,-390,390),Mathf.Clamp(d.z*MapScale,-201,201));
        }

        void Segment(Vector2 a, Vector2 b, Color color)
        {
            var d = b-a;
            if (d.sqrMagnitude < .1f) return;
            var mid = (a+b)*.5f;
            var line = Tile(map,"Route",mid.x,mid.y,d.magnitude+3,5,color,2);
            line.rectTransform.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
        }

        void DrawRoster()
        {
            Text(page,"슬라임",-583,-178,112,19,true);
            for (int i=0;i<Skills.Length;i++)
            {
                float x = -498+i*76;
                UiShapes.Shape(page,"Skill",new(x,-178),new(13,13),UiShapes.Disc,SkillColors[i]);
                Text(page,Skills[i],x+31,-178,43,14);
            }
            Pager(94,-178,rosterPage,roster.Count,RosterSize,i=> { rosterPage=i; DrawDesk(); });
            var strip = Tile(page,"Roster",-237,-236,812,72,Beige,22);
            if (roster.Count == 0) Text(strip.transform,"공장에 슬라임을 데려오세요.",0,0,460,17,false,Soft);
            for (int i=0;i<RosterSize && rosterPage*RosterSize+i<roster.Count;i++)
                Token(strip.transform,roster[rosterPage*RosterSize+i],new(-361+i*65.5f,0),52);
        }

        void Pager(float x,float y,int index,int count,int limit,System.Action<int> set)
        {
            int pages = Mathf.Max(1,(count+limit-1)/limit);
            Text(page,$"{index+1} / {pages}",x,y,65,15);
            if (pages < 2) return;
            Action(page,"<",x-52,y,36,Beige,()=>set((index+pages-1)%pages),32);
            Action(page,">",x+52,y,36,Beige,()=>set((index+1)%pages),32);
        }

        void DrawTasks()
        {
            Tile(page,"Job board",415,-28,450,626,Beige,25);
            Text(page,"작업 배정",299,253,160,21,true);
            Pager(546,253,taskPage,tasks.Count,Rows,i=>{taskPage=i; DrawDesk();});
            for (int i=0;i<Rows && taskPage*Rows+i<tasks.Count;i++)
            {
                var (plot,group) = tasks[taskPage*Rows+i];
                var row = Tile(page,"Job",415,182-i*94,420,86,Ivory,17);
                if (group != null)
                {
                    DeliveryRow(row.transform,group);
                    continue;
                }
                var station = (WorkStation)plot.Stock;
                Box(row.transform,"Building",Mid,new(-178,0),new(48,48),plot.Icon);
                Text(row.transform,SiteName(station),-61,19,174,17,true);
                Text(row.transform,station.IsReady ? station.RequiredSkillName+" 필요" : "공사 중",-91,-14,116,14,true,Soft);
                int skill = (int)station.RequiredSkill;
                UiShapes.Shape(row.transform,"Skill",new(-68,-14),new(13,13),UiShapes.Disc,SkillColors[skill]);
                Text(row.transform,$"{station.Assigned}/{station.WorkerCapacity}",158,20,72,14,false,Soft);
                for (int j=0;j<station.WorkerCapacity;j++)
                {
                    Vector2 at = new(176-(station.WorkerCapacity-1-j)*36,-15);
                    var s = j < station.Assigned ? station.AssignedWorker(j) : null;
                    if (s != null) { Token(row.transform,s,at,34); continue; }
                    var empty = UiShapes.Shape(row.transform,"Worker slot",at,new(33,33),UiShapes.Disc,BeigeDeep);
                    if (station.HasWindEcho && j == station.Assigned) { Text(empty.transform,"분신",0,0,32,11); continue; }
                    Text(empty.transform,"+",0,0,24,19,false,Soft);
                    Target(empty,a=>Assign(a,station));
                }
            }
            if (tasks.Count == 0) Text(page,"작업장을 건축하거나 운반을 지정하세요.",415,61,398,17,false,Soft);
            var transport = Tile(page,"Transport",415,-282,420,78,routing ? YellowSoft : Mint,19);
            Text(transport.transform,"운반 배정",-98,12,173,18,true);
            Text(transport.transform,"지도에서 출발지와 도착지를 선택하세요.",-18,-14,336,14,true);
            UiShapes.Shape(transport.transform,"Carrier slot",new(171,3),new(44,44),UiShapes.Disc,Ivory);
            Text(transport.transform,"+",171,3,32,22);
            Target(transport,StartRoute);
        }

        void Token(Transform parent,SlimeAgent slime,Vector2 at,float size)
        {
            bool picked = slime == selected;
            if (picked) UiShapes.Shape(parent,"Selected",at,Vector2.one*(size+7),UiShapes.Disc,Yellow);
            var rim = UiShapes.Shape(parent,"Worker "+slime.Kind,at,Vector2.one*size,UiShapes.Disc,Rim(slime));
            UiShapes.Shape(rim.transform,"Well",default,Vector2.one*(size-5),UiShapes.Disc,Ivory);
            Box(rim.transform,"Portrait",Mid,default,Vector2.one*(size-5),SlimeIcon(slime.Kind));
            if (routes.TryGetValue(slime,out var group))
            {
                float diameter = Mathf.Clamp(size*.33f,10,17);
                var dot = UiShapes.Shape(rim.transform,"Route badge",new(0,size*.5f),Vector2.one*diameter,UiShapes.Disc,Rim(slime));
                UiShapes.Shape(dot.transform,"Route color",default,Vector2.one*(diameter-4),UiShapes.Disc,group.color);
            }
            Click(rim,()=>Select(slime, fromClick: true));
            var events = rim.gameObject.AddComponent<EventTrigger>();
            Bind(events,EventTriggerType.BeginDrag,e =>
            {
                e.eligibleForClick = false;
                dragged = slime;
                dragImage = Box(page,"Dragged worker",Mid,default,new(58,58),SlimeIcon(slime.Kind));
                MoveDrag(e);
            });
            Bind(events,EventTriggerType.Drag,MoveDrag);
            Bind(events,EventTriggerType.EndDrag,e => EndDrag());
        }

        static void Bind(EventTrigger events,EventTriggerType type,System.Action<PointerEventData> run)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(data=>run((PointerEventData)data));
            events.triggers.Add(entry);
        }

        void MoveDrag(PointerEventData e)
        {
            if (dragImage == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(page,e.position,null,out var local);
            dragImage.rectTransform.anchoredPosition = local;
        }

        void EndDrag()
        {
            if (dragImage != null) Object.Destroy(dragImage.gameObject);
            dragImage = null;
            dragged = null;
        }

        void Target(Image image,System.Action<SlimeAgent> apply)
        {
            Click(image,()=>apply(selected));
            DropTarget(image,apply);
        }

        void DropTarget(Image image,System.Action<SlimeAgent> apply)
        {
            Bind(image.gameObject.AddComponent<EventTrigger>(),EventTriggerType.Drop,e =>
            {
                if (dragged != null) apply(dragged);
            });
        }

        void Select(SlimeAgent slime, bool fromClick = false)
        {
            if (fromClick && selected != slime) GameAudio.PlayUiSlot();
            inspected = null;
            foodOpen = false;
            selected = slime;
            rosterPage = roster.IndexOf(slime)/RosterSize;
            GroupTasks();
            if (routes.TryGetValue(slime,out var route)) route.page = route.members.IndexOf(slime)/CarriersPerPage;
            int row = tasks.FindIndex(t=>t.group != null && t.group.members.Contains(slime) || t.plot != null && t.plot.Stock == slime.Station);
            if (row >= 0) taskPage = row/Rows;
            CancelRoute();
        }

        void Assign(SlimeAgent slime,WorkStation station)
        {
            if (slime == null) { notice.text = "먼저 슬라임을 선택하세요."; return; }
            if (!station.HasRequiredSkill(slime)) { notice.text = station.RequiredSkillName+" 능력이 필요합니다."; return; }
            if (!station.Assign(slime)) { notice.text = "작업장과 빈자리를 확인하세요."; return; }
            if (station.Kind == StationKind.Farm) GameManager.Instance.Workshop.Complete(FactoryLesson.AssignFarm);
            Select(slime);
        }

        void StartRoute(SlimeAgent slime)
        {
            if (slime == null || slime.carrying <= 0) { notice.text = "운반 능력이 있는 슬라임을 선택하세요."; return; }
            selected = slime;
            routing = true;
            positions = false;
            pickup = null;
            DrawDesk();
        }

        void CancelRoute()
        {
            routing = false;
            pickup = null;
            DrawDesk();
        }

        void ChoosePlot(Plot plot)
        {
            var stock = plot.Stock;
            if (!routing)
            {
                if (inspected != plot) GameAudio.PlayUiSlot();
                inspected = plot;
                selected = null;
                foodOpen = false;
                detailPage = 0;
                DrawDesk();
                return;
            }
            if (stock == null || !stock.IsReady || stock == pickup || pickup == null && !stock.CanSend)
            {
                notice.text = "강조된 건물 중에서 선택하세요.";
                return;
            }
            if (pickup == null)
            {
                GameAudio.PlayUiSlot();
                pickup = stock;
                DrawDesk();
                return;
            }
            if (!selected.AssignRoute(pickup,stock)) { notice.text = "운반지를 다시 선택하세요."; return; }
            GameManager.Instance.Workshop.CompleteTransport();
            GameAudio.PlayUiSlot();
            Select(selected);
        }
    }
}
