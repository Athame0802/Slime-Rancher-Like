using UnityEngine;

namespace SlimeRancher
{
    internal enum GameSound
    {
        Damage,
        Jump,
        AirJump,
        Landing,
        Slide,
        Launch,
        SlimeCapture,
        SlimeRelease,
        ItemPickup,
        SlimeHop,
        SlimeEat,
        SlimeWall,
        SlimeVoice,
        Sale,
        Deposit,
        Reject,
        ThrowSoft,
        ThrowHard,
        Valve,
        Lever,
        Gate,
        Bell,
        Lantern,
        Vane,
        ProduceFarm,
        ProduceQuarry,
        ProduceSmelter,
        ProduceLaundry,
        ProduceRanch,
        ProduceCraft,
        WadeEnter,
        WadeStep,
        AnimalCapture,
        HarvestRoot,
        HarvestBranch,
        VentWarning,
        GustWarning,
        Unlock,
        SkillLearned,
        ConstructionComplete,
        WorkFarm,
        WorkQuarry,
        WorkSmelter,
        WorkLaundry,
        WorkRanch,
        WorkCraft,
        UiSlot,
        ConstructionImpact,
    }

    internal sealed class GameAudio : MonoBehaviour
    {
        internal const string MusicPath = "GameAudio/Music/";
        const string SoundPath = "GameAudio/Effects/";
        internal const float MusicVolume = .36f;
        const float FadeOutSeconds = 1.15f;
        const float FadeInSeconds = 1.6f;
        const float SuctionVolume = .45f;
        const string AmbiencePath = "GameAudio/Ambience/";

        readonly AudioSource[] spatialVoices = new AudioSource[8];
        readonly AudioClip[] effects = new AudioClip[System.Enum.GetValues(typeof(GameSound)).Length];
        readonly float[] spatialAvailableAt = new float[System.Enum.GetValues(typeof(GameSound)).Length];
        readonly AudioClip[][] footsteps = { new AudioClip[2], new AudioClip[2] };
        readonly int[] nextFootsteps = new int[2];
        AudioSource music, uiHover, playerEffects, groundEffects, suction;
        EffectVolume groundVolume, suctionVolume;
        ZoneType? musicZone;
        bool suctionHeld;
        float musicLevel, nextDamageAt, nextUiSlotAt, nextHoverAt;

        internal static void PlayUiSlot() => GameManager.Instance?.Audio.Play(GameSound.UiSlot, .55f);

        internal static void PlayUiHover()
        {
            var audio = GameManager.Instance?.Audio;
            if (!audio || !audio.uiHover || Time.unscaledTime < audio.nextHoverAt) return;
            var clip = audio.effects[(int)GameSound.UiSlot];
            if (!clip) return;
            audio.nextHoverAt = Time.unscaledTime + .055f;
            audio.uiHover.PlayOneShot(clip, .22f);
        }

        internal static void PlayConstructionImpact(Vector3 position, float weight)
        {
            float pitch = Mathf.Lerp(1.12f, .86f, weight);
            float volume = Mathf.Lerp(.43f, .68f, weight);
            GameManager.Instance?.PlaySoundAt(GameSound.ConstructionImpact, position, pitch, volume);
        }

        void OnEnable()
        {
            music = CreateSource("Region music", 30, 0f);
            music.loop = true;
            playerEffects = CreateSource("Player effects", 60, 1f);
            groundEffects = CreateSource("Ground movement", 70, 1f);
            suction = CreateSource("Air suction", 90, 0f);
            groundVolume = EffectChannel(groundEffects);
            suctionVolume = EffectChannel(suction);
            EffectChannel(playerEffects);
            uiHover = CreateSource("UI hover", 65, 1f);
            uiHover.pitch = 1.28f;
            EffectChannel(uiHover);
            suction.loop = true;
            suction.clip = Resources.Load<AudioClip>(SoundPath + "Suction");
            for (int i = 0; i < effects.Length; i++)
                effects[i] = Resources.Load<AudioClip>(SoundPath + (GameSound)i);
            for (int surface = 0; surface < footsteps.Length; surface++)
                for (int i = 0; i < footsteps[surface].Length; i++)
                    footsteps[surface][i] = LoadFootstep(surface, i);
            for (int i = 0; i < spatialVoices.Length; i++)
            {
                var voice = CreateSource("Positional effects " + (i + 1), 145, 1f);
                voice.spatialBlend = 1f;
                voice.rolloffMode = AudioRolloffMode.Linear;
                voice.minDistance = 1.5f;
                EffectChannel(voice);
                spatialVoices[i] = voice;
            }
        }

        AudioSource CreateSource(string label, int priority, float volume)
        {
            var child = transform.Find(label);
            if (child != null && child.TryGetComponent<AudioSource>(out var existing)) return existing;
            var node = new GameObject(label);
            node.transform.SetParent(transform, false);
            var source = node.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.priority = priority;
            source.volume = volume;
            source.dopplerLevel = 0f;
            return source;
        }

        static AudioClip LoadFootstep(int surface, int index) =>
            Resources.Load<AudioClip>(SoundPath + "Footstep" + (FootstepSurface)surface + (index + 1));

        static EffectVolume EffectChannel(AudioSource source) =>
            source.GetComponent<EffectVolume>() ?? source.gameObject.AddComponent<EffectVolume>();

