using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    public abstract partial class StockPoint
    {
        readonly List<(StockPoint destination, SlimeAgent carrier, ItemId item, float at)> recentLoads = new();
        internal bool IsTransferShelf => CanSend && !SeparateMaterials;
        internal bool HasTransportableStock(StockPoint target) => target != null && stock.HasLoadFor(target);
        
        internal bool CanPairLoad(SlimeAgent carrier, StockPoint destination, ItemId item)
        {
            for (int i = recentLoads.Count - 1; i >= 0; i--)
            {
                var load = recentLoads[i];
                if (Time.time - load.at > 8f) break;
                if (load.carrier != null && load.carrier != carrier && load.destination == destination &&
                    load.carrier.CargoSource == this && load.carrier.CargoDestination == destination &&
                    load.item == item) return true;
            }
            return false;
        }

        void NoteOrdinaryLoad(StockPoint destination, SlimeAgent carrier, ItemId item)
        {
            int i = 0;
            while (i < recentLoads.Count && Time.time - recentLoads[i].at > 8f) i++;
            if (i > 0) recentLoads.RemoveRange(0, i);
            recentLoads.Add((destination, carrier, item, Time.time));
        }

        internal void ReserveCargo(SlimeAgent carrier, ItemStack cargo)
        {
            if (this is Shop || cargo.Empty) return;
            incoming ??= new Dictionary<SlimeAgent, ItemStack>();
            ReleaseIncoming(carrier);
            incoming.Add(carrier, cargo);
            incomingCount += cargo.count;
        }

        internal bool CanAcceptReserved(SlimeAgent carrier, ItemStack unit)
        {
            if (incoming != null && incoming.TryGetValue(carrier, out var reservation) &&
                IsReady && reservation.id == unit.id && Accepts(unit.id)) return true;
            return CanStore(unit);
        }
    }
}
