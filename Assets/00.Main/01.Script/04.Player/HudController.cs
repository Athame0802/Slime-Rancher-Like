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
        const float GaugeHeight = 14f, GaugeWidth = 168f;
        const float SlotSize = 84f, SlotPitch = 116f;
        readonly Image[] slots = new Image[Inventory.SlotCount];
        readonly Image[] rings = new Image[Inventory.SlotCount];
        readonly Image[] counts = new Image[Inventory.SlotCount];
        readonly Image[] icons = new Image[Inventory.SlotCount];
        readonly TMP_Text[] names = new TMP_Text[Inventory.SlotCount];
        readonly TMP_Text[] quantities = new TMP_Text[Inventory.SlotCount];
        TMP_Text region, money, message, targetHint, health, stamina;
        Image healthFill, staminaFill, reticle, toast, hammer, hintPill;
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

            // Same cream-and-teal look as the purchase panel: pills, round cells and soft shadows.
            var area = Card(safe, "Region card", new Vector2(0f, 1f), new Vector2(116, -50), new Vector2(192, 50), UiPalette.Teal, 25);
            region = Label(area.rectTransform, "Region", Vector2.zero, new Vector2(164, 38), 20, Color.white, true);
            var wallet = Card(safe, "Wallet", Vector2.one, new Vector2(-126, -50), new Vector2(200, 54), UiPalette.Paper, 27);
            Box(wallet.rectTransform, "Coin", Center, new Vector2(-66, 0), new Vector2(46, 46), "Coin");
            money = Label(wallet.rectTransform, "Balance", new Vector2(18, 0), new Vector2(130, 40), 24, Ink, true);

            var vitals = Card(safe, "Player vitals", Vector2.zero, new Vector2(152, 80), new Vector2(268, 112), UiPalette.Cream, 32);
            (healthFill, health) = Gauge(vitals.rectTransform, "체력", "Heart", UiPalette.Pink, 23f);
            (staminaFill, stamina) = Gauge(vitals.rectTransform, "기력", "Energy", UiPalette.Teal, -23f);

            reticle = Box(safe, "Reticle", Center, Vector2.zero, new Vector2(13, 13), "Reticle");
            hintPill = UiShapes.Rounded(safe, "Target hint", new Vector2(0, -50), new Vector2(200, 40), UiPalette.Paper, 20);
            hintPill.color = new Color(1f, 0.992f, 0.97f, 0.93f);
            targetHint = Label(hintPill.rectTransform, "Target hint text", Vector2.zero, new Vector2(660, 52), 18, Ink, true);
            targetHint.enableAutoSizing = false;
            hintPill.gameObject.SetActive(false);

            var inventory = Card(safe, "Inventory tray", Bottom, new Vector2(0, 86), new Vector2(SlotPitch * slots.Length + 28, 140), UiPalette.Cream, 42);
            for (int i = 0; i < slots.Length; i++)
            {
                var at = new Vector2((i - (slots.Length - 1) * 0.5f) * SlotPitch, 14);
                rings[i] = UiShapes.Shape(inventory.rectTransform, "Selection ring", at, Vector2.one * (SlotSize + 16), UiShapes.Ring, UiPalette.Teal);
                slots[i] = UiShapes.Shape(inventory.rectTransform, "Slot " + (i + 1), at, Vector2.one * SlotSize, UiShapes.Disc, UiPalette.CellFill);
                var parent = slots[i].rectTransform;
                icons[i] = Box(parent, "Item icon", Center, Vector2.zero, new Vector2(54, 54));
                var number = UiShapes.Shape(parent, "Slot number", new Vector2(-32, 32), new Vector2(26, 26), UiShapes.Disc, UiPalette.Paper);
                Label(number.rectTransform, "Number", Vector2.zero, new Vector2(24, 22), 14, Soft, true).text = (i + 1).ToString();
                counts[i] = UiShapes.Rounded(parent, "Count", new Vector2(30, -30), new Vector2(46, 24), UiPalette.Teal, 12);
                quantities[i] = Label(counts[i].rectTransform, "Count text", Vector2.zero, new Vector2(42, 20), 14, Color.white, true);
                names[i] = Label(inventory.rectTransform, "Item name", at + new Vector2(0, -68), new Vector2(110, 22), 15, Ink, true);
            }

            toast = Card(safe, "Failure notice", Bottom, new Vector2(0, 190), new Vector2(470, 50), UiPalette.Paper, 25);
            var badge = UiShapes.Shape(toast.rectTransform, "Notice badge", new Vector2(-205, 0), new Vector2(36, 36), UiShapes.Disc, UiPalette.Pink);
            Box(badge.rectTransform, "Notice icon", Center, Vector2.zero, new Vector2(24, 24), "Notice");
            message = Label(toast.rectTransform, "Notice", new Vector2(18, 0), new Vector2(392, 40), 18, Ink, true);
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

        // A rounded card with a soft drop shadow. The returned root draws nothing itself; its first children
        // are the shadow and the card body, so anything added to it later is drawn on top of both.
        static Image Card(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, Color color, float radius)
        {
            var root = UiShapes.Shape(parent, name, Vector2.zero, size, null, Color.clear);
            root.enabled = false;
            root.rectTransform.anchorMin = root.rectTransform.anchorMax = anchor;
            root.rectTransform.anchoredPosition = offset;
            UiShapes.Rounded(root.transform, "Shadow", new Vector2(0, -4), size, UiPalette.Shadow, radius);
            UiShapes.Rounded(root.transform, "Body", Vector2.zero, size, color, radius);
            return root;
        }

        (Image, TMP_Text) Gauge(RectTransform parent, string name, string icon, Color tint, float y)
        {
            var disc = UiShapes.Shape(parent, name + " icon", new Vector2(-102f, y), new Vector2(42, 42), UiShapes.Disc, UiPalette.Paper);
            Box(disc.rectTransform, "Icon", Center, Vector2.zero, new Vector2(28, 28), icon);
            Label(parent, name, new Vector2(-46f, y + 10f), new Vector2(60, 20), 15, Ink, true, false).text = name;
            var number = Label(parent, name + " amount", new Vector2(70f, y + 10f), new Vector2(90, 20), 13, Soft, true);
            // 9-sliced pills: the fill gets shorter instead of being stretched or cropped, so the caps stay round.
            var track = UiShapes.Rounded(parent, name + " track", new Vector2(22f, y - 9f), new Vector2(GaugeWidth, GaugeHeight),
                UiPalette.CellFill, GaugeHeight * 0.5f);
            var fill = UiShapes.Rounded(track.rectTransform, name + " fill", Vector2.zero, Vector2.zero, tint, GaugeHeight * 0.5f);
            var rect = fill.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.up;
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(GaugeWidth, 0);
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
            AnimateSlots();
        }

        void AnimateSlots()
        {
            float blend = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            for (int i = 0; i < slots.Length; i++)
            {
                float target = i == player.Inventory.Selected ? 1.1f : 1f;
                float scale = Mathf.Lerp(slots[i].rectTransform.localScale.x, target, blend);
                slots[i].rectTransform.localScale = rings[i].rectTransform.localScale = Vector3.one * scale;
            }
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
            float ratio = maximum > 0f ? Mathf.Clamp01(value / maximum) : 0f;
            var rect = image.rectTransform;
            float full = ((RectTransform)rect.parent).rect.width;
            float height = ((RectTransform)rect.parent).rect.height;
            image.enabled = ratio > 0.001f;
            // Never narrower than the two rounded caps, so the ends stay circular.
            rect.sizeDelta = new Vector2(Mathf.Max(height, full * ratio), 0f);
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
            if (targetHint.text != hint)
            {
                targetHint.text = hint;
                hintPill.gameObject.SetActive(hint.Length > 0);
                if (hint.Length > 0)
                {
                    Vector2 size = targetHint.GetPreferredValues(hint, 660f, 0f);
                    hintPill.rectTransform.sizeDelta = new Vector2(Mathf.Min(size.x, 660f) + 40f, size.y + 16f);
                    targetHint.rectTransform.sizeDelta = new Vector2(Mathf.Min(size.x, 660f) + 4f, size.y + 4f);
                }
            }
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
                bool on = player.Inventory.Selected == i;
                slots[i].color = on ? UiPalette.CellSelected : UiPalette.CellFill;
                rings[i].enabled = on;
                icons[i].enabled = !stack.Empty;
                if (!stack.Empty) icons[i].sprite = SpriteFor(ItemIcon(stack));
                names[i].text = stack.Empty ? "" : ItemCatalog.DisplayName(stack);
                counts[i].gameObject.SetActive(!stack.Empty);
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
            Vector4 border = name switch
            {
                "Panel" or "Toast" or "Slot" or "SelectedSlot" => Vector4.one * 26f,
                "GaugeTrack" or "HealthBar" or "StaminaBar" => Vector4.one * 32f,
                _ => Vector4.zero
            };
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
