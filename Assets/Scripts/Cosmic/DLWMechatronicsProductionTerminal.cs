using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWMechatronicsProductionTerminal : MonoBehaviour
    {
        private const float InteractionDistance = 900f;
        private static readonly Color Cyan = new Color(0.25f, 0.9f, 1f, 1f);
        private static readonly Color Gold = new Color(0.98f, 0.72f, 0.25f, 1f);
        private static readonly Color Pale = new Color(0.92f, 0.96f, 0.98f, 1f);
        private static readonly Color Dark = new Color(0.006f, 0.02f, 0.035f, 0.995f);

        private RectTransform station;
        private DLWPlayerCapsuleController player;
        private GameObject prompt;
        private GameObject window;
        private readonly TMP_Text[] inputAmounts = new TMP_Text[3];
        private TMP_Text outputAmount;
        private TMP_Text processState;
        private TMP_Text synchronization;
        private Image progress;
        private float nextRefreshAt;

        internal static void Create(RectTransform uiRoot, RectTransform productionStation)
        {
            if (uiRoot == null || productionStation == null) return;
            GameObject host = new GameObject("MechatronicsProductionTerminal");
            host.transform.SetParent(uiRoot, false);
            DLWMechatronicsProductionTerminal terminal = host.AddComponent<DLWMechatronicsProductionTerminal>();
            terminal.station = productionStation;
            terminal.Build(uiRoot);
        }

        private void OnEnable() => DLWOnlineMechatronicsProductionRuntime.Changed += Refresh;

        private void OnDisable()
        {
            DLWOnlineMechatronicsProductionRuntime.Changed -= Refresh;
            if (window != null && window.activeSelf) player?.SetMovementLocked(false);
        }

        private void Update()
        {
            if (player == null)
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                if (canvas != null) player = canvas.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            }
            RectTransform capsule = player != null ? player.transform as RectTransform : null;
            bool near = capsule != null && station != null &&
                Vector2.Distance(capsule.anchoredPosition, station.anchoredPosition) <= InteractionDistance;
            if (prompt != null) prompt.SetActive(near && (window == null || !window.activeSelf));
            if (window != null && window.activeSelf && Time.unscaledTime >= nextRefreshAt)
            {
                nextRefreshAt = Time.unscaledTime + 0.25f;
                Refresh();
            }
            if (window != null && window.activeSelf && Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        private void Build(RectTransform uiRoot)
        {
            Image promptPanel = DLWMarketUi.CreatePanel(uiRoot, "MechatronicsPrompt", Dark, Cyan);
            DLWMarketUi.SetAnchors(promptPanel.rectTransform, new Vector2(0.29f, 0.055f), new Vector2(0.71f, 0.205f));
            prompt = promptPanel.gameObject;
            TMP_Text promptTitle = DLWMarketUi.CreateText(promptPanel.rectTransform, "Title",
                "КОМПЛЕКС МЕХАТРОННОГО ПРОИЗВОДСТВА · СЕКТОР 26", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(promptTitle.rectTransform, new Vector2(0.03f, 0.62f), new Vector2(0.97f, 0.91f));
            promptTitle.color = Cyan;
            Button open = DLWMarketUi.CreateButton(promptPanel.rectTransform, "Open", "ОТКРЫТЬ ПРОИЗВОДСТВО",
                new Color(0.02f, 0.11f, 0.16f, 1f), Cyan, Open, 17f);
            DLWMarketUi.SetAnchors(open.image.rectTransform, new Vector2(0.2f, 0.1f), new Vector2(0.8f, 0.53f));
            DLWObjectActionRuntime.Bind(prompt, open, uiRoot, station,
                "Станция мехатронных комплектов 26-Г", "Производство мехатронных комплектов и контроль производственной очереди.");
            prompt.SetActive(false);

            Image overlay = DLWMarketUi.CreatePanel(uiRoot, "MechatronicsWindow", Dark, Cyan);
            DLWMarketUi.Stretch(overlay.rectTransform, Vector2.zero, Vector2.zero);
            window = overlay.gameObject;
            DLWGameplayModalGuard.Attach(window);
            TMP_Text title = DLWMarketUi.CreateText(overlay.rectTransform, "Title",
                "СТАНЦИЯ МЕХАТРОННЫХ КОМПЛЕКТОВ 26-Г", 29f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.035f, 0.9f), new Vector2(0.79f, 0.965f));
            title.color = Pale;
            TMP_Text subtitle = DLWMarketUi.CreateText(overlay.rectTransform, "Subtitle",
                "ТОЧНАЯ СБОРКА · ПРИВОДЫ · АВТОМАТИКА · ONLINE-СКЛАД", 15f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(subtitle.rectTransform, new Vector2(0.036f, 0.85f), new Vector2(0.82f, 0.9f));
            subtitle.color = Cyan;
            Button close = DLWMarketUi.CreateButton(overlay.rectTransform, "Close", "ЗАКРЫТЬ ×",
                new Color(0.16f, 0.045f, 0.045f, 1f), new Color(1f, 0.42f, 0.3f, 1f), Close, 17f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.83f, 0.905f), new Vector2(0.965f, 0.96f));

            BuildInputCard(overlay.rectTransform, 0, "МЕТАЛЛИЧЕСКИЙ КОНЦЕНТРАТ",
                "DynastyLegacy/dlw_icon_metal_concentrate_v1", new Vector2(0.035f, 0.32f),
                new Vector2(0.19f, 0.78f), Gold);
            BuildInputCard(overlay.rectTransform, 1, "МИНЕРАЛЬНЫЙ КОНЦЕНТРАТ",
                "DynastyLegacy/dlw_icon_mineral_concentrate_v1", new Vector2(0.205f, 0.32f),
                new Vector2(0.36f, 0.78f), Cyan);
            BuildInputCard(overlay.rectTransform, 2, "СТАНДАРТНЫЕ ЭНЕРГОЯЧЕЙКИ",
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_standard_energy_cell_v03") != null ? "DynastyLegacy/dlw_icon_standard_energy_cell_v03" : "DynastyLegacy/dlw_icon_standard_energy_cell_v1", new Vector2(0.375f, 0.32f),
                new Vector2(0.53f, 0.78f), Gold);

            TMP_Text arrow = DLWMarketUi.CreateText(overlay.rectTransform, "Arrow", "→", 68f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(arrow.rectTransform, new Vector2(0.545f, 0.47f), new Vector2(0.63f, 0.65f));
            arrow.color = Cyan;
            Image outputCard = DLWMarketUi.CreatePanel(overlay.rectTransform, "KitOutput",
                new Color(0.012f, 0.055f, 0.075f, 1f), Cyan);
            DLWMarketUi.SetAnchors(outputCard.rectTransform, new Vector2(0.65f, 0.32f), new Vector2(0.94f, 0.78f));
            Image outputIcon = DLWMarketUi.CreateImage(outputCard.rectTransform, "Icon", Color.white);
            DLWMarketUi.SetAnchors(outputIcon.rectTransform, new Vector2(0.16f, 0.31f), new Vector2(0.84f, 0.9f));
            outputIcon.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_mechatronic_kit_v2");
            outputIcon.preserveAspect = true;
            TMP_Text outputName = DLWMarketUi.CreateText(outputCard.rectTransform, "Name",
                "МЕХАТРОННЫЙ КОМПЛЕКТ", 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(outputName.rectTransform, new Vector2(0.04f, 0.17f), new Vector2(0.96f, 0.31f));
            outputName.color = Cyan;
            outputAmount = DLWMarketUi.CreateText(outputCard.rectTransform, "Amount", string.Empty,
                18f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(outputAmount.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.17f));
            outputAmount.color = Pale;

            TMP_Text recipe = DLWMarketUi.CreateText(overlay.rectTransform, "Recipe",
                "ОДНА ПАРТИЯ: 100 МЕТАЛЛА + 50 МИНЕРАЛОВ + 5 ЭНЕРГОЯЧЕЕК → 20 КОМПЛЕКТОВ · ВРЕМЯ 01:00:00",
                17f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(recipe.rectTransform, new Vector2(0.05f, 0.235f), new Vector2(0.95f, 0.3f));
            recipe.color = Pale;
            processState = DLWMarketUi.CreateText(overlay.rectTransform, "State", string.Empty,
                18f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(processState.rectTransform, new Vector2(0.05f, 0.165f), new Vector2(0.77f, 0.225f));
            processState.color = Cyan;
            Image track = DLWMarketUi.CreatePanel(overlay.rectTransform, "ProgressTrack",
                new Color(0.018f, 0.045f, 0.055f, 1f), new Color(0.35f, 0.55f, 0.62f, 0.7f));
            DLWMarketUi.SetAnchors(track.rectTransform, new Vector2(0.05f, 0.13f), new Vector2(0.77f, 0.153f));
            progress = DLWMarketUi.CreateImage(track.rectTransform, "Progress", Cyan);
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Horizontal;
            progress.fillOrigin = (int)Image.OriginHorizontal.Left;
            DLWMarketUi.Stretch(progress.rectTransform, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            synchronization = DLWMarketUi.CreateText(overlay.rectTransform, "Synchronization", string.Empty,
                14f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(synchronization.rectTransform, new Vector2(0.05f, 0.055f), new Vector2(0.95f, 0.115f));
            synchronization.color = Gold;
            window.SetActive(false);
        }

        private void BuildInputCard(RectTransform parent, int index, string name, string iconPath,
            Vector2 min, Vector2 max, Color accent)
        {
            Image card = DLWMarketUi.CreatePanel(parent, "Input_" + index,
                new Color(0.012f, 0.048f, 0.065f, 1f), accent);
            DLWMarketUi.SetAnchors(card.rectTransform, min, max);
            Image icon = DLWMarketUi.CreateImage(card.rectTransform, "Icon", Color.white);
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(0.15f, 0.33f), new Vector2(0.85f, 0.9f));
            icon.sprite = global::DownloadedResources.Load<Sprite>(iconPath);
            icon.preserveAspect = true;
            TMP_Text caption = DLWMarketUi.CreateText(card.rectTransform, "Name", name, 14f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(caption.rectTransform, new Vector2(0.04f, 0.17f), new Vector2(0.96f, 0.33f));
            caption.color = accent;
            inputAmounts[index] = DLWMarketUi.CreateText(card.rectTransform, "Amount", string.Empty,
                16f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(inputAmounts[index].rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.17f));
            inputAmounts[index].color = Pale;
        }

        private void Open()
        {
            RectTransform capsule = player != null ? player.transform as RectTransform : null;
            if (capsule == null || station == null ||
                Vector2.Distance(capsule.anchoredPosition, station.anchoredPosition) > InteractionDistance) return;
            player.HoldPosition();
            player.SetMovementLocked(true);
            window.transform.SetAsLastSibling();
            window.SetActive(true);
            prompt.SetActive(false);
            nextRefreshAt = 0f;
            Refresh();
        }

        private void Close()
        {
            player?.SetMovementLocked(false);
            window.SetActive(false);
        }

        private void Refresh()
        {
            if (inputAmounts[0] == null || outputAmount == null) return;
            if (!DLWOnlineMechatronicsProductionRuntime.HasServerState)
            {
                for (int i = 0; i < inputAmounts.Length; i++) inputAmounts[i].text = "ОЖИДАНИЕ ДАННЫХ";
                outputAmount.text = "ОЖИДАНИЕ ДАННЫХ";
                processState.text = "СИНХРОНИЗАЦИЯ С ONLINE-МИРОМ";
                progress.fillAmount = 0f;
                synchronization.text = "СЕРВЕРНОЕ СОСТОЯНИЕ ПОКА НЕ ПОЛУЧЕНО";
                return;
            }
            int capacity = DLWOnlineMechatronicsProductionRuntime.CapacityPerResource;
            inputAmounts[0].text = DLWOnlineMechatronicsProductionRuntime.MetalConcentrate.ToString("N0") +
                " / " + capacity.ToString("N0");
            inputAmounts[1].text = DLWOnlineMechatronicsProductionRuntime.MineralConcentrate.ToString("N0") +
                " / " + capacity.ToString("N0");
            inputAmounts[2].text = DLWOnlineMechatronicsProductionRuntime.EnergyCells.ToString("N0") +
                " / " + DLWOnlineMechatronicsProductionRuntime.EnergyCellCapacity.ToString("N0");
            outputAmount.text = "НА СКЛАДЕ  " +
                DLWOnlineMechatronicsProductionRuntime.MechatronicKits.ToString("N0") + " / " +
                DLWOnlineMechatronicsProductionRuntime.OutputCapacity.ToString("N0");
            bool processing = !string.IsNullOrEmpty(DLWOnlineMechatronicsProductionRuntime.ProcessingResourceId);
            if (processing)
            {
                int remaining = Mathf.Max(0, Mathf.CeilToInt((float)(
                    DLWOnlineMechatronicsProductionRuntime.ProcessingEndsUnix -
                    DLWImperialWorldClock.UtcNowSeconds)));
                processState.text = "СБОРКА МЕХАТРОННОГО КОМПЛЕКТА · ОСТАЛОСЬ " +
                    string.Format("{0:00}:{1:00}:{2:00}", remaining / 3600, (remaining / 60) % 60, remaining % 60);
                progress.fillAmount = DLWOnlineMechatronicsProductionRuntime.Progress01;
            }
            else
            {
                bool full = DLWOnlineMechatronicsProductionRuntime.MechatronicKits >=
                    DLWOnlineMechatronicsProductionRuntime.OutputCapacity;
                processState.text = full ? "СКЛАД МЕХАТРОННЫХ КОМПЛЕКТОВ ЗАПОЛНЕН" :
                    "ОЖИДАНИЕ ПОЛНОГО КОМПЛЕКТА СЫРЬЯ";
                progress.fillAmount = full ? 1f : 0f;
            }
            synchronization.text = "ONLINE · РЕВИЗИЯ " + DLWOnlineMechatronicsProductionRuntime.Revision +
                " · ЗАВЕРШЕНО ПАРТИЙ: " + DLWOnlineMechatronicsProductionRuntime.CompletedBatches +
                " · ТРАНСПОРТ «СБОРЩИК»: 26 → 11 → 3 → 11 → 26";
        }
    }
}
