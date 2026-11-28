using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWCentralProcessingLineSnapshot
    {
        public string processingResourceId;
        public long processingEndsUnix;
        public int processingDurationSeconds;
    }

    internal static class DLWOnlineCentralProcessorRuntime
    {
        private static int[] raw;
        private static int[] output;
        private static DLWCentralProcessingLineSnapshot[] lines;
        private static string session;
        private static bool seen;
        private static float receivedAt;
        internal static long Revision { get; private set; }
        internal static bool HasServerState => raw != null && DLWOnlineWorldRuntime.CanUseServerWorld &&
            ProfileService.I != null && session == ProfileService.I.CurrentSessionToken &&
            Time.unscaledTime - receivedAt < 20f;
        internal static void BeginSnapshot() => seen = false;
        internal static void Apply(long revision, int[] rawAmounts, int[] outputAmounts,
            DLWCentralProcessingLineSnapshot[] lineStates)
        {
            seen = true;
            string current = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : null;
            if (current == session && raw != null && revision < Revision) return;
            session = current;
            Revision = revision;
            raw = rawAmounts;
            output = outputAmounts;
            lines = lineStates;
            receivedAt = Time.unscaledTime;
        }
        internal static void EndSnapshot()
        {
            if (seen) return;
            raw = null;
            output = null;
            lines = null;
        }
        internal static int Raw(int index) => HasServerState && index >= 0 && index < raw.Length ? Math.Max(0, raw[index]) : 0;
        internal static int Output(int index) => HasServerState && output != null && index >= 0 && index < output.Length ? Math.Max(0, output[index]) : 0;
        internal static DLWCentralProcessingLineSnapshot Line(int index) => HasServerState && lines != null && index >= 0 && index / 3 < lines.Length ? lines[index / 3] : null;
    }

    internal enum DLWCentralProcessingOrderState
    {
        Queued,
        Processing,
        ReadyForPickup,
        Completed,
        Failed
    }

    [Serializable]
    internal sealed class DLWCentralProcessingRecipe
    {
        public string recipeId;
        public string sourceLocation;
        public string processorId;
        public string processorLocation;
        public string processorTitle;
        public string rawResourceId;
        public string outputResourceId;
        public int inputAmount;
        public int outputAmount;
        public int durationSeconds;
    }

    [Serializable]
    internal sealed class DLWCentralProcessingOrder
    {
        public string orderId;
        public string recipeId;
        public string ownerId;
        public long startedUtcTicks;
        public long completesUtcTicks;
        public int state;
        public int rawBalanceBefore;
        public int outputBalanceBefore;
        public bool inputReserved;
        public bool pickupStarted;
        public bool completionChronicleRecorded;

        internal DLWCentralProcessingOrderState State
        {
            get => (DLWCentralProcessingOrderState)state;
            set => state = (int)value;
        }
    }

    [Serializable]
    internal sealed class DLWCentralProcessorState
    {
        public string ownerId;
        public int revision;
        public DLWCentralProcessingOrder order;
    }

    internal static class DLWCentralProcessorCatalog
    {
        internal const string ProcessorId = "dlw.processor.central_imperial";
        internal const int StandardInput = 50;
        internal const int StandardOutput = 40;
        internal const int BiomassInput = 20;
        internal const int BiomassOutput = 16;
        internal const int ProcessingSeconds = 12;
        internal const int FuelInput = 200;
        internal const int FuelOutput = 160;
        internal const int FuelProcessingSeconds = 720;

        internal static readonly DLWCentralProcessingRecipe[] All =
        {
            Recipe("stone", "№16 · КАМЕННОЕ СЕРДЦЕ", DLWSalvageInventoryState.StoneResourceId,
                DLWSalvageInventoryState.ConstructionStoneResourceId, StandardInput, StandardOutput,
                ProcessingSeconds, "SolarisBaseMetallurgyComplex", "11", "«СОЛАРИС-ПРАЙМ»"),
            Recipe("metal", "№16 · КАМЕННОЕ СЕРДЦЕ", DLWSalvageInventoryState.MetalOreResourceId,
                DLWSalvageInventoryState.MetalConcentrateResourceId, StandardInput, StandardOutput,
                ProcessingSeconds, "SolarisBaseMetallurgyComplex", "11", "«СОЛАРИС-ПРАЙМ»"),
            Recipe("mineral", "№16 · КАМЕННОЕ СЕРДЦЕ", DLWSalvageInventoryState.MineralRegolithResourceId,
                DLWSalvageInventoryState.MineralConcentrateResourceId, StandardInput, StandardOutput,
                ProcessingSeconds, "MnemosRareEarthWorks", "35", "«МНЕМОС»"),
            Recipe("food", "№33 · АГРАРНАЯ ЗОНА", DLWSalvageInventoryState.CropBiomassResourceId,
                DLWSalvageInventoryState.FoodResourceId, BiomassInput, BiomassOutput),
            Recipe("medicine", "№33 · АГРАРНАЯ ЗОНА", DLWSalvageInventoryState.MedicinalBiomassResourceId,
                DLWSalvageInventoryState.MedicinalConcentrateResourceId, BiomassInput, BiomassOutput),
            Recipe("fiber", "№33 · АГРАРНАЯ ЗОНА", DLWSalvageInventoryState.TechnicalBiomassResourceId,
                DLWSalvageInventoryState.PlantFiberResourceId, BiomassInput, BiomassOutput),
            Recipe("water", "№31 · БЕЛОЕ БЕЗМОЛВИЕ", DLWSalvageInventoryState.WaterIceResourceId,
                DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId, StandardInput, StandardOutput,
                ProcessingSeconds, "AetherionGasChemicalComplex", "11", "«ЭФИРИОН»"),
            Recipe("gas", "№31 · БЕЛОЕ БЕЗМОЛВИЕ", DLWSalvageInventoryState.GasClathrateIceResourceId,
                DLWSalvageInventoryState.FuelGasConcentrateResourceId, FuelInput, FuelOutput,
                FuelProcessingSeconds, "AetherionGasChemicalComplex", "11", "«ЭФИРИОН»"),
            Recipe("ammonia", "№31 · БЕЛОЕ БЕЗМОЛВИЕ", DLWSalvageInventoryState.AmmoniaCryoIceResourceId,
                DLWSalvageInventoryState.AmmoniaRefrigerantResourceId, StandardInput, StandardOutput,
                ProcessingSeconds, "AetherionGasChemicalComplex", "11", "«ЭФИРИОН»"),
            Recipe("carbon", "№19 · УГЛЕРОДНЫЙ ПОЯС", "carbonaceous_rock", "carbon_concentrate", StandardInput, StandardOutput,
                ProcessingSeconds, "SolarisBaseMetallurgyComplex", "11", "«СОЛАРИС-ПРАЙМ»"),
            Recipe("sulfide", "№19 · УГЛЕРОДНЫЙ ПОЯС", "sulfide_ore", "sulfide_concentrate", StandardInput, StandardOutput,
                ProcessingSeconds, "SolarisBaseMetallurgyComplex", "11", "«СОЛАРИС-ПРАЙМ»"),
            Recipe("phosphate", "№19 · УГЛЕРОДНЫЙ ПОЯС", "phosphate_rock", "phosphate_concentrate", StandardInput, StandardOutput,
                ProcessingSeconds, "SolarisBaseMetallurgyComplex", "11", "«СОЛАРИС-ПРАЙМ»")
        };

        internal static DLWCentralProcessingRecipe Find(string recipeId)
        {
            for (int i = 0; i < All.Length; i++)
                if (string.Equals(All[i].recipeId, recipeId, StringComparison.Ordinal))
                    return All[i];
            return null;
        }

        private static DLWCentralProcessingRecipe Recipe(string suffix, string source, string raw, string output,
            int input, int result, int duration = ProcessingSeconds, string processorId = "CentralImperialProcessor",
            string processorLocation = "11", string processorTitle = "ЦЕНТРАЛЬНЫЙ ПЕРЕРАБОТЧИК") => new DLWCentralProcessingRecipe
        {
            recipeId = "dlw.central_processor." + suffix,
            sourceLocation = source,
            rawResourceId = raw,
            outputResourceId = output,
            inputAmount = input,
            outputAmount = result,
            durationSeconds = duration,
            processorId = processorId,
            processorLocation = processorLocation,
            processorTitle = processorTitle
        };
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCentralProcessorService : MonoBehaviour
    {
        private const string StoragePrefix = "DynastyLegacy.CentralProcessor.v1.";
        private const float PollSeconds = 0.5f;
        private static DLWCentralProcessorService instance;

        private DLWCentralProcessorState state;
        private DLWSalvageInventoryState materials;
        private string loadedOwnerId = string.Empty;
        private float nextPoll;

        internal event Action Changed;
        internal DLWSalvageInventoryState Materials => materials;

        internal static DLWCentralProcessorService Ensure()
        {
            if (instance != null)
                return instance;
            GameObject host = new GameObject("DLW_CentralProcessorService");
            PersistentObjectUtility.DontDestroyOnLoad(host);
            return host.AddComponent<DLWCentralProcessorService>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            PersistentObjectUtility.DontDestroyOnLoad(gameObject);
            ResolveOwner(true);
        }

        private void Update()
        {
            if (Time.unscaledTime < nextPoll)
                return;
            nextPoll = Time.unscaledTime + PollSeconds;
            ResolveOwner(false);
            Reconcile();
        }

        private void OnDestroy()
        {
            if (instance != this)
                return;
            Save();
            instance = null;
        }

        internal void RefreshMaterials() => materials = DLWSalvageInventoryState.Load();

        internal DLWCentralProcessingOrder GetActiveOrder()
        {
            Reconcile();
            if (state?.order == null)
                return null;
            DLWCentralProcessingOrderState value = state.order.State;
            return value == DLWCentralProcessingOrderState.Queued ||
                   value == DLWCentralProcessingOrderState.Processing ||
                   value == DLWCentralProcessingOrderState.ReadyForPickup
                ? state.order
                : null;
        }

        internal int GetRemainingSeconds(DLWCentralProcessingOrder order)
        {
            if (order == null || order.State != DLWCentralProcessingOrderState.Processing)
                return 0;
            return Mathf.CeilToInt((float)TimeSpan.FromTicks(
                Math.Max(0L, order.completesUtcTicks - DateTime.UtcNow.Ticks)).TotalSeconds);
        }

        internal bool CanStart(DLWCentralProcessingRecipe recipe, out string reason)
        {
            return CanStart(recipe, string.Empty, string.Empty, out reason);
        }

        internal bool CanStart(DLWCentralProcessingRecipe recipe, string processorId,
            string processorLocation, out string reason)
        {
            ResolveOwner(false);
            RefreshMaterials();
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            if (profile == null || string.IsNullOrWhiteSpace(profile.Id))
            {
                reason = "Профиль игрока ещё не готов.";
                return false;
            }
            if (recipe == null || DLWCentralProcessorCatalog.Find(recipe.recipeId) == null)
            {
                reason = "Технологическая карта не поддерживается переработчиком.";
                return false;
            }
            if (!RecipeBelongsToProcessor(recipe, processorId, processorLocation))
            {
                reason = "Эта технологическая карта доступна только в комплексе " +
                    recipe.processorTitle + " сектора " + recipe.processorLocation + ".";
                return false;
            }
            if (GetActiveOrder() != null)
            {
                reason = "Центральное ядро уже обрабатывает другую партию.";
                return false;
            }
            int available = materials.GetResourceTotal(recipe.rawResourceId);
            if (available < recipe.inputAmount)
            {
                reason = "Недостаточно сырья: требуется " + recipe.inputAmount + ", доступно " + available + ".";
                return false;
            }
            reason = string.Empty;
            return true;
        }

        internal bool TryStart(DLWCentralProcessingRecipe recipe, out string reason)
        {
            return TryStart(recipe, string.Empty, string.Empty, out reason);
        }

        internal bool TryStart(DLWCentralProcessingRecipe recipe, string processorId,
            string processorLocation, out string reason)
        {
            if (!CanStart(recipe, processorId, processorLocation, out reason))
                return false;
            long started = DateTime.UtcNow.Ticks;
            state.order = new DLWCentralProcessingOrder
            {
                orderId = Guid.NewGuid().ToString("N"),
                recipeId = recipe.recipeId,
                ownerId = loadedOwnerId,
                startedUtcTicks = started,
                completesUtcTicks = started + TimeSpan.FromSeconds(recipe.durationSeconds).Ticks,
                rawBalanceBefore = materials.GetResourceTotal(recipe.rawResourceId),
                inputReserved = false,
                pickupStarted = false,
                completionChronicleRecorded = false,
                State = DLWCentralProcessingOrderState.Queued
            };
            Save();
            if (!materials.TryConsumeResource(recipe.rawResourceId, recipe.inputAmount))
            {
                state.order.State = DLWCentralProcessingOrderState.Failed;
                SaveAndNotify();
                reason = "Сырьё изменилось до подтверждения операции.";
                return false;
            }
            state.order.inputReserved = true;
            state.order.State = DLWCentralProcessingOrderState.Processing;
            SaveAndNotify();
            Record("central_processor_started_", "ЦЕНТРАЛЬНЫЙ ПЕРЕРАБОТЧИК ПРИНЯЛ СЫРЬЁ",
                Name(recipe.rawResourceId) + " передано в комплекс " + recipe.processorTitle +
                " сектора " + recipe.processorLocation + ".");
            reason = "Переработка запущена. Время цикла: " + recipe.durationSeconds + " сек.";
            return true;
        }

        internal bool TryCollect(out string reason)
        {
            return TryCollect(string.Empty, string.Empty, out reason);
        }

        internal bool TryCollect(string processorId, string processorLocation, out string reason)
        {
            RefreshMaterials();
            DLWCentralProcessingOrder order = GetActiveOrder();
            if (order == null || order.State != DLWCentralProcessingOrderState.ReadyForPickup)
            {
                reason = "Готовой партии пока нет.";
                return false;
            }
            DLWCentralProcessingRecipe recipe = DLWCentralProcessorCatalog.Find(order.recipeId);
            if (recipe == null)
            {
                reason = "Технологическая карта партии повреждена.";
                return false;
            }
            if (!RecipeBelongsToProcessor(recipe, processorId, processorLocation))
            {
                reason = "Готовая партия выдаётся только в комплексе " + recipe.processorTitle +
                    " сектора " + recipe.processorLocation + ".";
                return false;
            }
            if (materials.GetAcceptableAmount(recipe.outputResourceId, recipe.outputAmount) != recipe.outputAmount)
            {
                reason = "В грузовом отсеке недостаточно места. Готовая партия остаётся на станции.";
                return false;
            }
            order.outputBalanceBefore = materials.GetResourceTotal(recipe.outputResourceId);
            order.pickupStarted = true;
            Save();
            int added = materials.AddResource(recipe.outputResourceId, recipe.outputAmount);
            if (added != recipe.outputAmount)
            {
                if (added > 0)
                    materials.TryConsumeResource(recipe.outputResourceId, added);
                order.pickupStarted = false;
                SaveAndNotify();
                reason = "Не удалось безопасно разместить всю партию в грузовом отсеке.";
                return false;
            }
            order.pickupStarted = false;
            order.State = DLWCentralProcessingOrderState.Completed;
            SaveAndNotify();
            Record("central_processor_collected_", "ПАРТИЯ ЦЕНТРАЛЬНОГО ПЕРЕРАБОТЧИКА ПОЛУЧЕНА",
                Name(recipe.outputResourceId) + " загружено в капсулу игрока: " + recipe.outputAmount + " ед.");
            reason = "Готовый ресурс загружен: " + Name(recipe.outputResourceId).ToLowerInvariant() + " ×" + recipe.outputAmount + ".";
            return true;
        }

        private static bool RecipeBelongsToProcessor(DLWCentralProcessingRecipe recipe,
            string processorId, string processorLocation)
        {
            return recipe != null &&
                string.Equals(recipe.processorId, processorId, StringComparison.Ordinal) &&
                string.Equals(recipe.processorLocation, processorLocation, StringComparison.Ordinal);
        }

        private void Reconcile()
        {
            if (state?.order == null)
                return;
            DLWCentralProcessingOrder order = state.order;
            if (order.State == DLWCentralProcessingOrderState.Completed ||
                order.State == DLWCentralProcessingOrderState.Failed)
                return;
            DLWCentralProcessingRecipe recipe = DLWCentralProcessorCatalog.Find(order.recipeId);
            if (recipe == null)
            {
                order.State = DLWCentralProcessingOrderState.Failed;
                SaveAndNotify();
                return;
            }
            if (order.State == DLWCentralProcessingOrderState.Queued && !order.inputReserved)
            {
                RefreshMaterials();
                int current = materials.GetResourceTotal(recipe.rawResourceId);
                if (current <= order.rawBalanceBefore - recipe.inputAmount ||
                    materials.TryConsumeResource(recipe.rawResourceId, recipe.inputAmount))
                {
                    order.inputReserved = true;
                    order.State = DLWCentralProcessingOrderState.Processing;
                }
                else
                    order.State = DLWCentralProcessingOrderState.Failed;
                SaveAndNotify();
            }
            if (order.State == DLWCentralProcessingOrderState.ReadyForPickup && order.pickupStarted)
            {
                RefreshMaterials();
                if (materials.GetResourceTotal(recipe.outputResourceId) >= order.outputBalanceBefore + recipe.outputAmount)
                {
                    order.pickupStarted = false;
                    order.State = DLWCentralProcessingOrderState.Completed;
                    SaveAndNotify();
                }
                else
                {
                    order.pickupStarted = false;
                    SaveAndNotify();
                }
            }
            if (order.State == DLWCentralProcessingOrderState.Processing && DateTime.UtcNow.Ticks >= order.completesUtcTicks)
            {
                order.State = DLWCentralProcessingOrderState.ReadyForPickup;
                SaveAndNotify();
                if (!order.completionChronicleRecorded)
                {
                    order.completionChronicleRecorded = true;
                    Save();
                    Record("central_processor_ready_", "ГИБРИДНАЯ ПЕРЕРАБОТКА ЗАВЕРШЕНА",
                        Name(recipe.outputResourceId) + " ожидает получения в комплексе " +
                        recipe.processorTitle + " сектора " + recipe.processorLocation + ".");
                }
            }
        }

        private void ResolveOwner(bool force)
        {
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            string owner = profile != null && !string.IsNullOrWhiteSpace(profile.Id) ? profile.Id.Trim() : "device";
            if (!force && string.Equals(owner, loadedOwnerId, StringComparison.Ordinal))
                return;
            if (!string.IsNullOrEmpty(loadedOwnerId))
                Save();
            loadedOwnerId = owner;
            string json = PlayerPrefs.GetString(StorageKey(), string.Empty);
            state = string.IsNullOrWhiteSpace(json) ? new DLWCentralProcessorState() : JsonUtility.FromJson<DLWCentralProcessorState>(json);
            state ??= new DLWCentralProcessorState();
            state.ownerId = owner;
            RefreshMaterials();
            Changed?.Invoke();
        }

        private void Record(string prefix, string title, string body)
        {
            if (state?.order == null)
                return;
            CosmicPresenceService.Ensure().RecordChronicleEvent(
                CosmicPresenceService.DynastyLegacyWorld, prefix + state.order.orderId, title, body);
        }

        private void SaveAndNotify()
        {
            Save();
            Changed?.Invoke();
        }

        private void Save()
        {
            if (state == null || string.IsNullOrEmpty(loadedOwnerId))
                return;
            state.ownerId = loadedOwnerId;
            state.revision++;
            PlayerPrefs.SetString(StorageKey(), JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }

        private string StorageKey() => ClientProfileScope.AppendToKey(StoragePrefix + loadedOwnerId);
        private static string Name(string resourceId) => DLWSalvageInventoryState.GetResourceDisplayName(resourceId);
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCentralProcessorTerminal : MonoBehaviour
    {
        private const float InteractionDistance = 650f;
        private static readonly Color Panel = new Color(0.025f, 0.07f, 0.075f, 0.98f);
        private static readonly Color Orange = new Color(0.96f, 0.48f, 0.12f, 1f);
        private static readonly Color Green = new Color(0.35f, 0.92f, 0.42f, 1f);
        private static readonly Color Cyan = new Color(0.25f, 0.82f, 1f, 1f);
        private static readonly Color Ivory = new Color(0.9f, 0.94f, 0.88f, 1f);

        private RectTransform station;
        private DLWPlayerCapsuleController capsule;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private DLWCentralProcessorService service;
        private GameObject prompt;
        private GameObject overlay;
        private TMP_Text details;
        private TMP_Text balance;
        private TMP_Text status;
        private TMP_Text notice;
        private TMP_Text actionLabel;
        private Button actionButton;
        private Button[] recipeButtons;
        private Image selectedRawIcon;
        private Image selectedOutputIcon;
        private Image progressFill;
        private Outline infoOutline;
        private TMP_Text coreArrow;
        private TMP_Text outputCaption;
        private int selectedRecipe;
        private float nextRefresh;
        private bool controlsCaptured;
        private bool capsuleWasEnabled;
        private bool zoomWasEnabled;
        private bool transitWasEnabled;
        private bool imperialStocks = true;
        private string terminalTitle = "ЦЕНТРАЛЬНЫЙ ИМПЕРСКИЙ ПЕРЕРАБОТЧИК";
        private string[] allowedRecipeIds;
        private string processorId = string.Empty;
        private string processorLocation = string.Empty;
        private TMP_Text stockModeLabel;
        private TMP_Text gasRecipeYield;
        private Image gasRecipeOutputIcon;
        private Button restore;

        internal static void Create(RectTransform safeArea, RectTransform processorStation,
            DLWPlayerCapsuleController playerCapsule, DLWOrbitalZoomController zoomController,
            DLWOrbitalTransitSystem transitSystem)
        {
            if (safeArea == null || processorStation == null || playerCapsule == null)
                return;
            GameObject host = new GameObject("CentralImperialProcessorTerminal");
            host.transform.SetParent(safeArea, false);
            DLWCentralProcessorTerminal terminal = host.AddComponent<DLWCentralProcessorTerminal>();
            terminal.station = processorStation;
            terminal.processorId = processorStation.name;
            terminal.capsule = playerCapsule;
            terminal.zoom = zoomController;
            terminal.transit = transitSystem;
            terminal.service = DLWCentralProcessorService.Ensure();
            terminal.processorLocation = terminal.ResolveProcessorLocation();
            terminal.service.Changed += terminal.Refresh;
            terminal.Build(safeArea);
        }

        internal static void Create(RectTransform safeArea, RectTransform processorStation,
            DLWPlayerCapsuleController playerCapsule, DLWOrbitalZoomController zoomController,
            DLWOrbitalTransitSystem transitSystem, string title, string[] recipeIds)
        {
            if (safeArea == null || processorStation == null || playerCapsule == null) return;
            GameObject host = new GameObject(processorStation.name + "Terminal");
            host.transform.SetParent(safeArea, false);
            var terminal = host.AddComponent<DLWCentralProcessorTerminal>();
            terminal.station=processorStation; terminal.capsule=playerCapsule; terminal.zoom=zoomController;
            terminal.transit=transitSystem; terminal.terminalTitle=title; terminal.allowedRecipeIds=recipeIds;
            terminal.processorId=processorStation.name; terminal.processorLocation=terminal.ResolveProcessorLocation();
            terminal.service=DLWCentralProcessorService.Ensure(); terminal.service.Changed+=terminal.Refresh;
            terminal.Build(safeArea);
        }

        private bool RecipeAllowed(int index)
        {
            DLWCentralProcessingRecipe recipe=DLWCentralProcessorCatalog.All[index];
            if (!string.Equals(recipe.processorId,processorId,StringComparison.Ordinal) ||
                !string.Equals(recipe.processorLocation,processorLocation,StringComparison.Ordinal)) return false;
            if (allowedRecipeIds == null) return true;
            string id=recipe.recipeId;
            for(int i=0;i<allowedRecipeIds.Length;i++) if(allowedRecipeIds[i]==id) return true;
            return false;
        }

        private string ResolveProcessorLocation()
        {
            if (allowedRecipeIds != null)
                for (int i=0;i<allowedRecipeIds.Length;i++)
                {
                    DLWCentralProcessingRecipe recipe=DLWCentralProcessorCatalog.Find(allowedRecipeIds[i]);
                    if (recipe!=null && string.Equals(recipe.processorId,processorId,StringComparison.Ordinal))
                        return recipe.processorLocation;
                }
            return string.Equals(processorId,"CentralImperialProcessor",StringComparison.Ordinal) ? "11" :
                DLWOnlineWorldRuntime.CurrentLocationId;
        }

        private float ReachableInteractionDistance => station == null ? InteractionDistance :
            Mathf.Max(InteractionDistance,Mathf.Max(station.rect.width,station.rect.height)*.62f);

        private void OnDestroy()
        {
            if (service != null)
                service.Changed -= Refresh;
            RestoreControls();
        }

        private void Update()
        {
            if (prompt != null)
            {
                RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
                // While minimized, the production terminal still owns the capsule controls.
                // Never show a second open prompt until it is restored or explicitly closed.
                bool visible = !controlsCaptured && player != null && (overlay == null || !overlay.activeSelf) &&
                    Vector2.Distance(player.anchoredPosition, station.anchoredPosition) <= ReachableInteractionDistance;
                prompt.SetActive(visible);
            }
            if (overlay != null && overlay.activeSelf && Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.25f;
                Refresh();
            }
        }

        private void Build(RectTransform safeArea)
        {
            Image promptPanel = PanelImage(safeArea, "CentralProcessorPrompt", new Color(0.015f, 0.05f, 0.055f, 0.97f), Cyan);
            prompt = promptPanel.gameObject;
            Anchors(promptPanel.rectTransform, new Vector2(0.29f, 0.09f), new Vector2(0.71f, 0.22f));
            TMP_Text promptTitle = Text(promptPanel.rectTransform, "Title", terminalTitle, 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            Anchors(promptTitle.rectTransform, new Vector2(0.03f, 0.58f), new Vector2(0.97f, 0.91f));
            promptTitle.color = Cyan;
            Button open = MakeButton(promptPanel.rectTransform, "OpenProcessor", "ОТКРЫТЬ ПЕРЕРАБОТЧИК", new Color(0.04f, 0.24f, 0.27f, 1f), Open, 17f);
            Anchors(open.image.rectTransform, new Vector2(0.16f, 0.1f), new Vector2(0.84f, 0.54f));
            DLWObjectActionRuntime.Bind(prompt, open, safeArea, station,
                "Центральный имперский переработчик", "Переработка сырья по доступным технологиям.");
            prompt.SetActive(false);

            // Use the common station frame: its header owns the upper 11% of the
            // window, leaving this terminal's switching and production controls below it.
            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "CentralProcessorWindow", terminalTitle, Close, Minimize);
            Image window = frame.GetComponent<Image>();
            overlay = window.gameObject;
            Button stockMode = MakeButton(window.rectTransform, "StockMode", "ИМПЕРСКИЕ ЗАПАСЫ",
                new Color(0.04f, 0.20f, 0.24f, 1f), () =>
                {
                    imperialStocks = !imperialStocks;
                    Refresh();
                }, 15f);
            Anchors(stockMode.image.rectTransform, new Vector2(0.035f, 0.80f), new Vector2(0.55f, 0.875f));
            stockModeLabel = stockMode.GetComponentInChildren<TMP_Text>();

            recipeButtons = new Button[DLWCentralProcessorCatalog.All.Length];
            var visibleRecipeIndices = new List<int>();
            for (int i = 0; i < DLWCentralProcessorCatalog.All.Length; i++)
                if (RecipeAllowed(i)) visibleRecipeIndices.Add(i);

            // A complex owns only its assigned production lines.  Do not reserve the
            // old central-processor columns for recipes which are not available here.
            int visibleCount = visibleRecipeIndices.Count;
            int columns = visibleCount <= 2 ? 1 : visibleCount <= 6 ? 2 : 4;
            int rows = Mathf.Max(1, Mathf.CeilToInt(visibleCount / (float)columns));
            float recipeLeft = .035f;
            float recipeRight = allowedRecipeIds != null ? .55f : .60f;
            float infoLeft = allowedRecipeIds != null ? .58f : .62f;
            TMP_Text linesTitle = Text(window.rectTransform, "LinesTitle", "ДОСТУПНЫЕ ЛИНИИ", 15f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            Anchors(linesTitle.rectTransform, new Vector2(recipeLeft, .735f), new Vector2(recipeRight, .785f));
            linesTitle.color = Cyan;

            for (int visibleIndex = 0; visibleIndex < visibleCount; visibleIndex++)
            {
                int index = visibleRecipeIndices[visibleIndex];
                int captured = index;
                int column = visibleIndex % columns;
                int row = visibleIndex / columns;
                DLWCentralProcessingRecipe recipe = DLWCentralProcessorCatalog.All[index];
                Button button = MakeButton(window.rectTransform, "Recipe" + index, string.Empty,
                    new Color(0.025f, 0.1f, 0.105f, 1f), () => Select(captured), 15f);
                float columnWidth = (recipeRight - recipeLeft) / columns;
                float x0 = recipeLeft + column * columnWidth;
                float rowHeight = .52f / rows;
                float yMax = .72f - row * rowHeight;
                Anchors(button.image.rectTransform, new Vector2(x0, yMax - rowHeight + .018f),
                    new Vector2(x0 + columnWidth - .012f, yMax));

                Image rawIcon = ResourceIcon(button.image.rectTransform, "RawIcon", recipe.rawResourceId);
                Anchors(rawIcon.rectTransform, new Vector2(.08f, .35f), new Vector2(.30f, .93f));
                TMP_Text arrow = Text(button.image.rectTransform, "ConversionArrow", "›", 28f,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                Anchors(arrow.rectTransform, new Vector2(.38f, .38f), new Vector2(.55f, .93f));
                arrow.color = CategoryColor(index);
                Image outputIcon = ResourceIcon(button.image.rectTransform, "OutputIcon", recipe.outputResourceId);
                Anchors(outputIcon.rectTransform, new Vector2(.63f, .35f), new Vector2(.85f, .93f));
                TMP_Text amount = Text(button.image.rectTransform, "Yield", "×" + recipe.inputAmount + "  →  ×" + recipe.outputAmount,
                    18f, FontStyles.Bold, TextAlignmentOptions.Center);
                Anchors(amount.rectTransform, new Vector2(.04f, .04f), new Vector2(.96f, .29f));
                amount.color = Ivory;
                if (index == 7) { gasRecipeYield = amount; gasRecipeOutputIcon = outputIcon; }
                recipeButtons[index] = button;
            }

            Image info = PanelImage(window.rectTransform, "ProcessorDetails", Panel, Orange);
            Anchors(info.rectTransform, new Vector2(infoLeft, 0.18f), new Vector2(0.965f, 0.785f));
            infoOutline = info.GetComponent<Outline>();

            TMP_Text inputCaption = Text(info.rectTransform, "InputCaption", "СЫРЬЁ", 12f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            Anchors(inputCaption.rectTransform, new Vector2(0.08f, 0.91f), new Vector2(0.38f, 0.975f));
            inputCaption.color = new Color(Ivory.r, Ivory.g, Ivory.b, 0.7f);
            selectedRawIcon = ResourceIcon(info.rectTransform, "SelectedRawIcon", DLWCentralProcessorCatalog.All[0].rawResourceId);
            Anchors(selectedRawIcon.rectTransform, new Vector2(0.12f, 0.72f), new Vector2(0.34f, 0.91f));
            coreArrow = Text(info.rectTransform, "CoreArrow", "›", 52f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            Anchors(coreArrow.rectTransform, new Vector2(0.42f, 0.73f), new Vector2(0.58f, 0.92f));
            coreArrow.color = Orange;
            outputCaption = Text(info.rectTransform, "OutputCaption", "РЕЗУЛЬТАТ", 12f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            Anchors(outputCaption.rectTransform, new Vector2(0.62f, 0.91f), new Vector2(0.92f, 0.975f));
            outputCaption.color = Orange;
            selectedOutputIcon = ResourceIcon(info.rectTransform, "SelectedOutputIcon", DLWCentralProcessorCatalog.All[0].outputResourceId);
            Anchors(selectedOutputIcon.rectTransform, new Vector2(0.66f, 0.72f), new Vector2(0.88f, 0.91f));

            RectTransform readout = CreateReadout(info.rectTransform, "ProductionReadout", new Vector2(.055f, .225f), new Vector2(.945f, .70f));
            details = ReadoutText(readout, "Details", 21f, FontStyles.Normal, 68f);
            details.color = Ivory;
            balance = ReadoutText(readout, "Balance", 18f, FontStyles.Normal, 62f);
            balance.color = Cyan;
            status = ReadoutText(readout, "Status", 18f, FontStyles.Bold, 46f);
            status.color = Orange;

            Image progressTrack = PanelImage(info.rectTransform, "ProgressTrack", new Color(0.01f, 0.035f, 0.04f, 1f),
                new Color(Ivory.r, Ivory.g, Ivory.b, 0.35f));
            Anchors(progressTrack.rectTransform, new Vector2(0.055f, 0.175f), new Vector2(0.945f, 0.2f));
            progressFill = MakeImage(progressTrack.rectTransform, "ProgressFill", Orange);
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            progressFill.fillAmount = 0f;
            Anchors(progressFill.rectTransform, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));

            actionButton = MakeButton(info.rectTransform, "Action", "ВЫБЕРИТЕ ТЕХНОЛОГИЮ",
                new Color(0.05f, 0.3f, 0.23f, 1f), InvokeAction, 18f);
            Anchors(actionButton.image.rectTransform, new Vector2(0.055f, 0.035f), new Vector2(0.945f, 0.16f));
            actionLabel = actionButton.GetComponentInChildren<TMP_Text>();
            notice = Text(window.rectTransform, "Notice", "", 17f, FontStyles.Bold, TextAlignmentOptions.Left);
            Anchors(notice.rectTransform, new Vector2(0.04f, 0.055f), new Vector2(0.96f, 0.15f));
            notice.color = Orange;
            restore = DLWObjectWindowUi.Button(safeArea, "RestoreCentralProcessor", "", Restore,
                new Vector2(.34f, .025f), new Vector2(.66f, .115f));
            DLWObjectActionRuntime.Bind(restore.gameObject, restore, safeArea, station, terminalTitle,
                "Развернуть переработчик. Капсула остаётся зафиксирована у приёмного шлюза.", "expand");
            restore.gameObject.SetActive(false);
            if (allowedRecipeIds != null)
                for (int i=0;i<DLWCentralProcessorCatalog.All.Length;i++) if(RecipeAllowed(i)){selectedRecipe=i;break;}
            overlay.SetActive(false);
            Select(selectedRecipe);
        }

        private static RectTransform CreateReadout(Transform parent, string name, Vector2 min, Vector2 max)
        {
            RectTransform root = new GameObject(name, typeof(RectTransform), typeof(ScrollRect)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            Anchors(root, min, max);
            RectTransform viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D)).GetComponent<RectTransform>();
            viewport.SetParent(root, false);
            viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, .001f);
            Anchors(viewport, Vector2.zero, Vector2.one);
            RectTransform content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f, 1f); content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperLeft; layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false; layout.spacing = 7f;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = root.GetComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }

        private static TMP_Text ReadoutText(RectTransform parent, string name, float size, FontStyles style, float preferredHeight)
        {
            TMP_Text text = Text(parent, name, string.Empty, size, style, TextAlignmentOptions.TopLeft);
            text.overflowMode = TextOverflowModes.Overflow;
            var layout = text.gameObject.AddComponent<LayoutElement>();
            // Let TMP report the wrapped preferred height; only enforce a minimum.
            layout.minHeight = preferredHeight;
            return text;
        }

        private void Open()
        {
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            if (player == null || Vector2.Distance(player.anchoredPosition, station.anchoredPosition) > ReachableInteractionDistance)
                return;
            service.RefreshMaterials();
            DLWCentralProcessingOrder active = service.GetActiveOrder();
            if (active != null)
            {
                for (int i = 0; i < DLWCentralProcessorCatalog.All.Length; i++)
                    if (DLWCentralProcessorCatalog.All[i].recipeId == active.recipeId && RecipeAllowed(i))
                        selectedRecipe = i;
            }
            capsuleWasEnabled = capsule.enabled;
            zoomWasEnabled = zoom != null && zoom.enabled;
            transitWasEnabled = transit != null && transit.enabled;
            controlsCaptured = true;
            capsule.HoldPosition();
            capsule.enabled = false;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
            overlay.transform.SetAsLastSibling();
            overlay.SetActive(true);
            prompt.SetActive(false);
            if (restore != null) restore.gameObject.SetActive(false);
            notice.text = "Капсула зафиксирована у приёмного шлюза. Таймер продолжает идти после смены сцены.";
            Refresh();
        }

        private void Close()
        {
            if (overlay != null) overlay.SetActive(false);
            if (restore != null) restore.gameObject.SetActive(false);
            RestoreControls();
        }

        private void Minimize()
        {
            if (overlay == null || !overlay.activeSelf || !controlsCaptured) return;
            overlay.SetActive(false);
            if (restore != null) restore.gameObject.SetActive(true);
        }

        private void Restore()
        {
            if (!controlsCaptured || overlay == null) return;
            if (restore != null) restore.gameObject.SetActive(false);
            overlay.transform.SetAsLastSibling();
            overlay.SetActive(true);
            Refresh();
        }

        private void RestoreControls()
        {
            if (!controlsCaptured)
                return;
            if (capsule != null)
            {
                capsule.HoldPosition();
                capsule.enabled = capsuleWasEnabled;
            }
            if (zoom != null) zoom.enabled = zoomWasEnabled;
            if (transit != null) transit.enabled = transitWasEnabled;
            controlsCaptured = false;
        }

        private void Select(int index)
        {
            selectedRecipe = Mathf.Clamp(index, 0, DLWCentralProcessorCatalog.All.Length - 1);
            if (recipeButtons != null)
                for (int i = 0; i < recipeButtons.Length; i++)
                    if (recipeButtons[i] != null)
                        recipeButtons[i].image.color = i == selectedRecipe
                            ? Color.Lerp(Color.white, CategoryColor(i), .18f)
                            : new Color(.82f, .9f, .94f, 1f);
            if (notice != null) notice.text = string.Empty;
            Refresh();
        }

        private void Refresh()
        {
            if (service == null || details == null || overlay == null)
                return;
            if (stockModeLabel != null)
                stockModeLabel.text = imperialStocks ? "ИМПЕРСКИЕ ЗАПАСЫ  •  ЛИЧНОЕ СЫРЬЁ ›" : "ЛИЧНОЕ СЫРЬЁ  •  ИМПЕРСКИЕ ЗАПАСЫ ›";
            if (gasRecipeYield != null) gasRecipeYield.text = imperialStocks ? "×50  →  ×40" : "×200  →  ×160";
            if (gasRecipeOutputIcon != null) SetResourceIcon(gasRecipeOutputIcon,
                imperialStocks ? "primary_gas_clathrate" : DLWSalvageInventoryState.FuelGasConcentrateResourceId);
            if (imperialStocks)
            {
                RefreshImperialStocks();
                return;
            }
            service.RefreshMaterials();
            DLWCentralProcessingRecipe selected = DLWCentralProcessorCatalog.All[selectedRecipe];
            DLWCentralProcessingOrder order = service.GetActiveOrder();
            DLWCentralProcessingRecipe activeRecipe = order != null ? DLWCentralProcessorCatalog.Find(order.recipeId) : null;
            bool orderBelongsHere = activeRecipe != null &&
                string.Equals(activeRecipe.processorId,processorId,StringComparison.Ordinal) &&
                string.Equals(activeRecipe.processorLocation,processorLocation,StringComparison.Ordinal);
            DLWCentralProcessingRecipe shown = orderBelongsHere ? activeRecipe : selected;
            if (shown == null) shown = selected;
            int shownIndex = RecipeIndex(shown);
            Color accent = CategoryColor(shownIndex);
            SetResourceIcon(selectedRawIcon, shown.rawResourceId);
            SetResourceIcon(selectedOutputIcon, shown.outputResourceId);
            if (infoOutline != null) infoOutline.effectColor = accent;
            if (progressFill != null) progressFill.color = accent;
            if (coreArrow != null) coreArrow.color = accent;
            if (outputCaption != null) outputCaption.color = accent;
            status.color = accent;
            details.text = shown.sourceLocation + "\n" + Name(shown.rawResourceId) + "  ×" + shown.inputAmount +
                "  →  " + Name(shown.outputResourceId) + "  ×" + shown.outputAmount +
                "\nЦИКЛ ГИБРИДНОЙ ПЕРЕРАБОТКИ · " + shown.durationSeconds + " СЕК.";
            balance.text = "ЗАПАС В КАПСУЛЕ\n" + Name(shown.rawResourceId) + ":  " +
                service.Materials.GetResourceTotal(shown.rawResourceId) + "\n" + Name(shown.outputResourceId) + ":  " +
                service.Materials.GetResourceTotal(shown.outputResourceId);
            actionButton.interactable = false;
            if (order == null)
            {
                status.text = "ЯДРО СВОБОДНО";
                actionLabel.text = "ПЕРЕДАТЬ СЫРЬЁ В ПЕРЕРАБОТКУ";
                actionButton.interactable = service.CanStart(selected,processorId,processorLocation,out _);
                if (progressFill != null) progressFill.fillAmount = 0f;
            }
            else if (!orderBelongsHere)
            {
                status.text = "ЗАКАЗ ОБРАБАТЫВАЕТСЯ В " + (activeRecipe != null ? activeRecipe.processorTitle : "ДРУГОМ КОМПЛЕКСЕ");
                actionLabel.text = "ИСПОЛЬЗУЙТЕ НУЖНЫЙ КОМПЛЕКС";
                if (progressFill != null) progressFill.fillAmount = 0f;
            }
            else if (order.State == DLWCentralProcessingOrderState.ReadyForPickup)
            {
                status.text = "ПАРТИЯ ГОТОВА К ПОЛУЧЕНИЮ";
                actionLabel.text = "ЗАГРУЗИТЬ ГОТОВЫЙ РЕСУРС";
                actionButton.interactable = true;
                if (progressFill != null) progressFill.fillAmount = 1f;
            }
            else
            {
                int remaining = service.GetRemainingSeconds(order);
                status.text = "ПЕРЕРАБОТКА · ОСТАЛОСЬ " + Duration(remaining);
                actionLabel.text = "ЦЕНТРАЛЬНОЕ ЯДРО ЗАНЯТО";
                if (progressFill != null)
                    progressFill.fillAmount = 1f - Mathf.Clamp01(remaining / (float)Mathf.Max(1, shown.durationSeconds));
            }
        }

        private void InvokeAction()
        {
            if (imperialStocks) return;
            DLWCentralProcessingOrder order = service.GetActiveOrder();
            string result;
            DLWCentralProcessingRecipe activeRecipe=order!=null?DLWCentralProcessorCatalog.Find(order.recipeId):null;
            bool orderBelongsHere=activeRecipe!=null &&
                string.Equals(activeRecipe.processorId,processorId,StringComparison.Ordinal) &&
                string.Equals(activeRecipe.processorLocation,processorLocation,StringComparison.Ordinal);
            if (order != null && order.State == DLWCentralProcessingOrderState.ReadyForPickup && orderBelongsHere)
                service.TryCollect(processorId,processorLocation,out result);
            else if (order != null && !orderBelongsHere)
                result="Этот заказ принадлежит комплексу "+(activeRecipe!=null?activeRecipe.processorTitle:"другой станции")+".";
            else
                service.TryStart(DLWCentralProcessorCatalog.All[selectedRecipe],processorId,processorLocation,out result);
            notice.text = result;
            Refresh();
        }

        private void RefreshImperialStocks()
        {
            DLWCentralProcessingRecipe recipe = DLWCentralProcessorCatalog.All[selectedRecipe];
            // The common ice line preserves primary gas hydrate; fuel synthesis is a downstream factory.
            string resultId = selectedRecipe == 7 ? "primary_gas_clathrate" : recipe.outputResourceId;
            int input = selectedRecipe >= 3 && selectedRecipe <= 5 ? 20 : 50;
            int result = selectedRecipe >= 3 && selectedRecipe <= 5 ? 16 : 40;
            Color accent = CategoryColor(selectedRecipe);
            SetResourceIcon(selectedRawIcon, recipe.rawResourceId);
            SetResourceIcon(selectedOutputIcon, resultId);
            if (infoOutline != null) infoOutline.effectColor = accent;
            if (progressFill != null) { progressFill.color = accent; progressFill.fillAmount = 0f; }
            if (coreArrow != null) coreArrow.color = accent;
            if (outputCaption != null) outputCaption.color = accent;
            status.color = accent;
            details.text = recipe.sourceLocation + "\n" + Name(recipe.rawResourceId) + " ×" + input +
                " → " + Name(resultId) + " ×" + result + "\nЦИКЛ · 12 СЕК.";
            actionButton.interactable = false;
            actionLabel.text = "АВТОМАТИЧЕСКАЯ ПЕРЕРАБОТКА";
            notice.text = "Станции обслуживания 16 / 19 / 31 / 33 → сырьё в центр №11 → продукция в хранилище №3.\nЛичное сырьё остаётся в распоряжении игрока.";
            if (!DLWOnlineCentralProcessorRuntime.HasServerState)
            {
                balance.text = "ОЖИДАНИЕ ДАННЫХ ЦЕНТРАЛЬНОГО СКЛАДА";
                status.text = "НЕТ СВЕЖИХ ДАННЫХ";
                return;
            }
            balance.text = "НА ЦЕНТРАЛЬНОМ СКЛАДЕ\nСырьё: " + DLWOnlineCentralProcessorRuntime.Raw(selectedRecipe) +
                "\nГотово к вывозу: " + DLWOnlineCentralProcessorRuntime.Output(selectedRecipe);
            DLWCentralProcessingLineSnapshot line = DLWOnlineCentralProcessorRuntime.Line(selectedRecipe);
            if (line == null || string.IsNullOrEmpty(line.processingResourceId))
                status.text = "ЛИНИЯ ОЖИДАЕТ СЫРЬЁ ИЛИ ВЫВОЗ";
            else
            {
                int remaining = Math.Max(0, (int)(line.processingEndsUnix - DLWImperialWorldClock.UtcNowSeconds));
                status.text = "ЛИНИЯ: " + Name(line.processingResourceId) + " · " + Duration(remaining);
                if (progressFill != null) progressFill.fillAmount = 1f - Mathf.Clamp01(remaining /
                    (float)Math.Max(1, line.processingDurationSeconds));
            }
        }

        private static string Duration(int seconds) => string.Format("{0:00}:{1:00}", seconds / 60, seconds % 60);
        private static string Name(string resource) => resource == "primary_gas_clathrate"
            ? "ОЧИЩЕННЫЙ ГАЗОВЫЙ ГИДРАТ" : DLWSalvageInventoryState.GetResourceDisplayName(resource);

        private static int RecipeIndex(DLWCentralProcessingRecipe recipe)
        {
            for (int i = 0; i < DLWCentralProcessorCatalog.All.Length; i++)
                if (DLWCentralProcessorCatalog.All[i] == recipe ||
                    DLWCentralProcessorCatalog.All[i].recipeId == recipe.recipeId)
                    return i;
            return 0;
        }

        private static Color CategoryColor(int recipeIndex)
        {
            if (recipeIndex < 3) return Orange;
            if (recipeIndex < 6) return Green;
            return Cyan;
        }

        private static string CompactName(string resource)
        {
            if (resource == DLWSalvageInventoryState.StoneResourceId) return "МАССА";
            if (resource == DLWSalvageInventoryState.ConstructionStoneResourceId) return "КАМЕНЬ";
            if (resource == DLWSalvageInventoryState.MetalOreResourceId) return "РУДА";
            if (resource == DLWSalvageInventoryState.MetalConcentrateResourceId) return "МЕТАЛЛ";
            if (resource == DLWSalvageInventoryState.MineralRegolithResourceId) return "РЕГОЛИТ";
            if (resource == DLWSalvageInventoryState.MineralConcentrateResourceId) return "МИНЕРАЛЫ";
            if (resource == DLWSalvageInventoryState.CropBiomassResourceId) return "УРОЖАЙ";
            if (resource == DLWSalvageInventoryState.FoodResourceId) return "ПИЩА";
            if (resource == DLWSalvageInventoryState.MedicinalBiomassResourceId) return "ФИТОСЫРЬЁ";
            if (resource == DLWSalvageInventoryState.MedicinalConcentrateResourceId) return "КОНЦЕНТРАТ";
            if (resource == DLWSalvageInventoryState.TechnicalBiomassResourceId) return "ТЕХБИОМАССА";
            if (resource == DLWSalvageInventoryState.PlantFiberResourceId) return "ВОЛОКНО";
            if (resource == DLWSalvageInventoryState.WaterIceResourceId) return "ВОДЯНОЙ ЛЁД";
            if (resource == DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId) return "ТЕХВОДА";
            if (resource == DLWSalvageInventoryState.GasClathrateIceResourceId) return "КЛАТРАТ";
            if (resource == DLWSalvageInventoryState.FuelGasConcentrateResourceId) return "ТОПЛИВНЫЙ ГАЗ";
            if (resource == DLWSalvageInventoryState.AmmoniaCryoIceResourceId) return "КРИОЛЁД";
            if (resource == DLWSalvageInventoryState.AmmoniaRefrigerantResourceId) return "ХЛАДАГЕНТ";
            return Name(resource).ToUpperInvariant();
        }

        private static Image ResourceIcon(Transform parent, string name, string resource)
        {
            Image icon = MakeImage(parent, name, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            SetResourceIcon(icon, resource);
            return icon;
        }

        private static void SetResourceIcon(Image icon, string resource)
        {
            if (icon == null) return;
            icon.sprite = global::DownloadedResources.Load<Sprite>(ResourceIconPath(resource));
            icon.enabled = icon.sprite != null;
        }

        private static string ResourceIconPath(string resource)
        {
            string carbonIcon = DLWCarbonResourcePresentation.IconPath(resource);
            if (carbonIcon != null) return carbonIcon;
            if (resource == "primary_gas_clathrate") return "DynastyLegacy/dlw_icon_raw_clathrate_ice_manual_v05";
            if (resource == DLWSalvageInventoryState.StoneResourceId) return (global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_raw_stone_v16") != null ? "DynastyLegacy/dlw_icon_raw_stone_v16" : "DynastyLegacy/dlw_icon_raw_stone_v1");
            if (resource == DLWSalvageInventoryState.MetalOreResourceId) return "DynastyLegacy/dlw_icon_raw_metal_ore_manual_v09";
            if (resource == DLWSalvageInventoryState.MineralRegolithResourceId) return "DynastyLegacy/dlw_icon_raw_mineral_regolith_manual_v04";
            if (resource == DLWSalvageInventoryState.ConstructionStoneResourceId) return (global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_construction_stone_v06") != null ? "DynastyLegacy/dlw_icon_construction_stone_v06" : "DynastyLegacy/dlw_icon_construction_stone_v1");
            if (resource == DLWSalvageInventoryState.MetalConcentrateResourceId) return (global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_metal_concentrate_v04") != null ? "DynastyLegacy/dlw_icon_metal_concentrate_v04" : "DynastyLegacy/dlw_icon_metal_concentrate_v1");
            if (resource == DLWSalvageInventoryState.MineralConcentrateResourceId) return (global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_mineral_concentrate_v03") != null ? "DynastyLegacy/dlw_icon_mineral_concentrate_v03" : "DynastyLegacy/dlw_icon_mineral_concentrate_v1");
            if (resource == DLWSalvageInventoryState.CropBiomassResourceId) return "DynastyLegacy/dlw_icon_crop_biomass_v1";
            if (resource == DLWSalvageInventoryState.MedicinalBiomassResourceId) return "DynastyLegacy/dlw_icon_medicinal_biomass_v1";
            if (resource == DLWSalvageInventoryState.TechnicalBiomassResourceId) return global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_technical_biomass_v02") != null ? "DynastyLegacy/dlw_icon_technical_biomass_v02" : "DynastyLegacy/dlw_icon_technical_biomass_v1";
            if (resource == DLWSalvageInventoryState.FoodResourceId) return "DynastyLegacy/dlw_icon_food_v1";
            if (resource == DLWSalvageInventoryState.MedicinalConcentrateResourceId) return "DynastyLegacy/dlw_icon_medicinal_concentrate_v1";
            if (resource == DLWSalvageInventoryState.PlantFiberResourceId) return "DynastyLegacy/dlw_icon_plant_fiber_v1";
            if (resource == DLWSalvageInventoryState.WaterIceResourceId) return "DynastyLegacy/dlw_icon_raw_water_ice_manual_v10";
            if (resource == DLWSalvageInventoryState.GasClathrateIceResourceId) return "DynastyLegacy/dlw_icon_raw_clathrate_ice_manual_v05";
            if (resource == DLWSalvageInventoryState.AmmoniaCryoIceResourceId) return "DynastyLegacy/dlw_icon_raw_ammonia_ice_manual_v19";
            if (resource == DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId) return "DynastyLegacy/dlw_icon_purified_water_v1";
            if (resource == DLWSalvageInventoryState.FuelGasConcentrateResourceId) return "DynastyLegacy/dlw_icon_fuel_gas_concentrate_manual_v19";
            if (resource == DLWSalvageInventoryState.AmmoniaRefrigerantResourceId) return "DynastyLegacy/dlw_icon_ammonia_refrigerant_manual_v31";
            return string.Empty;
        }

        private static Image PanelImage(Transform parent, string name, Color color, Color outline)
        {
            Image panel = MakeImage(parent, name, color);
            Outline component = panel.gameObject.AddComponent<Outline>();
            component.effectColor = outline;
            component.effectDistance = new Vector2(1.5f, -1.5f);
            return panel;
        }

        private static Image MakeImage(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text Text(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TMP_Text text = go.GetComponent<TMP_Text>();
            MainLobbyButtonStyle.ApplyFont(text);
            text.text = value;
            text.fontSize = size;
            // This terminal opts out of the old sector HUD's forced 36pt reading
            // layout. Its rects are deliberately sized for landscape production UI.
            text.enableAutoSizing = false;
            text.fontSizeMin = size;
            text.fontSizeMax = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            return text;
        }

        private static Button MakeButton(Transform parent, string name, string label, Color color,
            UnityEngine.Events.UnityAction action, float size)
        {
            Image image = PanelImage(parent, name, color, new Color(Ivory.r, Ivory.g, Ivory.b, 0.7f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = Text(image.rectTransform, "Label", label, size, FontStyles.Bold, TextAlignmentOptions.Center);
            Anchors(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            text.color = Ivory;
            return button;
        }

        private static void Anchors(RectTransform rect, Vector2 min, Vector2 max)
            => Anchors(rect, min, max, Vector2.zero, Vector2.zero);

        private static void Anchors(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
