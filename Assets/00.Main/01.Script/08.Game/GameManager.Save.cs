using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlimeRancher
{
    public sealed partial class GameManager
    {
        const float AutoSaveInterval = 120f;
        const float AutoSaveRetryDelay = 30f;
        float autoSaveRemaining = AutoSaveInterval;
        internal readonly Dictionary<string, double> WildStarts = new();
        internal event Action ProgressSaved;
        internal bool IsRestoring { get; private set; }
        internal WorkshopProgress Workshop { get; private set; } = new();

        void TickAutoSave()
        {
            if (gameObject.scene.path != TitleScreen.GameScene ||
                IsRestoring || player == null || Time.deltaTime <= 0f) return;

            autoSaveRemaining -= Time.deltaTime;
            if (autoSaveRemaining > 0f || player.IsRecovering || !player.IsGrounded) return;

            if (SaveProgress()) return;
            autoSaveRemaining = AutoSaveRetryDelay;
            ShowMessage("자동 저장에 실패했습니다.");
        }

        internal bool SaveProgress()
        {
            var plan = FactoryExpansion.Active;
            if (Resting || IsRestoring || player == null || player.IsRecovering || plan == null ||
                gameObject.scene.path != TitleScreen.GameScene) return false;

            var plotIds = new Dictionary<StockPoint, int>();
            var plots = new PlotSave[plan.plots.Count];
            for (int i = 0; i < plots.Length; i++)
            {
                var plot = plan.plots[i];
                var state = new PlotSave
                {
                    owned = plot.owned, building = FactoryExpansion.BuildingType(plot),
                    stock = Array.Empty<ItemStack>(), materials = Array.Empty<ItemStack>(),
                    animals = Array.Empty<ItemId>(), glassOutput = Array.Empty<ItemId>(),
                    modeIds = Array.Empty<int>(), modeLabor = Array.Empty<double>()
                };
                var stock = plot.Stock;
                if (stock != null)
                {
                    plotIds.Add(stock, i);
                    stock.CaptureSave(state);
                    if (stock is WorkStation station) station.CaptureProduction(state);
                }
                plots[i] = state;
            }

            var owned = FindObjectsByType<SlimeAgent>(FindObjectsSortMode.None)
                .Where(slime => slime.gameObject.scene == gameObject.scene && slime.IncludeInSave).ToArray();
            var slimeIds = new Dictionary<SlimeAgent, int>(owned.Length);
            for (int i = 0; i < owned.Length; i++) slimeIds.Add(owned[i], i);
            var pickups = FindObjectsByType<FieldPickup>(FindObjectsSortMode.None)
                .Where(pickup => pickup.gameObject.scene == gameObject.scene)
                .Select(pickup => new PickupSave
                {
                    position = pickup.transform.position, item = pickup.GetItem(),
                    deliveryPlot = pickup.DeliveryShop && plotIds.TryGetValue(pickup.DeliveryShop, out int plot)
                        ? plot + 1 : 0,
                    saleDelay = pickup.SaleDelay
                })
                .Concat(FindObjectsByType<FoodItem>(FindObjectsSortMode.None)
                    .Where(food => food.gameObject.scene == gameObject.scene && food.IncludeInSave)
                    .Select(food => new PickupSave { position = food.transform.position, item = food.GetItem() }))
                .Where(pickup => !pickup.item.Empty).ToArray();

            var mist = FindFirstObjectByType<MoonmistEncounters>();
            var saved = new GameSaveData
            {
                wild = WildStarts.Select(pair => new WildState { key = pair.Key, start = pair.Value }).ToArray(),
                worldSeconds = WorldSeconds, firstCarrotShipped = FirstCarrotShipped,
                version = GameSave.Version, scene = gameObject.scene.path, money = Money, outings = Outing,
                passes = passes.OrderBy(zone => zone).ToArray(), visited = visited.OrderBy(zone => zone).ToArray(),
                player = player.CaptureSave(IsWorkMode), workshop = Workshop, plots = plots, pickups = pickups,
                shellwayBridge = FindFirstObjectByType<ShellwayTide>()?.SavedBridgeOpen == true,
                moonmistBridge = mist?.SavedBridgeOpen == true,
                mistEntry = mist?.Entry ?? 0, mistSignals = mist?.Signals ?? 0,
                vaneTurns = FindObjectsByType<DewwindVane>(FindObjectsSortMode.None).Sum(v => v.SavedTurns),
                windDoor = FindFirstObjectByType<DewwindCliffDoor>()?.IsOpen == true,
                emberPassage = FindFirstObjectByType<EmberglassCanyon>()?.SavedPassageOpen == true,
                slimes = owned.Select(slime => slime.CaptureSave(plotIds, slimeIds)).ToArray()
            };
            if (!GameSave.TryWrite(saved)) return false;
            autoSaveRemaining = AutoSaveInterval;
            ProgressSaved?.Invoke();
            return true;
        }

        IEnumerator RestoreProgress(GameSaveData saved)
        {
            float oldScale = Time.timeScale;
            IsRestoring = true;
            WorldSeconds = saved.worldSeconds;
            if (saved.wild != null)
                foreach (var state in saved.wild)
                    if (state != null && !string.IsNullOrEmpty(state.key) && double.IsFinite(state.start))
                        WildStarts[state.key] = state.start;
            Time.timeScale = 0f;
            try
            {
                // Allow scene Start methods to create the baseline factory plots.
                yield return null;
                if (!RunRestoreStep(() =>
                {
                    var plan = FactoryExpansion.Active;
                    if (plan == null && saved.plots.Length != 0)
                        throw new InvalidOperationException("Saved factory is missing from the scene.");
                    plan?.RestoreLayout(saved.plots);
                    Money = saved.money;
                    Workshop = saved.workshop;
                    FirstCarrotShipped = saved.firstCarrotShipped || Workshop.HasDone(FactoryLesson.HarvestCarrot);
                    passes.UnionWith(saved.passes);
                    visited.UnionWith(saved.visited);
                })) yield break;

                // Restored buildings initialize their stock displays and work positions in Start.
                yield return null;
                if (!RunRestoreStep(() => ApplyProgress(saved))) yield break;
            }
            finally
            {
                IsRestoring = false;
                Time.timeScale = oldScale;
            }
            if (Workshop.PartyInProgress || Workshop.Memory != null)
                RunRestoreStep(() =>
                {
                    var yard = FindFirstObjectByType<PartyYard>();
                    if (!yard) throw new InvalidOperationException("Party yard missing.");
                    if (Workshop.PartyInProgress) StorybookIntro.BeginEnding(player, yard);
                    else yard.RestoreMemory(Workshop.Memory);
                });
        }

        static bool RunRestoreStep(Action restore)
        {
            try
            {
                restore();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                GameSave.MarkLoadFailed();
                int title = SceneUtility.GetBuildIndexByScenePath(TitleScreen.ScenePath);
                if (title >= 0) LoadingScreen.Load(title);
                return false;
            }
        }

        void ApplyProgress(GameSaveData saved)
        {
            var plan = FactoryExpansion.Active;
            var stocks = new StockPoint[saved.plots.Length];
            for (int i = 0; i < stocks.Length; i++)
            {
                stocks[i] = plan.plots[i].Stock;
                if (stocks[i] is WorkStation station) station.RestoreProduction(saved.plots[i]);
                else stocks[i]?.RestoreSave(saved.plots[i]);
            }

            FindFirstObjectByType<ShellwayTide>()?.RestoreAccess(saved.shellwayBridge, saved.player.inkTrail);
            foreach (var vane in FindObjectsByType<DewwindVane>(FindObjectsSortMode.None))
                vane.RestoreTurns(saved.vaneTurns);
            if (saved.windDoor) FindFirstObjectByType<DewwindCliffDoor>()?.Open();
            FindFirstObjectByType<MoonmistEncounters>()?.RestoreSignals(saved.mistEntry,saved.mistSignals,saved.moonmistBridge);
            if (saved.moonmistBridge) FindFirstObjectByType<MoonmistEncounters>()?.RestoreBridge();
            if (saved.emberPassage) FindFirstObjectByType<EmberglassCanyon>()?.RestorePassage();
            Physics.SyncTransforms();
            player.RestoreSave(saved.player);
            if (saved.player.rockEarBrace) FindFirstObjectByType<EmberglassCanyon>()?.RestoreBond();
            if (saved.player.mistLantern) FindFirstObjectByType<MoonmistEncounters>()?.RestoreGuide();
            UpdatePlayerZone(player.transform.position);
            Outing = saved.outings;
            SetWorkMode(saved.player.workMode);
            MoneyChanged?.Invoke(Money);
            Physics.SyncTransforms();

            var slimes = new SlimeAgent[saved.slimes.Length];
            for (int i = 0; i < slimes.Length; i++)
            {
                var state = saved.slimes[i];
                slimes[i] = SlimeAgent.Create(state.position, state.item);
                slimes[i].transform.rotation = Quaternion.Euler(0f, state.yaw, 0f);
            }
            StockPoint At(int index) => index >= 0 ? stocks[index] : null;
            var order = Enumerable.Range(0, slimes.Length).OrderBy(i => saved.slimes[i].workerOrder).ToArray();
            foreach (int i in order)
            {
                var state = saved.slimes[i];
                if (At(state.station) is WorkStation station) station.Assign(slimes[i]);
                else if (state.from >= 0 && state.to >= 0) slimes[i].AssignRoute(At(state.from), At(state.to));
            }
            for (int i = 0; i < slimes.Length; i++)
            {
                var state = saved.slimes[i];
                if (state.donor >= 0 && state.receiver >= 0)
                    slimes[i].BindDawnLink(slimes[state.donor], slimes[state.receiver], state.skill);
            }
            foreach (int i in order)
            {
                var state = saved.slimes[i];
                var slime = slimes[i];
                if (slime.Station == null && At(state.station) is WorkStation station) station.Assign(slime);
                if (At(state.echo) is WorkStation echo) slime.SetEchoStation(echo);
                slime.RestoreCargo(state);
            }
            foreach (var pickup in saved.pickups)
            {
                if (pickup.deliveryPlot > 0 && pickup.deliveryPlot <= stocks.Length &&
                    stocks[pickup.deliveryPlot - 1] is Shop shop && Shop.CanSell(pickup.item))
                    FieldPickup.DropDelivery(shop, pickup.item, pickup.position, Vector3.zero,
                        Mathf.Clamp(pickup.saleDelay, 0f, 3f));
                else FieldPickup.DropLoose(pickup.item, pickup.position, Vector3.zero);
            }
        }
    }
}
