using System;
using System.Linq;
using UnityEngine;

namespace SlimeRancher
{
    internal sealed class MoonmistEncounters : MonoBehaviour
    {
        MoonmistAtmosphere atmosphere;
        Transform model, bridgeFrom, bridgeTo, pavilion;
        readonly MoonmistLandmark[] lamps = new MoonmistLandmark[6];
        int entryProgress, islandSignals;
        bool opened, transferAppeared;

        void Start()
        {
            atmosphere = GetComponent<MoonmistAtmosphere>();
            model = transform.Find("Wetland terrain and landmarks");
            if (model == null) { enabled = false; return; }
            bridgeFrom = Marker("Feature_BridgeFrom");
            bridgeTo = Marker("Feature_BridgeTo");
            pavilion = Marker("Feature_Legend");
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

        internal bool CanUse(int index)
        {
            if (!GameManager.HasPass(ZoneType.Wetland)) return false;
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
            if (index <= 1)
            {
                entryProgress++;
                lamps[index].Accent(new Color(.46f,1f,.74f));
                if (entryProgress == 2)
                {
                    var anchor = Marker("Anchor_Entrance");
                    Vector3 inward = (Marker("Anchor_Interior").position - anchor.position).normalized;
                    Vector3 side = Vector3.Cross(Vector3.up, inward);
                    Vector3 rest = anchor.position + inward * 5.0f - side * 4.38f;
                    var slime = SpawnEncounter(SlimeKind.MistLantern, rest);
                    slime.gameObject.AddComponent<MoonmistLandmark>().Configure(this, 6);
                    slime.FlashSkill();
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
            RaiseBridge();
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

        void RaiseBridge()
        {
            var walkway = new GameObject("Raised moonstone crossing");
            walkway.transform.SetParent(transform, false);
            Vector3 from = bridgeFrom.position, to = bridgeTo.position;
            var art = model.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r => r.name.StartsWith("Walk_MossFerry_", StringComparison.Ordinal));
            float segment = Vector3.Distance(from,to) / 7f;
            Vector3 forward = Vector3.ProjectOnPlane(to-from, Vector3.up).normalized;
            for (int i = 0; i <= 7; i++)
            {
                var stone = new GameObject("Raised moss stone", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
                stone.transform.SetParent(walkway.transform, false);
                stone.transform.SetPositionAndRotation(Vector3.Lerp(from,to,i/7f), Quaternion.LookRotation(forward));
                var mesh = StoneMesh(segment * .73f);
                stone.GetComponent<MeshFilter>().sharedMesh = mesh;
                stone.GetComponent<MeshCollider>().sharedMesh = mesh;
                if (art != null) stone.GetComponent<MeshRenderer>().sharedMaterial = art.sharedMaterial;
                bridgeMeshes.Add(mesh);
            }
        }

        readonly System.Collections.Generic.List<Mesh> bridgeMeshes = new();
        void OnDestroy()
        {
            foreach (var mesh in bridgeMeshes) Destroy(mesh);
        }

        static Mesh StoneMesh(float depth)
        {
            const int count = 10;
            var vertices = new Vector3[count * 2 + 2];
            var faces = new int[count * 12];
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count;
                float rim = 1f + .07f * Mathf.Sin(i * 5.31f);
                var point = new Vector3(Mathf.Cos(angle) * 1.51f * rim, 0f, Mathf.Sin(angle) * depth);
                vertices[i] = point;
                vertices[count+i] = point * .83f - Vector3.up * .30f;
                int next = (i+1)%count, j = i*12;
                faces[j] = 2*count; faces[j+1] = next; faces[j+2] = i;
                faces[j+3] = i; faces[j+4] = next; faces[j+5] = count+next;
                faces[j+6] = i; faces[j+7] = count+next; faces[j+8] = count+i;
                faces[j+9] = 2*count+1; faces[j+10] = count+i; faces[j+11] = count+next;
            }
            vertices[2*count+1] = Vector3.down * .30f;
            var mesh = new Mesh { name = "Faceted moonstone step", vertices = vertices, triangles = faces };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
