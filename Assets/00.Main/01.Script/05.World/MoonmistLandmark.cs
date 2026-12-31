using UnityEngine;

namespace SlimeRancher
{
    internal sealed class MoonmistLandmark : MonoBehaviour
    {
        MoonmistEncounters owner;
        int index;

        internal void Configure(MoonmistEncounters parent, int slot)
        {
            owner = parent;
            index = slot;
        }

        internal void Use(PlayerController player)
        {
            if (!GameManager.Night || owner == null) return;
            if (index != 6) { owner.Use(index); return; }
            if (!player.MeetMistLantern() && !player.GiveInvitation(ZoneType.Wetland)) return;
            var slime = GetComponent<SlimeAgent>();
            if (slime != null) slime.FlashSkill();
        }

        internal string Hint(PlayerController player, bool near)
        {
            if (!GameManager.Night || !near || owner == null) return "";
            if (index == 6) return !player.HasMistLantern ? "교감" :
                player.CanInvite(ZoneType.Wetland) ? "초대장 건네기" : "";
            return !owner.CanUse(index) ? "" : index == 5 ? "종 울리기" : "등불 켜기";
        }

        internal void Accent(Color color)
        {
            var light = gameObject.AddComponent<Light>();
            light.color = color;
            light.intensity = index == 5 ? 4.4f : 3.6f;
            light.range = index == 5 ? 8f : 5.6f;
            light.shadows = LightShadows.None;
        }
    }
}
