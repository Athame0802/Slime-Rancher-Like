using SlimePrototype;
using UnityEngine;

namespace SlimeRancher
{
    public sealed class ShellwayTide : MonoBehaviour
    {
        [SerializeField] Transform bay, buoy, gate, bridge, leverHandle, clockSpawn, legendarySpawn, inkEncounter, floodRestart;
        [SerializeField] Collider gateBlocker, bridgeFloor;
        [SerializeField] Transform[] shellTrail, recoveryRamps;
        [SerializeField] Transform[] valveHandles;
        [SerializeField] Renderer[] drainSignals, consoleSignals, tideMarks;

        const float Low = -4.10f, High = -.60f, PhaseSeconds = 60f, RefillSeconds = 600f;
        public const float RaisedBridgeAngle = -76f;
        static readonly Color Blue = new(.24f, .76f, .86f), Closed = new(.34f, .46f, .54f), Warning = new(1f, .65f, .22f);
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        readonly int[] alignment = new int[2];
        readonly Quaternion[] valveRest = new Quaternion[2];

        MaterialPropertyBlock lightProperties;
        Quaternion leverRest;
        float startedAt, bayY, buoyY, gateY, leverAngle, opening, nextClock, nextLegend, nextAttempt;
        bool unfold, summoning, clockPlaced, legendPlaced, inkLearned;
        int shells;
        Vector3 observer = new(10000f, 10000f, 10000f);
        RegionGate accessGate;
        SlimeAgent clock, legendary;
        ShellwayFoam foam;
        WorldWaterSurface waterSurface;
        SlimeSkillFlash inkFlash;

        void Awake()
        {
            startedAt = Time.time;
            lightProperties = new MaterialPropertyBlock();
            bayY = bay.position.y;
            waterSurface = new WorldWaterSurface(transform, transform.TransformPoint(new Vector3(-59f, 0f, -18f)), true);
            accessGate = GetComponentInParent<Zone>()?.GetComponentInChildren<RegionGate>();
            if (accessGate == null && transform.parent != null && transform.parent.parent != null)
                accessGate = transform.parent.parent.GetComponentInChildren<RegionGate>();
            buoyY = buoy.localPosition.y;
            gateY = gate.localPosition.y;
            leverRest = leverHandle.localRotation;
            for (int i = 0; i < valveRest.Length; i++) valveRest[i] = valveHandles[i].localRotation;
            bridgeFloor.enabled = false;
            gateBlocker.enabled = true;
            SetBridgePose();
            inkEncounter.gameObject.SetActive(false);
        }

        void Update() => Advance(Time.time, Time.deltaTime);
        void OnDestroy()
        {
            foam?.Dispose();
            waterSurface?.Dispose();
        }

        float Phase(float now) => Mathf.Repeat(now - startedAt, PhaseSeconds * 2f);

        internal float WaterHeight(float now)
        {
            float phase = Phase(now);
            float amount = Mathf.Min(Mathf.InverseLerp(60f, 65f, phase), Mathf.InverseLerp(120f, 115f, phase));
            return Mathf.SmoothStep(Low, High, amount);
        }

        internal bool IsLow(float now) => Phase(now) < PhaseSeconds;
        bool IsUpperMark(float now) => !IsLow(now) && WaterHeight(now) >= High - .08f;

        internal bool CanUseValve(float now) => IsLow(now) && !summoning && legendary == null && now >= nextLegend;
        internal bool CanUseLever(float now) => alignment[0] == 1 && alignment[1] == 1 && IsUpperMark(now)
            && !summoning && legendary == null && now >= nextLegend;
        internal bool CanBond => shells == 3 && !inkLearned;
        internal bool SavedBridgeOpen => unfold;

        internal void RestoreAccess(bool bridgeOpen, bool learnedInk)
        {
            inkLearned |= learnedInk;
            if (inkLearned)
            {
                shells = shellTrail.Length;
                inkEncounter.gameObject.SetActive(true);
            }
            if (!bridgeOpen) return;
            unfold = true;
            opening = 1f;
            SetBridgePose();
        }

