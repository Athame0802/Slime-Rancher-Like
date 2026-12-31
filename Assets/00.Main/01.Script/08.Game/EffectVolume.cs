using UnityEngine;

namespace SlimeRancher
{
    [RequireComponent(typeof(AudioSource))]
    internal sealed class EffectVolume : MonoBehaviour
    {
        AudioSource source;
        float level;

        internal float Level
        {
            get => level;
            set
            {
                level = value;
                Apply();
            }
        }

        void Awake()
        {
            source = GetComponent<AudioSource>();
            level = source.volume;
        }

        void OnEnable()
        {
            GameOptions.EffectsVolumeChanged += Apply;
            Apply();
        }

        void OnDisable() => GameOptions.EffectsVolumeChanged -= Apply;

        void Apply() => source.volume = level * GameOptions.EffectsVolume;
    }
}
