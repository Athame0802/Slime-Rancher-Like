using UnityEngine;

namespace SlimeRancher
{
    public sealed class DewwindInteraction : MonoBehaviour
    {
        public enum Action { None = 0, AirPouch = 2, Vane = 3, Lever = 5, Rabbit = 6 }

        [SerializeField] Action action;
        [SerializeField] DewwindVane vane;
        DewwindMeadow region;
        DewwindRabbit rabbit;

        void Awake()
        {
            region = GetComponentInParent<DewwindMeadow>();
            if (action == Action.Rabbit) rabbit = GetComponentInParent<DewwindRabbit>();
        }

        internal string Hint(PlayerController player, string key)
        {
            if (key.Length == 0) return "";
            return action switch
            {
                Action.AirPouch when !player.HasWindGlide && NearAirPouch(player) => $"[{key}] 교감",
                Action.AirPouch when NearAirPouch(player) && player.CanInvite(ZoneType.Dewwind) => $"[{key}] 초대장 건네기",
                Action.Vane when !GameManager.Night => $"[{key}] 돌리기",
                Action.Lever when region.CanPullWindmillLever => $"[{key}] 당기기",
                Action.Rabbit when rabbit.CanCatch(player.transform.position) =>
                    $"[{key}] 고기 채집" + (player.Inventory.CanAdd(new ItemStack(ItemId.LiveFieldRabbit, 1))
                        ? $" · {player.Bindings.Display(PlayerCommand.Sprint)}+{key} 생포" : ""),
                _ => ""
            };
        }

        internal void Use(PlayerController player)
        {
            switch (action)
            {
                case Action.AirPouch:
                    if (NearAirPouch(player) && !player.MeetAirPouch()) player.GiveInvitation(ZoneType.Dewwind);
                    break;
                case Action.Vane:
                    vane.Turn();
                    break;
                case Action.Lever:
                    region.PullWindmillLever();
                    break;
                case Action.Rabbit:
                    if (player.Bindings.Held(PlayerCommand.Sprint))
                        rabbit.TryCaptureAlive(player);
                    else rabbit.TryCatch(player.transform.position, Time.time);
                    break;
            }
        }

        bool NearAirPouch(PlayerController player) =>
            (player.transform.position - transform.position).sqrMagnitude <= 2.75f * 2.75f;

    }
}
