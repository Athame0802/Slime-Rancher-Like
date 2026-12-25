using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static SlimeRancher.HudController;
using static SlimeRancher.UiPalette;

namespace SlimeRancher
{
    internal sealed partial class FactoryUI
    {
        sealed class DeliveryGroup
        {
            internal Color color;
            internal readonly List<SlimeAgent> members = new();
            internal readonly List<Vector2> points = new();
            internal readonly List<Vector2> samples = new();
            internal Vector2 middle;
            internal int page;
        }

        readonly Dictionary<(StockPoint from, StockPoint to),DeliveryGroup> deliveries = new();
        readonly Dictionary<SlimeAgent,DeliveryGroup> routes = new();
        RenderTexture snapshot;
        static readonly Color32[] RoutePalette =
        {
            new(119,177,243,255), new(249,139,165,255), new(112,208,174,255),
            new(196,152,241,255), new(252,180,108,255), new(109,210,226,255)
        };
        int nextColor;

        static Color RouteColor(int index) => index < RoutePalette.Length
            ? (Color)RoutePalette[index]
            : Color.HSVToRGB(Mathf.Repeat(.13f + index*.381966f,1f),.43f,.94f);
        const int CarriersPerPage = 6;

        // The desk pauses simulation. Capture once and reuse the same projection on every redraw.
        void CaptureMap()
        {
            if (snapshot != null) return;
            var cam = Camera;
            var previous = cam.targetTexture;
            var active = RenderTexture.active;
            var pos = cam.transform.localPosition;
            var rotation = cam.transform.localRotation;
            float near = cam.nearClipPlane, fov = cam.fieldOfView, aspect = cam.aspect;
            var suppressed = new List<Renderer>();
            snapshot = RenderTexture.GetTemporary(1624,860,24);
            try
            {
                const float altitude = 36f;
                var center = Plan.Yard.center;
                center.y = Plan.Yard.min.y + .068f + altitude;
                cam.transform.SetPositionAndRotation(center,Quaternion.Euler(90,0,0));
                cam.targetTexture = snapshot;
                cam.aspect = 812f / 430f;
                cam.nearClipPlane = 5f;
                cam.fieldOfView = Mathf.Atan(215f / (MapScale * altitude)) * 2f * Mathf.Rad2Deg;
                foreach (var slime in roster)
                    foreach (var renderer in slime.GetComponentsInChildren<Renderer>())
                    {
                        if (renderer.forceRenderingOff) continue;
                        suppressed.Add(renderer);
                        renderer.forceRenderingOff = true;
                    }
                cam.Render();
            }
            finally
            {
                foreach (var renderer in suppressed) if (renderer != null) renderer.forceRenderingOff = false;
                cam.targetTexture = previous;
                RenderTexture.active = active;
                cam.transform.SetLocalPositionAndRotation(pos,rotation);
                cam.nearClipPlane = near;
                cam.fieldOfView = fov;
                cam.ResetAspect();
                if (!Mathf.Approximately(cam.aspect,aspect)) cam.aspect = aspect;
            }
        }

        void ReleaseMap()
        {
            if (snapshot != null) RenderTexture.ReleaseTemporary(snapshot);
            snapshot = null;
            deliveries.Clear();
            routes.Clear();
            nextColor = 0;
        }

        void GroupTasks()
        {
            tasks.Clear();
            routes.Clear();
            foreach (var plot in Plan.plots)
                if (plot.Stock is WorkStation) tasks.Add((plot,null));
            foreach (var group in deliveries.Values) group.members.Clear();
            foreach (var s in roster)
            {
                if (!s.IsCarrying) continue;
                var key = (s.CargoSource,s.CargoDestination);
                if (!deliveries.TryGetValue(key,out var group))
                {
                    group = new DeliveryGroup { color = RouteColor(nextColor++) };
                    deliveries.Add(key,group);
                    s.BuildTransportPath(path);
                    group.points.Add(MapPoint(s.CargoSource.transform.position));
                    foreach (var p in path) group.points.Add(MapPoint(p));
                    group.points.Add(MapPoint(s.CargoDestination.transform.position));
                }
                if (group.members.Count == 0) tasks.Add((null,group));
                group.members.Add(s);
                routes[s] = group;
            }
        }

