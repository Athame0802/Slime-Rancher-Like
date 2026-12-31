using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static SlimeRancher.HudController;
using static SlimeRancher.FactoryLesson;

namespace SlimeRancher
{
    internal sealed class WorkshopTutorial
    {
        readonly PlayerController player;
        readonly PlayerRigBuilder rig;
        readonly TutorialPopup popup;
        readonly RectTransform safe, offer, marker;
        readonly Button learn;
        float oldScale, nextScan;
        SlimeAgent worker;
        float carrotInFlightUntil;
        internal void CarrotLaunched(float seconds) => carrotInFlightUntil = Time.time + seconds;
        int lastPercent = -1;
        string growth;
        WorkSkill scannedSkill;

        internal bool IsOpen => offer.gameObject.activeSelf;

        internal WorkshopTutorial(RectTransform safe, PlayerController player, TutorialPopup popup)
        {
            this.player = player;
            this.safe = safe;
            this.popup = popup;
            rig = player.GetComponent<PlayerRigBuilder>();
            Vector2 center = Vector2.one * .5f;
            marker = Card(safe, "Deferred lesson", center, Vector2.zero, new(38, 42), UiPalette.Yellow, 19).rectTransform;
            Label(marker, "Attention", Vector2.zero, new(34, 40), 30, Ink, true).text = "!";
            marker.gameObject.SetActive(false);

            offer = MenuArt.Frame(safe, "Transport offer", new(-24,0), new(382,244)).rectTransform;
            offer.anchorMin = offer.anchorMax = new(1,.5f);
            offer.pivot = new(1, .5f);
            var face = HudController.Rect(offer, "Foreman", center, new(-119, 69), new(112, 112)).gameObject.AddComponent<RawImage>();
            face.texture = Resources.Load<Texture2D>("WorkshopUI/ForemanFaces");
            face.uvRect = new(1f / 3, .5f, 1f / 3, .5f);
            face.raycastTarget = false;
            Label(offer, "Offer title", new(51, 63), new(222, 42), 23, Ink, true).text = "운반 자동화";
            Label(offer, "Offer text", new(0, -9), new(342, 64), 18, TextInk, true, false).text =
                "벌써 세 번이나 직접 나르셨네요!\n판매와 배급을 슬라임에게 맡겨 볼까요?";
            learn = PauseMenu.AddButton(offer, "지금 배우기", new(-83, -77), new(162, 48), UiPalette.Mint, () =>
            {
                GameManager.Instance.Workshop.LearnTransport();
                Close();
            });
            PauseMenu.AddButton(offer, "나중에", new(91, -77), new(144, 48), UiPalette.Beige, Defer);
            offer.gameObject.SetActive(false);
        }

        internal bool TryPrompt(GameManager gm, ForemanDialogue dialogue)
        {
            if (gm == null || !gm.Workshop.PartyUnlocked || player.InDewwind ||
                gm.PlayerZone != ZoneType.Factory || !GameManager.IsInsideFactory(player.transform.position)) return false;
            if (gm.Workshop.NeedsHandover)
            {
                dialogue.Handover();
                return true;
            }
            if (gm.Workshop.Transport != TransportLesson.Offered) return false;
            oldScale = Time.timeScale;
            Time.timeScale = 0;
            player.FreeCursor();
            offer.SetAsLastSibling();
            offer.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(learn.gameObject);
            return true;
        }

        internal void Defer()
        {
            GameManager.Instance.Workshop.DeferTransport();
            Close();
        }

        internal void Close(bool resume = true)
        {
            if (offer == null || !IsOpen) return;
            offer.gameObject.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(null);
            Time.timeScale = oldScale;
            if (resume) player.ResumeWorldInput();
        }

        void UpdateMarker(bool show)
        {
            var target = rig.PostedForeman;
            var view = player.ViewCamera;
            if (!show || target == null || view == null)
            {
                marker.gameObject.SetActive(false);
                return;
            }
            Vector3 point = target.position + Vector3.up * 2.1f;
            Vector3 screen = view.WorldToScreenPoint(point);
            bool visible = screen.z > 0 && screen.z < 40 && Screen.safeArea.Contains(screen) &&
                !Physics.Linecast(view.transform.position, point, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            marker.gameObject.SetActive(visible);
            if (!visible) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, screen, null, out var local);
            marker.anchoredPosition = local + Vector2.up * (3 * Mathf.Sin(Time.time * 4));
        }

