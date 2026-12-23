using UnityEngine;

namespace SlimeRancher
{
    public sealed class EmberglassControl : MonoBehaviour
    {
        public enum Action { NorthValve, SouthValve, Lever, Bond }
        [SerializeField] EmberglassCanyon canyon;
        [SerializeField] Action action;

        internal string Hint(PlayerController player, bool near)
        {
            if (!near || !canyon.CanUse(action, player, Time.time)) return "";
            return action switch
            {
                Action.Lever => "E 당기기",
                Action.Bond => "E 교감",
                _ => "E 잠그기"
            };
        }

        internal void Use(PlayerController player) => canyon.Use(action, player, Time.time);
    }
}
