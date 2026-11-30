using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static SlimeRancher.HudController;

namespace SlimeRancher
{
    // Purchase panel shared by build sites, the shop and the quarry ore picker.
    // Left: a grid of round item buttons. Right: preview, name, description, cost and the action button.
    // The world is paused while it is open.
    internal sealed class WorkshopMenu
    {
        const int Columns = 3, Rows = 4;
        const float Cell = 100f, CellPitchX = 124f, CellPitchY = 112f;
        static readonly Vector2 PanelSize = new Vector2(940, 580);
        static readonly Vector2 GridOrigin = new Vector2(-344, 172);
        const float DetailX = 232f;

        static readonly string[] BuildingIcons = { "BuildFarm", "BuildQuarry", "BuildSmelter", "BuildLaundry", "BuildSupply", "BuildStorage", "BuildShop" };
        static readonly string[] BuildingInfo =
        {
            "마법 슬라임이 밭을 돌아다니며 마력을 뿌려 작물을 기른다. 당근이나 순무를 던져 심으면 계속 수확할 수 있다.",
            "채광 슬라임이 바닥을 파서 광석을 캐낸다. 캘 광석은 채석장 앞에서 E로 고를 수 있다.",
            "불 슬라임이 불 자리에 들어가 위에 얹은 광석을 녹여 주괴로 만든다. 광석을 던져 넣으면 된다.",
            "물 슬라임이 세탁기 안에 들어가 빨랫감과 함께 빙글빙글 돌며 빨래를 한다.",
            "배고픈 슬라임이 찾아와 밥을 먹는 곳이다. 음식을 던져 채워 두면 된다.",
            "아이템을 던져 넣어 보관한다. 길게 흡입하면 다시 꺼낼 수 있다.",
            "업그레이드를 사고 농작물이나 제련한 광물을 팔 수 있다."
        };
        static readonly string[] ProductIcons = { "Heart", "Energy", "Jump", "Shell", "Flame", "Laundry" };
        static readonly string[] ProductInfo =
        {
            "최대 체력이 25 늘어난다.",
            "최대 기력이 25 늘어나 더 오래 달릴 수 있다.",
            "공중에서 한 번 더 뛸 수 있다.",
            "해변 지역으로 가는 길이 열린다.",
            "뜨거운 화염 지대로 가는 길이 열린다.",
            "세탁소에 넣을 빨랫감 3개를 받는다."
        };
        static readonly string[] OreInfo =
        {
            "가장 기본적인 광석이다. 빠르게 캘 수 있다.",
            "캐는 데 노동력이 더 들지만 단단한 철 주괴의 재료가 된다."
        };

        readonly RectTransform safe;
        readonly PlayerController player;
        readonly Image overlay, panel;
        readonly TMP_Text heading, balance, title, description, costText, actionText;
        readonly Image previewIcon, costCoin, submitFill;
        readonly Button submit;
        readonly Image[] cellFills, rings, icons, dots, badges;
        readonly Button[] choices;
        Component subject;
        int selected, count;
        float openedAt;
        internal bool IsOpen => overlay.gameObject.activeSelf;

