using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    // Each wing grows outwards one plot at a time. Only purchased rectangles belong to the factory.
    internal sealed class FactoryExpansion : MonoBehaviour
    {
        internal sealed class Plot
        {
            internal Vector3 center;
            internal bool owned;
            internal int side, row, column;
            internal Transform occupant;
            internal BuildSite Empty => occupant != null ? occupant.GetComponent<BuildSite>() : null;
            internal StockPoint Stock => occupant != null ? occupant.GetComponentInChildren<StockPoint>() : null;
            internal ManagementTable Table => occupant != null ? occupant.GetComponent<ManagementTable>() : null;
            internal string Name => Stock != null ? Stock.StockName : Table != null ? "관리 테이블" : owned ? "빈 부지" : "미구매";
            internal string Icon => Stock switch
            {
                WorkStation station => "Build" + station.Kind,
                SupplyDepot => "BuildSupply", StorageChest => "BuildStorage", Shop => "BuildShop",
                _ => Table != null ? "BuildManagement" : "Hammer"
            };
        }

        const int Columns = 2;
        internal const int Capacity = 6*Columns;
        internal float OuterEdge => Yard.extents.x + Columns*Width;
        const float Width = 14.5f;
        internal static FactoryExpansion Active { get; private set; }
        internal readonly List<Plot> plots = new();
        internal Bounds Yard { get; private set; }
        internal int Purchased { get; private set; }
        internal int Price => 120 + 80 * Purchased;
        internal int Copper => 2 + Purchased;
        internal int Iron => Purchased;
        readonly List<GameObject> walls = new();

        internal static void Install(Zone owner)
        {
            var yard = owner.transform.parent;
            if (yard == null || owner.TryGetComponent<FactoryExpansion>(out _)) return;
            var plan = owner.gameObject.AddComponent<FactoryExpansion>();
            Active = plan;
            plan.Yard = owner.GetComponent<BoxCollider>().bounds;
            foreach (Transform child in yard)
            {
                if (child.GetComponent<BuildSite>() != null || child.GetComponentInChildren<StockPoint>() != null)
                    plan.plots.Add(new Plot { center = child.position, owned = true, occupant = child });
                else if (child.name is "Side wall" or "Side coping" or "Wall pilaster" or "Wall lamp" or "WallSconce")
                    plan.walls.Add(child.gameObject);
            }
            for (int column = 1; column <= Columns; column++)
            for (int side = -1; side <= 1; side += 2)
                for (int row = -1; row <= 1; row++)
                {
                    var center = plan.Yard.center;
                    center.x += side * (plan.Yard.extents.x + Width * (column-.5f));
                    center.z += row * plan.Yard.size.z / 3f;
                    center.y = plan.Yard.min.y + .068f;
                    plan.plots.Add(new Plot { center = center, side = side, row = row, column = column });
                }
            RestHouse.Install(yard, plan.Yard);
            PartyYard.Install(plan);
            // Keep the original fifteen plot numbers stable.
            plan.plots.Sort((a,b) => (a.column > 1) != (b.column > 1) ? a.column.CompareTo(b.column) : Mathf.Abs(a.center.z - b.center.z) < 3f
                ? a.center.x.CompareTo(b.center.x) : b.center.z.CompareTo(a.center.z));
        }

        void OnDestroy() { if (Active == this) Active = null; }

        internal bool ContainsExtension(Vector3 point)
        {
            if (point.y < Yard.min.y || point.y > Yard.max.y) return false;
            foreach (var p in plots)
                if (p.side != 0 && p.owned && Mathf.Abs(point.x - p.center.x) <= Width * .5f &&
                    Mathf.Abs(point.z - p.center.z) <= Yard.size.z / 6f) return true;
            return false;
        }

        internal bool Buy(Plot plot, Inventory bag)
        {
            if (!Available(plot) || !plots.Contains(plot) ||
                bag.CountOf(ItemId.CopperIngot) < Copper || bag.CountOf(ItemId.IronIngot) < Iron ||
                !GameManager.TrySpend(Price)) return false;
            for (int i = 0; i < Copper; i++) bag.Take(ItemId.CopperIngot);
            for (int i = 0; i < Iron; i++) bag.Take(ItemId.IronIngot);
            UnlockPlot(plot);
            RebuildWalls();
            SlimeNavigation.LayoutChanged();
            return true;
        }

        void UnlockPlot(Plot plot)
        {
            Purchased++;
            plot.owned = true;
            FieldVisuals.Ground(transform.parent, "Expansion paving",
                transform.parent.InverseTransformPoint(plot.center - Vector3.up * .05f),
                new Vector3(Width, .1f, Yard.size.z / 3f), "Paving");
            CreateSite(plot);
        }

        internal static int BuildingType(Plot plot) => plot.Stock switch
        {
            WorkStation { Kind: StationKind.Ranch } => (int)BuildKind.Ranch,
            WorkStation { Kind: StationKind.Crafting } => (int)BuildKind.Crafting,
            WorkStation { Kind: StationKind.FishTank } => (int)BuildKind.FishTank,
            WorkStation station => (int)station.Kind,
            SupplyDepot => (int)BuildKind.Supply,
            StorageChest => (int)BuildKind.Storage,
            Shop => (int)BuildKind.Shop,
            _ => plot.Table != null ? (int)BuildKind.Management : -1
        };

        internal void RestoreLayout(PlotSave[] saved)
        {
            if (saved.Length != plots.Count)
                throw new System.InvalidOperationException("The saved factory layout does not match the scene.");
            for (int i = 0; i < plots.Count; i++)
            {
                var plot = plots[i];
                var state = saved[i];
                if (!state.owned) continue;
                if (!plot.owned) UnlockPlot(plot);
                if (state.building == BuildingType(plot)) continue;
                if (plot.occupant != null && plot.Empty == null)
                {
                    plot.occupant.gameObject.SetActive(false);
                    Destroy(plot.occupant.gameObject);
                    CreateSite(plot);
                }
                if (state.building >= 0) plot.Empty.RestoreBuilding((BuildKind)state.building);
            }
            if (Purchased > 0) RebuildWalls();
            Physics.SyncTransforms();
            SlimeNavigation.LayoutChanged();
        }

        void CreateSite(Plot plot)
        {
            plot.occupant = new GameObject("Build plot").transform;
            plot.occupant.SetParent(transform.parent, false);
            plot.occupant.position = plot.center;
            plot.occupant.gameObject.AddComponent<BuildSite>();
        }

        internal bool Available(Plot p) => p != null && !p.owned && p.side != 0 &&
            (p.column == 1 || plots.Exists(q => q.owned && q.side == p.side && q.row == p.row && q.column == p.column-1));

        void RebuildWalls()
        {
            foreach (var wall in walls) { wall.SetActive(false); Destroy(wall); }
            walls.Clear();
            float depth = Yard.size.z / 3f;
            foreach (var p in plots)
            {
                if (p.side == 0) continue;
                Vector3 center = p.center;
                center.y = Yard.min.y;
                if (Available(p))
                    Wall(center - Vector3.right * (p.side * Width * .5f), Vector3.left*p.side, depth);
                if (!p.owned) continue;
                if (p.column == Columns)
                    Wall(center + Vector3.right * (p.side * Width * .5f), Vector3.left*p.side, depth);
                for (int d = -1; d <= 1; d += 2)
                    if (!plots.Exists(q => q.side == p.side && q.column == p.column && q.row == p.row + d && q.owned))
                        Wall(center + Vector3.forward * (d * depth * .5f), Vector3.back*d, Width);
            }
        }

        void Wall(Vector3 position, Vector3 inward, float length)
        {
            var root = new GameObject("Expansion boundary").transform;
            walls.Add(root.gameObject);
            root.SetParent(transform.parent,false);
            root.SetPositionAndRotation(position,Quaternion.LookRotation(inward));
            var wall = WorkshopVisuals.Box(root, "Back wall",Vector3.up*1.24f,
                new Vector3(length,2.45f,.54f),0xE2BA8C,solid:true);
            WorkshopAssets.ReplaceWall(wall.transform);
            var lamp = WorkshopAssets.Place("WallSconce",root,new Vector3(0,2.05f,.48f));
            if (lamp != null) lamp.localScale = Vector3.one*.72f;
        }

        internal bool CanMove(Plot from, Plot to)
        {
            if (from == null || from.occupant == null || from.Empty != null || to == null ||
                !to.owned || to.Empty == null || to == from) return false;
            foreach (var c in Physics.OverlapBox(to.center + Vector3.up * 1.5f, new Vector3(3.4f, 1.46f, 3.4f),
                Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (c is CharacterController || c.attachedRigidbody != null) return false;
            return true;
        }

        internal bool Move(Plot from, Plot to)
        {
            if (!CanMove(from, to)) return false;
            var stock = from.Stock;
            (to.occupant, from.occupant) = (from.occupant, to.occupant);
            to.occupant.position = to.center;
            from.occupant.position = from.center;
            if (stock is WorkStation station) station.ResetMovedSeats();
            Physics.SyncTransforms();
            SlimeNavigation.LayoutChanged();
            foreach (var slime in FindObjectsByType<SlimeAgent>(FindObjectsSortMode.None))
                if (slime.IsWorking || slime.IsCarrying || GameManager.IsInsideFactory(slime.PickupCenter))
                    slime.RefreshFactoryPath();
            GameManager.ClearSelection();
            return true;
        }

        internal void Demolish(Plot plot)
        {
            if (plot == null || !plot.owned || plot.Empty != null) return;
            GameManager.ClearSelection();
            var stock = plot.Stock;
            if (stock != null)
            {
                foreach (var slime in FindObjectsByType<SlimeAgent>(FindObjectsSortMode.None))
                    slime.RemoveWorkplace(stock);
                var goods = new List<ItemStack>();
                stock.CollectContents(goods);
                if (stock is WorkStation station) station.CollectExtras(goods);
                plot.occupant.gameObject.SetActive(false);
                for (int i = 0; i < goods.Count; i++)
                {
                    float angle = i * 2.4f;
                    Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Vector3 spot = plot.center + radial * (1.1f + .22f * (i % 11)) + Vector3.up * (.6f + .35f * (i / 22));
                    FieldPickup.DropLoose(goods[i], spot, Vector3.zero);
                }
            }
            Destroy(plot.occupant.gameObject);
            CreateSite(plot);
            SlimeNavigation.LayoutChanged();
        }
    }
}
