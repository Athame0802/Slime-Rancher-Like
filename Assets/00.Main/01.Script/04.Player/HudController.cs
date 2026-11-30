using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimeRancher
{
    public sealed class HudController : MonoBehaviour
    {
        public PlayerController player;

        internal static readonly Color Ink = new Color32(44, 75, 65, 255);
        internal static readonly Color Soft = new Color32(72, 96, 84, 255);
        static readonly Vector2 Center = Vector2.one * 0.5f;
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        readonly Image[] slots = new Image[Inventory.SlotCount];
        readonly Image[] icons = new Image[Inventory.SlotCount];
        readonly TMP_Text[] names = new TMP_Text[Inventory.SlotCount];
        readonly TMP_Text[] quantities = new TMP_Text[Inventory.SlotCount];
        TMP_Text region, money, message, targetHint, health, stamina;
        Image healthFill, staminaFill, reticle, toast, hammer;
        internal WorkshopMenu Menu { get; private set; }
        RectTransform safe;
        GameManager gm;
        float messageUntil;
        Rect previousSafe;

        void Start()
        {
            if (player == null) player = GetComponent<PlayerController>();
            gm = GameManager.Instance;
            var root = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 810);
            scaler.matchWidthOrHeight = 0.65f;
            safe = Rect(root.transform, "Safe area", Center, Vector2.zero, Vector2.zero);

            Vector2 leftTop = new Vector2(0f, 1f);
            var area = Box(safe, "Region card", leftTop, new Vector2(112, -49), new Vector2(176, 48), "Panel", true);
            region = Label(area.rectTransform, "Region", Vector2.zero, new Vector2(146, 36), 20, Ink, true);
            var wallet = Box(safe, "Wallet", Vector2.one, new Vector2(-126, -50), new Vector2(200, 54), "Panel", true);
            Box(wallet.rectTransform, "Coin", Center, new Vector2(-65, 1), new Vector2(58, 58), "Coin");
            money = Label(wallet.rectTransform, "Balance", new Vector2(19, 0), new Vector2(130, 40), 24, Ink, true);

            var vitals = Box(safe, "Player vitals", Vector2.zero, new Vector2(136, 73), new Vector2(232, 102), "Panel", true);
            (healthFill, health) = Gauge(vitals.rectTransform, "체력", "Heart", "HealthBar", 21f);
            (staminaFill, stamina) = Gauge(vitals.rectTransform, "기력", "Energy", "StaminaBar", -21f);

            reticle = Box(safe, "Reticle", Center, Vector2.zero, new Vector2(13, 13), "Reticle");
            targetHint = Label(safe, "Target hint", new Vector2(0, -42), new Vector2(680, 55), 19, Color.white, true);
            targetHint.outlineColor = new Color32(42, 62, 54, 255);
            targetHint.outlineWidth = 0.21f;

            var inventory = Box(safe, "Inventory tray", Bottom, new Vector2(0, 73), new Vector2(470, 100), "Panel", true);
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = Box(inventory.rectTransform, "Slot " + (i + 1), Center,
                    new Vector2((i - (slots.Length - 1) * 0.5f) * 112, 0), new Vector2(104, 82), "Slot", true);
                var parent = slots[i].rectTransform;
                Label(parent, "Slot number", new Vector2(-34, 25), new Vector2(21, 20), 14, Soft).text = (i + 1).ToString();
                icons[i] = Box(parent, "Item icon", Center, new Vector2(0, 8), new Vector2(45, 45));
                names[i] = Label(parent, "Item name", new Vector2(0, -25), new Vector2(97, 24), 16, Ink);
                quantities[i] = Label(parent, "Count", new Vector2(32, 25), new Vector2(35, 19), 13, Ink, true);
            }

            toast = Box(safe, "Failure notice", Bottom, new Vector2(0, 156), new Vector2(450, 45), "Toast", true);
            Box(toast.rectTransform, "Notice icon", Center, new Vector2(-199, 0), new Vector2(25, 25), "Notice");
            message = Label(toast.rectTransform, "Notice", new Vector2(17, 0), new Vector2(387, 39), 18, Ink);
            toast.gameObject.SetActive(false);
            hammer = Box(safe, "Work marker", Center, Vector2.zero, new Vector2(49, 49), "Hammer");
            hammer.gameObject.SetActive(false);
            hammer.rectTransform.SetAsFirstSibling();

            Menu = new WorkshopMenu(safe, player);
            player.Inventory.Changed += RedrawSlots;
            player.Inventory.SelectionChanged += OnSelected;
            RedrawSlots();
            if (gm == null) return;
            gm.MoneyChanged += OnMoney;
            gm.MessageChanged += OnMessage;
            OnMoney(gm.Money);
        }

        (Image, TMP_Text) Gauge(RectTransform parent, string name, string icon, string art, float y)
        {
            Box(parent, name + " icon", Center, new Vector2(-85f, y), new Vector2(28, 28), icon);
            Label(parent, name, new Vector2(-36f, y + 7f), new Vector2(49, 20), 14, Ink, true, false).text = name;
            var number = Label(parent, name + " amount", new Vector2(58f, y + 7f), new Vector2(76, 20), 13, Soft);
            var track = Box(parent, name + " track", Center, new Vector2(17f, y - 9f), new Vector2(151, 12), "GaugeTrack");
            var fill = Box(track.rectTransform, name + " fill", Center, Vector2.zero, new Vector2(151, 12), art);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            return (fill, number);
        }

        void LateUpdate()
        {
            if (gm == null) return;
            RefreshSafeArea();
            if (Menu.IsOpen) Menu.Fit();
            string place = gm.IsWorkMode ? "공장 · 지시 중" : GameManager.ZoneName(gm.PlayerZone);
            if (region.text != place) region.text = place;
            UpdateGauge(healthFill, health, player.Health, player.MaxHealth);
            UpdateGauge(staminaFill, stamina, player.Stamina, player.MaxStamina);
            if (toast.gameObject.activeSelf && Time.unscaledTime >= messageUntil) toast.gameObject.SetActive(false);
            UpdateTarget();
            UpdateHammer();
        }

        void RefreshSafeArea()
        {
            Rect area = Screen.safeArea;
            if (previousSafe == area) return;
            previousSafe = area;
            safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
        }

        static void UpdateGauge(Image image, TMP_Text label, float value, float maximum)
        {
            image.fillAmount = Mathf.Clamp01(value / maximum);
            string valueText = $"{Mathf.CeilToInt(value)} / {Mathf.CeilToInt(maximum)}";
            if (label.text != valueText) label.text = valueText;
        }

        void UpdateTarget()
        {
            Transform target = player.AimTarget;
            string hint = "";
            if (target != null && !Menu.IsOpen)
            {
                if (target.GetComponentInParent<SlimeAgent>() is SlimeAgent slime)
                {
                    string job = slime.IsEating ? "식사 중" : slime.IsWorking ? slime.Station.StockName :
                        slime.IsCarrying ? "운반 중" : "자유 행동";
                    hint = $"{ItemCatalog.SlimeName(slime.Kind)} · {job} · 포만도 {Mathf.FloorToInt(slime.hunger)}%";
                    if (gm.IsWorkMode)
                    {
                        string skills = "";
                        if (slime.magic > 0) skills += $"  마법 {slime.magic}";
                        if (slime.fire > 0) skills += $"  불 {slime.fire}";
                        if (slime.water > 0) skills += $"  물 {slime.water}";
                        if (slime.mining > 0) skills += $"  채광 {slime.mining}";
                        if (slime.carrying > 0) skills += $"  운반 {slime.carrying}";
                        if (skills.Length > 0) hint += "\n" + skills.TrimStart();
                    }
                }
                else if (target.GetComponentInParent<BuildSite>() != null)
                    hint = player.InInteractionRange ? "건축 부지 · E 건축 목록" : "건축 부지";
                else if (target.GetComponentInParent<StockPoint>() is StockPoint stock)
                {
                    hint = stock.StockName;
                    if (!stock.IsReady) hint += " · 공사 중";
                    else if (stock is Shop) hint += player.InInteractionRange ? " · E 상품 목록" : "";
                    else if (stock is WorkStation station)
                    {
                        hint += $" · 일꾼 {station.Assigned}/{station.WorkerCapacity}";
                        if (station.Kind == StationKind.Quarry)
                            hint += $" · {ItemCatalog.DisplayName(station.Output)} {station.ProductionProgress:P0}" +
                                (player.InInteractionRange ? " · E 광종 선택" : "");
                        else if (station.Kind == StationKind.Farm)
                            hint += " · " + station.Status + (station.MaterialCount + station.Count > 0 ? " · " + stock.PileHint(target, player.AimPoint) : "");
                        else hint += " · " + stock.PileHint(target, player.AimPoint);
                    }
                    else hint += $" · {stock.Count}/{stock.Capacity} · 던져 넣기 / 길게 흡입";
                }
                else if (target.GetComponentInParent<RegionGate>() is RegionGate gate) hint = gate.Hint;
                else if (target.GetComponentInParent<IFieldItem>() is IFieldItem item) hint = ItemCatalog.DisplayName(item.GetItem());
            }
            if (targetHint.text != hint) targetHint.text = hint;
            reticle.enabled = !Menu.IsOpen;
        }

        void UpdateHammer()
        {
            Camera view = player.ViewCamera;
            WorkStation station = gm.SelectedSlime != null ? gm.SelectedSlime.Station : null;
            if (view == null || station == null || !gm.IsWorkMode)
            {
                hammer.gameObject.SetActive(false);
                return;
            }
            Vector3 point = station.transform.position + Vector3.up * (station.Kind == StationKind.Smelter ? 4.15f : 3.65f);
            Vector3 screen = view.WorldToViewportPoint(point);
            bool visible = screen.z > 0 && screen.x > 0.02f && screen.x < 0.98f && screen.y > 0.05f && screen.y < 0.97f;
            if (visible && Physics.Linecast(view.transform.position, point, out var obstruction,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                visible = obstruction.collider.GetComponentInParent<WorkStation>() == station;
            hammer.gameObject.SetActive(visible);
            if (!visible) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, view.WorldToScreenPoint(point), null, out var local);
            hammer.rectTransform.anchoredPosition = local + Vector2.up * (2f * Mathf.Sin(Time.time * 4f));
        }

        void RedrawSlots()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var stack = player.Inventory[i];
                slots[i].sprite = SpriteFor(player.Inventory.Selected == i ? "SelectedSlot" : "Slot");
                icons[i].enabled = !stack.Empty;
                if (!stack.Empty) icons[i].sprite = SpriteFor(ItemIcon(stack));
                names[i].text = stack.Empty ? "" : ItemCatalog.DisplayName(stack);
                quantities[i].text = stack.Empty ? "" : "×" + stack.count;
            }
        }

        static string ItemIcon(ItemStack item) => item.id switch
        {
            ItemId.Slime => "Slime" + item.slimeKind,
            ItemId.Carrot => "Carrot",
            ItemId.Turnip => "Turnip",
            ItemId.CopperOre => "Ore",
            ItemId.IronOre => "IronOre",
            ItemId.CopperIngot => "Ingot",
            ItemId.IronIngot => "IronIngot",
            ItemId.CleanLaundry => "CleanLaundry",
            _ => "Laundry"
        };

        static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            return rect;
        }

        internal static Sprite SpriteFor(string name)
        {
            if (Sprites.TryGetValue(name, out var sprite)) return sprite;
            var texture = Resources.Load<Texture2D>("WorkshopUI/" + name);
            if (texture == null) return null;
            Vector4 border = name is "Panel" or "Toast" or "Slot" or "SelectedSlot" ? Vector4.one * 26f : Vector4.zero;
            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Center, 120f,
                0, SpriteMeshType.FullRect, border);
            Sprites.Add(name, sprite);
            return sprite;
        }

        internal static Image Box(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, string art = null, bool sliced = false)
        {
            var image = Rect(parent, name, anchor, offset, size).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            if (art != null) image.sprite = SpriteFor(art);
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = !sliced && art is not ("GaugeTrack" or "HealthBar" or "StaminaBar");
            return image;
        }

        internal static TMP_Text Label(Transform parent, string name, Vector2 offset, Vector2 bounds, int size, Color color,
            bool bold = false, bool center = true)
        {
            var label = Rect(parent, name, Center, offset, bounds).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = TMP_Settings.defaultFontAsset;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.fontSize = size;
            label.color = color;
            label.alignment = center ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            label.raycastTarget = false;
            label.richText = false;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.78f;
            label.fontSizeMax = size;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        void OnSelected(int index) => RedrawSlots();
        void OnMoney(int amount)
        {
            money.text = $"{amount:N0} 코인";
            Menu?.UpdateAction();
        }

        void OnMessage(string value)
        {
            message.text = value;
            toast.transform.SetAsLastSibling();
            toast.gameObject.SetActive(true);
            messageUntil = Time.unscaledTime + 3f;
        }

        void OnDestroy()
        {
            if (player != null)
            {
                player.Inventory.Changed -= RedrawSlots;
                player.Inventory.SelectionChanged -= OnSelected;
            }
            if (gm == null) return;
            gm.MoneyChanged -= OnMoney;
            gm.MessageChanged -= OnMessage;
        }
    }
}
