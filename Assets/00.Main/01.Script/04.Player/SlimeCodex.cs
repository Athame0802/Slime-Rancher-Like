using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SlimeRancher.HudController;

namespace SlimeRancher
{
    internal sealed class SlimeCodex
    {
        const float PopupSeconds = 6f;
        static readonly Vector2 Center = Vector2.one * 0.5f;
        static readonly Vector2 PopupSize = new Vector2(414, 152);
        static readonly Vector2 PanelSize = new Vector2(932, 524);
        static readonly Color MutedStatInk = Color.Lerp(Ink, Soft, .68f);
        static readonly (WorkSkill Skill, string Name, string Icon)[] Stats =
        {
            (WorkSkill.Magic, "마법", "StatMagic"),
            (WorkSkill.Fire, "불", "StatFire"),
            (WorkSkill.Water, "물", "StatWater"),
            (WorkSkill.Mining, "채광", "StatMining"),
            (WorkSkill.Carrying, "운반", "StatCarrying"),
            (WorkSkill.Crafting, "제작", "StatCrafting")
        };

        readonly RectTransform safe, shortcut, popup, panel;
        readonly RectTransform partyShortcut;
        readonly TMP_Text partyKey;
        readonly RectTransform entries;
        readonly Image[] appetite = new Image[10];
        readonly TMP_Text foodNeed, shortcutKey;
        readonly Image backdrop, popupIcon, detailIcon;
        readonly TMP_Text popupName, popupDescription, popupSkill;
        readonly TMP_Text progress, empty, detailName, detailDescription, detailSkill, detailHabitat;
        readonly TMP_Text[] detailStatValues = new TMP_Text[Stats.Length];
        readonly GameObject detail;
        readonly PlayerController player;
        readonly Queue<SlimeKind> pending = new();
        readonly Dictionary<SlimeKind, Image> tiles = new();
        SlimeKind? selected;
        float remaining, previousTimeScale;

        internal bool IsOpen => backdrop.gameObject.activeSelf;

        internal float ActiveCornerTop
        {
            get
            {
                var card = popup.gameObject.activeSelf ? popup : partyShortcut.gameObject.activeSelf ? partyShortcut : shortcut;
                return card.gameObject.activeSelf
                    ? card.anchoredPosition.y + card.rect.height * card.localScale.y * .5f
                    : 0f;
            }
        }

