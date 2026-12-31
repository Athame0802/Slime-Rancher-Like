using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    public sealed partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public ZoneType PlayerZone { get; private set; } = ZoneType.Grassland;
        public bool IsWorkMode { get; private set; }
        internal double WorldSeconds { get; private set; }
        internal const int DayEnd = 720, Cycle = 1200;
        internal double DayTime => WorldSeconds % Cycle;
        internal static bool Night => Instance && Instance.DayTime >= DayEnd;
        internal bool FirstCarrotShipped;
        public int Money { get; private set; }
        public SlimeAgent SelectedSlime { get; private set; }
        public StockPoint TransportSource { get; private set; }
        internal int Outing { get; private set; }

        public event Action<int> MoneyChanged;
        public event Action<bool> WorkModeChanged;
        public event Action OrderAccepted;
        public event Action<string> MessageChanged;

        readonly HashSet<ZoneType> passes = new HashSet<ZoneType>();
        readonly HashSet<ZoneType> visited = new HashSet<ZoneType>();
        Zone[] zones;
        Zone factory;
        FrontierRoutes frontierRoutes;
        Collider plains;
        PlayerController player;
        internal GameAudio Audio { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this) { enabled = false; return; }
            Instance = this;
            zones = FindObjectsByType<Zone>(FindObjectsSortMode.None);
            foreach (var zone in zones)
                if (zone.ZoneType == ZoneType.Factory) factory = zone;
            Money = 100;
            Audio = gameObject.AddComponent<GameAudio>();
        }

        void Start()
        {
            var ranch = GameObject.Find("SR_Rancher");
            var crossings = FindObjectsByType<FrontierCrossing>(FindObjectsSortMode.None);
            frontierRoutes = new FrontierRoutes(crossings);
            foreach (var route in crossings)
            {
                string bed = route.name switch
                {
                    "Shellway stepping rocks" => "CoastBed",
                    "Echolime stepping shelves" => "CaveBed",
                    _ => "WindBed",
                };
                Vector3 center = Vector3.Lerp(route.StartPoint, route.EndPoint, bed == "CaveBed" ? .76f : .5f);
                float range = Mathf.Max(17f, Vector3.Distance(route.StartPoint, route.EndPoint) * .68f);
                GameAudio.PlaceAmbience(route.transform, bed, center, range, .29f, 60f);
            }
            var boardwalk = GameObject.Find("Wetland approach boardwalk");
            if (boardwalk != null && boardwalk.TryGetComponent<Collider>(out var crossing))
                GameAudio.PlaceAmbience(boardwalk.transform, "WindBed", crossing.bounds.center, 52f, .22f, 80f);
            if (ranch != null)
            {
                var ground = ranch.transform.Find("Sculpted plains") ?? ranch.transform.Find("SR_Ground");
                if (ground != null) plains = ground.GetComponentInChildren<Collider>();
                WorkshopAssets.DressMap(ranch.transform);
            }
            gameObject.AddComponent<RegionVisibility>();
            var saved = GameSave.TakePending(gameObject.scene.path);
            if (saved != null) StartCoroutine(RestoreProgress(saved));
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8)) AddMoney(1000);
        }
