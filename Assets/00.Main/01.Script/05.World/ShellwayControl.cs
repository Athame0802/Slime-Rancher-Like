using UnityEngine;

namespace SlimeRancher
{
    public sealed class ShellwayControl : MonoBehaviour
    {
        [SerializeField] ShellwayTide tide;
        [SerializeField] int control;

        internal string Hint(PlayerController player, bool near)
        {
            if (!near) return "";
            return control switch
            {
                0 or 1 when tide.CanUseValve(Time.time) => "돌리기",
                2 when tide.CanUseLever(Time.time) => "당기기",
                3 when tide.CanBond => "교감",
                3 when player.CanInvite(ZoneType.Beach) => "초대장 건네기",
                _ => ""
            };
        }

        internal void Use(PlayerController player)
        {
            if (control < 2) tide.TurnValve(control, Time.time);
            else if (control == 2) tide.PullLever(Time.time);
            else tide.Bond(player);
        }
    }
}