        internal SlimeCodex(RectTransform safe, PlayerController player, HudController hud)
        {
            this.safe = safe;
            this.player = player;

            shortcut = Card(safe, "Slime codex shortcut", Vector2.right, Vector2.zero, new Vector2(198, 36), UiPalette.Ivory, 18).rectTransform;
            var key = UiShapes.Rounded(shortcut, "Key", new Vector2(-51, 0), new Vector2(72, 26), UiPalette.YellowSoft, 8);
            shortcutKey = Label(key.transform, "Shortcut key", Vector2.zero, new Vector2(66, 24), 15, Ink, true);
            Label(shortcut, "Shortcut label", new Vector2(40, 0), new Vector2(104, 28), 16, Ink, true).text = "슬라임 도감";
            partyShortcut = Card(safe, "Party shortcut", Vector2.right, Vector2.zero, new Vector2(198, 36), UiPalette.Ivory, 18).rectTransform;
            var partyCap = UiShapes.Rounded(partyShortcut, "Key", new Vector2(-51, 0), new Vector2(72, 26), UiPalette.Mint, 8);
            partyKey = Label(partyCap.transform, "Party key", Vector2.zero, new Vector2(66, 24), 15, Ink, true);
            Label(partyShortcut, "Party label", new Vector2(40, 0), new Vector2(106, 28), 16, Ink, true).text = "파티 준비 현황";
            hud.TrackHudText(partyShortcut);

            popup = Card(safe, "Slime discovery", Vector2.right, Vector2.zero, PopupSize, UiPalette.Ivory, 26).rectTransform;
            var well = UiShapes.Shape(popup, "Icon well", new Vector2(-154, 24), new Vector2(74, 74), UiShapes.Disc, UiPalette.YellowSoft);
            popupIcon = Box(well.transform, "Slime icon", Center, Vector2.zero, new Vector2(64, 64));
            Label(popup, "Discovery label", new Vector2(40, 54), new Vector2(288, 20), 14, Ink, true, false).text = "첫 획득";
            popupName = UiShapes.Emphasize(Label(popup, "Slime name", new Vector2(40, 31), new Vector2(288, 29), 23, Ink, true, false));
            popupDescription = Label(popup, "Description", new Vector2(40, 5), new Vector2(288, 26), 15, Ink, false, false);
            var skillBar = UiShapes.Rounded(popup, "Skill card", new Vector2(0, -43), new Vector2(378, 48), UiPalette.Beige, 15);
            popupSkill = Label(skillBar.transform, "Skill", Vector2.zero, new Vector2(350, 44), 16, Ink, true, false);
            hud.TrackHudText(shortcut);
            hud.TrackHudText(popup);
            popup.gameObject.SetActive(false);

            backdrop = Box(safe, "Codex backdrop", Center, Vector2.zero, Vector2.zero);
            backdrop.color = new Color32(70, 52, 40, 90);
            backdrop.raycastTarget = true;
            backdrop.rectTransform.anchorMin = Vector2.zero;
            backdrop.rectTransform.anchorMax = Vector2.one;

            panel = Card(backdrop.transform, "Slime codex", Center, Vector2.zero, PanelSize, UiPalette.Ivory, 44).rectTransform;
            UiShapes.Emphasize(Label(panel, "Title", new Vector2(-324, 216), new Vector2(218, 52), 30, Ink, true, false)).text = "슬라임 도감";
            progress = Label(panel, "Discovery count", new Vector2(-100, 215), new Vector2(156, 34), 17, Soft, true);
            var close = UiShapes.Rounded(panel, "Close", new Vector2(361, 217), new Vector2(144, 34), UiPalette.Beige, 17);
            AddButton(close).onClick.AddListener(Close);
            Label(close.transform, "Close label", Vector2.zero, new Vector2(136, 30), 15, Ink, true).text = "닫기 · ESC";

            var viewport = Box(panel, "Codex viewport", Center, new Vector2(-225, -20), new Vector2(428, 404));
            viewport.color = Color.clear;
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            entries = (RectTransform)new GameObject("Discovered slimes", typeof(RectTransform)).transform;
            entries.SetParent(viewport.transform, false);
            entries.anchorMin = Vector2.up;
            entries.anchorMax = Vector2.one;
            entries.pivot = Vector2.up;
            entries.anchoredPosition = Vector2.zero;
            entries.sizeDelta = new Vector2(0, 404);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = entries;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;
            var grid = entries.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(96, 88);
            grid.spacing = new Vector2(10, 10);
            grid.padding = new RectOffset(5, 5, 5, 5);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;

            foreach (SlimeKind kind in SlimeGuide.Entries.Keys)
            {
                var tile = UiShapes.Rounded(entries, kind.ToString(), Vector2.zero, grid.cellSize, UiPalette.Beige, 18);
                AddButton(tile).onClick.AddListener(() => Select(kind, fromClick: true));
                Box(tile.transform, "Icon", Center, new Vector2(0, 9), new Vector2(55, 55), SlimeIcon(kind));
                Label(tile.transform, "Name", new Vector2(0, -29), new Vector2(89, 23), 13, Ink, true).text = ItemCatalog.SlimeName(kind);
                tiles.Add(kind, tile);
            }

            empty = Label(panel, "Empty codex", new Vector2(0, -12), new Vector2(362, 100), 19, Ink);
            empty.text = "아직 발견한 슬라임이 없어요.\n슬라임을 흡입해 도감에 등록하세요.";

            var sheet = UiShapes.Rounded(panel, "Species details", new Vector2(222, -20), new Vector2(420, 404), UiPalette.Beige, 30);
            detail = sheet.gameObject;
            var portrait = UiShapes.Shape(sheet.transform, "Portrait well", new Vector2(0, 155), new Vector2(76, 76), UiShapes.Disc, UiPalette.YellowSoft);
            detailIcon = Box(portrait.transform, "Portrait", Center, Vector2.zero, new Vector2(72, 72));
            detailName = UiShapes.Emphasize(Label(sheet.transform, "Slime name", new Vector2(0, 101), new Vector2(378, 34), 26, Ink, true));
            detailHabitat = Label(sheet.transform, "Species habitat", new Vector2(0, 73), new Vector2(376, 26), 15, Soft, true);
            detailDescription = Label(sheet.transform, "Description", Vector2.zero, new Vector2(352, 44), 18, Ink);
            var diet = UiShapes.Rounded(sheet.transform, "Base appetite", new Vector2(0, 41),
                new Vector2(376, 34), UiPalette.Ivory, 15);
            Label(diet.transform, "Appetite", new Vector2(-133, 0), new Vector2(100, 23), 14, Ink, true).text = "100% 필요량";
            for (int i = 0; i < appetite.Length; i++)
                appetite[i] = Box(diet.transform, "Carrot " + i, Center, new Vector2(-77 + i * 22, 0), new Vector2(22, 22), "Carrot");
            foodNeed = Label(diet.transform, "Fullness", new Vector2(151, 0), new Vector2(62, 24), 15, Ink, true);
            CreateStats(sheet.transform);
            var skill = UiShapes.Rounded(sheet.transform, "Skill card", new Vector2(0, -148), new Vector2(376, 88), UiPalette.Ivory, 22);
            Label(skill.transform, "Skill heading", new Vector2(0, 28), new Vector2(342, 20), 15, Ink, true, false).text = "스킬";
            detailSkill = Label(skill.transform, "Skill text", new Vector2(0, -10), new Vector2(342, 55), 17, Ink, false, false);
            backdrop.gameObject.SetActive(false);
        }

