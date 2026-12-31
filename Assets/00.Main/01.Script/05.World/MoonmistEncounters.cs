using System;
using System.Linq;
using UnityEngine;

namespace SlimeRancher
{
    internal sealed class MoonmistEncounters : MonoBehaviour
    {
        MoonmistAtmosphere atmosphere;
        Transform model, bridgeFrom, bridgeTo, pavilion, bridge;
        readonly MoonmistLandmark[] lamps = new MoonmistLandmark[6];
        int entryProgress, islandSignals;
        bool opened, transferAppeared;
        SlimeAgent lanternGuide;

        void Start()
        {
            atmosphere = GetComponent<MoonmistAtmosphere>();
            model = transform.Find("Wetland terrain and landmarks");
            if (model == null) { enabled = false; return; }
            bridgeFrom = Marker("Feature_BridgeFrom");
            bridgeTo = Marker("Feature_BridgeTo");
            pavilion = Marker("Feature_Legend");
            bridge = transform.Find("Raised moonstone crossing");
            if (bridgeFrom == null || bridgeTo == null || pavilion == null) { enabled = false; return; }
            string[] names = { "Light_EntryLeft", "Light_EntryRight", "Light_Reed", "Light_Stone", "Light_Moss", "Feature_Bell" };
            for (int i = 0; i < names.Length; i++)
            {
                Transform anchor = Marker(names[i]);
                if (anchor == null) continue;
                var handle = new GameObject(i == 5 ? "Moonmist bell interaction" : "Moonmist lantern interaction");
                handle.transform.SetParent(transform, false);
                handle.transform.position = anchor.position;
                var box = handle.AddComponent<BoxCollider>();
                box.size = i == 5 ? new Vector3(1.2f,1.8f,1f) : new Vector3(.67f,.93f,.64f);
                lamps[i] = handle.AddComponent<MoonmistLandmark>();
                lamps[i].Configure(this, i);
            }
        }

        Transform Marker(string name) => model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        void Update()
        {
            if (transferAppeared || bridgeFrom == null || GameManager.Instance == null ||
                GameManager.Instance.PlayerZone != ZoneType.Wetland) return;
            var player = approachPlayer != null ? approachPlayer : approachPlayer = FindAnyObjectByType<PlayerController>();
            if (player == null || (player.transform.position - bridgeFrom.position).sqrMagnitude > 12f*12f) return;
            Vector3 shore = bridgeFrom.position - (bridgeTo.position - bridgeFrom.position).normalized * 1.28f;
            SpawnEncounter(SlimeKind.TransferPod, shore);
            transferAppeared = true;
        }

        PlayerController approachPlayer;

        internal int Entry => entryProgress;
        internal int Signals => islandSignals;
        internal void RestoreSignals(int entry, int signals, bool solved)
        {
            entryProgress = Mathf.Clamp(entry,0,2);
            islandSignals = signals & 7;
            opened = solved;
            for (int i=0; i<5; i++)
                if ((i < 2 ? i < entryProgress : (islandSignals & (1 << (i-2))) != 0) && lamps[i])
                    lamps[i].Accent(new Color(.46f,1f,.74f));
            if (entryProgress == 2) RestoreGuide();
        }

        internal bool SavedBridgeOpen => bridge != null && bridge.gameObject.activeSelf;

        internal void RestoreBridge()
        {
            if (bridge != null) bridge.gameObject.SetActive(true);
        }

        internal void RestoreGuide()
        {
            if (lanternGuide != null || model == null) return;
            entryProgress = 2;
            var anchor = Marker("Anchor_Entrance");
            Vector3 inward = (Marker("Anchor_Interior").position - anchor.position).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, inward);
            Vector3 rest = anchor.position + inward * 5.0f - side * 4.38f;
            lanternGuide = SpawnEncounter(SlimeKind.MistLantern, rest);
            lanternGuide.moveSpeed = 0f;
            lanternGuide.wanderRadius = 0f;
            lanternGuide.gameObject.AddComponent<MoonmistLandmark>().Configure(this, 6);
        }

        internal bool CanUse(int index)
        {
            if (!GameManager.Night || !GameManager.HasPass(ZoneType.Wetland)) return false;
            return index switch
            {
                0 or 1 => atmosphere.IsDense && entryProgress == index,
                5 => !opened && islandSignals == 7 && atmosphere.IsDense,
                _ => (islandSignals & (1 << (index - 2))) == 0
            };
        }

        internal void Use(int index)
        {
            if (!CanUse(index)) return;
            GameManager.PlayWorldSound(index == 5 ? GameSound.Bell : GameSound.Lantern, lamps[index].transform.position,
                index == 5 ? .86f : .65f);
            if (index <= 1)
            {
                entryProgress++;
                lamps[index].Accent(new Color(.46f,1f,.74f));
                if (entryProgress == 2)
                {
                    RestoreGuide();
                    lanternGuide.FlashSkill();
                }
                return;
            }
            if (index < 5)
            {
                islandSignals |= 1 << (index - 2);
                Color tint = index == 2 ? new Color(1f,.80f,.43f) : index == 3
                    ? new Color(.64f,.86f,1f) : new Color(.59f,1f,.68f);
                lamps[index].Accent(tint);
                var bell = Marker("Feature_Bell");
                Vector3 along = (bridgeTo.position - bridgeFrom.position).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, along).normalized;
                Vector3 echo = bell.position + right * ((index - 3) * 2.15f) + along * (index == 4 ? 3.8f : 1.7f);
                var signal = new GameObject("Moonmist bell mirror light",typeof(Light));
                signal.transform.SetParent(transform, false);
                signal.transform.position = echo;
                var light = signal.GetComponent<Light>();
                light.color = tint;
                light.intensity = 2.3f;
                light.range = 4.1f;
                return;
            }
            opened = true;
            lamps[5].Accent(new Color(1f,.81f,.43f));
            if (bridge != null)
            {
                bridge.gameObject.SetActive(true);
                GameManager.PlayWorldSound(GameSound.Gate, bridgeFrom.position, .64f);
            }
            SpawnEncounter(SlimeKind.DawnBell, pavilion.position).FlashSkill();
        }

        SlimeAgent SpawnEncounter(SlimeKind kind, Vector3 point)
        {
            if (Physics.Raycast(point + Vector3.up * .72f, Vector3.down, out var floor, 1.62f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floor.normal.y > .55f)
                point.y = floor.point.y + .02f;
            var agent = Instantiate(SlimeAgent.PrefabFor(kind), point, Quaternion.LookRotation(
                Vector3.ProjectOnPlane(-transform.forward, Vector3.up)), null);
            agent.wanderRadius = Mathf.Min(agent.wanderRadius, .72f);
            return agent;
        }
    }
}
