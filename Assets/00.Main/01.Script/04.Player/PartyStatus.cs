using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static SlimeRancher.HudController;
using static SlimeRancher.UiPalette;

namespace SlimeRancher
{
    internal sealed class PartyStatus
    {
        static readonly Vector2 Center = Vector2.one * .5f;
        static readonly ZoneType[] Regions =
            { ZoneType.Dewwind, ZoneType.Beach, ZoneType.Ember, ZoneType.Echolime, ZoneType.Wetland };
        static readonly string[] Stages = { "골조 준비", "구동부 조립", "상판 주문", "식탁 완성" };

        readonly PlayerController player;
        readonly RectTransform safe, panel;
        readonly GameObject overlay;
        readonly Button close;
        readonly TMP_Text heading, headline;
        PartyStation station;
        readonly List<Action<WorkshopProgress>> refresh = new();
        float previousScale;

        internal bool IsOpen => overlay.activeSelf;
        internal bool Available => GameManager.Instance != null && GameManager.Instance.Workshop.PartyUnlocked;

        internal PartyStatus(RectTransform safe, PlayerController player)
        {
            this.safe = safe;
            this.player = player;
            var shade = Box(safe, "Party backdrop", Center, Vector2.zero, Vector2.zero);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.color = new Color32(58, 43, 35, 125);
            shade.raycastTarget = true;
            overlay = shade.gameObject;
            panel = MenuArt.Frame(shade.transform, "Party status", Vector2.zero, new(1060,636)).rectTransform;
            var flags = MenuArt.Art(panel, "Bunting", new(0,-3), new(394,66), "Garland");
            flags.rectTransform.anchorMin = flags.rectTransform.anchorMax = new(.5f,1f);
            heading = Text(panel, "파티 준비 현황", -325, 269, 320, 32, true);
            close = PauseMenu.AddButton(panel, "닫기 · ESC", new(419, 270), new(148, 40), Beige, Close);
            headline = Text(panel, "", 61, 268, 506, 18, false);
            FoodList();
            Invitations();
            Table();
            overlay.SetActive(false);
        }

        static TMP_Text Text(Transform parent, string text, float x, float y, float width, int size, bool left)
        {
            var label = Label(parent, text.Length == 0 ? "Progress" : text, new(x, y), new(width, size + 12),
                size, TextInk, true, !left);
            label.text = text;
            return MenuArt.Letter(label);
        }

        Transform Section(string name, Vector2 pos, Vector2 size, Color accent, Func<WorkshopProgress,string> progress)
        {
            var background = MenuArt.Inset(panel, name, pos, size);
            // Keep the cream rows neutral so status colours remain distinct in each section.
            background.color = accent == Mint ? new Color32(192, 250, 243, 255)
                : accent == Sky ? new Color32(193, 229, 255, 255)
                : new Color32(255, 212, 180, 255);
            var area = background.transform;
            float y = size.y / 2 - 32;
            UiShapes.Rounded(area, "Accent", new(25-size.x/2, y), new(7, 23), accent, 4);
            Text(area, name, 143-size.x/2, y, 204, 22, true);
            var badge = UiShapes.Rounded(area, "Count", new(size.x/2-82, y), new(126, 32), accent, 16);
            var label = Text(badge.transform, "", 0, 0, 118, 17, false);
            refresh.Add(w => label.text = progress(w));
            return area;
        }

