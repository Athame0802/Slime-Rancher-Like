using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlimeRancher
{
    public sealed partial class HudController : MonoBehaviour
    {
        public PlayerController player;

        internal static readonly Color Ink = UiPalette.Ink;
        internal static readonly Color Soft = UiPalette.InkSoft;
        static readonly Vector2 Center = Vector2.one * 0.5f;
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        const float GaugeHeight = 14f, GaugeWidth = 168f;
        static readonly Vector2 SlotSize = new Vector2(100, 110);
        const float SlotPitch = 116f, SlotRadius = 26f, SlotBaseY = 74f;

        readonly RectTransform[] slotCards = new RectTransform[Inventory.MaximumSlots];
        readonly Image[] slots = new Image[Inventory.MaximumSlots];
        readonly Image[] rings = new Image[Inventory.MaximumSlots];
        readonly Image[] counts = new Image[Inventory.MaximumSlots];
        readonly Image[] icons = new Image[Inventory.MaximumSlots];
        readonly TMP_Text[] names = new TMP_Text[Inventory.MaximumSlots];
        readonly TMP_Text[] quantities = new TMP_Text[Inventory.MaximumSlots];
        TMP_Text region, money, message, targetHint, health, stamina;
        Image expansionHint, healthFill, staminaFill, reticle, toast, hammer, hintPill;
        TutorialPopup tutorial;
        internal WorkshopMenu Menu { get; private set; }
        internal SlimeCodex Codex { get; private set; }
        internal FactoryUI Factory { get; private set; }
        bool IsPanelOpen => Menu.IsOpen || Codex.IsOpen || Factory.IsOpen;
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

            var status = Rect(safe, "Status", Center, Vector2.zero, Vector2.zero);
            status.anchorMin = Vector2.zero;
            status.anchorMax = Vector2.one;
            var area = Card(status, "Region card", new Vector2(0f, 1f), new Vector2(116, -50), new Vector2(192, 52), UiPalette.Ivory, 26);
            region = UiShapes.Emphasize(Label(area.rectTransform, "Region", Vector2.zero, new Vector2(166, 40), 22, Ink, true));
            var wallet = Card(status, "Wallet", Vector2.one, new Vector2(-118, -50), new Vector2(184, 52), UiPalette.Ivory, 26);
            Box(wallet.rectTransform, "Coin", Center, new Vector2(-60, 0), new Vector2(44, 44), "Coin");
            money = Label(wallet.rectTransform, "Balance", new Vector2(18, 0), new Vector2(112, 40), 24, Ink, true);

            var vitals = Card(status, "Player vitals", Vector2.zero, new Vector2(152, 80), new Vector2(268, 112), UiPalette.Ivory, 30);
            (healthFill, health) = Gauge(vitals.rectTransform, "체력", "Heart", UiPalette.Pink, 23f);
            (staminaFill, stamina) = Gauge(vitals.rectTransform, "기력", "Energy", UiPalette.Mint, -23f);

            reticle = Box(safe, "Reticle", Center, Vector2.zero, new Vector2(13, 13), "Reticle");
            hintPill = UiShapes.Rounded(safe, "Target hint", new Vector2(0, -50), new Vector2(200, 40), UiPalette.Ivory, 20);
            hintPill.color = new Color(1f, 0.988f, 0.96f, 0.94f);
            targetHint = Label(hintPill.rectTransform, "Target hint text", Vector2.zero, new Vector2(560, 52), 18, Ink, true);
            targetHint.enableAutoSizing = false;
            hintPill.gameObject.SetActive(false);

            // Each inventory slot is its own card.
            for (int i = 0; i < slots.Length; i++)
            {
                var card = Card(status, "Slot " + (i + 1), Bottom,
                    new Vector2((i - (slots.Length - 1) * 0.5f) * SlotPitch, SlotBaseY), SlotSize, UiPalette.Ivory, SlotRadius);
                slotCards[i] = card.rectTransform;
                slots[i] = card.transform.Find("Body").GetComponent<Image>();
                rings[i] = UiShapes.Outline(card.transform, "Selection ring", Vector2.zero, SlotSize + Vector2.one * 6, UiPalette.Yellow, SlotRadius + 3);
                var well = UiShapes.Shape(card.transform, "Icon well", new Vector2(0, 10), new Vector2(68, 68), UiShapes.Disc, UiPalette.Beige);
                icons[i] = Box(well.rectTransform, "Item icon", Center, Vector2.zero, new Vector2(54, 54));
                var number = UiShapes.Shape(card.transform, "Slot number", new Vector2(-36, 40), new Vector2(24, 24), UiShapes.Disc, UiPalette.BeigeDeep);
                Label(number.rectTransform, "Number", Vector2.zero, new Vector2(22, 20), 13, Soft, true).text = (i + 1).ToString();
                counts[i] = UiShapes.Rounded(card.transform, "Count", new Vector2(30, -14), new Vector2(42, 22), UiPalette.MintDeep, 11);
                quantities[i] = Label(counts[i].rectTransform, "Count text", Vector2.zero, new Vector2(40, 18), 13, Color.white, true);
                names[i] = Label(card.transform, "Item name", new Vector2(0, -40), new Vector2(92, 20), 14, Ink, true);
            }

            expansionHint = Card(status, "Expand shortcut", Bottom, new(0, 174), new(156, 38), UiPalette.Ivory, 19);
            var key = UiShapes.Rounded(expansionHint.transform, "Key", new(-55,0), new(28,26), UiPalette.YellowSoft, 9);
            Label(key.transform,"Key name",Vector2.zero,new(26,24),16,Ink,true).text = "B";
            Label(expansionHint.transform,"Expand",new(17,0),new(105,32),17,Ink,true).text = "부지 확장";
            expansionHint.gameObject.SetActive(false);
            toast = Card(safe, "Notice", Bottom, new Vector2(0, 178), new Vector2(470, 50), UiPalette.AlertFill, 25);
            var badge = UiShapes.Shape(toast.rectTransform, "Notice badge", new Vector2(-205, 0), new Vector2(36, 36), UiShapes.Disc, UiPalette.AlertBadge);
            Box(badge.rectTransform, "Notice icon", Center, Vector2.zero, new Vector2(24, 24), "Notice");
            message = Label(toast.rectTransform, "Notice text", new Vector2(18, 0), new Vector2(392, 40), 18, UiPalette.AlertInk, true);
            toast.gameObject.SetActive(false);
            hammer = Box(safe, "Work marker", Center, Vector2.zero, new Vector2(49, 49), "Hammer");
            hammer.gameObject.SetActive(false);
            hammer.rectTransform.SetAsFirstSibling();

            Menu = new WorkshopMenu(safe, player);
            Codex = new SlimeCodex(safe, player);
            tutorial = new TutorialPopup(safe);
            Factory = new FactoryUI(safe, player, status.gameObject);
            player.SlimeDiscovered += Codex.OnDiscovered;
            player.Inventory.Changed += RedrawSlots;
            player.Inventory.SelectionChanged += OnSelected;
            RedrawSlots();
            if (gm == null) return;
            gm.MoneyChanged += OnMoney;
            gm.MessageChanged += OnMessage;
            OnMoney(gm.Money);
        }

        // A rounded card with a soft drop shadow. The returned root draws nothing itself; its first children are
        // the shadow and the card "Body", so anything added to it later is drawn on top of both.
        internal static Image Card(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, Color color, float radius)
        {
            var root = UiShapes.Shape(parent, name, Vector2.zero, size, null, Color.clear);
            root.enabled = false;
            root.rectTransform.anchorMin = root.rectTransform.anchorMax = anchor;
            root.rectTransform.anchoredPosition = offset;
            UiShapes.DropShadow(root.transform, "Shadow", Vector2.zero, size, radius);
            UiShapes.Rounded(root.transform, "Body", Vector2.zero, size, color, radius);
            return root;
        }

        (Image, TMP_Text) Gauge(RectTransform parent, string name, string icon, Color tint, float y)
        {
            var disc = UiShapes.Shape(parent, name + " icon", new Vector2(-102f, y), new Vector2(42, 42), UiShapes.Disc, UiPalette.Beige);
            Box(disc.rectTransform, "Icon", Center, Vector2.zero, new Vector2(28, 28), icon);
            Label(parent, name, new Vector2(-46f, y + 10f), new Vector2(60, 20), 15, Ink, true, false).text = name;
            var number = Label(parent, name + " amount", new Vector2(70f, y + 10f), new Vector2(90, 20), 13, Soft, true);
            // 9-sliced pills: the fill gets shorter instead of being stretched or cropped, so the caps stay round.
            var track = UiShapes.Rounded(parent, name + " track", new Vector2(22f, y - 9f), new Vector2(GaugeWidth, GaugeHeight),
                UiPalette.BeigeDeep, GaugeHeight * 0.5f);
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
            RefreshSafeArea();
            Codex.Tick(Menu.IsOpen || Factory.IsOpen);
            tutorial.Tick(player.Tutorials.Current, IsPanelOpen);
            if (gm == null) return;
            if (Menu.IsOpen) Menu.Fit();
            expansionHint.gameObject.SetActive(gm.IsWorkMode && !IsPanelOpen);
            string place = player.InDewwind ? "이슬바람 초지" : GameManager.ZoneName(gm.PlayerZone);
            if (region.text != place) region.text = place;
            UpdateGauge(healthFill, health, player.Health, player.MaxHealth);
            UpdateGauge(staminaFill, stamina, player.Stamina, player.MaxStamina);
            if (toast.gameObject.activeSelf && Time.unscaledTime >= messageUntil) toast.gameObject.SetActive(false);
            PlaceToast();
            UpdateTarget();
            UpdateHammer();
            UpdateMistIndicator();
            AnimateSlots();
        }

        // The selected slot card lifts a little and grows; the others settle back.
        void AnimateSlots()
        {
            float blend = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            for (int i = 0; i < slots.Length; i++)
            {
                bool on = i == player.Inventory.Selected;
                var card = slotCards[i];
                float scale = Mathf.Lerp(card.localScale.x, on ? 1.08f : 1f, blend);
                card.localScale = Vector3.one * scale;
                Vector2 at = card.anchoredPosition;
                at.y = Mathf.Lerp(at.y, SlotBaseY + (on ? 8f : 0f), blend);
                card.anchoredPosition = at;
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

        // Short, useful hover text only: what it is, and the one thing you can do or need to know.
        void UpdateTarget()
        {
            Transform target = player.AimTarget;
            string hint = "";
            if (target != null && !IsPanelOpen)
            {
                bool near = player.InInteractionRange;
                if (target.GetComponentInParent<MoonmistLandmark>() is MoonmistLandmark landmark)
                    hint = landmark.Hint(near);
                else if (target.GetComponentInParent<EmberglassControl>() is EmberglassControl canyon)
                    hint = canyon.Hint(player, near);
                else if (target.GetComponentInParent<ShellwayControl>() is ShellwayControl coast)
                    hint = coast.Hint(near);
                else if (target.GetComponentInParent<DewwindInteraction>() is DewwindInteraction interaction)
                    hint = interaction.Hint(player, near);
                else if (target.GetComponentInParent<FoodItem>() is FoodItem foodItem)
                {
                    var live = foodItem.CapturableAnimal;
                    var id = foodItem.GetItem().id;
                    var food = ItemCatalog.FoodStats(id);
                    if (live != ItemId.None)
                    {
                        hint = ItemCatalog.DisplayName(live);
                        if (near && player.Inventory.CanAdd(new ItemStack(live, 1)))
                        {
                            player.Tutorials.OfferCapture();
                            hint += " · Shift+E 생포";
                        }
                    }
                    else hint = $"{ItemCatalog.DisplayName(id)} · {ItemCatalog.RarityName(food.grade)} · " +
                        $"{ItemCatalog.FoodCategoryName(ItemCatalog.CategoryOf(id))} · 작업량 {food.labor:0.#} · 포만도 {food.fullness:0}";
                }
                else if (target.GetComponentInParent<SlimeAgent>() is { Kind: SlimeKind.CompassFlower } guide)
                {
                    hint = ItemCatalog.SlimeName(guide.Kind);
                    if (near && !player.HasDiscoveredSlime(guide.Kind)) hint += " · E 교감";
                }
                else if (target.GetComponentInParent<SlimeAgent>() is SlimeAgent slime)
                {
                    hint = $"{ItemCatalog.SlimeName(slime.Kind)} · 포만도 {Mathf.FloorToInt(slime.hunger)}%";
                    if (slime.PreferredFood != FoodCategory.None)
                        hint += $" · 선호 {ItemCatalog.FoodCategoryName(slime.PreferredFood)}";
                    if (gm.IsWorkMode)
                    {
                        string skills = "";
                        foreach (var (skill, name) in WorkLabels)
                        {
                            int value = slime.Skill(skill);
                            if (value > 0) skills += $"  {name} {value}";
                        }
                        if (skills.Length > 0) hint += "\n" + skills.TrimStart();
                    }
                    string ability = MoonmistAbilities.Name(slime.Kind);
                    if (ability.Length == 0) ability = DewwindAbilities.Name(slime.Kind);
                    if (slime.Kind == SlimeKind.SignalLeaf && slime.MoonmistStoppedReason is { Length: > 0 } stop)
                        hint += " · " + stop;
                    if (ability.Length > 0) hint += "\n" + ability;
                    if (gm.IsWorkMode && slime.Kind == SlimeKind.DawnBell)
                        hint += " · Shift+클릭 편성" + (slime.HasDawnSelection ? slime.DawnLinkActive ? " · 연결 중" : " · 연결 대기" : "");
                    if (gm.IsWorkMode && slime.Kind == SlimeKind.Windseed && slime.Station != null)
                        hint += slime.EchoStation == null ? " · 두 번째 작업장 Shift+클릭" : " · 보조 " + slime.EchoStation.StockName;
                }
                else if (target.GetComponentInParent<ManagementTable>() != null)
                    hint = !near ? "관리 테이블" : gm.IsWorkMode ? "관리 테이블 · E 건물 관리" : "관리 테이블 · E 작업 관리";
                else if (target.GetComponentInParent<BuildSite>() != null)
                    hint = near ? "건축 부지 · E 건축" : "건축 부지";
                else if (target.GetComponentInParent<StockPoint>() is StockPoint stock)
                {
                    hint = stock.StockName;
                    if (!stock.IsReady) hint += " · 공사 중";
                    else if (stock is Shop shop)
                    {
                        ItemStack item = player.Inventory.SelectedItem;
                        int price = ItemCatalog.SalePrice(item.id);
                        if (!gm.IsWorkMode && item.id == ItemId.Slime &&
                            shop.Intake is ShopIntake chute && chute.IsAimingIntoOpening(target))
                            hint = "슬라임을 놓아줄 바닥을 조준하세요.";
                        else if (!gm.IsWorkMode && Shop.CanSell(item) &&
                            shop.Intake is ShopIntake intake && intake.IsAimingIntoOpening(target))
                            hint = $"{ItemCatalog.DisplayName(item)} · 개당 {price}코인";
                    }
                    else if (stock is WorkStation station)
                    {
                        if (station.HasWindEcho) hint += " · 바람 분신 작업 중";
                        if (gm.IsWorkMode)
                        {
                            hint += $" · 일꾼 {station.Assigned}/{station.WorkerCapacity}";
                            if (station.Kind == StationKind.Farm && station.FarmBalance is { Length: > 0 } farmBalance)
                                hint += "\n" + farmBalance;
                        }
                        else if (station.Kind == StationKind.Quarry)
                            hint += $" · {ItemCatalog.DisplayName(station.Output)}";
                        else if (station.Kind is StationKind.Farm or StationKind.Ranch or StationKind.Crafting or StationKind.Smelter)
                            hint += " · " + station.Status;
                        else hint += " · " + stock.PileHint(target, player.AimPoint);
                        if (station.OutingReport is { Length: > 0 } report) hint += "\n" + report;
                        if (station.ThermometerHint is { Length: > 0 } reason) hint += "\n빈칸 눈금 · " + reason;
                        if (station.GlassOutputCount > 0) hint += $"\n유리막 {station.GlassOutputCount}/2";
                    }
                    else
                    {
                        hint += $" · {stock.Count}/{stock.Capacity}";
                        if (stock is SupplyDepot depot && depot.AvailableFoodSummary() is { Length: > 0 } food)
                            hint += "\n" + food;
                    }
                    if (near && stock.IsReady)
                    {
                        if (gm.IsWorkMode) hint += " · E 건물 관리";
                        else if (stock is Shop) hint += " · E 상점";
                        else if (stock is WorkStation) hint += " · E 작업장 설정";
                    }
                    if (stock.ReservedIncoming > 0) hint += $" · 입고 예약 {stock.ReservedIncoming}";
                }
                else if (target.GetComponentInParent<RegionGate>() is RegionGate gate) hint = gate.Hint;
                else if (target.GetComponentInParent<IFieldItem>() is IFieldItem item)
                {
                    var stack = item.GetItem();
                    hint = ItemCatalog.DisplayName(stack);
                    var category = ItemCatalog.CategoryOf(stack.id);
                    if (category != FoodCategory.None) hint += " · " + ItemCatalog.FoodCategoryName(category);
                }
            }
            if (!IsPanelOpen && player.DawnDraftPrompt is { Length: > 0 } draft) hint = draft;
            if (targetHint.text != hint)
            {
                targetHint.text = hint;
                hintPill.gameObject.SetActive(hint.Length > 0);
                if (hint.Length > 0)
                {
                    Vector2 size = targetHint.GetPreferredValues(hint, 560f, 0f);
                    hintPill.rectTransform.sizeDelta = new Vector2(Mathf.Min(size.x, 560f) + 40f, size.y + 16f);
                    targetHint.rectTransform.sizeDelta = new Vector2(Mathf.Min(size.x, 560f) + 4f, size.y + 4f);
                }
            }
            reticle.enabled = !IsPanelOpen;
        }

        void UpdateHammer()
        {
            Camera view = player.ViewCamera;
            WorkStation station = gm.SelectedSlime != null ? gm.SelectedSlime.Station : null;
            if (IsPanelOpen || view == null || station == null || !gm.IsWorkMode)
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
            int visibleSlots = player.Inventory.Count;
            for (int i = 0; i < slots.Length; i++)
            {
                slotCards[i].gameObject.SetActive(i < visibleSlots);
                if (i >= visibleSlots) continue;
                slotCards[i].anchoredPosition = new Vector2((i - (visibleSlots - 1) * .5f) * SlotPitch, SlotBaseY);
                var stack = player.Inventory[i];
                bool on = player.Inventory.Selected == i;
                slots[i].color = on ? UiPalette.YellowSoft : UiPalette.Ivory;
                rings[i].enabled = on;
                icons[i].enabled = !stack.Empty;
                if (!stack.Empty) icons[i].sprite = SpriteFor(ItemIcon(stack));
                names[i].text = stack.Empty ? "" : ItemCatalog.DisplayName(stack);
                counts[i].gameObject.SetActive(!stack.Empty);
                quantities[i].text = stack.Empty ? "" : "×" + stack.count;
            }
        }

        internal static string ItemIcon(ItemStack item) => item.id switch
        {
            ItemId.Slime => SlimeIcon(item.slimeKind),
            var id when ItemCatalog.IsFood(id) => id.ToString(),
            ItemId.CopperOre => "Ore",
            ItemId.IronOre => "IronOre",
            ItemId.CopperIngot => "Ingot",
            ItemId.IronIngot => "IronIngot",
            ItemId.CleanLaundry => "CleanLaundry",
            ItemId.LiveFieldRabbit => "LiveFieldRabbit",
            ItemId.LiveStonebackQuail or ItemId.LiveReedDuck => item.id.ToString(),
            ItemId.Sand or ItemId.Clay or ItemId.RockSalt or ItemId.Glass or ItemId.FiredClay => item.id.ToString(),
            _ when CraftingRecipe.IsProduct(item.id) => item.id.ToString(),
            _ => "Laundry"
        };

        internal static string SlimeIcon(SlimeKind kind) => "Slime" + kind;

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
            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Center, 120f);
            Sprites.Add(name, sprite);
            return sprite;
        }

        internal static Image Box(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, string art = null)
        {
            var image = Rect(parent, name, anchor, offset, size).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            if (art != null) image.sprite = SpriteFor(art);
            image.preserveAspect = true;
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
            money.text = $"{amount:N0}";
            Menu?.UpdateAction();
        }

        // Notices sit above the inventory; while a panel is open they move to the top so they never cover it.
        void PlaceToast()
        {
            var rect = toast.rectTransform;
            bool top = IsPanelOpen || gm.IsWorkMode;
            rect.anchorMin = rect.anchorMax = top ? new Vector2(0.5f, 1f) : Bottom;
            rect.anchoredPosition = top ? new Vector2(0, -50) : new Vector2(0, 178);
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
            Codex?.Close();
            if (player != null)
            {
                player.Inventory.Changed -= RedrawSlots;
                player.Inventory.SelectionChanged -= OnSelected;
                if (Codex != null) player.SlimeDiscovered -= Codex.OnDiscovered;
            }
            if (gm == null) return;
            gm.MoneyChanged -= OnMoney;
            gm.MessageChanged -= OnMessage;
        }
    }
}