        void CreateStats(Transform sheet)
        {
            const float width = 376f;
            float cell = width / Stats.Length;
            var row = UiShapes.Rounded(sheet, "Species stats", new Vector2(0, -62), new Vector2(width, 76), UiPalette.Ivory, 20);
            for (int i = 0; i < Stats.Length; i++)
            {
                var (skill, label, icon) = Stats[i];
                float left = i * cell - width / 2f;
                float x = left + cell / 2f;
                if (i > 0)
                    UiShapes.Rounded(row.transform, "Stat divider", new Vector2(left, 0), new Vector2(1.5f, 53), UiPalette.BeigeDeep, .75f);
                Box(row.transform, $"{skill} icon", Center, new Vector2(x, 17), new Vector2(30, 30), icon);
                Label(row.transform, $"{skill} label", new Vector2(x, -5.5f), new Vector2(cell, 15), 13, MutedStatInk, true).text = label;
                detailStatValues[i] = Label(row.transform, $"{skill} value", new Vector2(x, -23.5f), new Vector2(cell, 20), 21, Ink, true);
            }
        }

        static Button AddButton(Image image)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        internal void Open()
        {
            RefreshEntries();
            backdrop.transform.SetAsLastSibling();
            backdrop.gameObject.SetActive(true);
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            player.FreeCursor();
        }

        internal void Close()
        {
            if (!IsOpen) return;
            backdrop.gameObject.SetActive(false);
            Time.timeScale = previousTimeScale;
            if (player != null) player.ResumeWorldInput();
        }

        internal void OnDiscovered(SlimeKind kind)
        {
            pending.Enqueue(kind);
            if (IsOpen) RefreshEntries();
        }

