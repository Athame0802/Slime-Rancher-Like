using UnityEngine;

namespace SlimeRancher
{
    public sealed partial class PlayerController
    {
        SlimeAgent dawnEditor, dawnDonor, dawnReceiver;
        MoonmistBeacon beacon;
        Vector3 beaconPosition;
        float nextBeaconAt, beaconUntil;
        internal bool HasMistLantern { get; private set; }
        bool EditingDawnLink => dawnEditor != null;

        internal string DawnDraftPrompt
        {
            get
            {
                if (dawnEditor == null) return "";
                string select = Bindings.Display(PlayerCommand.Primary);
                if (dawnDonor == null) return $"새벽 종 편성 · [{select}] 제공할 일꾼 선택";
                if (dawnReceiver == null) return $"새벽 종 편성 · [{select}] 받을 슬라임 선택";
                return $"스탯 선택 · {Bindings.Display(PlayerCommand.Slot1)} 마법 · {Bindings.Display(PlayerCommand.Slot2)} 불" +
                    $" · {Bindings.Display(PlayerCommand.Slot3)} 물 · {Bindings.Display(PlayerCommand.Slot4)} 채광" +
                    $" · {Bindings.Display(PlayerCommand.Slot5)} 제작";
            }
        }

        void CloseDawnDraft() => dawnEditor = dawnDonor = dawnReceiver = null;

        void BeginDawnDraft(SlimeAgent bell)
        {
            GameManager.ClearSelection();
            dawnEditor = bell;
            dawnDonor = dawnReceiver = null;
        }

        void ReadDawnDraft()
        {
            if (Bindings.Pressed(PlayerCommand.Secondary))
            {
                CloseDawnDraft();
                return;
            }
            if (dawnReceiver == null)
            {
                if (!Bindings.Pressed(PlayerCommand.Primary) || AimTarget == null ||
                    AimTarget.GetComponentInParent<SlimeAgent>() is not SlimeAgent chosen ||
                    !GameManager.IsInsideFactory(chosen.PickupCenter)) return;
                if (dawnDonor == null)
                {
                    if (chosen.CanBeDawnDonor) dawnDonor = chosen;
                    return;
                }
                if (chosen != dawnDonor && chosen.isActiveAndEnabled && !chosen.IsSucked)
                    dawnReceiver = chosen;
                return;
            }
            WorkSkill? skill = Bindings.Pressed(PlayerCommand.Slot1) ? WorkSkill.Magic :
                Bindings.Pressed(PlayerCommand.Slot2) ? WorkSkill.Fire :
                Bindings.Pressed(PlayerCommand.Slot3) ? WorkSkill.Water :
                Bindings.Pressed(PlayerCommand.Slot4) ? WorkSkill.Mining :
                Bindings.Pressed(PlayerCommand.Slot5) ? WorkSkill.Crafting : null;
            if (!skill.HasValue) return;
            if (dawnEditor.BindDawnLink(dawnDonor, dawnReceiver, skill.Value)) CloseDawnDraft();
            else
            {
                dawnReceiver = null;
                GameManager.ShowMessage("연결할 수 있는 동료와 높일 스탯을 골라주세요.");
            }
        }

        internal bool MeetMistLantern()
        {
            if (HasMistLantern) return false;
            HasMistLantern = true;
            GameManager.Instance?.Audio.Play(GameSound.SkillLearned, .77f);
            Tutorials.Begin(TutorialId.MistLantern, "작은 등대",
                "가까운 바닥을 겨누고\n돌아올 자리에 등대를 놓으세요.", 1f);
            return true;
        }

        internal bool TryPlaceMistBeacon(RaycastHit ground, float now)
        {
            if (!HasMistLantern || now < nextBeaconAt || ground.collider == null || ground.distance > 12f ||
                ground.normal.y < .57f || ground.collider.GetComponentInParent<StockPoint>() != null ||
                ground.collider.GetComponentInParent<IFieldItem>() != null ||
                ground.collider.GetComponentInParent<RegionGate>() != null) return false;
            beaconPosition = ground.point + Vector3.up * .065f;
            beaconUntil = now + 45f;
            nextBeaconAt = now + 12f;
            if (beacon == null) beacon = MoonmistBeacon.Create();
            beacon.Place(beaconPosition);
            Tutorials.Advance(TutorialId.MistLantern, 1f);
            return true;
        }

        internal bool TryGetMistBeacon(out Vector3 position)
        {
            position = beaconPosition;
            return beacon != null && Time.time < beaconUntil;
        }

        void TickMistBeacon()
        {
            if (beacon != null && Time.time >= beaconUntil) beacon.Hide();
        }

        void RemoveMistBeacon()
        {
            if (beacon == null) return;
            Destroy(beacon.gameObject);
            beacon = null;
        }
    }
}
