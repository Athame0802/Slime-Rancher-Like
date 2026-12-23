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

        internal string Hint(PlayerController player, bool near) => action switch
        {
            Action.AirPouch when near && !player.HasWindGlide && NearAirPouch(player) => "E 교감",
            Action.Vane when near => "E 돌리기",
            Action.Lever when near && region.CanPullWindmillLever => "E 당기기",
            Action.Rabbit when near && rabbit.CanCatch(player.transform.position) =>
                player.Inventory.CanAdd(new ItemStack(ItemId.LiveFieldRabbit, 1)) ? "E 고기 채집 · Shift+E 생포" : "E 고기 채집",
            _ => string.Empty
        };

        internal void Use(PlayerController player)
        {
            switch (action)
            {
                case Action.AirPouch:
                    if (NearAirPouch(player)) player.MeetAirPouch();
                    break;
                case Action.Vane:
                    vane.Turn();
                    break;
                case Action.Lever:
                    region.PullWindmillLever();
                    break;
                case Action.Rabbit:
                    if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                        rabbit.TryCaptureAlive(player);
                    else rabbit.TryCatch(player.transform.position, Time.time);
                    break;
            }
        }

        bool NearAirPouch(PlayerController player) =>
            (player.transform.position - transform.position).sqrMagnitude <= 2.75f * 2.75f;

    }
}
