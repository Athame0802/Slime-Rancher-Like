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
                Action.Lever => "당기기",
                Action.Bond => player.HasRockEarBrace ? "초대장 건네기" : "교감",
                _ => "잠그기"
            };
        }

        internal void Use(PlayerController player) => canyon.Use(action, player, Time.time);
    }
}