        internal bool ShowLesson(GameManager gm, bool blocked)
        {
            if (IsOpen) offer.localScale = Vector3.one * Mathf.Clamp01(Mathf.Min(
                (safe.rect.width - 48) / offer.rect.width, (safe.rect.height - 48) / offer.rect.height));
            bool available = !blocked && gm != null && !gm.IsRestoring && !player.IsRecovering && !player.InDewwind;
            bool inside = available && gm.PlayerZone == ZoneType.Factory;
            bool needsHelp = inside && gm.Workshop.ShopShortfall > 0;
            UpdateMarker(inside && !gm.IsWorkMode && (needsHelp || gm.Workshop.Transport == TransportLesson.Deferred));
            if (!available) return false;
            var w = gm.Workshop;
            if (needsHelp)
            {
                if (gm.IsWorkMode) return LeaveWork(0);
                return Guide("상점 재건", "건축비가 부족해요. 공장 입구의\n작업반장에게 말을 걸어 보세요.", PlayerCommand.Interact, 0);
            }
            if (inside && w.ShopFunded && FactoryExpansion.Active != null)
            {
                bool hasSite = FactoryExpansion.Active.plots.Exists(plot => plot.owned && plot.Empty != null);
                return Build(gm, BuildKind.Shop, hasSite, null, 0);
            }
            if (!inside && (gm.PlayerZone != ZoneType.Grassland || player.Tutorials.Current != null)) return false;

            if (w.PartyUnlocked)
                return inside && w.Transport == TransportLesson.Learning && Assign(gm, true);

            // Completed actions stay saved. Re-evaluate only what the next action needs.
            if (!w.HasDone(CaptureSlime)) return Capture(gm);
            if (!w.HasDone(CollectCarrot)) return Collect(gm);
            bool hasCarrot = player.Inventory.CountOf(ItemId.Carrot) > 0;
            bool needHarvest = !w.HasDone(HarvestCarrot) ||
                !hasCarrot && (!w.HasDone(SellCarrot) || w.HasDone(BuildDepot) && !w.HasDone(SupplyCarrot));
            bool needFarm = !w.HasDone(PlantCarrot | AssignFarm) || needHarvest;
            var plan = FactoryExpansion.Active;
            if (plan == null) return false;

            WorkStation farm = null;
            bool harvested = false, vacant = false, hasFarm = false;
            Shop shop = null;
            SupplyDepot depot = null;
            foreach (var plot in plan.plots)
            {
                if (!plot.owned) continue;
                vacant |= plot.Empty != null;
                switch (plot.Stock)
                {
                    case WorkStation { Kind: StationKind.Farm } candidate:
                        hasFarm = true;
                        harvested |= candidate.HasOutput(ItemId.Carrot);
                        if (candidate.Output == ItemId.Carrot && (farm == null || candidate.Assigned > farm.Assigned))
                            farm = candidate;
                        break;
                    case Shop store when shop == null || store.IsReady:
                        shop = store;
                        break;
                    case SupplyDepot supply when depot == null || supply.IsReady && supply.Count < supply.Capacity:
                        depot = supply;
                        break;
                }
            }

            if (needFarm)
            {
                bool plant = !w.HasDone(PlantCarrot) || farm == null && (!harvested || !w.HasDone(AssignFarm));
                if (plant && !hasCarrot && Time.time >= carrotInFlightUntil) return Collect(gm);
                bool needsWorker = !w.HasDone(AssignFarm) || !harvested && (farm == null || farm.Assigned == 0);
                if (needsWorker && !HasHeldWorker(WorkSkill.Magic) && !HasWorker(WorkSkill.Magic))
                    return Capture(gm);
                if (!inside) return ReturnToFactory(!hasFarm || plant ? 2 : needsWorker ? 3 : 4);
                if (!hasFarm) return Build(gm, BuildKind.Farm, vacant, shop, 2);
                if (plant)
                {
                    if (!hasCarrot) return false;
                    foreach (var plot in plan.plots)
                        if (plot.Stock is WorkStation { Kind: StationKind.Farm, MaterialCount: 0 })
                            return Shoot(gm, "당근 심기", "당근 슬롯을 선택하고 빈 마법 농장에\n당근 한 개를 발사하세요.", 2);
                    if (gm.IsWorkMode) return LeaveWork(2);
                    if (!HasEmptySlot()) return ClearSlot(2);
                    return Guide("농장 비우기", "농장에 심은 다른 작물을 흡입해\n당근을 심을 자리를 만드세요.", PlayerCommand.Secondary, 2);
                }
                if (needsWorker) return Assign(gm, false);
                if (needHarvest)
                {
                    if (Time.time < carrotInFlightUntil && w.HasDone(HarvestCarrot)) return false;
                    return Harvest(gm, harvested ? null : farm, w.HasDone(SellCarrot) ? 7 : 4);
                }
            }
            if (!inside) return ReturnToFactory(!w.HasDone(SellCarrot) ? 5 :
                !w.HasDone(BuildDepot) || depot == null ? 6 : 7);
            if (!w.HasDone(SellCarrot))
            {
                if (shop == null) return Build(gm, BuildKind.Shop, vacant, null, 5);
                if (!shop.IsReady) return false;
                return Shoot(gm, "첫 판매", "당근을 상점 투입구로 발사하세요.\n배급할 당근도 한 개 남겨 두세요.", 5);
            }
            if (!w.HasDone(BuildDepot) || depot == null)
                return Build(gm, BuildKind.Supply, vacant, shop, 6);
            if (!depot.IsReady) return false;
            if (depot.Count >= depot.Capacity)
            {
                if (gm.IsWorkMode) return LeaveWork(7);
                return Guide("배급소 비우기", "배급소에서 음식을 흡입해\n당근이 들어갈 자리를 만드세요.", PlayerCommand.Secondary, 7);
            }
            return Shoot(gm, "첫 배급", "배급소에 당근을 발사해 일하는\n슬라임의 밥을 채워 주세요.", 7);
        }

