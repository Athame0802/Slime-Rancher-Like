using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SlimeRancher
{
    [Flags]
    internal enum FactoryLesson
    {
        None = 0, CaptureSlime = 1, CollectCarrot = 2, PlantCarrot = 4, AssignFarm = 8,
        HarvestCarrot = 16, SellCarrot = 32, BuildDepot = 64, SupplyCarrot = 128,
        All = CaptureSlime | CollectCarrot | PlantCarrot | AssignFarm |
              HarvestCarrot | SellCarrot | BuildDepot | SupplyCarrot
    }

    internal enum TransportLesson { Waiting, Offered, Deferred, Learning, Complete }

    [Serializable]
    internal sealed class WorkshopProgress
    {
        internal const int TopPrice = 1000;
        internal const int DeliveryGoal = 3;
        internal const int InvitationCount = 5;
        internal static readonly ItemId[] PartyFoods = Enum.GetValues(typeof(ItemId)).Cast<ItemId>()
            .Where(PartyFood).OrderBy(id => ItemCatalog.IsFood(id) ? (int)ItemCatalog.CategoryOf(id) : int.MaxValue).ToArray();
        internal static int FoodGoal => PartyFoods.Length;
        internal static readonly (ItemId id, int total)[] TableParts =
        {
            (ItemId.AssemblyKit, 3), (ItemId.IronFastener, 6), (ItemId.DriveModule, 1), (ItemId.WovenWire, 2)
        };

        [SerializeField] FactoryLesson lessons;
        [SerializeField] int deliveries;
        [SerializeField] TransportLesson transport;
        [SerializeField] List<ItemId> collectedProducts = new();
        [SerializeField] List<ZoneType> invited = new();
        [SerializeField] List<ItemId> foods = new();
        [SerializeField] int kits, fasteners, drives, wires;
        [SerializeField] bool topPurchased, partyHeld, invitationsAnnounced;
        [SerializeField] bool partyInProgress;
        [SerializeField] PartyMemory memory;
        internal PartyMemory Memory => partyHeld && memory != null && memory.Valid() ? memory : null;
        internal bool PartyInProgress => partyInProgress;
        [SerializeField] bool shopFunded;
        internal bool ShopFunded => shopFunded;

        internal int ShopShortfall
        {
            get
            {
                var gm = GameManager.Instance;
                var plan = FactoryExpansion.Active;
                if (shopFunded || gm == null || plan == null || gm.IsRestoring) return 0;
                int missing = BuildSite.CostOf(BuildKind.Shop) - gm.Money;
                if (missing <= 0) return 0;
                foreach (var plot in plan.plots)
                    if (plot.Stock is Shop) return 0;
                return missing;
            }
        }

        internal void AcceptShopFunds()
        {
            int missing = ShopShortfall;
            if (missing <= 0) return;
            shopFunded = true;
            GameManager.AddMoney(missing);
        }

        internal void ShopBuilt() => shopFunded = false;

        internal bool NeedsHandover => PartyUnlocked && !invitationsAnnounced;
        internal void AnnounceInvitations() => invitationsAnnounced = PartyUnlocked;

        internal bool HasDone(FactoryLesson lesson) => (lessons & lesson) == lesson;
        internal bool PartyUnlocked => HasDone(FactoryLesson.All);
        internal bool SalesPaused => HasDone(FactoryLesson.SellCarrot) && !PartyUnlocked;
        internal int RemainingInvitations => PartyUnlocked ? InvitationCount - invited.Count : 0;
        internal bool Invited(ZoneType region) => invited.Contains(region);
        internal bool HasFood(ItemId id) => foods.Contains(id);
        internal int FoodCount => foods.Count;
        internal int Deliveries => deliveries;
        internal TransportLesson Transport => transport;
        internal bool PartyHeld => partyHeld;
        internal int TableStage => topPurchased ? 3 : !FrameReady ? 0 : DriveReady ? 2 : 1;
        bool FrameReady => kits == 3 && fasteners == 6;
        bool DriveReady => drives == 1 && wires == 2;
        bool AllReady => PartyUnlocked && invited.Count == InvitationCount && foods.Count == FoodGoal && topPurchased;
        internal bool CanStartParty => AllReady && !partyHeld && !partyInProgress;

        // Record successful actions independently so an early sale or build is never lost.
        internal void Complete(FactoryLesson lesson) => lessons |= lesson;

        internal void CollectProduct(ItemId id)
        {
            if (id == ItemId.Carrot) Complete(FactoryLesson.HarvestCarrot);
            if (PartyUnlocked && transport == TransportLesson.Waiting && !collectedProducts.Contains(id))
                collectedProducts.Add(id);
        }

        internal void Deliver(ItemId id, bool sale)
        {
            if (id == ItemId.Carrot)
                Complete(sale ? FactoryLesson.SellCarrot : FactoryLesson.SupplyCarrot);

            // Selling a stack one projectile at a time counts once until another pickup.
            if (!collectedProducts.Remove(id)) return;
            if (++deliveries == DeliveryGoal)
            {
                transport = TransportLesson.Offered;
                collectedProducts.Clear();
            }
        }

        internal void DeferTransport()
        {
            if (transport == TransportLesson.Offered) transport = TransportLesson.Deferred;
        }

        internal void LearnTransport()
        {
            if (transport is TransportLesson.Offered or TransportLesson.Deferred)
                transport = TransportLesson.Learning;
        }

        internal void CompleteTransport()
        {
            transport = TransportLesson.Complete;
            collectedProducts.Clear();
        }

        internal bool CanInvite(ZoneType region, PlayerController player) =>
            PartyUnlocked && !NeedsHandover && !Invited(region) && player.HasBond(region);

        internal bool TryInvite(ZoneType region, PlayerController player)
        {
            if (!CanInvite(region, player)) return false;
            invited.Add(region);
            return true;
        }

        static bool PartyFood(ItemId id) => ItemCatalog.IsFood(id) ||
            id is ItemId.FruitJam or ItemId.PickledMushrooms or ItemId.DriedMeat;

        internal bool TryDonateFood(ItemId id, Inventory inventory)
        {
            if (!PartyUnlocked || !PartyFood(id) || HasFood(id) || !inventory.Take(id)) return false;
            foods.Add(id);
            return true;
        }

        internal int PartsNeeded(ItemId id) => id switch
        {
            ItemId.AssemblyKit => TableParts[0].total - kits,
            ItemId.IronFastener => TableParts[1].total - fasteners,
            ItemId.DriveModule => TableParts[2].total - drives,
            ItemId.WovenWire => TableParts[3].total - wires,
            _ => 0
        };

        internal bool TryDonatePart(ItemId id, Inventory inventory)
        {
            if (!PartyUnlocked || PartsNeeded(id) <= 0 || !inventory.Take(id)) return false;
            switch (id)
            {
                case ItemId.AssemblyKit: kits++; break;
                case ItemId.IronFastener: fasteners++; break;
                case ItemId.DriveModule: drives++; break;
                case ItemId.WovenWire: wires++; break;
            }
            return true;
        }

        internal bool TryBuyTop()
        {
            if (!PartyUnlocked || TableStage != 2 || !GameManager.TrySpend(TopPrice)) return false;
            topPurchased = true;
            return true;
        }

        internal bool TryStartParty()
        {
            if (!CanStartParty) return false;
            partyInProgress = true;
            if (GameManager.Instance.SaveProgress()) return true;
            partyInProgress = false;
            return false;
        }

        internal bool CompleteParty(PartyMemory snapshot)
        {
            if (!partyInProgress || snapshot == null) return false;
            partyInProgress = false;
            partyHeld = true;
            memory = snapshot;
            if (GameManager.Instance.SaveProgress()) return true;
            memory = null;
            partyInProgress = true;
            partyHeld = false;
            return false;
        }

        internal bool Valid()
        {
            if ((lessons & ~FactoryLesson.All) != 0 || !Enum.IsDefined(typeof(TransportLesson), transport) ||
                deliveries is < 0 or > DeliveryGoal || collectedProducts == null || foods == null || invited == null)
                return false;
            if (transport != TransportLesson.Complete &&
                (transport == TransportLesson.Waiting) != (deliveries < DeliveryGoal)) return false;
            if (!PartyUnlocked && (deliveries != 0 || collectedProducts.Count != 0 || invited.Count != 0 ||
                foods.Count != 0 || kits != 0 || fasteners != 0 || drives != 0 || wires != 0)) return false;
            return kits is >= 0 and <= 3 && fasteners is >= 0 and <= 6 &&
                drives is >= 0 and <= 1 && wires is >= 0 and <= 2 &&
                (!topPurchased || FrameReady && DriveReady) && (!(partyHeld || partyInProgress) || AllReady) &&
                !(partyHeld && partyInProgress) &&
                invited.Count <= InvitationCount && invited.Distinct().Count() == invited.Count &&
                invited.All(zone => zone is ZoneType.Dewwind or ZoneType.Beach or ZoneType.Ember or ZoneType.Echolime or ZoneType.Wetland) &&
                foods.Count <= FoodGoal && foods.All(PartyFood) && foods.Distinct().Count() == foods.Count &&
                (transport == TransportLesson.Waiting || collectedProducts.Count == 0) &&
                collectedProducts.Count <= Enum.GetValues(typeof(ItemId)).Length &&
                collectedProducts.Distinct().Count() == collectedProducts.Count &&
                collectedProducts.All(id => id != ItemId.None && Enum.IsDefined(typeof(ItemId), id));
        }
    }
}