#endif

        Light daylight;
        float daylightIntensity;
        Color daylightColor;
        Quaternion daylightRotation;

        void UpdateSky()
        {
            float t = (float)DayTime;
            float night = Mathf.SmoothStep(0,1,Mathf.InverseLerp(675,765,t)) *
                          (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1140,1200,t)));
            float dusk = Mathf.Clamp01(1-Mathf.Abs(t-682)/65);
            Shader.SetGlobalVector("_RanchTwilight",new Vector4(night,dusk,0,0));
            if (!daylight)
            {
                daylight = RenderSettings.sun;
                if (!daylight) return;
                daylightIntensity = daylight.intensity;
                daylightRotation = daylight.transform.rotation;
                daylightColor = daylight.color;
            }
            daylight.color = Color.Lerp(Color.Lerp(daylightColor,new Color(1,.61f,.39f),dusk),
                new Color(.52f,.68f,1),night);
            daylight.intensity = daylightIntensity * (1-.56f*night-.16f*dusk);
            daylight.transform.rotation = Quaternion.AngleAxis(44f*Mathf.Sin(t*Mathf.PI*2/Cycle),Vector3.up) * daylightRotation;
        }

        void LateUpdate()
        {
            if (!IsRestoring && !Resting && !justRested) WorldSeconds += Time.deltaTime;
            UpdateSky();
            if (!Resting && !justRested) TickAutoSave();
            justRested = false;
            if (Time.deltaTime > 0f) SlimeNavigation.ProcessPaths();
            Audio.UpdateMusic(player != null && player.isActiveAndEnabled
                ? MusicZoneAt(player.transform.position, player.FeetPosition, player.InDewwind)
                : null);
        }

        internal void FollowPlayer(PlayerController controller) => player = controller;

        internal void PlaySoundAt(GameSound sound, Vector3 position, float pitch, float volume = .62f)
        {
            if (player != null && player.isActiveAndEnabled && player.CameraTransform != null)
                Audio.PlaySpatial(sound, position, player.CameraTransform.position, pitch, volume);
        }

        internal static void PlayWorldSound(GameSound sound, Vector3 position, float volume = .62f) =>
            Instance?.PlaySoundAt(sound, position, 1f, volume);

        void OnDestroy()
        {
            if (Resting) EndFastForward();
            if (Instance == this) Shader.SetGlobalVector("_RanchTwilight", Vector4.zero);
            if (Instance == this) SlimeNavigation.ResetRequests();
            if (Instance == this) Instance = null;
        }

        internal bool CheckFrontierCrossing(Vector3 feet, bool grounded, out Vector3 recovery)
        {
            recovery = default;
            return frontierRoutes != null && frontierRoutes.CheckCrossings(feet, grounded, out recovery);
        }

        internal bool TryGetFactoryEntrance(out Vector3 ground, out Quaternion rotation)
        {
            ground = default;
            rotation = Quaternion.identity;
            if (factory == null || factory.transform.parent == null) return false;
            var yard = factory.transform.parent;
            Vector3 gate = Vector3.zero;
            int pillars = 0;
            foreach (Transform part in yard)
            {
                if (part.name != "Entrance pillar") continue;
                gate += yard.InverseTransformPoint(part.position);
                pillars++;
            }
            if (pillars == 0) return false;
            gate /= pillars;
            gate.y = 0f;
            ground = yard.TransformPoint(gate + Vector3.forward * 2.2f);
            rotation = Quaternion.LookRotation(-yard.forward, Vector3.up);
            return true;
        }

        public static void AddMoney(int amount)
        {
            if (Instance == null) return;
            Instance.Money += amount;
            Instance.MoneyChanged?.Invoke(Instance.Money);
        }

        public static bool TrySpend(int amount)
        {
            if (Instance == null || amount < 0 || Instance.Money < amount) return false;
            AddMoney(-amount);
            return true;
        }

        public static bool HasPass(ZoneType zone) => Instance != null && Instance.passes.Contains(zone);
        internal static bool HasVisited(ZoneType zone) => Instance != null && Instance.visited.Contains(zone);
        internal static bool HasRegion(ZoneType type) => Instance != null &&
            Array.Exists(Instance.zones, zone => zone != null && zone.ZoneType == type);

        public static void Unlock(ZoneType zone)
        {
            if (Instance != null && Instance.passes.Add(zone))
                Instance.Audio.Play(GameSound.Unlock, .78f);
        }

        public static bool IsInsideFactory(Vector3 position) =>
            Instance != null && Instance.factory != null && Instance.factory.Contains(position);

        public static string ZoneName(ZoneType type) => type switch
        {
            ZoneType.Factory => "공장", ZoneType.Beach => "조개물길 해안", ZoneType.Ember => "잔불유리 협곡",
            ZoneType.Echolime => "울림석회 동굴", ZoneType.Dewwind => "이슬바람 초지",
            ZoneType.Wetland => "달안개 습지", _ => "초원"
        };

        public void UpdatePlayerZone(Vector3 position)
        {
            ZoneType next = FindPlayerZone(position) ?? ZoneType.Grassland;
            if (RequiresPass(next)) visited.Add(next);
            if (PlayerZone == next) return;
            if (PlayerZone == ZoneType.Factory && next != ZoneType.Factory) Outing++;
            PlayerZone = next;
            if (next != ZoneType.Factory && IsWorkMode) SetWorkMode(false);
        }

        ZoneType? FindPlayerZone(Vector3 position)
        {
            bool insideGrassland = false;
            foreach (var zone in zones)
            {
                if (zone == null || !zone.Contains(position)) continue;
                if (zone.ZoneType == ZoneType.Grassland)
                {
                    insideGrassland = true;
                    continue;
                }
                if (!RequiresPass(zone.ZoneType) || HasPass(zone.ZoneType)) return zone.ZoneType;
            }
            return insideGrassland ? ZoneType.Grassland : null;
        }

        static bool RequiresPass(ZoneType zone) =>
            zone is ZoneType.Beach or ZoneType.Ember or ZoneType.Echolime or ZoneType.Wetland;

        internal ZoneType? MusicZoneAt(Vector3 position, Vector3 feet, bool inDewwind)
        {
            if (frontierRoutes != null && frontierRoutes.IsOnApproach(feet)) return null;
            if (inDewwind) return ZoneType.Dewwind;
            var region = FindPlayerZone(position);
            if (region.HasValue) return region;

            // The grassland floor extends beyond the small volume that places meadow grass.
            if (plains != null && Physics.Raycast(feet + Vector3.up * .2f, Vector3.down, out var floor, 3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floor.collider == plains)
                return ZoneType.Grassland;
            return null;
        }

        public static void TryToggleWorkMode()
        {
            if (Instance == null) return;
            if (!Instance.IsWorkMode && Instance.PlayerZone != ZoneType.Factory)
            {
                ShowMessage("지시 모드는 공장 안에서 사용할 수 있습니다.");
                return;
            }
            Instance.SetWorkMode(!Instance.IsWorkMode);
        }

        public void SetWorkMode(bool on)
        {
            if (on == IsWorkMode || (on && PlayerZone != ZoneType.Factory)) return;
            IsWorkMode = on;
            if (!on) ClearSelection();
            WorkModeChanged?.Invoke(on);
        }

        public static void SelectSlime(SlimeAgent slime)
        {
            if (Instance == null || !Instance.IsWorkMode || slime == null) return;
            if (Instance.SelectedSlime == slime) return;
            ClearSelection();
            Instance.SelectedSlime = slime;
            slime.SetSelected(true);

        }

        public static void AssignSelected(WorkStation station)
        {
            if (Instance == null || !Instance.IsWorkMode || station == null) return;
            var slime = Instance.SelectedSlime;
            if (slime == null) { ShowMessage("먼저 슬라임을 골라야 합니다."); return; }
            if (!station.IsReady) { ShowMessage(station.StockName + " 공사가 진행 중입니다."); return; }
            if (!station.HasRequiredSkill(slime))
            {
                ShowMessage(station.RequiredSkillName + " 스탯이 있는 슬라임만 " + station.StockName + "에 배정할 수 있습니다.");
                return;
            }
            if (!station.Assign(slime)) { ShowMessage("작업장에 빈 자리가 없습니다."); return; }
            if (station.Kind == StationKind.Farm) Instance.Workshop.Complete(FactoryLesson.AssignFarm);
            ClearSelection();
            Instance.OrderAccepted?.Invoke();

        }

        internal static void SetWindEchoTarget(WorkStation station)
        {
            if (Instance == null || !Instance.IsWorkMode) return;
            var slime = Instance.SelectedSlime;
            if (slime == null || slime.Kind != SlimeKind.Windseed) return;
            if (slime.Station == null)
            {
                ShowMessage("바람씨앗 슬라임을 먼저 작업장에 배치하세요.");
                return;
            }
            if (station == slime.Station)
            {
                slime.SetEchoStation(null);
                ShowMessage("바람 분신의 보조 작업장을 해제했습니다.");
            }
            else
            {
                if (station == null || !station.IsReady || !station.HasRequiredSkill(slime) || station.Assigned >= station.WorkerCapacity)
                {
                    ShowMessage("필요 스탯을 갖추고 빈자리가 있는 보조 작업장을 고르세요.");
                    return;
                }
                slime.SetEchoStation(station);
                ShowMessage(station.StockName + "에 바람 분신을 연결했습니다.");
            }
            ClearSelection();
            Instance.OrderAccepted?.Invoke();
        }

        public static void SetTransportPoint(StockPoint point)
        {
            if (Instance == null || !Instance.IsWorkMode || point == null) return;
            if (point is WorkStation station && !station.IsReady || point is Shop shop && !shop.IsReady)
            {
                ShowMessage(point.StockName + " 공사가 진행 중입니다.");
                return;
            }
            var slime = Instance.SelectedSlime;
            if (slime == null || slime.carrying <= 0) { ShowMessage("운반 스탯이 있는 슬라임을 골라야 합니다."); return; }
            if (Instance.TransportSource == null)
            {
                if (!point.CanSend) { ShowMessage("물품을 내보낼 수 있는 출발지를 골라야 합니다."); return; }
                Instance.TransportSource = point;
                return;
            }
            var source = Instance.TransportSource;
            if (!slime.AssignRoute(source, point))
            {
                ShowMessage("서로 다른 건축물 두 곳을 골라야 합니다.");
                return;
            }
            Instance.Workshop.CompleteTransport();
            ClearSelection();
            Instance.OrderAccepted?.Invoke();

        }

        public static void ClearSelection()
        {
            if (Instance == null) return;
            if (Instance.SelectedSlime != null) Instance.SelectedSlime.SetSelected(false);
            Instance.SelectedSlime = null;
            Instance.TransportSource = null;
        }

        public static void ShowMessage(string message) => Instance?.MessageChanged?.Invoke(message);
    }
}