        bool Build(GameManager gm, BuildKind kind, bool vacant, Shop shop, int step)
        {
            if (!vacant)
                return Guide("건축 부지 확보", "지시 모드에서 부지를 확장하거나\n사용하지 않는 건물을 정리하세요.",
                    gm.IsWorkMode ? PlayerCommand.Expand : PlayerCommand.WorkMode, step);
            int cost = BuildSite.CostOf(kind);
            if (gm.Money < cost)
            {
                if (shop == null)
                    return kind != BuildKind.Shop && Build(gm, BuildKind.Shop, vacant, null, step);
                if (!shop.IsReady) return false;
                for (int i = 0; i < player.Inventory.Count; i++)
                    if (Shop.CanSell(player.Inventory[i]))
                        return Shoot(gm, "건축비 마련", $"상점에 물건을 판매해\n건축비 {cost}코인을 마련하세요.", step);
                if (gm.IsWorkMode) return LeaveWork(step);
                if (!player.Inventory.CanAdd(new ItemStack(ItemId.Carrot, 1))) return ClearSlot(step);
                return Guide("건축비 마련", "상점에 판매할 당근을 농장에서\n수확하거나 초원에서 채집하세요.", PlayerCommand.Secondary, step);
            }
            if (gm.IsWorkMode) return LeaveWork(step);
            string name = BuildSite.NameOf(kind);
            return Guide(name + " 건설", $"빈 부지에서 {name} 건설을\n선택하세요. ({cost}코인)", PlayerCommand.Interact, step);
        }

        bool HasEmptySlot()
        {
            for (int i = 0; i < player.Inventory.Count; i++)
                if (player.Inventory[i].Empty) return true;
            return false;
        }

        bool ClearSlot(int step) =>
            Guide("슬롯 비우기", "필요 없는 물건을 꺼내\n인벤토리에 자리를 만드세요.", PlayerCommand.Primary, step);

        bool Capture(GameManager gm)
        {
            if (gm.IsWorkMode) return LeaveWork(0);
            if (!player.Inventory.CanAdd(new ItemStack(ItemId.Slime, 1))) return ClearSlot(0);
            return Guide("슬라임 포획", "초원의 분홍 슬라임을 조준하고\n흡입 키를 길게 누르세요.", PlayerCommand.Secondary, 0);
        }

        bool Collect(GameManager gm)
        {
            if (gm.IsWorkMode) return LeaveWork(1);
            if (!player.Inventory.CanAdd(new ItemStack(ItemId.Carrot, 1))) return ClearSlot(1);
            return Guide("당근 채집", "주변에 떨어진 당근이나 초원에서\n자라는 당근을 흡입하세요.", PlayerCommand.Secondary, 1);
        }

