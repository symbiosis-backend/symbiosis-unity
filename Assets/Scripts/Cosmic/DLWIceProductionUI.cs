using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Runtime UI for the sector 31 cryogenic production chain.
    [DisallowMultipleComponent]
    internal sealed class DLWIceRefineryStatusPanel : MonoBehaviour
    {
        private static readonly string[] RawIds =
        {
            DLWSalvageInventoryState.WaterIceResourceId,
            DLWSalvageInventoryState.GasClathrateIceResourceId,
            DLWSalvageInventoryState.AmmoniaCryoIceResourceId
        };

        private static readonly string[] OutputIds =
        {
            DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId,
            DLWSalvageInventoryState.FuelGasConcentrateResourceId,
            DLWSalvageInventoryState.AmmoniaRefrigerantResourceId,
            DLWSalvageInventoryState.CompressedOxygenResourceId
        };

        private static readonly string[] RawIconPaths =
        {
            "DynastyLegacy/dlw_icon_raw_water_ice_manual_v10",
            "DynastyLegacy/dlw_icon_raw_clathrate_ice_manual_v05",
            "DynastyLegacy/dlw_icon_raw_ammonia_ice_manual_v19"
        };

        private static readonly string[] OutputIconPaths =
        {
            "DynastyLegacy/dlw_icon_purified_water_v1",
            "DynastyLegacy/dlw_icon_fuel_gas_concentrate_manual_v19",
            "DynastyLegacy/dlw_icon_ammonia_refrigerant_manual_v31",
            "DynastyLegacy/dlw_icon_compressed_oxygen_manual_v10"
        };

        private static readonly Color Cyan = new Color(0.2f, 0.88f, 1f, 1f);
        private static readonly Color Gold = new Color(0.96f, 0.7f, 0.22f, 1f);
        private static readonly Color Pale = new Color(0.9f, 0.96f, 1f, 1f);
        private static readonly Color Dark = new Color(0.006f, 0.025f, 0.045f, 0.985f);

        private readonly TMP_Text[] rawAmounts = new TMP_Text[3];
        private readonly TMP_Text[] outputAmounts = new TMP_Text[4];
        private DLWIceProductionService production;
        private RectTransform worldRoot;
        private RectTransform refinery;
        private DLWPlayerCapsuleController player;
        private GameObject prompt;
        private GameObject window;
        private DLWIceStationWindow stationWindow;
        private TMP_Text processingText;
        private TMP_Text routeText;
        private Image processingProgress;
        private bool windowOpen;
        private float nextRefreshAt;

        internal static void Create(RectTransform uiRoot, RectTransform orbitalWorld, RectTransform refineryRoot,
            DLWIceProductionService service, DLWPlayerCapsuleController localPlayer)
        {
            if (uiRoot == null || orbitalWorld == null || refineryRoot == null || service == null || localPlayer == null ||
                uiRoot.GetComponent<DLWIceRefineryStatusPanel>() != null)
                return;
            DLWIceRefineryStatusPanel panel = uiRoot.gameObject.AddComponent<DLWIceRefineryStatusPanel>();
            panel.production = service;
            panel.worldRoot = orbitalWorld;
            panel.refinery = refineryRoot;
            panel.player = localPlayer;
            panel.Build(uiRoot);
        }

        private void Build(RectTransform uiRoot)
        {
            // Match the Ark of Alloy interaction: the prompt belongs to the world and
            // follows the refinery, while the information window stays in the safe UI area.
            Image promptBack = DLWMarketUi.CreatePanel(worldRoot, "IceRefineryInteractionPrompt", Dark, Cyan);
            promptBack.rectTransform.anchorMin = promptBack.rectTransform.anchorMax =
                promptBack.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            promptBack.rectTransform.sizeDelta = new Vector2(520f, 190f);
            promptBack.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(refinery, new Vector2(0f, 610f));
            prompt = promptBack.gameObject;
            TMP_Text title = DLWMarketUi.CreateText(promptBack.rectTransform, "Title",
                "СТАНЦИЯ ОБСЛУЖИВАНИЯ «ОТТЕПЕЛЬ»", 30f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.91f));
            title.color = Cyan;
            TMP_Text hint = DLWMarketUi.CreateText(promptBack.rectTransform, "Hint", "ХРАНЕНИЕ И ДОСТАВКА СЫРЬЯ",
                13f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(hint.rectTransform, new Vector2(0.06f, 0.43f), new Vector2(0.94f, 0.63f));
            hint.color = new Color(0.7f, 0.88f, 0.92f, 1f);
            Button open = DLWMarketUi.CreateButton(promptBack.rectTransform, "Open", "ИНФО",
                new Color(0.025f, 0.13f, 0.18f, 1f), Cyan, Open, 16f);
            DLWMarketUi.SetAnchors(open.image.rectTransform, new Vector2(0.22f, 0.08f), new Vector2(0.78f, 0.39f));
            DLWObjectActionRuntime.Bind(prompt, open, uiRoot, refinery, "ОТТЕПЕЛЬ",
                DLWIceStationLore.Description(refinery.name));
            DLWObjectActionRuntime.SetInformationCards(prompt,
                new DLWObjectActionRuntime.InformationCard { Title="ПРИЁМКА", IconKey="package", Description="Хранение трёх потоков сырья до отправки в сектор 11." },
                new DLWObjectActionRuntime.InformationCard { Title="СКЛАД", IconKey="package", Description="Общие запасы комплекса. Личный трюм персонажа учитывается отдельно." },
                new DLWObjectActionRuntime.InformationCard { Title="ДОСТАВКА", IconKey="orbit", Description="Конвои доставляют сырьё в Центральный имперский переработчик сектора 11." });
            DLWIceTrainingService.BindElements(prompt,refinery.name);
            DLWIceTrainingService.BindQuestButton(prompt,refinery.name,()=>Open(true));
            prompt.SetActive(false);

            stationWindow = DLWIceStationWindow.Create(uiRoot, "ОТТЕПЕЛЬ", "СКЛАД И ДОСТАВКА", Close);
            stationWindow.SetStation(refinery.name);
            window = stationWindow.gameObject;
            RectTransform content = stationWindow.Content;

            Image header = DLWMarketUi.CreatePanel(content, "Header",
                new Color(0.012f, 0.055f, 0.075f, 1f), Gold);
            DLWPhoneHudStyle.GlassPanel(header, 24f);
            DLWMarketUi.SetAnchors(header.rectTransform, new Vector2(0.025f, 0.83f), new Vector2(0.975f, 0.975f));
            TMP_Text heading = DLWMarketUi.CreateText(header.rectTransform, "Heading",
                "ОТТЕПЕЛЬ · ХРАНЕНИЕ СЫРЬЯ", 30f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(heading.rectTransform, new Vector2(0.025f, 0.5f), new Vector2(0.78f, 0.9f));
            heading.color = Pale;
            processingText = DLWMarketUi.CreateText(header.rectTransform, "Processing", string.Empty, 30f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(processingText.rectTransform, new Vector2(0.026f, 0.08f), new Vector2(0.82f, 0.48f));
            processingText.color = Cyan;
            for (int i = 0; i < 3; i++)
                BuildResourceRow(content, i);

            Image progressBack = DLWMarketUi.CreateImage(content, "ProcessingProgressBack",
                new Color(0.04f, 0.075f, 0.085f, 1f));
            DLWMarketUi.SetAnchors(progressBack.rectTransform, new Vector2(0.07f, 0.175f), new Vector2(0.93f, 0.195f));
            processingProgress = DLWMarketUi.CreateImage(progressBack.rectTransform, "ProcessingProgress", Gold);
            DLWMarketUi.Stretch(processingProgress.rectTransform, Vector2.zero, Vector2.zero);
            processingProgress.type = Image.Type.Filled;
            processingProgress.fillMethod = Image.FillMethod.Horizontal;

            Image footer = DLWMarketUi.CreatePanel(content, "Footer",
                new Color(0.012f, 0.047f, 0.06f, 1f), Cyan);
            DLWPhoneHudStyle.GlassPanel(footer, 24f);
            DLWMarketUi.SetAnchors(footer.rectTransform, new Vector2(0.025f, 0.025f), new Vector2(0.975f, 0.15f));
            routeText = DLWMarketUi.CreateText(footer.rectTransform, "Route", string.Empty, 30f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(routeText.rectTransform, new Vector2(0.03f, 0.1f), new Vector2(0.97f, 0.9f));
            routeText.color = Gold;
            stationWindow.SetPresented(false);
        }

        private void BuildResourceRow(RectTransform root, int index)
        {
            float top = 0.81f - index * 0.20f;
            Color accent = index == 0 ? Cyan : index == 1 ? new Color(0.3f, 0.66f, 1f, 1f) :
                new Color(0.8f, 1f, 0.48f, 1f);
            Image card = DLWMarketUi.CreatePanel(root, "WarehouseRow_" + index,
                new Color(0.012f, 0.05f, 0.065f, 1f), accent);
            DLWPhoneHudStyle.GlassPanel(card, 24f);
            DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(0.035f, top - 0.175f), new Vector2(0.965f, top));

            BuildResourceHalf(card.rectTransform, 0.02f, 0.43f, RawIconPaths[index], RawIds[index],
                true, index, accent);
            TMP_Text destination = DLWMarketUi.CreateText(card.rectTransform, "Destination",
                "→ ЦЕНТРАЛЬНЫЙ ПЕРЕРАБОТЧИК\nСЕКТОР 11", 23f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(destination.rectTransform, new Vector2(0.48f, 0.14f), new Vector2(0.98f, 0.86f));
            destination.color = Gold;
        }

        private void BuildClathrateTransitHalf(RectTransform card, Color accent)
        {
            Image icon = DLWMarketUi.CreateImage(card, "TransitIcon", Color.white);
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(0.57f, 0.12f), new Vector2(0.69f, 0.88f));
            icon.sprite = global::DownloadedResources.Load<Sprite>(RawIconPaths[1]);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            TMP_Text name = DLWMarketUi.CreateText(card, "TransitName",
                "ОЧИЩЕННЫЙ ГАЗОВЫЙ ГИДРАТ", 28f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            name.enableAutoSizing = true;
            name.fontSizeMin = 16f;
            name.fontSizeMax = 28f;
            DLWMarketUi.SetAnchors(name.rectTransform, new Vector2(0.70f, 0.42f), new Vector2(0.98f, 0.92f));
            name.color = accent;
            outputAmounts[1] = DLWMarketUi.CreateText(card, "TransitAmount", "0",
                12f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(outputAmounts[1].rectTransform,
                new Vector2(0.70f, 0.08f), new Vector2(0.98f, 0.43f));
            outputAmounts[1].color = Pale;
        }

        private void BuildOxygenOutputRow(RectTransform root)
        {
            Color accent = new Color(0.4f, 0.92f, 1f, 1f);
            Image card = DLWMarketUi.CreatePanel(root, "WarehouseRow_Oxygen",
                new Color(0.012f, 0.05f, 0.065f, 1f), accent);
            DLWPhoneHudStyle.GlassPanel(card, 24f);
            DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(0.035f, 0.215f), new Vector2(0.965f, 0.345f));
            BuildResourceHalf(card.rectTransform, 0.02f, 0.43f, RawIconPaths[0], RawIds[0],
                true, -1, accent);
            TMP_Text note = DLWMarketUi.CreateText(card.rectTransform, "ByproductNote",
                "ДОП. ВЫХОД", 8.5f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(note.rectTransform, new Vector2(0.42f, 0.56f), new Vector2(0.58f, 0.88f));
            note.color = Gold;
            TMP_Text arrow = DLWMarketUi.CreateText(card.rectTransform, "Arrow", "→", 23f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(arrow.rectTransform, new Vector2(0.44f, 0.08f), new Vector2(0.56f, 0.62f));
            arrow.color = Gold;
            BuildResourceHalf(card.rectTransform, 0.57f, 0.98f, OutputIconPaths[3], OutputIds[3],
                false, 3, accent);
        }

        private void BuildResourceHalf(RectTransform card, float left, float right, string iconPath,
            string resourceId, bool raw, int index, Color accent)
        {
            Image icon = DLWMarketUi.CreateImage(card, raw ? "RawIcon" : "OutputIcon", Color.white);
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(left, 0.12f), new Vector2(left + 0.12f, 0.88f));
            icon.sprite = global::DownloadedResources.Load<Sprite>(iconPath);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            TMP_Text name = DLWMarketUi.CreateText(card, raw ? "RawName" : "OutputName",
                DLWSalvageInventoryState.GetResourceDisplayName(resourceId), 28f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(name.rectTransform, new Vector2(left + 0.13f, 0.42f), new Vector2(right, 0.92f));
            name.color = accent;
            TMP_Text amount = DLWMarketUi.CreateText(card, raw ? "RawAmount" : "OutputAmount", "0",
                14f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(amount.rectTransform, new Vector2(left + 0.13f, 0.08f), new Vector2(right, 0.43f));
            amount.color = Pale;
            if (raw)
            {
                if (index >= 0) rawAmounts[index] = amount;
            }
            else outputAmounts[index] = amount;
        }

        private void Update()
        {
            ResolvePlayer();
            if (DLWOnlineWorldRuntime.IsObservingContract)
            {
                windowOpen = false;
                if (prompt != null) prompt.SetActive(false);
                if (window != null) stationWindow.CancelEntry();
                return;
            }
            bool isOpen = windowOpen;
            RectTransform capsule = player != null ? player.transform as RectTransform : null;
            bool nearby = IsNearRefinery(capsule);
            if (prompt != null)
            {
                prompt.SetActive(nearby && !isOpen && !stationWindow.EntryBusy);
            }
            if (!nearby && windowOpen)
                Close();
            if (Time.unscaledTime >= nextRefreshAt)
            {
                nextRefreshAt = Time.unscaledTime + 0.25f;
                Refresh();
            }
        }

        private void Open()
        {
            Open(false);
        }

        private void Open(bool training)
        {
            if (DLWOnlineWorldRuntime.IsObservingContract)
                return;
            ResolvePlayer();
            RectTransform capsule = player != null ? player.transform as RectTransform : null;
            if (!IsNearRefinery(capsule))
                return;
            stationWindow.Enter(player, refinery, worldRoot, () =>
            {
                OpenDocked();
                if(training) stationWindow.OpenTraining();
            }, () => windowOpen = false);
        }

        private void OpenDocked()
        {
            windowOpen = true;
            stationWindow.Show();
            window.transform.SetAsLastSibling();
            prompt.SetActive(false);
            Refresh();
        }

        private void Close()
        {
            windowOpen = false;
            stationWindow.ExitStation();
        }

        private void ResolvePlayer()
        {
            if (player != null && player.gameObject.scene == gameObject.scene)
                return;
            player = null;
            if (worldRoot != null)
                player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (player != null)
                return;

            DLWPlayerCapsuleController[] candidates =
                FindObjectsByType<DLWPlayerCapsuleController>(FindObjectsInactive.Include);
            for (int i = 0; i < candidates.Length; i++)
            {
                if (candidates[i] != null && candidates[i].gameObject.scene == gameObject.scene)
                {
                    player = candidates[i];
                    return;
                }
            }
        }

        private bool IsNearRefinery(RectTransform capsule)
        {
            if (capsule == null || refinery == null || worldRoot == null)
                return false;
            Vector2 playerPosition = worldRoot.InverseTransformPoint(capsule.position);
            Vector2 refineryPosition = worldRoot.InverseTransformPoint(refinery.position);
            Vector2 delta = playerPosition - refineryPosition;
            float edgeX = Mathf.Max(0f, Mathf.Abs(delta.x) - 820f);
            float edgeY = Mathf.Max(0f, Mathf.Abs(delta.y) - 500f);
            return new Vector2(edgeX, edgeY).sqrMagnitude <= 1050f * 1050f;
        }

        private void Refresh()
        {
            if (production == null || rawAmounts[0] == null)
                return;
            production.Tick();
            for (int i = 0; i < 3; i++)
            {
                rawAmounts[i].text = production.GetInput(RawIds[i]) + "/" +
                    DLWIceProductionService.InputCapacityPerResource;
            }
            processingText.text = "НАКОПЛЕНИЕ СЫРЬЯ · ОТПРАВКА В СЕКТОР 11";
            if (processingProgress != null)
                processingProgress.transform.parent.gameObject.SetActive(false);
            routeText.text = BuildRouteStatus();
        }

        private string BuildRouteStatus()
        {
            const string route = "ДОСТАВКА СЫРЬЯ · 31 → ARGUS CRYO → ARGUS FERRUM → 11";
            if (DLWOnlineWorldRuntime.CanUseServerWorld && DLWOnlineIceCargoRuntime.HasServerState)
            {
                int cargo = DLWOnlineIceCargoRuntime.RawWaterIce + DLWOnlineIceCargoRuntime.RawClathrateIce +
                    DLWOnlineIceCargoRuntime.RawAmmoniaIce + DLWOnlineIceCargoRuntime.PurifiedWater +
                    DLWOnlineIceCargoRuntime.FuelGasConcentrate +
                    DLWOnlineIceCargoRuntime.AmmoniaRefrigerant;
                string stage = OnlineRouteDisplayName(DLWOnlineIceCargoRuntime.RouteStage);
                bool waiting = string.IsNullOrEmpty(DLWOnlineIceCargoRuntime.RouteStage) ||
                    DLWOnlineIceCargoRuntime.RouteStage == "waiting_ice_reservoir";
                return route + "\n" + stage + (waiting
                    ? "  ·  ГОТОВО К ОТПРАВКЕ " + (production.GetInput(RawIds[0]) + production.GetInput(RawIds[1]) + production.GetInput(RawIds[2])) + "/" +
                      DLWIceProductionService.ShipmentThreshold
                    : "  ·  " + Mathf.RoundToInt(DLWOnlineIceCargoRuntime.Progress01 * 100f) +
                      "%  ·  ГРУЗ " + cargo);
            }

            DLWIceShipmentRouteStage localStage = production.ShipmentRouteStage;
            return route + "\n" + DLWIceProductionService.RouteDisplayName(localStage) +
                (localStage == DLWIceShipmentRouteStage.None
                    ? "  ·  ГОТОВО К ОТПРАВКЕ " + (production.GetInput(RawIds[0]) + production.GetInput(RawIds[1]) + production.GetInput(RawIds[2])) + "/" +
                      DLWIceProductionService.ShipmentThreshold
                    : "  ·  " + Mathf.RoundToInt(production.ShipmentRouteProgress01 * 100f) +
                      "%  ·  ГРУЗ " + production.PendingShipmentTotal);
        }

        private static string OnlineRouteDisplayName(string stage)
        {
            switch (stage)
            {
                case "loading_ice_reservoir": return "ПОГРУЗКА У СТАНЦИИ";
                case "outbound_ice_ring": return "31 → " + DynastyOrbitCatalog.NorthGateDisplayName;
                case "outbound_north_gate": return "ПЕРЕХОД ЧЕРЕЗ " + DynastyOrbitCatalog.NorthGateDisplayName;
                case "outbound_right_guard": return "ТЕЛЕПОРТ " + DynastyOrbitCatalog.NorthGateDisplayName + " → " + DynastyOrbitCatalog.RightGuardDisplayName;
                case "outbound_craftsmen": return DynastyOrbitCatalog.RightGuardDisplayName + " → 11";
                case "delivering_water_storage": return "11 → ВОДНЫЙ РЕЗЕРВ 3";
                case "unloading_water_storage": return "РАЗГРУЗКА В ВОДНЫЙ РЕЗЕРВ 3";
                case "leaving_water_storage": return "ВОДНЫЙ РЕЗЕРВ 3 → 11";
                case "return_craftsmen": return "ВОЗВРАТ ЧЕРЕЗ 11";
                case "return_right_guard": return "11 → " + DynastyOrbitCatalog.RightGuardDisplayName;
                case "return_north_gate": return "ТЕЛЕПОРТ " + DynastyOrbitCatalog.RightGuardDisplayName + " → " + DynastyOrbitCatalog.NorthGateDisplayName;
                case "return_ice_reservoir": return DynastyOrbitCatalog.NorthGateDisplayName + " → БЕЛОЕ БЕЗМОЛВИЕ";
                default: return "ОЖИДАНИЕ СЫРЬЯ У СТАНЦИИ";
            }
        }

        private void OnDestroy()
        {
            stationWindow?.CancelEntry();
            windowOpen = false;
        }
    }
}
