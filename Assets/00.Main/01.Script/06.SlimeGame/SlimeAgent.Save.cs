using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    public sealed partial class SlimeAgent
    {
        bool belongsToPlayer;
        internal bool IncludeInSave => belongsToPlayer || IsWorking || IsCarrying;

        internal SlimeSave CaptureSave(Dictionary<StockPoint, int> plots, Dictionary<SlimeAgent, int> slimes)
        {
            int PlotOf(StockPoint point) => point != null && plots.TryGetValue(point, out int i) ? i : -1;
            int SlimeOf(SlimeAgent slime) => slime != null && slimes.TryGetValue(slime, out int i) ? i : -1;
            return new SlimeSave
            {
                item = GetItem(), position = transform.position, yaw = transform.eulerAngles.y,
                station = PlotOf(Station), echo = PlotOf(EchoStation), workerOrder = Station?.SaveWorkerOrder(this) ?? -1,
                from = PlotOf(cargoSource), to = PlotOf(cargoDestination), cargo = cargo,
                cargoReserved = cargoDestination?.HasIncomingReservation(this) == true,
                donor = SlimeOf(dawnDonor), receiver = SlimeOf(dawnReceiver), skill = dawnSkill
            };
        }

        internal void RestoreCargo(SlimeSave saved)
        {
            if (saved.cargo.Empty) return;
            if (!IsCarrying)
            {
                FieldPickup.DropLoose(saved.cargo, PickupCenter + Vector3.up * .25f, Vector3.zero);
                return;
            }
            cargo = saved.cargo;
            if (saved.cargoReserved) cargoDestination.ReserveCargo(this, cargo);
            ShowCargo();
        }
    }
}
