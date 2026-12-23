using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    public sealed partial class SlimeAgent
    {
        const float MealThreshold = 35f;
        static readonly List<SlimeAgent> Transporters = new();
        static readonly HashSet<SlimeAgent> BellLinks = new();

        readonly HashSet<SupplyDepot> watchedDepots = new();
        bool mealSkillChecked, knotRefilling;
        float moonUntil;
        uint moonBatch, assignmentVersion, donorAssignment, knotFullSeen;
        SlimeAgent dawnSource, dawnDonor, dawnReceiver;
        WorkSkill dawnSkill;
        Transform greenLeaf, amberLeaf, coralLeaf;
        int lastSignal = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetMoonmistSkills()
        {
            Transporters.Clear();
            BellLinks.Clear();
        }

        bool BeforeMealSearch(float now)
        {
            if (hunger > MealThreshold)
            {
                mealSkillChecked = false;
                moonUntil = 0f;
                return false;
            }
            if (kind == SlimeKind.MoonHollow)
            {
                if (!mealSkillChecked)
                {
                    mealSkillChecked = true;
                    if (Station != null && Station.ProductionProgress >= .85f && Station.IsProducing(this))
                    {
                        moonUntil = now + 5f;
                        moonBatch = Station.BatchSerial;
                        FlashSkill();
                    }
                }
                if (now < moonUntil && Station != null && Station.BatchSerial == moonBatch && Station.IsProducing(this))
                    return true;
                if (moonUntil > 0f) nextFoodScan = 0f;
                moonUntil = 0f;
            }
            else if (kind == SlimeKind.ClayReturn && !mealSkillChecked)
            {
                mealSkillChecked = true;
                if (cargoDestination != null && cargoDestination is not Shop && !cargo.Empty &&
                    CanPerformWork && AtTransportPoint(cargoDestination))
                {
                    int count = cargo.count;
                    if (Deliver()) ReleaseGathering();
                    if (cargo.count < count) FlashSkill();
                }
            }
            return false;
        }

        void RememberMealDepot(SupplyDepot source)
        {
            if (kind != SlimeKind.FireflyDust || !(IsWorking || IsCarrying) || source == null) return;
            if (watchedDepots.Add(source)) source.WatchEmptyStock(this);
        }

        void EndMoonmistAssignment()
        {
            assignmentVersion++;
            moonUntil = 0f;
            foreach (var point in watchedDepots)
                if (point != null) point.StopWatchingEmptyStock(this);
            watchedDepots.Clear();
        }

        internal int LimitKnotLoad(StockPoint target, int max)
        {
            if (kind != SlimeKind.KnotPennant || target is not SupplyDepot depot) return max;
            if (knotFullSeen != depot.KnotFullRevision)
            {
                knotFullSeen = depot.KnotFullRevision;
                knotRefilling = false;
            }
            if (depot.Count >= 8) knotRefilling = false;
            else if (depot.Count < 4) knotRefilling = true;

            return knotRefilling ? Mathf.Clamp(8 - depot.Count - depot.ReservedIncoming, 0, max) : 0;
        }

        internal static SlimeAgent BuoyAssignedTo(StockPoint target)
        {
            foreach (var worker in Transporters)
                if (worker != null && worker.kind == SlimeKind.BuoyPack && worker.isActiveAndEnabled &&
                    !worker.IsSucked && worker.cargoDestination == target) return worker;
            return null;
        }

        bool AtTransportPoint(StockPoint point) =>
            point.WithinGatheringRange(transform.position, .43f) &&
            (gathering != point.Gathering || !hasGatheringPosition || CloseToGatheringPoint());

        bool TryPassCargo()
        {
            if (kind != SlimeKind.TransferPod || cargo.Empty || !cargoDestination.IsTransferShelf ||
                !AtTransportPoint(cargoDestination)) return false;
            foreach (var receiver in Transporters)
            {
                if (receiver == this || receiver == null || !receiver.CanPerformWork || !receiver.IsCarrying ||
                    receiver.cargoSource != cargoDestination || !receiver.cargo.Empty ||
                    !receiver.AtTransportPoint(cargoDestination)) continue;

                var portion = cargo;
                portion.count = Mathf.Min(cargo.count, receiver.CarryCapacity);
                while (portion.count > 0 && !receiver.cargoDestination.CanStore(portion)) portion.count--;
                if (portion.Empty) continue;

                receiver.cargoDestination.ReserveCargo(receiver, portion);
                receiver.cargo = portion;
                cargo.count -= portion.count;
                receiver.ShowCargo();
                receiver.ReleaseGathering();
                receiver.ClearNavigation();
                FlashSkill();
                return true;
            }
            return false;
        }

        internal bool CanBeDawnDonor => isActiveAndEnabled && !IsSucked && (IsWorking || IsCarrying) &&
            GameManager.IsInsideFactory(PickupCenter) && dawnSource == null;
        internal bool HasDawnSelection => dawnReceiver != null;
        internal bool DawnLinkActive => dawnReceiver != null && dawnReceiver.dawnSource == this &&
            CanHoldDawnLink && dawnDonor != null && dawnDonor.CanBeDawnDonor &&
            dawnDonor.assignmentVersion == donorAssignment;
        bool CanHoldDawnLink => kind == SlimeKind.DawnBell && isActiveAndEnabled &&
            !IsSucked && GameManager.IsInsideFactory(PickupCenter);

        internal bool BindDawnLink(SlimeAgent donor, SlimeAgent receiver, WorkSkill skill)
        {
            if (!CanHoldDawnLink || donor == null || receiver == null || donor == receiver ||
                skill == WorkSkill.Carrying || !donor.CanBeDawnDonor || receiver.IsSucked || !receiver.isActiveAndEnabled ||
                !GameManager.IsInsideFactory(receiver.PickupCenter) ||
                receiver.dawnSource != null && receiver.dawnSource != this ||
                Mathf.Min(3, donor.BaseSkill(skill)) <= receiver.BaseSkill(skill)) return false;
            foreach (var bell in BellLinks)
                if (bell != null && bell != this && bell.dawnDonor == receiver) return false;

            RemoveDawnLink();
            dawnDonor = donor;
            dawnReceiver = receiver;
            dawnSkill = skill;
            donorAssignment = donor.assignmentVersion;
            receiver.dawnSource = this;
            BellLinks.Add(this);
            FlashSkill();
            receiver.FlashSkill();
            return true;
        }

        void RemoveDawnLink()
        {
            if (dawnReceiver != null && dawnReceiver.dawnSource == this) dawnReceiver.dawnSource = null;
            dawnReceiver = dawnDonor = null;
            BellLinks.Remove(this);
        }

        int DawnSkillBonus(WorkSkill skill) =>
            dawnSource != null && dawnSource.dawnSkill == skill && dawnSource.DawnLinkActive
                ? Mathf.Min(3, dawnSource.dawnDonor.BaseSkill(skill)) : 0;

        internal string MoonmistStoppedReason
        {
            get
            {
                if (!(IsWorking || IsCarrying)) return "";
                if (IsEating || depot != null || nearbyFood != null || hunger <= 0f) return "배급 대기";
                if (Station != null) return Station.ProductionStopReason(this);
                if (cargo.Empty)
                {
                    if (kind == SlimeKind.KnotPennant && LimitKnotLoad(cargoDestination, CarryCapacity) == 0) return "";
                    if (cargoSource.HasTransportableStock(cargoDestination)) return "";
                    return cargoSource.Count > 0 ? "도착지 적재 불가" : "재료 부족";
                }
                var one = cargo;
                one.count = 1;
                return cargoDestination.CanAcceptReserved(this, one) ? "" : "출력 포화";
            }
        }

        void UpdateSignalLeaves()
        {
            if (kind != SlimeKind.SignalLeaf) return;
            if (greenLeaf == null)
            {
                foreach (var child in rig.GetComponentsInChildren<Transform>(true))
                    switch (child.name)
                    {
                        case "Motion_GreenLeaf": greenLeaf = child; break;
                        case "Motion_AmberLeaf": amberLeaf = child; break;
                        case "Motion_CoralLeaf": coralLeaf = child; break;
                    }
            }
            if (greenLeaf == null || amberLeaf == null || coralLeaf == null) return;
            int signal = Station == null && !IsCarrying ? 0
                : MoonmistStoppedReason.Length > 0 ? 3
                : Station != null && Station.IsProducing(this) || IsCarrying && (!cargo.Empty || IsMovingOnGround) ? 1 : 2;
            if (lastSignal == signal) return;
            if (lastSignal > 0 && signal > 0) FlashSkill();
            lastSignal = signal;
            greenLeaf.gameObject.SetActive(signal is 0 or 1);
            amberLeaf.gameObject.SetActive(signal is 0 or 2);
            coralLeaf.gameObject.SetActive(signal is 0 or 3);
        }

        void DisableMoonmistSkills()
        {
            if (kind == SlimeKind.DawnBell) RemoveDawnLink();
            Transporters.Remove(this);
            foreach (var point in watchedDepots)
                if (point != null) point.StopWatchingEmptyStock(this);
            watchedDepots.Clear();
        }
    }
}
