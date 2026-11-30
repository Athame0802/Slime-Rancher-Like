using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static SlimeRancher.HudController;

namespace SlimeRancher
{
    internal sealed class WorkshopMenu
    {
        static readonly Vector2 Center = Vector2.one * 0.5f;
        static readonly string[] BuildingIcons = { "Carrot", "Ore", "Flame", "Laundry", "Bowl", "Crate", "Coin" };
        static readonly string[] ProductIcons = { "Heart", "Energy", "Jump", "Shell", "Flame", "Laundry" };
        readonly RectTransform safe;
        readonly PlayerController player;
        readonly Image overlay, panel;
        readonly TMP_Text heading, actionText;
        readonly Button close;
        readonly Button submit;
        readonly Button[] choices;
        readonly TMP_Text[] captions;
        readonly Image[] icons;
        Component subject;
        int selected;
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
            overlay = Box(safe, "Workshop menu backdrop", Center, Vector2.zero, Vector2.zero);
            overlay.rectTransform.anchorMin = Vector2.zero;
            overlay.rectTransform.anchorMax = Vector2.one;
            overlay.color = new Color32(42, 69, 58, 96);
            overlay.raycastTarget = true;
            panel = Box(overlay.transform, "Workshop menu", Center, Vector2.zero, new Vector2(610, 440), "Panel", true);
            heading = Label(panel.transform, "Menu title", new Vector2(-110, 168), new Vector2(310, 42), 30, Ink, true, false);
            close = MakeButton("Close", new Vector2(242, 168), new Vector2(62, 42), Close);
            Label(close.transform, "Close label", Vector2.zero, new Vector2(55, 34), 16, Ink).text = "닫기";
            int capacity = Mathf.Max(BuildingIcons.Length, Shop.ProductCount);
            choices = new Button[capacity];
            captions = new TMP_Text[capacity];
            icons = new Image[capacity];
            for (int i = 0; i < capacity; i++)
            {
                int index = i;
                choices[i] = MakeButton("Option " + i, new Vector2(i % 2 == 0 ? -142 : 142, 101 - (i / 2) * 63),
                    new Vector2(272, 55), () => Select(index));
                icons[i] = Box(choices[i].transform, "Icon", Center, new Vector2(-104, 0), new Vector2(36, 36));
                captions[i] = Label(choices[i].transform, "Option label", new Vector2(22, 0), new Vector2(202, 49), 17, Ink, true, false);
            }
            submit = MakeButton("Confirm selection", new Vector2(0, -165), new Vector2(294, 54), Confirm);
            submit.image.sprite = SpriteFor("SelectedSlot");
            actionText = Label(submit.transform, "Action", Vector2.zero, new Vector2(265, 42), 20, Ink, true);
            overlay.gameObject.SetActive(false);
        }

        Button MakeButton(string label, Vector2 offset, Vector2 size, UnityEngine.Events.UnityAction click)
        {
            var image = Box(panel.transform, label, Center, offset, size, "Slot", true);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color32(255, 246, 203, 255);
            colors.pressedColor = new Color32(217, 204, 153, 255);
            button.colors = colors;
            button.onClick.AddListener(click);
            return button;
        }

        internal bool Open(Transform target)
        {
            var plot = target.GetComponentInParent<BuildSite>();
            var shop = target.GetComponentInParent<Shop>();
            var quarry = target.GetComponentInParent<WorkStation>();
            int count;
            if (plot != null)
            {
                subject = plot;
                heading.text = "건축할 시설";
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

            float height = 188f + 63f * Mathf.CeilToInt(count / 2f);
            panel.rectTransform.sizeDelta = new Vector2(610f, height);
            heading.rectTransform.anchoredPosition = new Vector2(-110, height * 0.5f - 52f);
            close.image.rectTransform.anchoredPosition = new Vector2(242, height * 0.5f - 52f);
            submit.image.rectTransform.anchoredPosition = new Vector2(0, 55f - height * 0.5f);
            for (int i = 0; i < choices.Length; i++)
            {
                choices[i].gameObject.SetActive(i < count);
                choices[i].image.rectTransform.anchoredPosition = new Vector2(i % 2 == 0 ? -142 : 142,
                    height * 0.5f - 119f - i / 2 * 63f);
            }
            overlay.gameObject.SetActive(true);
            Refresh();
            Select(selected);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return true;
        }

        internal void Fit()
        {
            Vector2 size = panel.rectTransform.sizeDelta;
            float scale = Mathf.Clamp(Mathf.Min((safe.rect.width - 18) / size.x, (safe.rect.height - 18) / size.y), 0.1f, 1f);
            panel.rectTransform.localScale = Vector3.one * scale;
            if (subject == null) Close();
        }

        void Refresh()
        {
            for (int i = 0; i < choices.Length; i++)
            {
                if (!choices[i].gameObject.activeSelf) continue;
                string icon, caption;
                if (subject is BuildSite)
                {
                    var kind = (BuildKind)i;
                    icon = BuildingIcons[i];
                    caption = BuildSite.NameOf(kind) + " · " + BuildSite.CostOf(kind) + " 코인";
                }
                else if (subject is Shop shop)
                {
                    icon = ProductIcons[i];
                    caption = Shop.ProductName(i) + (shop.Owned(player, i) ? " · 보유 중" : $" · {Shop.Price(i)} 코인");
                }
                else
                {
                    icon = i == 0 ? "Ore" : "IronOre";
                    caption = ItemCatalog.DisplayName(i == 0 ? ItemId.CopperOre : ItemId.IronOre);
                }
                icons[i].sprite = SpriteFor(icon);
                captions[i].text = caption;
            }
        }

        void Select(int index)
        {
            selected = index;
            for (int i = 0; i < choices.Length; i++)
                choices[i].image.sprite = SpriteFor(i == selected ? "SelectedSlot" : "Slot");
            UpdateAction();
        }

        internal void UpdateAction()
        {
            if (!IsOpen) return;
            bool owned = subject is Shop shop && shop.Owned(player, selected);
            int price = subject is Shop ? Shop.Price(selected) : subject is BuildSite ? BuildSite.CostOf((BuildKind)selected) : 0;
            int missing = price - GameManager.Instance.Money;
            submit.interactable = !owned && missing <= 0;
            actionText.text = owned ? "이미 보유 중" : missing > 0 ? $"{missing} 코인 부족" :
                subject is BuildSite ? "건축하기" : subject is WorkStation ? "광종 적용" : "구매하기";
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
                Refresh();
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
            subject = null;
            player.ResumeWorldInput();
        }
    }
}