        Button ActionRow(Image row, bool pantry, Func<WorkshopProgress,bool> submit)
        {
            row.raycastTarget = true;
            var button = row.gameObject.AddComponent<HoverButton>();
            button.targetGraphic = row;
            var colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                if (!IsOpen || station == null || station.IsPantry != pantry || !button.interactable) return;
                GameAudio.PlayUiSlot();
                submit(GameManager.Instance.Workshop);
                Redraw();
            });
            return button;
        }

        void FoodList()
        {
            var area = Section("파티 음식", new(-224,-28), new(544,522), Mint, w => $"{w.FoodCount} / {WorkshopProgress.FoodGoal}");
            int i = 0;
            foreach (var id in WorkshopProgress.PartyFoods)
            {
                var row = MenuArt.Inset(area, id.ToString(), new(i % 2 == 0 ? -128 : 128, 177 - i / 2 * 44), new(249, 39));
                Box(row.transform, "Food", Center, new(-99,0), new(28,28), ItemIcon(new ItemStack(id,1)));
                Text(row.transform, ItemCatalog.DisplayName(id), -15, 0, 126, 17, true);
                var state = Text(row.transform, "", 79, 0, 66, 15, false);
                var give = ActionRow(row, true, w => w.TryDonateFood(id, player.Inventory));
                refresh.Add(w =>
                {
                    bool done = w.HasFood(id);
                    bool ready = station != null && station.IsPantry && !done && player.Inventory.Has(id);
                    give.interactable = ready;
                    row.color = done ? Mint : ready ? Yellow : Ivory;
                    state.text = done ? "납품 완료" : ready ? "맡기기" : "준비 중";
                    state.color = done || ready ? Headline : TextInk;
                });
                i++;
            }
            Text(area, "종류별로 한 개씩", 128,-219,238,16,false).color = TextInk;
        }

        void Invitations()
        {
            var area = Section("초대장", new(282, 108), new(428,250), Sky,
                w => $"{Regions.Length - w.RemainingInvitations} / {Regions.Length}");
            for (int i = 0; i < Regions.Length; i++)
            {
                var zone = Regions[i];
                var row = MenuArt.Inset(area, zone.ToString(), new(0, 46 - i*35), new(390,31));
                Text(row.transform, GameManager.ZoneName(zone), -53,0,240,17,true);
                var state = Text(row.transform, "", 117,0,118,16,false);
                refresh.Add(w =>
                {
                    bool done = w.Invited(zone);
                    row.color = done ? Mint : Ivory;
                    state.text = done ? "전달 완료" : player.HasBond(zone) ? "교감 · 미전달" : "미교감";
                });
            }
        }

        void Table()
        {
            var area = Section("회전 식탁", new(282,-164), new(428,250), Yellow, w => Stages[w.TableStage]);
            int i = 0;
            foreach (var (id, total) in WorkshopProgress.TableParts)
            {
                var row = MenuArt.Inset(area, id.ToString(), new(i%2 == 0 ? -99 : 99, 37-i/2*52), new(192,46));
                Box(row.transform, "Part", Center, new(-72,0), new(28,28), id.ToString());
                Text(row.transform, ItemCatalog.DisplayName(id), -6,0,94,16,true);
                var count = Text(row.transform, "", 61,0,46,16,false);
                var give = ActionRow(row, false, w => w.TryDonatePart(id, player.Inventory));
                refresh.Add(w =>
                {
                    int left = w.PartsNeeded(id);
                    bool ready = station != null && !station.IsPantry && left > 0 && player.Inventory.Has(id);
                    give.interactable = ready;
                    count.text = $"{total-left}/{total}";
                    row.color = left == 0 ? Mint : ready ? Yellow : Ivory;
                });
                i++;
            }
            var top = MenuArt.Inset(area, "Oak top", new(0,-77), new(390,52));
            Box(top.transform, "Coin", Center, new(-168,0), new(29,29), "Coin");
            Text(top.transform, "원목 상판", -85,0,114,18,true);
            var price = Text(top.transform, "", 77,0,222,17,false);
            var order = ActionRow(top, false, w => w.TryBuyTop());
            refresh.Add(w =>
            {
                bool bought = w.TableStage == 3;
                bool canOrder = station != null && !station.IsPantry && w.TableStage == 2;
                int missing = WorkshopProgress.TopPrice - GameManager.Instance.Money;
                order.interactable = canOrder && missing <= 0;
                top.color = bought ? Mint : order.interactable ? Yellow : YellowSoft;
                price.text = bought ? "결제 완료" : order.interactable ? $"{WorkshopProgress.TopPrice:N0}코인 · 주문하기" :
                    canOrder ? $"{missing:N0}코인 부족" : $"남은 비용  {WorkshopProgress.TopPrice:N0} 코인";
            });
        }

        void LayoutStation()
        {
            bool all = station == null;
            bool food = !all && station.IsPantry;
            float width = all ? 1060 : food ? 610 : 540;
            float height = all ? 636 : food ? 676 : 404;
            panel.sizeDelta = new(width, height);
            heading.rectTransform.anchoredPosition = new(205-width/2, height/2-49);
            close.GetComponent<RectTransform>().anchoredPosition = new(width/2-111, height/2-48);
            headline.rectTransform.anchoredPosition = all ? new(61,268) : new(0,height/2-98);
            void SectionAt(string title, bool show, Vector2 normal)
            {
                var section = (RectTransform)panel.Find(title);
                section.gameObject.SetActive(show);
                section.anchoredPosition = all ? normal : new(0,-48);
            }
            SectionAt("파티 음식", all || food, new(-224,-28));
            SectionAt("초대장", all, new(282,108));
            SectionAt("회전 식탁", !food, new(282,-164));
        }

        void Redraw()
        {
            var w = GameManager.Instance.Workshop;
            heading.text = station == null ? "파티 준비 현황" : station.Title;
            headline.text = w.PartyHeld ? "파티를 열었어요!" :
                w.CanStartParty ? "준비 완료! 작업반장에게 말을 걸어 보세요." :
                station == null ? "음식과 부품은 공장 입구 옆 파티 마당으로!" :
                station.IsPantry ? "노란색 음식을 누르면 한 개씩 맡길 수 있어요." :
                w.TableStage == 2 ? $"원목 상판 주문  ·  보유 {GameManager.Instance.Money:N0}코인" :
                w.TableStage == 3 ? "회전 식탁이 완성됐어요!" : "노란색 부품을 누르면 한 개씩 납품해요.";
            foreach (var update in refresh) update(w);
        }

        internal bool Open() => OpenAt(null);

        internal bool OpenAt(PartyStation source)
        {
            if (!Available || IsOpen) return false;
            station = source;
            LayoutStation();
            Redraw();
            previousScale = Time.timeScale;
            Time.timeScale = 0;
            player.FreeCursor();
            overlay.transform.SetAsLastSibling();
            overlay.SetActive(true);
            Fit();
            EventSystem.current?.SetSelectedGameObject(close.gameObject);
            return true;
        }

        internal void Fit()
        {
            if (IsOpen) panel.localScale = Vector3.one * Mathf.Clamp01(Mathf.Min(
                (safe.rect.width-32)/panel.rect.width, (safe.rect.height-32)/panel.rect.height));
        }

        internal void Close()
        {
            if (overlay == null || !IsOpen) return;
            overlay.SetActive(false);
            station = null;
            EventSystem.current?.SetSelectedGameObject(null);
            Time.timeScale = previousScale;
            player.ResumeWorldInput();
        }
    }
}