        void DeliveryRow(Transform row,DeliveryGroup group)
        {
            var list = group.members;
            UiShapes.Shape(row,"Route key",new(-184,21),new(14,14),UiShapes.Disc,group.color);
            Text(row,"운반  "+list.Count+"마리",-112,21,112,16,true);
            Text(row,Delivery(list[0]),-62,-13,258,15,true,Soft);
            const int limit = CarriersPerPage;
            int pages = (list.Count+limit-1)/limit;
            group.page = Mathf.Min(group.page,pages-1);
            if (pages > 1)
                Action(row,$"{group.page+1}/{pages}  ›",-38,21,65,Beige,()=>{group.page=(group.page+1)%pages; DrawDesk();},26);
            int count = Mathf.Min(limit,list.Count-group.page*limit);
            for (int i=0;i<count;i++)
            {
                int column = i%3, rowCount = Mathf.Min(3,count-i/3*3);
                Vector2 at = new(173-(rowCount-1-column)*41,count<=3 ? 0 : 17-i/3*37);
                Token(row,list[group.page*limit+i],at,count<=3 ? 38 : 30);
            }
        }

        void DrawMap()
        {
            map = Tile(page,"Factory map",-237,65,812,430,Ivory,25).rectTransform;
            map.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var photo = new GameObject("Factory aerial",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            photo.rectTransform.SetParent(map,false);
            photo.rectTransform.sizeDelta = map.sizeDelta;
            photo.texture = snapshot;
            photo.raycastTarget = false;
            Tile(map,"Map wash",0,0,812,430,new Color(.98f,.97f,.89f,.17f));
            foreach (var group in deliveries.Values)
                if (group.members.Count > 0) DrawRoute(group);
            if (!routing && selected != null && !selected.IsCarrying)
            {
                selected.CopyWorkPath(path);
                for (int i=1;i<path.Count;i++) Segment(MapPoint(path[i-1]),MapPoint(path[i]),Rim(selected));
            }
            if (!positions && !routing) DrawCarriers();
            foreach (var plot in Plan.plots)
            {
                if (!plot.owned || plot.Empty != null) continue;
                var pos = MapPoint(plot.center);
                var stock = plot.Stock;
                bool highlight = routing && stock != null && stock.IsReady &&
                    (pickup == null ? stock.CanSend : stock != pickup);
                bool on = plot == inspected || stock != null && (stock == pickup || !routing && selected != null &&
                    (stock == selected.Station || stock == selected.CargoSource || stock == selected.CargoDestination));
                var cell = Tile(map,plot.Name,pos.x,pos.y,105,88,Color.clear);
                cell.rectTransform.localScale = Vector3.one*(MapScale/10.4f);
                var title = Tile(cell.transform,"Site",0,39,108,22,on ? Yellow : highlight ? Mint : Ivory,12);
                Text(title.transform,plot.Name+" "+Number(plot),0,0,104,14);
                var well = UiShapes.Shape(cell.transform,"Site marker",new(0,-4),new(48,48),UiShapes.Disc,on ? Yellow : highlight ? Mint : Ivory);
                Box(well.transform,"Building",Mid,default,new(42,42),plot.Icon);
                Click(cell,()=>ChoosePlot(plot));
                if (!routing && stock is WorkStation target) DropTarget(cell,s=>Assign(s,target));
                if (positions || routing || stock is not WorkStation station) continue;
                int count = station.Assigned;
                float pitch = Mathf.Min(25,110f/Mathf.Max(1,count));
                for (int i=0;i<count;i++)
                    Token(cell.transform,station.AssignedWorker(i),new((i-(count-1)*.5f)*pitch,-37),Mathf.Min(26,pitch+3));
            }
            if (routing) return;
            if (positions)
            {
                foreach (var s in roster)
                    if (s != selected) Token(map,s,MapPoint(s.transform.position),s.MapDiameter*MapScale+5);
                var here = MapPoint(player.transform.position);
                UiShapes.Shape(map,"Player",here,new(18,18),UiShapes.Disc,Headline);
                UiShapes.Shape(map,"Player center",here,new(11,11),UiShapes.Disc,Yellow);
                Text(map,"나",here.x,here.y+17,32,13,false,Headline);
            }
            if (selected != null && (positions || !selected.IsCarrying && !selected.IsWorking))
                Token(map,selected,MapPoint(selected.transform.position),positions ? selected.MapDiameter*MapScale+5 : 27);
        }

        void DrawRoute(DeliveryGroup group)
        {
            group.samples.Clear();
            var points = group.points;
            var first = group.members[0];
            bool paired = deliveries.TryGetValue((first.CargoDestination,first.CargoSource),out var reverse)
                && reverse.members.Count > 0;
            Vector2 offset = paired ? Vector2.Perpendicular(points[^1]-points[0]).normalized*6 : default;
            float length = 0;
            for (int i=1;i<points.Count;i++) length += Vector2.Distance(points[i-1],points[i]);
            float distance = 0;
            for (int i=1;i<points.Count;i++)
            {
                var a = points[i-1]+offset;
                var b = points[i]+offset;
                float step = Vector2.Distance(a,b);
                if (step < .01f) continue;
                for (float d=0;d<step;d+=7f) group.samples.Add(Vector2.Lerp(a,b,d/step));
                if (points.Count == 2)
                {
                    // Only the assignment is known. Use dots instead of inventing a walkable path.
                    for (float d=0;d<step;d+=10)
                        UiShapes.Shape(map,"Delivery link",Vector2.Lerp(a,b,d/step),new(5,5),UiShapes.Disc,group.color);
                }
                else Segment(a,b,group.color);
                if (distance <= length*.5f && distance+step >= length*.5f)
                {
                    group.middle = Vector2.Lerp(a,b,(length*.5f-distance)/step);
                    var dir = (b-a).normalized;
                    var tip = group.middle+dir*8;
                    foreach (int sign in new[]{-1,1})
                        Segment(tip,tip-dir*10+Vector2.Perpendicular(dir)*7*sign,group.color);
                }
                distance += step;
            }
        }

        static Vector2 CarrierPosition(DeliveryGroup group, Vector2 size, List<Rect> used, List<Vector2> lines)
        {
            Vector2 half = size*.5f;
            Vector2 center = group.middle;
            float best = float.PositiveInfinity;
            // Prefer nearby space on either side of the path, widening the search only when crowded.
            for (int gap=10;gap<=82;gap+=18)
            {
                foreach (var sample in group.samples)
                {
                    TryPlace(sample + Vector2.up*(half.y+gap));
                    TryPlace(sample - Vector2.up*(half.y+gap));
                    TryPlace(sample + Vector2.right*(half.x+gap));
                    TryPlace(sample - Vector2.right*(half.x+gap));
                }
                if (best < 1000) break;
            }
            return center;

            void TryPlace(Vector2 at)
            {
                if (Mathf.Abs(at.x)+half.x > 398 || Mathf.Abs(at.y)+half.y > 209) return;
                float score = Vector2.Distance(at,group.middle);
                if (score >= best) return;
                var area = new Rect(at-half-Vector2.one*5,size+Vector2.one*10);
                foreach (var other in used) if (area.Overlaps(other)) score += 3000;
                if (score >= best) return;
                foreach (var p in lines)
                    if (area.Contains(p)) { score += 1000; break; }
                if (score < best) { best = score; center = at; }
            }
        }

        void DrawCarriers()
        {
            var used = new List<Rect>();
            var lines = new List<Vector2>();
            foreach (var route in deliveries.Values)
                if (route.members.Count > 0) lines.AddRange(route.samples);
            foreach (var p in Plan.plots)
                if (p.owned && p.Empty == null)
                {
                    var site = MapPoint(p.center);
                    float scale = MapScale/10.4f;
                    used.Add(new Rect(site+new Vector2(-54,28)*scale,new Vector2(108,22)*scale));
                    used.Add(new Rect(site-new Vector2(24,28)*scale,new Vector2(48,48)*scale));
                    if (p.Stock is WorkStation station && station.Assigned > 0)
                    {
                        float width = Mathf.Min(114,station.Assigned*26);
                        used.Add(new Rect(site-new Vector2(width*.5f,50)*scale,new Vector2(width,26)*scale));
                    }
                }
            foreach (var group in deliveries.Values)
            {
                if (group.members.Count == 0) continue;
                int count = group.members.Count;
                int columns = Mathf.Min(count,5);
                var size = new Vector2(columns*28+6,Mathf.CeilToInt(count/5f)*31+5);
                var center = CarrierPosition(group,size,used,lines);
                used.Add(new Rect(center-size*.5f,size));
                var plate = Tile(map,"Carriers",center.x,center.y,size.x,size.y,Ivory,15);
                UiShapes.Outline(plate.transform,"Route outline",default,size,group.color,15);
                for (int i=0;i<count;i++)
                {
                    int n = Mathf.Min(5,count-i/5*5);
                    Token(plate.transform,group.members[i],new((i%5-(n-1)*.5f)*28,size.y*.5f-20-31*(i/5)),26);
                }
            }
        }
    }
}
