using UnityEngine;

namespace SlimeRancher
{
    internal sealed class MoonmistLandmark : MonoBehaviour
    {
        MoonmistEncounters owner;
        int index;
        bool met;

        internal void Configure(MoonmistEncounters parent, int slot)
        {
            owner = parent;
            index = slot;
        }

        internal void Use(PlayerController player)
        {
            if (owner == null) return;
            if (index != 6) { owner.Use(index); return; }
            if (met || !player.MeetMistLantern()) return;
            met = true;
            var slime = GetComponent<SlimeAgent>();
            if (slime != null) slime.FlashSkill();
            Destroy(gameObject, .80f);
        }

        internal string Hint(bool near)
        {
            if (!near || owner == null) return "";
            if (index == 6) return met ? "" : "E 교감";
            return !owner.CanUse(index) ? "" : index == 5 ? "E 종 울리기" : "E 등불 켜기";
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
