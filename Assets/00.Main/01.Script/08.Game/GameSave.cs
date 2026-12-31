using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace SlimeRancher
{
    [Serializable]
    internal sealed class GameSaveData
    {
        public int version;
        // Additive v2 fields. Older saves default to zero/null.
        public double worldSeconds;
        public bool firstCarrotShipped;
        public int mistEntry, mistSignals, vaneTurns;
        public bool windDoor;
        public WildState[] wild;
        public string scene;
        public int money, outings;
        public ZoneType[] passes, visited;
        public PlayerSave player;
        public WorkshopProgress workshop;
        public bool shellwayBridge, moonmistBridge, emberPassage;
        public PlotSave[] plots;
        public SlimeSave[] slimes;
        public PickupSave[] pickups;
    }

    [Serializable]
    internal sealed class PlayerSave
    {
        public Vector3 position;
        public float yaw, pitch, health, stamina;
        public int healthUpgrades, staminaUpgrades, selectedSlot;
        public bool doubleJump, windGlide, mistLantern, rockEarBrace, inkTrail, inMeadow, workMode;
        public InventorySlotSave[] inventory;
        public SlimeKind[] discoveries;
        public TutorialSave[] tutorials;
    }

    [Serializable]
    internal sealed class InventorySlotSave
    {
        public ItemStack[] items;
    }

    [Serializable]
    internal sealed class TutorialSave
    {
        public TutorialId id;
        public string title, instruction;
        public float goal, progress;
    }

    [Serializable]
    internal sealed class PlotSave
    {
        public bool owned;
        public int building = -1;
        public ItemStack[] stock, materials;
        public int recipe, ranchTurn;
        public int facilityNumber;
        public double labor;
        public ItemId ore;
        public ItemId[] animals, glassOutput;
        public int[] modeIds;
        public double[] modeLabor;
    }

    [Serializable]
    internal sealed class SlimeSave
    {
        public ItemStack item, cargo;
        public Vector3 position;
        public float yaw;
        public int station = -1, echo = -1, from = -1, to = -1, donor = -1, receiver = -1;
        public int workerOrder = -1;
        public WorkSkill skill;
        public bool cargoReserved;
    }

    [Serializable]
    internal sealed class WildState
    {
        public string key;
        public double start;
    }

    [Serializable]
    internal sealed class PickupSave
    {
        // One-based so saves without delivery information default to ordinary loose items.
        public int deliveryPlot;
        public float saleDelay;
        public Vector3 position;
        public ItemStack item;
    }

    internal static class GameSave
    {
        internal const int Version = 2;
        static readonly int TutorialCount = Enum.GetValues(typeof(TutorialId)).Length;
        const int MaximumFileBytes = 8 * 1024 * 1024;
        static readonly UTF8Encoding Utf8 = new(false, true);
        static GameSaveData pending;
        static bool loadFailed;
        static string SaveDirectory
        {
            get
            {
#if UNITY_EDITOR
                if (TestFolder != null) return TestFolder;
                return Path.Combine(Application.dataPath, "..", "UserSettings", "SlimeWorkshop");
#else
                return Application.persistentDataPath;
#endif
            }
        }
        static string SavePath => Path.Combine(SaveDirectory, "progress.sav");
#if UNITY_EDITOR
        internal static string TestFolder { get; set; }
#endif
        internal static bool Exists => File.Exists(SavePath) || File.Exists(SavePath + ".bak");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPending()
        {
#if UNITY_EDITOR
            TestFolder = null;
#endif
            pending = null;
            loadFailed = false;
        }

        internal static void QueueLoad(GameSaveData data) => pending = data;
        internal static void MarkLoadFailed() => loadFailed = true;

        internal static bool ConsumeLoadFailure()
        {
            bool failed = loadFailed;
            loadFailed = false;
            return failed;
        }

        internal static GameSaveData TakePending(string scene)
        {
            if (pending?.scene != scene) return null;
            var data = pending;
            pending = null;
            return data;
        }

        internal static bool TryWrite(GameSaveData data)
        {
            if (!Valid(data)) return false;
            string path = SavePath;
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(SaveDirectory);
                string encoded = Convert.ToBase64String(Utf8.GetBytes(JsonUtility.ToJson(data)));
                if (encoded.Length > MaximumFileBytes) return false;
                using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    var bytes = Utf8.GetBytes(encoded);
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(flushToDisk: true);
                }
                if (File.Exists(path))
                    File.Replace(temporary, path, TryReadFile(path, out _) ? path + ".bak" : null);
                else File.Move(temporary, path);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not save game: {ex.Message}");
                return false;
            }
            finally
            {
                try { File.Delete(temporary); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }

        internal static bool TryRead(out GameSaveData data) =>
            TryReadFile(SavePath, out data) || TryReadFile(SavePath + ".bak", out data);

        static bool TryReadFile(string path, out GameSaveData data)
        {
            data = null;
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists || file.Length <= 0 || file.Length > MaximumFileBytes) return false;
                var decoded = Utf8.GetString(Convert.FromBase64String(File.ReadAllText(path, Utf8)));
                var candidate = JsonUtility.FromJson<GameSaveData>(decoded);
                if (!Valid(candidate)) return false;
                data = candidate;
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException or ArgumentException)
            {
                return false;
            }
        }

        static bool Valid(GameSaveData data)
        {
            if (data == null || data.version != Version || !double.IsFinite(data.worldSeconds) || data.worldSeconds < 0 || data.scene != TitleScreen.GameScene || data.player == null ||
                data.workshop == null || !data.workshop.Valid() ||
                data.wild is { Length: > 10000 } ||
                data.wild != null && data.wild.Any(w => w == null || string.IsNullOrEmpty(w.key) || !double.IsFinite(w.start)) ||
                data.money < 0 || data.outings < 0 || !Defined(data.passes) || !Defined(data.visited) ||
                data.plots == null || data.plots.Length > 100 || data.slimes == null || data.slimes.Length > 4000 ||
                data.pickups == null || data.pickups.Length > 10000) return false;
            var p = data.player;
            return Finite(p.position) && float.IsFinite(p.yaw) && float.IsFinite(p.pitch) &&
                float.IsFinite(p.health) && float.IsFinite(p.stamina) &&
                p.healthUpgrades is >= 0 and <= 3 && p.staminaUpgrades is >= 0 and <= 3 &&
                p.inventory != null && p.inventory.Length is >= Inventory.SlotCount and <= Inventory.MaximumSlots &&
                p.selectedSlot >= 0 && p.selectedSlot < p.inventory.Length &&
                p.inventory.All(slot => slot != null && slot.items != null && slot.items.Length <= 1000 &&
                    slot.items.All(item => Item(item) && item.count == 1 && item.CanStackWith(slot.items[0])) &&
                    (slot.items.Length == 0 || slot.items.Length <= ItemCatalog.MaxStack(slot.items[0].id))) &&
                Defined(p.discoveries) && p.tutorials != null && p.tutorials.Length <= TutorialCount &&
                p.tutorials.All(t => t != null && Enum.IsDefined(typeof(TutorialId), t.id) &&
                    float.IsFinite(t.progress) && float.IsFinite(t.goal) && t.goal > 0f &&
                    !string.IsNullOrEmpty(t.title) && !string.IsNullOrEmpty(t.instruction)) &&
                p.tutorials.Select(t => t.id).Distinct().Count() == p.tutorials.Length &&
                data.plots.All(plot => plot != null && plot.facilityNumber >= 0 && plot.facilityNumber < int.MaxValue && (plot.building == -1 ||
                    Enum.IsDefined(typeof(BuildKind), plot.building) && plot.owned) &&
                    Items(plot.stock) && Items(plot.materials) && Defined(plot.animals) && Defined(plot.glassOutput) &&
                    Enum.IsDefined(typeof(ItemId), plot.ore) && double.IsFinite(plot.labor) && plot.labor >= 0 &&
                    plot.recipe >= 0 && plot.recipe < CraftingRecipe.Count &&
                    plot.modeIds != null && plot.modeLabor != null && plot.modeIds.Length == plot.modeLabor.Length &&
                    plot.modeIds.Length <= 1000 && plot.modeLabor.All(value => double.IsFinite(value) && value >= 0) &&
                    plot.animals.Length <= 3 && plot.animals.All(id => ItemCatalog.RanchProduct(id) != ItemId.None)) &&
                data.slimes.All(s => s != null && Finite(s.position) && float.IsFinite(s.yaw) &&
                    Item(s.item) && s.item.id == ItemId.Slime && SlimeAgent.PrefabFor(s.item.slimeKind) != null &&
                    (s.cargo.Empty || Item(s.cargo)) &&
                    Index(s.station, data.plots.Length) && Index(s.echo, data.plots.Length) &&
                    Index(s.from, data.plots.Length) && Index(s.to, data.plots.Length) &&
                    Index(s.donor, data.slimes.Length) && Index(s.receiver, data.slimes.Length) &&
                    Enum.IsDefined(typeof(WorkSkill), s.skill)) &&
                data.pickups.All(pickup => pickup != null && Item(pickup.item) && Finite(pickup.position));
        }

        static bool Index(int index, int length) => index >= -1 && index < length;
        static bool Defined<T>(T[] items) where T : struct, Enum =>
            items != null && items.Length <= 1000 && items.All(item => Enum.IsDefined(typeof(T), item));
        static bool Items(ItemStack[] items) => items != null && items.Length <= 1000 && items.All(Item);
        static bool Item(ItemStack item) => !item.Empty && item.count <= 1000 &&
            Enum.IsDefined(typeof(ItemId), item.id) && float.IsFinite(item.fullness) &&
            (item.id != ItemId.Slime || Enum.IsDefined(typeof(SlimeKind), item.slimeKind) &&
                float.IsFinite(item.slimeColor.r) && float.IsFinite(item.slimeColor.g) &&
                float.IsFinite(item.slimeColor.b) && float.IsFinite(item.slimeColor.a));
        static bool Finite(Vector3 vector) => float.IsFinite(vector.x) && float.IsFinite(vector.y) && float.IsFinite(vector.z);
    }
}
