using UnityEngine;

namespace SlimeRancher
{
    public sealed class ShellwayControl : MonoBehaviour
    {
        [SerializeField] ShellwayTide tide;
        [SerializeField] int control;

        internal string Hint(bool near)
        {
            if (!near) return "";
            return control switch
            {
                0 or 1 when tide.CanUseValve(Time.time) => "E 돌리기",
                2 when tide.CanUseLever(Time.time) => "E 당기기",
                3 when tide.CanBond => "E 교감",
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