        bool Harvest(GameManager gm, WorkStation growing, int step)
        {
            if (gm.IsWorkMode) return LeaveWork(step);
            if (!player.Inventory.CanAdd(new ItemStack(ItemId.Carrot, 1))) return ClearSlot(step);
            if (growing != null)
            {
                int percent = Mathf.FloorToInt(growing.ProductionProgress * 100);
                if (percent != lastPercent)
                {
                    lastPercent = percent;
                    growth = $"당근 재배 중  {percent}%\n다 자라면 농장 출하대에서 흡입하세요.";
                }
                return Guide("당근 수확", growth, PlayerCommand.Secondary, step);
            }
            return Guide("당근 수확", step == 7 ? "배급할 당근을 농장 출하대에서\n한 개 더 흡입하세요." :
                "농장 출하대에서 판매와 배급에 쓸\n당근을 흡입하세요.", PlayerCommand.Secondary, step);
        }

        bool Guide(string title, string text, PlayerCommand command, int step, int total = 8)
        {
            popup.Show(title, text, player.Bindings.Display(command), (float)step / total);
            return true;
        }

        bool LeaveWork(int step) => Guide("지시 모드 해제", "지시 모드를 종료하세요.", PlayerCommand.WorkMode, step);

        bool ReturnToFactory(int step)
        {
            popup.Show("공장 복귀", "공장 안으로 돌아가세요.", "이동", step / 8f);
            return true;
        }

        bool Shoot(GameManager gm, string title, string text, int step) =>
            gm.IsWorkMode ? LeaveWork(step) : Guide(title, text, PlayerCommand.Primary, step);

        bool HasHeldWorker(WorkSkill skill)
        {
            for (int i = 0; i < player.Inventory.Count; i++)
            {
                var item = player.Inventory[i];
                if (item.id == ItemId.Slime && SlimeAgent.PrefabFor(item.slimeKind)?.Skill(skill) > 0) return true;
            }
            return false;
        }

        bool HasWorker(WorkSkill skill)
        {
            if (worker != null && worker.isActiveAndEnabled && !worker.IsSucked &&
                worker.Skill(skill) > 0 && GameManager.IsInsideFactory(worker.transform.position)) return true;
            if (scannedSkill == skill && Time.time < nextScan) return false;
            scannedSkill = skill;
            nextScan = Time.time + .5f;
            foreach (var slime in Object.FindObjectsByType<SlimeAgent>(FindObjectsSortMode.None))
                if (!slime.IsSucked && slime.Skill(skill) > 0 && GameManager.IsInsideFactory(slime.transform.position))
                {
                    worker = slime;
                    return true;
                }
            return false;
        }

        bool Assign(GameManager gm, bool transport)
        {
            var skill = transport ? WorkSkill.Carrying : WorkSkill.Magic;
            int step = transport ? 0 : 3;
            var selected = gm.SelectedSlime;
            if (selected == null || selected.Skill(skill) <= 0)
            {
                if (!HasWorker(skill))
                {
                    if (gm.IsWorkMode) return LeaveWork(step);
                    if (HasHeldWorker(skill))
                        return Guide("슬라임 꺼내기", "슬라임 슬롯을 선택하고 공장 안의\n빈 바닥에 발사하세요.", PlayerCommand.Primary, step);
                    if (!player.Inventory.CanAdd(new ItemStack(ItemId.Slime, 1))) return ClearSlot(step);
                    return Guide(transport ? "운반 슬라임" : "농장 슬라임", "초원에서 분홍 슬라임을 흡입한 뒤\n공장으로 데려오세요.", PlayerCommand.Secondary, step);
                }
                if (!gm.IsWorkMode)
                    return Guide("지시 모드", "지시 모드를 켜서 작업반장과 함께\n슬라임에게 일을 맡기세요.", PlayerCommand.WorkMode, step);
                return Guide("슬라임 선택", transport ? "운반 능력이 있는 슬라임을 선택하세요." :
                    "마법 능력이 있는 슬라임을 선택하세요.", PlayerCommand.Primary, step);
            }
            if (!transport) return Guide("농장 배정", "당근을 심은 마법 농장을 선택하세요.", PlayerCommand.Primary, 3);
            return gm.TransportSource == null
                ? Guide("운반 출발지", "생산품을 가져올 농장을 지정하세요.", PlayerCommand.Secondary, 1, 3)
                : Guide("운반 도착지", "자동 판매는 상점, 자동 배급은 배급소를\n도착지로 지정하세요.", PlayerCommand.Secondary, 2, 3);
        }
    }
}