        internal void TurnValve(int index, float now)
        {
            if ((uint)index >= alignment.Length || !CanUseValve(now)) return;
            alignment[index] = (alignment[index] + 1) % 4;
            GameManager.PlayWorldSound(GameSound.Valve, valveHandles[index].position, .72f);
        }

        internal void PullLever(float now)
        {
            if (!CanUseLever(now)) return;
            unfold = true;
            summoning = true;
            GameManager.PlayWorldSound(GameSound.Lever, leverHandle.position, .76f);
            GameManager.PlayWorldSound(GameSound.Gate, bridge.position, .66f);
        }

        internal void Bond(PlayerController player)
        {
            if (player == null) return;
            if (CanBond)
            {
                inkLearned = true;
                player.EnableInkTrail();
            }
            else if (!inkLearned || !player.GiveInvitation(ZoneType.Beach)) return;
            SlimeSkillFlash.Emit(inkEncounter.GetComponentInChildren<SlimePrototypeBody>(), inkEncounter, ref inkFlash);
        }

        internal void ObserveFeet(Vector3 feet)
        {
            observer = feet;
            if (shells == shellTrail.Length) return;
            Vector3 offset = feet - shellTrail[shells].position;
            if (Mathf.Abs(offset.y) < .65f && SlimeNavigation.Flat(offset).sqrMagnitude < 1.5f * 1.5f)
            {
                shells++;
                if (shells == shellTrail.Length) inkEncounter.gameObject.SetActive(true);
            }
        }

        internal Vector3 CurrentAt(Vector3 feet, float now)
        {
            float flood = WaterHeight(now) - feet.y;
            if (flood < .05f || !IsCoastalWater(feet)) return Vector3.zero;

            Transform target = recoveryRamps[0];
            for (int i = 1; i < recoveryRamps.Length; i++)
                if ((recoveryRamps[i].position - feet).sqrMagnitude < (target.position - feet).sqrMagnitude)
                    target = recoveryRamps[i];
            return SlimeNavigation.Flat(target.position - feet).normalized * Mathf.Lerp(1.1f, 2.8f, Mathf.Clamp01(flood));
        }

        bool IsCoastalWater(Vector3 feet)
        {
            Vector3 coastal = transform.InverseTransformPoint(feet);
            return coastal.y >= -7.2f && coastal.x is >= -111f and <= -8f &&
                coastal.z is >= -36f and <= 19f;
        }

        internal bool TryGetCoastalRecovery(Vector3 feet, out Vector3? dryGround)
        {
            dryGround = null;
            if (!IsCoastalWater(feet)) return false;
            if (floodRestart != null && TryDryGround(floodRestart.position, out var entry))
            {
                dryGround = entry;
                return true;
            }
            if (accessGate != null && TryDryGround(accessGate.transform.position - accessGate.transform.right * 1.6f,
                out var access))
            {
                dryGround = access;
                return true;
            }
            foreach (var ramp in recoveryRamps)
            {
                if (ramp == null || !TryDryGround(ramp.position, out var candidate)) continue;
                if (dryGround == null || (candidate - feet).sqrMagnitude < (dryGround.Value - feet).sqrMagnitude)
                    dryGround = candidate;
            }
            return true;
        }

