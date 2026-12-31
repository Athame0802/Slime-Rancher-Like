using System;
using SlimePrototype;
using UnityEngine;

namespace SlimeRancher
{
    public sealed class EmberglassCanyon : MonoBehaviour
    {
        [Serializable] sealed class Vent
        {
            public Transform opening;
            public Renderer fissure;
            public ParticleSystem plume;
            public float offset;
            [NonSerialized] public int lastHit = int.MinValue;
            [NonSerialized] public int lastWarning = int.MinValue;
            [NonSerialized] public int lastVisual = -1;
        }

        [SerializeField] Vent[] vents;
        [SerializeField] Transform shelf, exceptionalSpot, legendarySpot, bond;
        [SerializeField] Transform[] valveWheels;
        [SerializeField] Transform leverHandle;
        [SerializeField] Renderer[] valveLamps, panelLamps;
        [SerializeField] GameObject[] heatBarriers;

        const float VentCycle = 10f;
        const float ExceptionalRefill = 90f, LegendaryRefill = 600f;
        static readonly Color Warm = new(1f, .34f, .14f), Cool = new(.23f, .83f, .93f);
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        readonly bool[] valves = new bool[2];
        readonly Quaternion[] valveRest = new Quaternion[2];
        MaterialPropertyBlock tint;
        Quaternion leverRest;
        PlayerController player;
        SlimePrototypeBody bondBody;
        SlimeSkillFlash bondFlash;
        SlimeAgent exceptional, legendary;
        float started, nextExceptional, nextLegendary, nextCheck;
        bool exceptionalPlaced, legendaryPlaced, summoning, opened, bondReady;
        bool crossedCenter;
        int enteredFrom;

