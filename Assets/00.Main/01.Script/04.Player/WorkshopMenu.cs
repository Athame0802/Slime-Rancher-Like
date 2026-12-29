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

        static readonly string[] BuildingIcons =
            { "BuildFarm", "BuildQuarry", "BuildSmelter", "BuildLaundry", "BuildSupply", "BuildStorage", "BuildShop", "BuildRanch", "BuildCrafting", "BuildManagement", "BuildFishTank" };
        static readonly string[] BuildingInfo =
        {
            "과일, 채소, 버섯을 던져 심으면 마법 슬라임이 기른다.",
            "채광 슬라임이 광석과 재료를 캔다. E로 캘 품목을 바꾼다.",
            "불 슬라임이 광석을 주괴로 제련하고 모래와 점토를 가공한다.",
            "물 슬라임이 세탁기 안에 들어가 빨랫감과 함께 빙글빙글 돌며 빨래를 한다.",
            "배고픈 슬라임이 찾아와 밥을 먹는 곳이다. 음식을 던져 채워 두면 된다.",
            "아이템을 던져 넣어 보관한다. 길게 흡입하면 다시 꺼낼 수 있다.",
            "업그레이드를 사고 농작물이나 제련한 광물을 팔 수 있다.",
            "생포한 동물을 최대 3마리까지 함께 키운다. 채소를 넣으면 마법 슬라임이 차례로 돌봐 고기를 생산한다.",
            "선택한 레시피의 재료를 넣으면 제작 스탯이 있는 슬라임이 제품을 만든다.",
            "공장 지도에서 슬라임 위치와 경로를 보고 작업과 운반지를 지정한다.",
            "생선 한 마리를 던져 넣으면 물 스탯이 있는 슬라임이 같은 종류의 생선을 기른다."
        };
        static readonly string[] OreInfo =
        {
            "구리 주괴를 제련한다.",
            "철 주괴를 제련한다.",
            "제련소에서 유리로 가공한다.",
            "제련소에서 구운 점토로 가공한다.",
            "버섯 절임병과 말린 고기를 만들 때 쓴다."
        };

        readonly RectTransform safe;
        readonly PlayerController player;
        readonly ForemanDialogue foreman;
        readonly Image overlay, panel;
        readonly TMP_Text heading, balance, title, description, costText, actionText;
        readonly Image previewIcon, costCoin, submitFill;
        readonly Button submit;
        readonly Button previousPage, nextPage;
        readonly TMP_Text pageText;
        readonly Image[] cellFills, rings, icons, dots, badges;
        readonly Button[] choices;
        Component subject;
        int selected, count, page;
        float openedAt;
        internal bool IsOpen => overlay.gameObject.activeSelf;

        internal WorkshopMenu(RectTransform safe, PlayerController player, ForemanDialogue foreman)
        {
            this.safe = safe;
            this.player = player;
            this.foreman = foreman;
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
                choices[i].onClick.AddListener(() => Select(page * choices.Length + index, fromClick: true));
                icons[i] = Box(cellFills[i].transform, "Icon", Vector2.one * 0.5f, Vector2.zero, new Vector2(70, 70));
                badges[i] = UiShapes.Rounded(cellFills[i].transform, "Owned", new Vector2(0, -46), new Vector2(54, 22), UiPalette.MintDeep, 11);
                Label(badges[i].transform, "Owned text", Vector2.zero, new Vector2(50, 18), 13, Color.white, true).text = "보유";
            }
            previousPage = MakeButton(root, "Previous recipes", new Vector2(-315, -237), new Vector2(72, 40), UiPalette.Beige, 20, () => ChangePage(-1));
            nextPage = MakeButton(root, "Next recipes", new Vector2(-121, -237), new Vector2(72, 40), UiPalette.Beige, 20, () => ChangePage(1));
            Label(previousPage.transform, "Previous", Vector2.zero, new Vector2(60, 32), 16, Ink, true).text = "이전";
            Label(nextPage.transform, "Next", Vector2.zero, new Vector2(60, 32), 16, Ink, true).text = "다음";
            pageText = Label(root, "Page", new Vector2(-218, -237), new Vector2(106, 36), 16, Ink, true);

            UiShapes.Rounded(root, "Divider", new Vector2(-14, -10), new Vector2(5, 470), UiPalette.BeigeDeep, 2.5f);

            UiShapes.DropShadow(root, "Preview shadow", new Vector2(DetailX, 156), new Vector2(160, 160), 80f, 8f);
            var preview = UiShapes.Shape(root, "Preview", new Vector2(DetailX, 156), new Vector2(160, 160), UiShapes.Disc, UiPalette.YellowSoft);
            UiShapes.Shape(preview.transform, "Preview rim", Vector2.zero, new Vector2(160, 160), UiShapes.Ring, UiPalette.Yellow);
            previewIcon = Box(preview.transform, "Preview icon", Vector2.one * 0.5f, Vector2.zero, new Vector2(118, 118));
            title = UiShapes.Emphasize(Label(root, "Name", new Vector2(DetailX, 46), new Vector2(380, 50), 32, Ink, true));
            title.enableAutoSizing = true;
            title.fontSizeMin = 21;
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

        static Component InteractionSubject(Transform target)
        {
            var plot = target.GetComponentInParent<BuildSite>();
            if (plot != null) return plot;
            var shop = target.GetComponentInParent<Shop>();
            if (shop != null && shop.IsReady) return shop;
            var station = target.GetComponentInParent<WorkStation>();
            return station != null && station.IsReady ? station : null;
        }

        internal string InteractionLabel(Transform target) => InteractionSubject(target) switch
        {
            BuildSite => "건축",
            Shop => "상점 열기",
            WorkStation { Kind: StationKind.Quarry } => "광종 선택",
            WorkStation { Kind: StationKind.Smelter } => "제련 재료 선택",
            WorkStation { Kind: StationKind.Crafting } => "제작법 선택",
            WorkStation => "작업장 설정",
            _ => ""
        };

        internal bool Open(Transform target)
        {
            subject = InteractionSubject(target);
            if (subject is BuildSite plot)
            {
                heading.text = "건축";
                count = BuildingIcons.Length;
                selected = (int)(GameManager.Instance.Workshop.ShopFunded ? BuildKind.Shop : plot.Selection);
            }
            else if (subject is Shop)
            {
                heading.text = "상점";
                count = Shop.ProductCount;
                selected = 0;
            }
            else if (subject is WorkStation station)
            {
                heading.text = station.StockName;
                (count, selected) = station.Kind switch
                {
                    StationKind.Quarry => (WorkStation.QuarryMaterials.Length + 1,
                        System.Array.IndexOf(WorkStation.QuarryMaterials, station.Output)),
                    StationKind.Smelter => (WorkStation.SmelterMaterials.Length + 1, station.SmelterMode),
                    StationKind.Crafting => (CraftingRecipe.Count + 1, station.RecipeIndex),
                    _ => (1, 0)
                };
            }
            else return false;

            page = Mathf.Max(0, selected) / choices.Length;
            DrawPage();
            overlay.gameObject.SetActive(true);
            openedAt = Time.unscaledTime;
            // The world (slimes, physics, production) waits while the player is in a panel.
            Time.timeScale = 0f;
            Select(Mathf.Clamp(selected, 0, count - 1));
            player.FreeCursor();
            return true;
        }

        bool IsShelfUpgrade(int index) => subject is WorkStation && index == count - 1;
        bool IsLocked(int index) => subject is WorkStation { Kind: StationKind.Quarry } && !IsShelfUpgrade(index) &&
            WorkStation.QuarryMaterials[index] == ItemId.RockSalt && !GameManager.HasVisited(ZoneType.Beach);

        void ChangePage(int delta)
        {
            int next = Mathf.Clamp(page + delta, 0, (count - 1) / choices.Length);
            if (page == next) return;
            page = next;
            DrawPage();
            Select(page * choices.Length);
        }

        void DrawPage()
        {
            int pages = (count - 1) / choices.Length + 1;
            previousPage.gameObject.SetActive(pages > 1);
            nextPage.gameObject.SetActive(pages > 1);
            pageText.gameObject.SetActive(pages > 1);
            previousPage.interactable = page > 0;
            nextPage.interactable = page + 1 < pages;
            pageText.text = $"{page + 1} / {pages}";
            for (int i = 0; i < choices.Length; i++)
            {
                int index = page * choices.Length + i;
                bool used = index < count;
                cellFills[i].gameObject.SetActive(used);
                dots[i].gameObject.SetActive(!used);
                if (used) icons[i].sprite = SpriteFor(IconOf(index));
            }
        }

        string IconOf(int index) => IsShelfUpgrade(index) ? "OutputShelfExpansion" : subject switch
        {
            BuildSite => BuildingIcons[index],
            Shop => Shop.ProductIcon(index),
            WorkStation { Kind: StationKind.Crafting } => ItemIcon(CraftingRecipe.At(index).Output),
            WorkStation { Kind: StationKind.Smelter } => index == 0 ? "AutoSmelt" :
                ItemIcon(new ItemStack(WorkStation.RefinedProduct(WorkStation.SmelterMaterials[index]), 1)),
            _ => ItemIcon(new ItemStack(WorkStation.QuarryMaterials[index], 1))
        };

        string NameOf(int index) => IsShelfUpgrade(index) ? "수령함 확장" : subject switch
        {
            BuildSite => BuildSite.NameOf((BuildKind)index),
            Shop => Shop.ProductName(player, index),
            WorkStation { Kind: StationKind.Crafting } => CraftingRecipe.At(index).Name,
            WorkStation { Kind: StationKind.Smelter } => index == 0 ? "자동 제련" :
                ItemCatalog.DisplayName(WorkStation.RefinedProduct(WorkStation.SmelterMaterials[index])),
            _ => ItemCatalog.DisplayName(WorkStation.QuarryMaterials[index])
        };

        string InfoOf(int index) => IsShelfUpgrade(index) ? "수령함 30 → 45개\n조립 키트 ×1 필요" : subject switch
        {
            BuildSite => BuildingInfo[index],
            Shop => Shop.ProductInfo(index),
            WorkStation { Kind: StationKind.Crafting } => CraftingRecipe.At(index).Description(),
            WorkStation { Kind: StationKind.Smelter } => index switch
            {
                0 => "사용할 수 있는 재료를 자동으로 가공한다.",
                3 => "모래 3개를 녹여 유리 2개를 만든다.",
                4 => "점토 2개를 구워 구운 점토 2개를 만든다.",
                _ => ItemCatalog.DisplayName(WorkStation.SmelterMaterials[index]) + " 1개를 제련한다."
            },
            _ when IsLocked(index) => "조개물길 해안에 처음 방문하면 캘 수 있다.",
            _ => OreInfo[index]
        };

        int PriceOf(int index) => subject switch
        {
            BuildSite => BuildSite.CostOf((BuildKind)index),
            Shop => Shop.Price(player, index),
            _ when IsShelfUpgrade(index) => WorkStation.ShelfUpgradePrice,
            _ => 0
        };

        bool Owned(int index) => subject switch
        {
            Shop shop => shop.Owned(player, index),
            WorkStation station when IsShelfUpgrade(index) => station.ShelfExpanded,
            WorkStation { Kind: StationKind.Crafting } station => station.RecipeIndex == index,
            WorkStation { Kind: StationKind.Smelter } station => station.SmelterMode == index,
            WorkStation quarry => quarry.Output == WorkStation.QuarryMaterials[index],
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
            for (int i = 0; i < choices.Length && page * choices.Length + i < count; i++)
            {
                float target = page * choices.Length + i == selected ? 1.08f + Mathf.Sin(Time.unscaledTime * 3.2f) * 0.015f : 1f;
                var cell = cellFills[i].rectTransform;
                float current = Mathf.Lerp(cell.localScale.x, target, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                cell.localScale = Vector3.one * current;
                rings[i].rectTransform.localScale = cell.localScale;
            }
        }

        void Select(int index, bool fromClick = false)
        {
            if (fromClick && index != selected) GameAudio.PlayUiSlot();
            selected = index;
            for (int i = 0; i < choices.Length; i++)
            {
                int option = page * choices.Length + i;
                bool on = option == selected && option < count;
                rings[i].gameObject.SetActive(on);
                if (option < count)
                {
                    cellFills[i].color = on ? UiPalette.YellowSoft : UiPalette.Beige;
                    badges[i].gameObject.SetActive(Owned(option));
                }
            }
            previewIcon.sprite = SpriteFor(IconOf(selected));
            title.text = NameOf(selected);
            description.text = InfoOf(selected);
            UpdateAction();
        }

        bool ForemanIntervenes => subject is BuildSite && (BuildKind)selected != BuildKind.Shop &&
            GameManager.Instance.Workshop.ShopFunded;

        internal void UpdateAction()
        {
            if (!IsOpen || subject == null) return;
            int money = GameManager.Instance != null ? GameManager.Instance.Money : 0;
            balance.text = $"{money:N0}";
            bool owned = Owned(selected);
            int price = PriceOf(selected);
            bool expansion = IsShelfUpgrade(selected);
            bool free = subject is WorkStation && !expansion;
            costCoin.gameObject.SetActive(!free);
            costText.gameObject.SetActive(!free);
            string have = money < price ? $"<color=#{ColorUtility.ToHtmlStringRGB(UiPalette.Short)}>{money:N0}</color>" : $"{money:N0}";
            costText.text = $"{have} / {price:N0}";
            // Keep the coin snug against the left edge of the centred amount.
            float width = costText.GetPreferredValues(costText.text).x;
            costCoin.rectTransform.anchoredPosition = new Vector2(DetailX + 20 - width * 0.5f - 24f, -148);
            bool affordable = free || money >= price;
            bool kitMissing = expansion && !player.Inventory.Has(ItemId.AssemblyKit);
            bool locked = IsLocked(selected);
            submit.interactable = ForemanIntervenes || !owned && affordable && !kitMissing && !locked;
            submitFill.color = submit.interactable ? UiPalette.Yellow : UiPalette.BeigeDeep;
            actionText.color = submit.interactable ? Ink : Soft;
            actionText.text = ForemanIntervenes ? "건축" : owned ? (free ? "선택됨" : expansion ? "확장 완료" : "보유 중") :
                locked ? "잠김" : !affordable ? "코인 부족" : kitMissing ? "조립 키트 부족" :
                expansion ? "확장" : subject is BuildSite ? "건축" : free ? "적용" : "구매";
        }

        void Confirm()
        {
            if (ForemanIntervenes)
            {
                Close();
                foreman.StopOtherConstruction();
                return;
            }
            if (subject is BuildSite plot)
            {
                if (plot.Build((BuildKind)selected)) Close();
            }
            else if (subject is Shop shop)
            {
                shop.Buy(player, selected);
                Select(selected);
            }
            else if (subject is WorkStation station)
            {
                if (IsShelfUpgrade(selected))
                {
                    if (station.ExpandShelf(player)) Select(selected);
                    return;
                }
                if (station.Kind == StationKind.Crafting) station.SetCraftRecipe(selected);
                else if (station.Kind == StationKind.Smelter) station.SetSmelterMode(selected);
                else station.SetOre(WorkStation.QuarryMaterials[selected]);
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