        static bool TryDryGround(Vector3 sample, out Vector3 ground)
        {
            ground = default;
            if (!Physics.Raycast(sample + Vector3.up * 1.4f, Vector3.down, out var hit, 2.4f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < .64f ||
                hit.point.y < High + .12f) return false;
            ground = hit.point;
            return true;
        }

        internal void Advance(float now, float seconds)
        {
            float height = WaterHeight(now);
            waterSurface?.SetTide(height);
            var water = bay.position;
            water.y = bayY + height - Low;
            bay.position = water;
            var level = buoy.localPosition;
            level.y = buoyY + (height - Low) * .48f;
            buoy.localPosition = level;
            bool warn = Phase(now) >= 55f && IsLow(now);
            for (int i = 0; i < 2; i++)
            {
                var target = Quaternion.AngleAxis(alignment[i] * 90f, Vector3.up) * valveRest[i];
                valveHandles[i].localRotation = Quaternion.RotateTowards(valveHandles[i].localRotation, target, 335f * seconds);
                Tint(drainSignals[i], alignment[i] == 1 ? Blue : warn ? Warning : Closed);
                Tint(consoleSignals[i], alignment[i] == 1 ? Blue : Closed);
                Tint(tideMarks[i], warn ? Warning : IsUpperMark(now) ? Blue : Closed);
                Tint(shellTrail[i].GetComponent<Renderer>(), i < shells ? Blue : Closed);
            }
            Tint(shellTrail[2].GetComponent<Renderer>(), shells == 3 ? Blue : Closed);
            leverAngle = Mathf.MoveTowards(leverAngle, summoning ? 47f : 0f, 170f * seconds);
            leverHandle.localRotation = leverRest * Quaternion.AngleAxis(leverAngle, Vector3.right);

            if (unfold && opening < 1f)
            {
                opening = Mathf.MoveTowards(opening, 1f, seconds / 1.75f);
                SetBridgePose();
            }
            if (Application.isPlaying && (observer - bay.position).sqrMagnitude < 95f * 95f && Phase(now) is >= 55f and < 66f)
            {
                foam ??= new ShellwayFoam(transform);
                foam.Move(height, Mathf.InverseLerp(55f, 65f, Phase(now)), now);
            }
            UpdateEncounters(now);
        }

        void SetBridgePose()
        {
            float smooth = Mathf.SmoothStep(0f, 1f, opening);
            var gatePosition = gate.localPosition;
            gatePosition.y = gateY + 2.72f * smooth;
            gate.localPosition = gatePosition;
            bridge.localRotation = Quaternion.AngleAxis(RaisedBridgeAngle * (1f - smooth), Vector3.right);
            gateBlocker.enabled = opening < 1f;
            bridgeFloor.enabled = opening >= 1f;
        }

        void UpdateEncounters(float now)
        {
            if (clockPlaced && clock == null)
            {
                clockPlaced = false;
                nextClock = now + 90f;
            }
            if (legendPlaced && legendary == null)
            {
                legendPlaced = false;
                nextLegend = now + RefillSeconds;
                alignment[0] = alignment[1] = 0;
            }
            if (now < nextAttempt) return;
            nextAttempt = now + .45f;
            if (!clockPlaced && now >= nextClock && IsLow(now) && (observer - clockSpawn.position).sqrMagnitude <= 22f * 22f)
            {
                clock = Spawn(SlimeKind.WaterClock, clockSpawn);
                clockPlaced = clock != null;
            }
            if (!summoning || opening < 1f) return;
            legendary = Spawn(SlimeKind.FoamStamp, legendarySpawn);
            legendPlaced = legendary != null;
            summoning = !legendPlaced;
        }

        static SlimeAgent Spawn(SlimeKind kind, Transform anchor)
        {
            var prefab = SlimeAgent.PrefabFor(kind);
            if (prefab == null) return null;
            var motor = prefab.GetComponent<CharacterController>();
            Vector3 anchorPoint = anchor.position + Vector3.up * (motor.skinWidth + .045f + motor.height * .5f - motor.center.y);
            return SlimeAgent.HasSpawnClearance(prefab, anchorPoint) ? Instantiate(prefab, anchorPoint, anchor.rotation) : null;
        }

        void Tint(Renderer renderer, Color color)
        {
            lightProperties.SetColor(BaseColor, color);
            lightProperties.SetColor(Emission, color * .24f);
            renderer.SetPropertyBlock(lightProperties);
        }
    }
}