        void Awake()
        {
            started = Time.time;
            tint = new MaterialPropertyBlock();
            for (int i = 0; i < valveWheels.Length; i++) valveRest[i] = valveWheels[i].localRotation;
            leverRest = leverHandle.localRotation;
            for (int i = 0; i < vents.Length; i++)
            {
                var vent = vents[i];
                vent.fissure = EmberglassCrater.Install(vent.opening, vent.fissure, i);
                if (vent.plume.isPlaying) vent.plume.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            bond.gameObject.SetActive(false);
        }

        void Start() => player = FindAnyObjectByType<PlayerController>();

        void Update()
        {
            if (player != null) Advance(player, Time.time, Time.deltaTime);
        }

        internal void Advance(PlayerController observer, float now, float seconds)
        {
            if (!GameManager.HasPass(ZoneType.Ember)) return;
            Vector3 feet = observer.FeetPosition;
            for (int i = 0; i < vents.Length; i++)
                UpdateVent(vents[i], observer, feet, now);
            ObserveTraining(vents[0], feet, observer.IsGrounded, now);
            AnimateHardware(seconds);
            if (now < nextCheck) return;
            nextCheck = now + .35f;
            UpdateEncounters(observer, feet, now);
        }

        float Phase(Vent vent, float now) => Mathf.Repeat(now - started + vent.offset, VentCycle);

        void UpdateVent(Vent vent, PlayerController observer, Vector3 feet, float now)
        {
            float phase = Phase(vent, now);
            int visual = phase < 3f ? 0 : phase < 5f ? 1 : 2;
            var contact = feet - vent.opening.position;
            bool nearby = contact.sqrMagnitude < 62f * 62f;
            int shown = nearby ? visual : 2;
            if (shown != vent.lastVisual)
            {
                vent.lastVisual = shown;
                Tint(vent.fissure, shown == 2 ? new Color(.37f, .17f, .14f) : Warm,
                    shown == 1 ? 2.4f : shown == 0 ? .85f : .12f);
                var emission = vent.plume.emission;
                emission.enabled = shown != 2;
                emission.rateOverTime = shown == 1 ? 22f : 5f;
                var main = vent.plume.main;
                main.startSpeed = shown == 1 ? new ParticleSystem.MinMaxCurve(1.8f, 3.7f) : new ParticleSystem.MinMaxCurve(.25f, .55f);
                if (shown != 2 && !vent.plume.isPlaying) vent.plume.Play();
                if (shown == 2 && vent.plume.isPlaying) vent.plume.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            int cycle = Mathf.FloorToInt((now - started + vent.offset) / VentCycle);
            if (phase is >= 2f and < 3f && vent.lastWarning != cycle && contact.sqrMagnitude < 18f * 18f)
            {
                vent.lastWarning = cycle;
                GameManager.PlayWorldSound(GameSound.VentWarning, vent.opening.position, .85f);
            }
            if (visual != 1 || vent.lastHit == cycle || Mathf.Abs(contact.y) > 1.15f ||
                SlimeNavigation.Flat(contact).sqrMagnitude >= EmberglassCrater.HazardRadius * EmberglassCrater.HazardRadius) return;
            vent.lastHit = cycle;
            observer.TakeCanyonBlast(contact.sqrMagnitude > .014f ? contact : observer.transform.forward);
        }

        void ObserveTraining(Vent training, Vector3 feet, bool grounded, float now)
        {
            if (bondReady) return;
            Vector3 gap = feet - training.opening.position;
            if (!grounded || Mathf.Abs(gap.y) > .5f || Mathf.Abs(gap.x) > 2.6f || Mathf.Abs(gap.z) > 1.45f ||
                Phase(training, now) < 5f)
            {
                enteredFrom = 0;
                crossedCenter = false;
                return;
            }
            if (Mathf.Abs(gap.x) < .60f && Mathf.Abs(gap.z) < .95f && enteredFrom != 0)
                crossedCenter = true;
            if (Mathf.Abs(gap.x) < 1.05f) return;
            int side = gap.x > 0f ? 1 : -1;
            if (enteredFrom == 0) enteredFrom = side;
            else if (side != enteredFrom && crossedCenter)
            {
                bondReady = true;
                bond.gameObject.SetActive(true);
            }
        }

        internal bool SavedPassageOpen => opened;

        internal void RestoreBond()
        {
            bondReady = true;
            bond.gameObject.SetActive(true);
        }

        internal void RestorePassage()
        {
            opened = true;
            foreach (var barrier in heatBarriers) barrier.SetActive(false);
        }

        internal bool CanUse(EmberglassControl.Action action, PlayerController observer, float now)
        {
            if (!GameManager.HasPass(ZoneType.Ember) || observer == null) return false;
            return action switch
            {
                EmberglassControl.Action.Bond => bondReady && (!observer.HasRockEarBrace || observer.CanInvite(ZoneType.Ember)),
                EmberglassControl.Action.Lever => valves[0] && valves[1] && !summoning && legendary == null && now >= nextLegendary,
                _ => !valves[(int)action] && !summoning && legendary == null && now >= nextLegendary
            };
        }

        internal void Use(EmberglassControl.Action action, PlayerController observer, float now)
        {
            if (!CanUse(action, observer, now)) return;
            if (action == EmberglassControl.Action.Bond)
            {
                if (observer.LearnRockEarBrace() || observer.GiveInvitation(ZoneType.Ember))
                {
                    bondBody = bond.GetComponentInChildren<SlimePrototypeBody>();
                    SlimeSkillFlash.Emit(bondBody, bond, ref bondFlash);
                }
                return;
            }
            if (action != EmberglassControl.Action.Lever)
            {
                int index = (int)action;
                valves[index] = true;
                GameManager.PlayWorldSound(GameSound.Valve, valveWheels[index].position, .72f);
                return;
            }
            summoning = true;
            GameManager.PlayWorldSound(GameSound.Lever, leverHandle.position, .76f);
            RestorePassage();
            if (heatBarriers.Length > 0)
                GameManager.PlayWorldSound(GameSound.Gate, heatBarriers[0].transform.position, .62f);
        }

        void AnimateHardware(float seconds)
        {
            for (int i = 0; i < valves.Length; i++)
            {
                var pose = valveRest[i] * Quaternion.AngleAxis(valves[i] ? 90f : 0f, Vector3.forward);
                valveWheels[i].localRotation = Quaternion.RotateTowards(valveWheels[i].localRotation, pose, seconds * 165f);
                Tint(valveLamps[i], valves[i] ? Cool : Warm, valves[i] ? 1.3f : .35f);
                Tint(panelLamps[i], valves[i] ? Cool : Warm, valves[i] ? 1.3f : .35f);
            }
            var leverPose = leverRest * Quaternion.AngleAxis(opened ? -42f : 0f, Vector3.forward);
            leverHandle.localRotation = Quaternion.RotateTowards(leverHandle.localRotation, leverPose, seconds * 145f);
        }

        void UpdateEncounters(PlayerController observer, Vector3 feet, float now)
        {
            if (exceptionalPlaced && exceptional == null)
            {
                exceptionalPlaced = false;
                nextExceptional = now + ExceptionalRefill;
            }
            if (legendaryPlaced && legendary == null)
            {
                legendaryPlaced = false;
                nextLegendary = now + LegendaryRefill;
                valves[0] = valves[1] = false;
            }
            Vector3 foot = feet - shelf.position;
            bool onShelf = observer.HasDoubleJump && observer.IsGrounded && Mathf.Abs(foot.y) < .28f &&
                Mathf.Abs(foot.x) < 2.8f && foot.z is > -1.45f and < 3.4f;
            if (!exceptionalPlaced && now >= nextExceptional && onShelf)
            {
                exceptional = Spawn(SlimeKind.HeatShieldGlass, exceptionalSpot);
                exceptionalPlaced = exceptional != null;
            }
            if (!summoning) return;
            legendary = Spawn(SlimeKind.SunsetWick, legendarySpot);
            legendaryPlaced = legendary != null;
            summoning = !legendaryPlaced;
        }

        static SlimeAgent Spawn(SlimeKind kind, Transform point)
        {
            var prefab = SlimeAgent.PrefabFor(kind);
            if (prefab == null) return null;
            var capsule = prefab.GetComponent<CharacterController>();
            Vector3 position = point.position + Vector3.up *
                (capsule.height * .5f - capsule.center.y + capsule.skinWidth + .045f);
            return SlimeAgent.HasSpawnClearance(prefab, position) ? Instantiate(prefab, position, point.rotation) : null;
        }

        void Tint(Renderer renderer, Color color, float emission)
        {
            if (renderer == null) return;
            tint.SetColor(BaseColor, color);
            tint.SetColor(EmissionColor, color * emission);
            renderer.SetPropertyBlock(tint);
        }
    }
}
