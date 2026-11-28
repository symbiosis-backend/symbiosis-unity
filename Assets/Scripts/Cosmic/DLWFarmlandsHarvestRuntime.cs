using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWFarmlandsHarvestController : MonoBehaviour
    {
        private const int CapsulesPerStation = 4;
        private const int CapsuleCapacity = 80;
        private const int HarvestAmount = 4;
        private const float InteractionDistance = 1200f;
        private static readonly Color AgrarianGreen = new Color(0.38f, 0.94f, 0.5f, 1f);
        private static readonly Color Cyan = new Color(0.2f, 0.88f, 1f, 1f);
        private static readonly Color Error = new Color(1f, 0.38f, 0.25f, 1f);

        private static readonly string[] ResourceIds =
        {
            DLWSalvageInventoryState.CropBiomassResourceId,
            DLWSalvageInventoryState.MedicinalBiomassResourceId,
            DLWSalvageInventoryState.TechnicalBiomassResourceId
        };

        private static readonly string[] SpritePaths =
        {
            "DynastyLegacy/dlw_farmlands_harvest_capsule_v1",
            "DynastyLegacy/dlw_farmlands_medicinal_microbiosphere_v1",
            "DynastyLegacy/dlw_farmlands_fiber_cocoon_v1"
        };

        private static readonly Vector2[] CapsuleSizes =
        {
            new Vector2(310f, 350f),
            new Vector2(345f, 345f),
            new Vector2(300f, 380f)
        };

        private readonly List<DLWFarmlandsHarvestCapsule> capsules = new List<DLWFarmlandsHarvestCapsule>(9);
        private readonly Dictionary<DLWResourceNodeState, DLWResourceNodeService> services =
            new Dictionary<DLWResourceNodeState, DLWResourceNodeService>();

        private RectTransform worldRoot;
        private RectTransform safeAreaRoot;
        private RectTransform playerRoot;
        private DLWPlayerCapsuleController playerController;
        private DLWSalvageInventoryState inventory;
        private DLWSalvageInventoryHud inventoryHud;
        private GameObject interactionPanel;
        private TMP_Text interactionTitle;
        private TMP_Text interactionStatus;
        private TMP_Text interactionButtonLabel;
        private Image interactionProgress;
        private Button interactionButton;
        private DLWFarmlandsHarvestCapsule activeCapsule;
        private Coroutine harvestRoutine;
        private bool built;

        private IEnumerator Start()
        {
            RectTransform[] stations = Array.Empty<RectTransform>();
            for (int attempt = 0; attempt < 360; attempt++)
            {
                worldRoot = FindWorldRoot(gameObject.scene);
                safeAreaRoot = FindNamedRect(gameObject.scene, "SafeArea");
                if (worldRoot != null)
                {
                    stations = FindSourceStations(worldRoot);
                    playerController = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
                    playerRoot = playerController != null ? playerController.transform as RectTransform : null;
                }
                if (worldRoot != null && safeAreaRoot != null && playerRoot != null && stations.Length >= 3)
                    break;
                yield return null;
            }

            if (worldRoot == null || safeAreaRoot == null || playerRoot == null || stations.Length < 3)
            {
                Debug.LogWarning("[DynastyLegacy] Farmlands harvest capsules could not find stations, player or SafeArea.");
                yield break;
            }

            BuildHarvestCapsules(stations);
            inventory = DLWSalvageInventoryState.Load();
            DLWOnlineCapsuleCargoRuntime.Bind(inventory);
            inventoryHud = safeAreaRoot.GetComponentInChildren<DLWSalvageInventoryHud>(true);
            if (inventoryHud == null)
                inventoryHud = DLWSalvageInventoryHud.Create(safeAreaRoot, inventory);
            DLWIceReservoirRuntime.CreateForAgrarian(worldRoot, safeAreaRoot, stations, inventory, inventoryHud);
            playerController.RefreshObstacles();
            playerController.transform.SetAsLastSibling();
            // The shared station runtime owns interaction and server-persisted harvesting.
            enabled = false;
        }

        private void Update()
        {
            if (!built)
                return;

            for (int i = 0; i < capsules.Count; i++)
                services[capsules[i].State].Tick();
            if (DLWOnlineWorldRuntime.IsObservingContract)
            {
                SetActiveCapsule(null);
                return;
            }
            if (harvestRoutine == null)
                UpdateNearestCapsule();
        }

        private void BuildHarvestCapsules(RectTransform[] stations)
        {
            IDLWResourceNodePersistence persistence = new DLWLocalResourceNodePersistence();
            for (int stationIndex = 0; stationIndex < 3; stationIndex++)
            {
                RectTransform station = stations[stationIndex];
                Sprite sprite = global::DownloadedResources.Load<Sprite>(SpritePaths[stationIndex]);
                for (int localIndex = 0; localIndex < CapsulesPerStation; localIndex++)
                {
                    DLWResourceBackdropRuntime.Add(worldRoot, sprite, CapsuleSizes[stationIndex],
                        3300 + stationIndex * CapsulesPerStation + localIndex);
                    string nodeId = "dlw.farmlands." + ResourceIds[stationIndex] + "." + (localIndex + 1).ToString("00");
                    DLWResourceNodeState state = persistence.Load(nodeId, ResourceIds[stationIndex], CapsuleCapacity);
                    DLWResourceNodeService service = new DLWResourceNodeService(state, persistence);
                    service.Tick();
                    RectTransform root = new GameObject("StationStock_" + nodeId,
                        typeof(RectTransform)).GetComponent<RectTransform>();
                    root.SetParent(station, false);
                    root.anchoredPosition = Vector2.zero;
                    root.sizeDelta = Vector2.zero;
                    DLWFarmlandsHarvestCapsule stock = root.gameObject.AddComponent<DLWFarmlandsHarvestCapsule>();
                    stock.Configure(station, null, state, Vector2.zero, Vector2.zero, stationIndex, 0f);
                    capsules.Add(stock);
                    services[state] = service;
                }
            }
        }

        private void BuildInteractionPanel()
        {
            Image panel = CreateImage(safeAreaRoot, "FarmlandsHarvestInteraction", new Color(0.008f, 0.035f, 0.03f, 0.97f));
            interactionPanel = panel.gameObject;
            SetAnchors(panel.rectTransform, new Vector2(0.34f, 0.19f), new Vector2(0.66f, 0.38f));
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(AgrarianGreen.r, AgrarianGreen.g, AgrarianGreen.b, 0.78f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            interactionTitle = CreateText(panel.rectTransform, "Title", "СЫРЬЕВАЯ СТАНЦИЯ", 19f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(interactionTitle.rectTransform, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.94f));
            interactionTitle.color = AgrarianGreen;
            interactionStatus = CreateText(panel.rectTransform, "Status", string.Empty, 13f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(interactionStatus.rectTransform, new Vector2(0.07f, 0.43f), new Vector2(0.93f, 0.72f));
            interactionStatus.color = new Color(0.78f, 0.92f, 0.87f, 1f);

            Image progressBack = CreateImage(panel.rectTransform, "ProgressBack", new Color(0.025f, 0.09f, 0.075f, 1f));
            SetAnchors(progressBack.rectTransform, new Vector2(0.12f, 0.34f), new Vector2(0.88f, 0.4f));
            interactionProgress = CreateImage(progressBack.rectTransform, "Progress", AgrarianGreen);
            Stretch(interactionProgress.rectTransform);
            interactionProgress.type = Image.Type.Filled;
            interactionProgress.fillMethod = Image.FillMethod.Horizontal;
            interactionProgress.fillAmount = 0f;

            interactionButton = CreateButton(panel.rectTransform, "Collect", "СОБРАТЬ СЫРЬЁ", BeginHarvest);
            SetAnchors(interactionButton.image.rectTransform, new Vector2(0.27f, 0.07f), new Vector2(0.73f, 0.29f));
            interactionButtonLabel = interactionButton.GetComponentInChildren<TMP_Text>(true);
            DLWObjectActionRuntime.Bind(interactionPanel, interactionButton, safeAreaRoot,
                () => activeCapsule?.Root, "СЫРЬЕВАЯ СТАНЦИЯ",
                "Сбор сырья на аграрной станции. Доступность зависит от запаса и свободного места в трюме.", "package");
            interactionPanel.SetActive(false);
        }

        private void UpdateNearestCapsule()
        {
            DLWFarmlandsHarvestCapsule nearest = null;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < capsules.Count; i++)
            {
                DLWFarmlandsHarvestCapsule capsule = capsules[i];
                if (capsule == null || !capsule.IsCollectible)
                    continue;
                float distance = Vector2.Distance(playerRoot.anchoredPosition, capsule.Root.anchoredPosition);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = capsule;
                }
            }
            SetActiveCapsule(nearestDistance <= InteractionDistance ? nearest : null);
        }

        private void SetActiveCapsule(DLWFarmlandsHarvestCapsule capsule)
        {
            activeCapsule = capsule;
            bool active = capsule != null;
            interactionPanel.SetActive(active);
            if (!active)
                return;
            RefreshInteractionPanel();
        }

        private void RefreshInteractionPanel()
        {
            if (activeCapsule == null)
                return;
            string displayName = DLWSalvageInventoryState.GetResourceDisplayName(activeCapsule.State.ResourceId);
            interactionTitle.text = displayName;
            interactionStatus.text = "СБОР НА СТАНЦИИ " + HarvestAmount +
                " ЕД.  ·  ВЕС +" + HarvestAmount * DLWSalvageInventoryState.GetUnitWeight(activeCapsule.State.ResourceId);
            interactionButton.interactable = activeCapsule.IsCollectible && harvestRoutine == null;
            if (harvestRoutine == null)
                interactionButtonLabel.text = "СОБРАТЬ СЫРЬЁ";
        }

        private void BeginHarvest()
        {
            if (activeCapsule == null || !activeCapsule.IsCollectible || harvestRoutine != null)
                return;
            harvestRoutine = StartCoroutine(Harvest(activeCapsule));
        }

        private IEnumerator Harvest(DLWFarmlandsHarvestCapsule target)
        {
            string harvestingCharacterId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            playerController.HoldPosition();
            playerController.enabled = false;
            interactionButton.interactable = false;
            interactionButtonLabel.text = "СБОР...";
            interactionProgress.fillAmount = 0f;
            float duration = DLWCharacterEfficiencyService.ExtractionDuration(1.65f);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                interactionProgress.fillAmount = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }

            bool inRange = target != null && target.IsCollectible &&
                Vector2.Distance(playerRoot.anchoredPosition, target.Root.anchoredPosition) <= InteractionDistance + 20f;
            if (inRange && DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                if (harvestingCharacterId != DLWOnlineCharacterRosterService.ActiveCharacterId)
                {
                    FinishHarvest(target, false, 0);
                    yield break;
                }
                bool started = DLWOnlineWorldRuntime.TryHarvestFarmlands(target.State.NodeId, HarvestAmount,
                    (accepted, added) => FinishHarvest(target, accepted, added));
                if (started)
                    yield break;
                FinishHarvest(target, false, 0);
                yield break;
            }
            int added = 0;
            if (inRange)
                added = services[target.State].TryExtract(HarvestAmount,
                    amount => inventory.AddResource(target.State.ResourceId, amount));

            FinishHarvest(target, inRange && added > 0, added, inRange);
        }

        private void FinishHarvest(DLWFarmlandsHarvestCapsule target, bool accepted, int added,
            bool wasInRange = true)
        {
            if (inventoryHud != null && !wasInRange)
                inventoryHud.ShowNotice("СБОР ОТМЕНЁН: СТАНЦИЯ НЕДОСТУПНА", Error);
            else if (inventoryHud != null && accepted && added > 0 && target != null)
                inventoryHud.ShowNotice("СОБРАНО: " + DLWSalvageInventoryState.GetResourceDisplayName(target.State.ResourceId) +
                    " +" + added, AgrarianGreen);
            else if (inventoryHud != null)
                inventoryHud.ShowNotice(DLWOnlineWorldRuntime.CanUseServerWorld
                    ? "СЕРВЕР НЕ ПОДТВЕРДИЛ СБОР: ПРОВЕРЬТЕ ДИСТАНЦИЮ И ГРУЗ"
                    : "В ГРУЗОВОМ ОТСЕКЕ НЕТ МЕСТА ИЛИ ПРЕВЫШЕН ВЕС", Error);

            interactionProgress.fillAmount = 0f;
            harvestRoutine = null;
            if (playerController != null)
                playerController.enabled = true;
            SetActiveCapsule(null);
        }

        private static RectTransform[] FindSourceStations(RectTransform root)
        {
            if (root == null)
                return Array.Empty<RectTransform>();
            Transform structures = root.Find("LocationStructures");
            if (structures == null)
                return Array.Empty<RectTransform>();
            List<RectTransform> result = new List<RectTransform>(3);
            for (int i = 0; i < structures.childCount; i++)
            {
                if (structures.GetChild(i) is RectTransform station &&
                    station.name.StartsWith("FarmlandsStation_0", StringComparison.Ordinal) &&
                    !station.name.Contains("ArchiveProcessor"))
                    result.Add(station);
            }
            result.Sort((left, right) => string.CompareOrdinal(left.name, right.name));
            return result.ToArray();
        }

        private static RectTransform FindWorldRoot(Scene scene)
        {
            return FindNamedRect(scene, "WorldObjects");
        }

        private static RectTransform FindNamedRect(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                RectTransform[] rects = roots[i].GetComponentsInChildren<RectTransform>(true);
                for (int j = 0; j < rects.Length; j++)
                {
                    if (rects[j].name == name)
                        return rects[j];
                }
            }
            return null;
        }

        private static Button CreateButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction action)
        {
            Image image = CreateImage(parent, name, new Color(0.05f, 0.18f, 0.13f, 1f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = AgrarianGreen;
            outline.effectDistance = new Vector2(1f, -1f);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, 13f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            text.color = Color.white;
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject value = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            value.transform.SetParent(parent, false);
            Image image = value.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWFarmlandsHarvestCapsule : MonoBehaviour
    {
        private RectTransform station;
        internal RectTransform Root => station;
        internal DLWResourceNodeState State { get; private set; }
        internal bool IsCollectible => State != null && State.IsAvailable;

        internal void Configure(RectTransform sourceStation, Image capsuleBody, DLWResourceNodeState state,
            Vector2 sourceDockOffset, Vector2 targetOrbitOffset, int sourceStationIndex, float movementPhase)
        {
            station = sourceStation;
            State = state;
        }
    }
}