        internal void UpdateMusic(ZoneType? zone)
        {
            float elapsed = Time.unscaledDeltaTime;
            if (musicZone == zone)
            {
                if (music.clip != null)
                    musicLevel = Mathf.MoveTowards(musicLevel, MusicVolume, MusicVolume * elapsed / FadeInSeconds);
            }
            else
            {
                musicLevel = Mathf.MoveTowards(musicLevel, 0f, MusicVolume * elapsed / FadeOutSeconds);
                if (musicLevel <= 0f)
                {
                    music.Stop();
                    musicZone = zone;
                    music.clip = zone.HasValue ? Resources.Load<AudioClip>(MusicPath + zone.Value) : null;
                    if (music.clip != null) music.Play();
                }
            }
            music.volume = musicLevel * GameOptions.MusicVolume;
        }

        internal void SetSuction(bool active)
        {
            suctionHeld = active;
            if (active && suction.clip != null && !suction.isPlaying) suction.Play();
        }

        void Update()
        {
            if (!suction.isPlaying) return;
            float target = suctionHeld ? SuctionVolume : 0f;
            float seconds = suctionHeld ? .075f : .12f;
            suctionVolume.Level = Mathf.MoveTowards(suctionVolume.Level, target, SuctionVolume * Time.unscaledDeltaTime / seconds);
            if (!suctionHeld && suctionVolume.Level <= 0f) suction.Stop();
        }

        internal void Play(GameSound sound, float volume)
        {
            var clip = effects[(int)sound];
            if (clip == null) return;
            if (sound == GameSound.Damage)
            {
                if (Time.unscaledTime < nextDamageAt) return;
                nextDamageAt = Time.unscaledTime + .38f;
            }
            if (sound == GameSound.UiSlot)
            {
                if (Time.unscaledTime < nextUiSlotAt) return;
                nextUiSlotAt = Time.unscaledTime + .065f;
            }
            playerEffects.PlayOneShot(clip, volume);
        }

        internal void PlayFootstep(FootstepSurface surface, bool sprinting)
        {
            int bank = (int)surface;
            int index = nextFootsteps[bank];
            var clip = footsteps[bank][index];
            nextFootsteps[bank] = (index + 1) % footsteps[bank].Length;
            if (clip == null) clip = footsteps[bank][index] = LoadFootstep(bank, index);
            PlayGroundClip(clip, sprinting ? .63f : .49f);
        }

        internal void PlayGroundSound(GameSound sound, float volume) => PlayGroundClip(effects[(int)sound], volume);

        internal void StopGroundSound()
        {
            if (groundEffects != null) groundEffects.Stop();
        }

        void PlayGroundClip(AudioClip clip, float volume)
        {
            if (clip == null) return;
            groundEffects.clip = clip;
            groundVolume.Level = volume;
            groundEffects.Play();
        }

        internal void PlaySpatial(GameSound sound, Vector3 position, Vector3 listener, float pitch, float volume)
        {
            float range = sound switch
            {
                GameSound.SlimeVoice => 9f,
                GameSound.WorkFarm or GameSound.WorkQuarry or GameSound.WorkSmelter or
                    GameSound.WorkLaundry or GameSound.WorkRanch or GameSound.WorkCraft => 10f,
                GameSound.Sale or GameSound.Deposit => 19f,
                GameSound.Bell => 30f,
                GameSound.ConstructionImpact => 16f,
                GameSound.Gate or GameSound.VentWarning or GameSound.GustWarning or GameSound.ConstructionComplete => 22f,
                _ => 14f,
            };
            if ((position - listener).sqrMagnitude >= range * range) return;
            int index = (int)sound;
            float now = Time.unscaledTime;
            var clip = effects[index];
            if (now < spatialAvailableAt[index] || clip == null) return;
            foreach (var voice in spatialVoices)
            {
                if (voice.isPlaying) continue;
                voice.transform.position = position;
                voice.clip = clip;
                voice.pitch = pitch;
                voice.GetComponent<EffectVolume>().Level = volume;
                voice.maxDistance = range;
                voice.Play();
                spatialAvailableAt[index] = now + (sound switch
                {
                    GameSound.SlimeVoice => 2.2f,
                    GameSound.SlimeWall => .09f,
                    GameSound.SlimeEat => .17f,
                    GameSound.Sale or GameSound.Deposit => .12f,
                    GameSound.VentWarning => .035f,
                    GameSound.ConstructionImpact => .22f,
                    GameSound.ProduceFarm or GameSound.ProduceQuarry or GameSound.ProduceSmelter or
                        GameSound.ProduceLaundry or GameSound.ProduceRanch or GameSound.ProduceCraft => .3f,
                    _ => .11f,
                });
                return;
            }
        }

        internal static void PlayThrownImpact(Collision collision, bool hard, ref byte playedContacts)
        {
            if (collision.contactCount == 0) return;
            var hit = collision.GetContact(0);
            byte contact = (byte)(hit.normal.y >= .45f ? 1 : 2);
            float speed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, hit.normal));
            if ((playedContacts & contact) != 0 || speed < .85f) return;
            playedContacts |= contact;
            GameManager.PlayWorldSound(hard ? GameSound.ThrowHard : GameSound.ThrowSoft, hit.point,
                Mathf.Lerp(.38f, .75f, Mathf.InverseLerp(.85f, 7f, speed)));
        }

        internal static void PlaceAmbience(Transform parent, string sound, Vector3 position, float range, float volume, float spread = 0f)
        {
            var clip = Resources.Load<AudioClip>(AmbiencePath + sound);
            if (clip == null) return;
            var emitter = new GameObject(sound + " ambience", typeof(AudioSource));
            emitter.transform.SetParent(parent, false);
            emitter.transform.position = position;
            var source = emitter.GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.clip = clip;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = range * .18f;
            source.maxDistance = range;
            source.spread = spread;
            source.priority = 180;
            source.dopplerLevel = 0f;
            source.volume = volume;
            EffectChannel(source);
            source.Play();
        }
    }
}