        internal WorkshopMenu(RectTransform safe, PlayerController player)
        {
            this.safe = safe;
            this.player = player;
            if (EventSystem.current == null)
            {
                var events = new GameObject("HUD input", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(safe, false);
            }
            overlay = Box(safe, "Purchase menu backdrop", Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            overlay.rectTransform.anchorMin = Vector2.zero;
            overlay.rectTransform.anchorMax = Vector2.one;
            overlay.color = new Color32(70, 52, 40, 90);
            overlay.raycastTarget = true;

            // Coin balance in the top-right corner, over the HUD wallet.
            var wallet = Card(overlay.transform, "Balance", Vector2.one, new Vector2(-118, -50), new Vector2(184, 52), UiPalette.Ivory, 26);
            Box(wallet.transform, "Coin", Vector2.one * 0.5f, new Vector2(-60, 0), new Vector2(44, 44), "Coin");
            balance = Label(wallet.transform, "Amount", new Vector2(18, 0), new Vector2(112, 40), 24, Ink, true);

            var frame = Card(overlay.transform, "Purchase menu", Vector2.one * 0.5f, Vector2.zero, PanelSize, UiPalette.Ivory, 72);
            panel = frame;
            var body = frame.transform.Find("Body").GetComponent<Image>();
            body.raycastTarget = true;
            Transform root = frame.transform;

            var header = Card(root, "Title", Vector2.one * 0.5f, new Vector2(0, PanelSize.y * 0.5f), new Vector2(280, 62), UiPalette.Ivory, 31);
            UiShapes.Outline(header.transform, "Title rim", Vector2.zero, new Vector2(280, 62), UiPalette.Mint, 31);
            heading = UiShapes.Emphasize(Label(header.transform, "Title text", Vector2.zero, new Vector2(250, 48), 28, Ink, true));
            var close = MakeButton(root, "Close", new Vector2(-PanelSize.x * 0.5f + 92, PanelSize.y * 0.5f - 2),
                new Vector2(118, 42), UiPalette.Beige, 21, Close);
            Label(close.transform, "Close text", Vector2.zero, new Vector2(110, 34), 16, Soft, true).text = "닫기 · ESC";

            int capacity = Columns * Rows;
            choices = new Button[capacity];
            cellFills = new Image[capacity];
            rings = new Image[capacity];
            icons = new Image[capacity];
            dots = new Image[capacity];
            badges = new Image[capacity];
            for (int i = 0; i < capacity; i++)
            {
                int index = i;
                Vector2 at = GridOrigin + new Vector2(i % Columns * CellPitchX, -(i / Columns) * CellPitchY);
                dots[i] = UiShapes.Shape(root, "Empty slot", at, new Vector2(28, 28), UiShapes.Disc, UiPalette.BeigeDeep);
                rings[i] = UiShapes.Shape(root, "Selection ring", at, new Vector2(Cell + 18, Cell + 18), UiShapes.Ring, UiPalette.Yellow);
                cellFills[i] = UiShapes.Shape(root, "Option " + i, at, new Vector2(Cell, Cell), UiShapes.Disc, UiPalette.Beige);
                cellFills[i].raycastTarget = true;
                choices[i] = cellFills[i].gameObject.AddComponent<Button>();
                choices[i].targetGraphic = cellFills[i];
                choices[i].colors = Tint();
                choices[i].onClick.AddListener(() => Select(index));
                icons[i] = Box(cellFills[i].transform, "Icon", Vector2.one * 0.5f, Vector2.zero, new Vector2(70, 70));
                badges[i] = UiShapes.Rounded(cellFills[i].transform, "Owned", new Vector2(0, -46), new Vector2(54, 22), UiPalette.MintDeep, 11);
                Label(badges[i].transform, "Owned text", Vector2.zero, new Vector2(50, 18), 13, Color.white, true).text = "보유";
            }

            UiShapes.Rounded(root, "Divider", new Vector2(-14, -10), new Vector2(5, 470), UiPalette.BeigeDeep, 2.5f);

            UiShapes.DropShadow(root, "Preview shadow", new Vector2(DetailX, 156), new Vector2(160, 160), 80f, 8f);
            var preview = UiShapes.Shape(root, "Preview", new Vector2(DetailX, 156), new Vector2(160, 160), UiShapes.Disc, UiPalette.YellowSoft);
            UiShapes.Shape(preview.transform, "Preview rim", Vector2.zero, new Vector2(160, 160), UiShapes.Ring, UiPalette.Yellow);
            previewIcon = Box(preview.transform, "Preview icon", Vector2.one * 0.5f, Vector2.zero, new Vector2(118, 118));
            title = UiShapes.Emphasize(Label(root, "Name", new Vector2(DetailX, 46), new Vector2(380, 50), 32, Ink, true));
            var sheet = UiShapes.Rounded(root, "Description", new Vector2(DetailX, -58), new Vector2(420, 118), UiPalette.Beige, 30);
            description = Label(sheet.transform, "Description text", Vector2.zero, new Vector2(372, 96), 17, Ink);
            description.enableAutoSizing = true;
            description.fontSizeMin = 13;
            description.overflowMode = TextOverflowModes.Overflow;

            costCoin = Box(root, "Cost coin", Vector2.one * 0.5f, new Vector2(DetailX - 78, -148), new Vector2(34, 34), "Coin");
            costText = Label(root, "Cost", new Vector2(DetailX + 20, -148), new Vector2(220, 36), 23, Ink, true);
            costText.enableAutoSizing = false;
            costText.richText = true;
            UiShapes.DropShadow(root, "Buy shadow", new Vector2(DetailX, -218), new Vector2(232, 62), 31f);
            submit = MakeButton(root, "Buy", new Vector2(DetailX, -218), new Vector2(232, 62), UiPalette.Yellow, 31, Confirm);
            submitFill = submit.image;
            actionText = Label(submit.transform, "Buy text", Vector2.zero, new Vector2(210, 46), 25, Ink, true);

            overlay.gameObject.SetActive(false);
        }

        static ColorBlock Tint()
        {
            var colors = ColorBlock.defaultColorBlock;
            colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.fadeDuration = 0.08f;
            return colors;
        }

        static Button MakeButton(Transform parent, string name, Vector2 offset, Vector2 size, Color color, float radius,
            UnityEngine.Events.UnityAction click)
        {
            var image = UiShapes.Rounded(parent, name, offset, size, color, radius);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.colors = Tint();
            button.onClick.AddListener(click);
            return button;
        }

        internal bool Open(Transform target)
        {
            var plot = target.GetComponentInParent<BuildSite>();
            var shop = target.GetComponentInParent<Shop>();
            var quarry = target.GetComponentInParent<WorkStation>();
            if (plot != null)
            {
                subject = plot;
                heading.text = "건축";
                count = BuildingIcons.Length;
                selected = (int)plot.Selection;
            }
            else if (shop != null && shop.IsReady)
            {
                subject = shop;
                heading.text = "상점";
                count = Shop.ProductCount;
                selected = 0;
            }
            else if (quarry != null && quarry.IsReady && quarry.Kind == StationKind.Quarry)
            {
                subject = quarry;
                heading.text = "채석장 광종";
                count = 2;
                selected = quarry.Output == ItemId.IronOre ? 1 : 0;
            }
            else return false;

            for (int i = 0; i < choices.Length; i++)
            {
                bool used = i < count;
                cellFills[i].gameObject.SetActive(used);
                dots[i].gameObject.SetActive(!used);
                if (used) icons[i].sprite = SpriteFor(IconOf(i));
            }
            overlay.gameObject.SetActive(true);
            openedAt = Time.unscaledTime;
            // The world (slimes, physics, production) waits while the player is in a panel.
            Time.timeScale = 0f;
            Select(Mathf.Clamp(selected, 0, count - 1));
            player.FreeCursor();
            return true;
        }

        string IconOf(int index) => subject switch
        {
            BuildSite => BuildingIcons[index],
            Shop => ProductIcons[index],
            _ => index == 0 ? "Ore" : "IronOre"
        };

        string NameOf(int index) => subject switch
        {
            BuildSite => BuildSite.NameOf((BuildKind)index),
            Shop => Shop.ProductName(index),
            _ => ItemCatalog.DisplayName(index == 0 ? ItemId.CopperOre : ItemId.IronOre)
        };

        string InfoOf(int index) => subject switch
        {
            BuildSite => BuildingInfo[index],
            Shop => ProductInfo[index],
            _ => OreInfo[index]
        };

        int PriceOf(int index) => subject switch
        {
            BuildSite => BuildSite.CostOf((BuildKind)index),
            Shop => Shop.Price(index),
            _ => 0
        };

        bool Owned(int index) => subject switch
        {
            Shop shop => shop.Owned(player, index),
            WorkStation quarry => quarry.Output == (index == 0 ? ItemId.CopperOre : ItemId.IronOre),
            _ => false
        };

        // Keeps the panel inside the screen and runs the small open/selection animations.
        internal void Fit()
        {
            if (subject == null) { Close(); return; }
            float scale = Mathf.Clamp(Mathf.Min((safe.rect.width - 18) / PanelSize.x, (safe.rect.height - 18) / PanelSize.y), 0.1f, 1f);
            float t = Mathf.Clamp01((Time.unscaledTime - openedAt) / 0.22f);
            float pop = 1f + Mathf.Sin(t * Mathf.PI) * 0.035f - (1f - t) * 0.08f;
            panel.rectTransform.localScale = Vector3.one * (scale * pop);
            for (int i = 0; i < count; i++)
            {
                float target = i == selected ? 1.08f + Mathf.Sin(Time.unscaledTime * 3.2f) * 0.015f : 1f;
                var cell = cellFills[i].rectTransform;
                float current = Mathf.Lerp(cell.localScale.x, target, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                cell.localScale = Vector3.one * current;
                rings[i].rectTransform.localScale = cell.localScale;
            }
        }

        void Select(int index)
        {
            selected = index;
            for (int i = 0; i < choices.Length; i++)
            {
                bool on = i == selected && i < count;
                rings[i].gameObject.SetActive(on);
                if (i < count)
                {
                    cellFills[i].color = on ? UiPalette.YellowSoft : UiPalette.Beige;
                    badges[i].gameObject.SetActive(Owned(i));
                }
            }
            previewIcon.sprite = SpriteFor(IconOf(selected));
            title.text = NameOf(selected);
            description.text = InfoOf(selected);
            UpdateAction();
        }

        internal void UpdateAction()
        {
            if (!IsOpen || subject == null) return;
            int money = GameManager.Instance != null ? GameManager.Instance.Money : 0;
            balance.text = $"{money:N0}";
            bool owned = Owned(selected);
            int price = PriceOf(selected);
            bool free = subject is WorkStation;
            costCoin.gameObject.SetActive(!free);
            costText.gameObject.SetActive(!free);
            string have = money < price ? $"<color=#{ColorUtility.ToHtmlStringRGB(UiPalette.Short)}>{money:N0}</color>" : $"{money:N0}";
            costText.text = $"{have} / {price:N0}";
            // Keep the coin snug against the left edge of the centred amount.
            float width = costText.GetPreferredValues(costText.text).x;
            costCoin.rectTransform.anchoredPosition = new Vector2(DetailX + 20 - width * 0.5f - 24f, -148);
            bool affordable = free || money >= price;
            submit.interactable = !owned && affordable;
            submitFill.color = submit.interactable ? UiPalette.Yellow : UiPalette.BeigeDeep;
            actionText.color = submit.interactable ? Ink : Soft;
            actionText.text = owned ? (free ? "선택됨" : "보유 중") : !affordable ? "코인 부족" :
                subject is BuildSite ? "건축" : free ? "광종 적용" : "구매";
        }

        void Confirm()
        {
            if (subject is BuildSite plot)
            {
                if (plot.Build((BuildKind)selected)) Close();
            }
            else if (subject is Shop shop)
            {
                shop.Buy(player, selected);
                Select(selected);
            }
            else if (subject is WorkStation quarry)
            {
                quarry.SetOre(selected == 0 ? ItemId.CopperOre : ItemId.IronOre);
                Close();
            }
        }

        internal void Close()
        {
            overlay.gameObject.SetActive(false);
            Time.timeScale = 1f;
            subject = null;
            player.ResumeWorldInput();
        }
    }
}