        internal void Tick(bool workshopOpen)
        {
            if (IsOpen)
                panel.localScale = Vector3.one * Mathf.Clamp01(Mathf.Min((safe.rect.width - 24f) / PanelSize.x,
                    (safe.rect.height - 24f) / PanelSize.y));

            bool isPlaying = !IsOpen && !workshopOpen;
            shortcut.gameObject.SetActive(isPlaying);
            bool showParty = isPlaying && GameManager.Instance != null && GameManager.Instance.Workshop.PartyUnlocked;
            partyShortcut.gameObject.SetActive(showParty);
            if (!isPlaying)
            {
                popup.gameObject.SetActive(false);
                return;
            }

            // Keep the corner labels above the inventory when the available width is tight.
            float bottom = safe.rect.width < 820f ? 153f : 24f;
            shortcut.anchoredPosition = new Vector2(-121, bottom + 18);
            if (showParty)
            {
                partyShortcut.anchoredPosition = new Vector2(-121, bottom + 60);
                partyKey.text = player.Bindings.Display(PlayerCommand.Party);
                bottom += 42f;
            }
            string key = player.Bindings.Display(PlayerCommand.Codex);
            if (shortcutKey.text != key) shortcutKey.text = key;
            float scale = Mathf.Clamp01((safe.rect.width - 44f) / PopupSize.x);
            float popupBottom = Mathf.Max(bottom + 48f, safe.rect.width < 1320f ? 151f : 72f);
            popup.localScale = Vector3.one * scale;
            popup.anchoredPosition = new Vector2(-22f - PopupSize.x * scale * 0.5f, popupBottom + PopupSize.y * scale * 0.5f);

            if (remaining <= 0f && pending.TryDequeue(out var kind))
            {
                popupIcon.sprite = SpriteFor(SlimeIcon(kind));
                popupName.text = ItemCatalog.SlimeName(kind);
                popupDescription.text = SlimeGuide.Entries[kind].Description;
                string skill = SlimeGuide.SkillText(kind);
                popupSkill.transform.parent.gameObject.SetActive(skill.Length > 0);
                popupSkill.text = skill.Length > 0 ? $"스킬 · {skill}" : string.Empty;
                remaining = PopupSeconds;
            }
            popup.gameObject.SetActive(remaining > 0f);
            remaining = Mathf.Max(0f, remaining - Time.unscaledDeltaTime);
        }

        void RefreshEntries()
        {
            SlimeKind? first = null;
            int count = 0;
            foreach (SlimeKind kind in SlimeGuide.Entries.Keys)
            {
                bool discovered = player.HasDiscoveredSlime(kind);
                tiles[kind].gameObject.SetActive(discovered);
                if (!discovered) continue;
                first ??= kind;
                count++;
            }
            progress.text = $"{count} / {tiles.Count}종 발견";
            entries.sizeDelta = new Vector2(0, Mathf.Max(404f, 98f * Mathf.CeilToInt(count / 4f)));
            empty.gameObject.SetActive(first == null);
            detail.SetActive(first != null);
            if (first is SlimeKind kindToShow)
                Select(selected is SlimeKind last && tiles[last].gameObject.activeSelf ? last : kindToShow);
        }

        void Select(SlimeKind kind, bool fromClick = false)
        {
            if (fromClick && selected != kind) GameAudio.PlayUiSlot();
            if (selected is SlimeKind previous) tiles[previous].color = UiPalette.Beige;
            selected = kind;
            tiles[kind].color = UiPalette.YellowSoft;
            detailIcon.sprite = SpriteFor(SlimeIcon(kind));
            detailName.text = ItemCatalog.SlimeName(kind);
            int carrots = ItemCatalog.CarrotsToFill(kind);
            foodNeed.text = $"{carrots * ItemCatalog.StandardFoodFullness:0}";
            for (int i = 0; i < appetite.Length; i++)
                appetite[i].color = i < carrots ? Color.white : new Color(.42f, .36f, .30f, .23f);
            string habitat = SlimeGuide.SpecializedHabitat(kind);
            string region = string.IsNullOrEmpty(habitat) ? "" : habitat + " · ";
            detailHabitat.text = $"{ItemCatalog.RarityName(ItemCatalog.RarityOf(kind))} · {region}{ItemCatalog.FoodCategoryName(ItemCatalog.PreferredFoodOf(kind))}";
            detailDescription.text = SlimeGuide.Entries[kind].Description;
            var species = SlimeAgent.PrefabFor(kind);
            for (int i = 0; i < Stats.Length; i++)
            {
                int? value = species != null ? species.Skill(Stats[i].Skill) : null;
                detailStatValues[i].text = value?.ToString() ?? "—";
                detailStatValues[i].color = value > 0 ? Ink : MutedStatInk;
            }
            detailSkill.text = SlimeGuide.SkillText(kind);
            detailSkill.transform.parent.gameObject.SetActive(detailSkill.text.Length > 0);
        }
    }
}
