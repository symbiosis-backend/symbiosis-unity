using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWVacuumGlassworksTerminal : MonoBehaviour
    {
        private const float InteractionDistance = 1000f;
        private static readonly Color Cyan = new Color(0.25f, 0.9f, 1f, 1f);
        private static readonly Color Gold = new Color(0.98f, 0.72f, 0.25f, 1f);
        private static readonly Color Pale = new Color(0.92f, 0.96f, 0.98f, 1f);
        private static readonly Color Dark = new Color(0.006f, 0.02f, 0.035f, 0.995f);

        private RectTransform station;
        private DLWPlayerCapsuleController player;
        private GameObject prompt;
        private GameObject window;
        private TMP_Text stoneAmount;
        private TMP_Text mineralAmount;
        private TMP_Text outputAmount;
        private TMP_Text processState;
        private TMP_Text synchronization;
        private Image progress;
        private float nextRefreshAt;

        internal static void Create(RectTransform uiRoot, RectTransform productionStation)
        {
            if (uiRoot == null || productionStation == null) return;
            GameObject host = new GameObject("VacuumGlassworksTerminal");
            host.transform.SetParent(uiRoot, false);
            DLWVacuumGlassworksTerminal terminal = host.AddComponent<DLWVacuumGlassworksTerminal>();
            terminal.station = productionStation;
            terminal.Build(uiRoot);
        }

        private void OnEnable() => DLWOnlineVacuumGlassProductionRuntime.Changed += Refresh;

        private void OnDisable()
        {
            DLWOnlineVacuumGlassProductionRuntime.Changed -= Refresh;
            if (window != null && window.activeSelf && player != null) player.SetMovementLocked(false);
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
            Image promptPanel = DLWMarketUi.CreatePanel(uiRoot, "VacuumGlassPrompt", Dark, Cyan);
            DLWMarketUi.SetAnchors(promptPanel.rectTransform, new Vector2(0.29f, 0.055f), new Vector2(0.71f, 0.205f));
            prompt = promptPanel.gameObject;
            TMP_Text promptTitle = DLWMarketUi.CreateText(promptPanel.rectTransform, "Title",
                "ВАКУУМНЫЙ СТЕКОЛЬНЫЙ КОМПЛЕКС · СЕКТОР 35", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(promptTitle.rectTransform, new Vector2(0.03f, 0.62f), new Vector2(0.97f, 0.91f));
            promptTitle.color = Cyan;
            Button open = DLWMarketUi.CreateButton(promptPanel.rectTransform, "Open", "ОТКРЫТЬ ПРОИЗВОДСТВО",
                new Color(0.02f, 0.11f, 0.16f, 1f), Cyan, Open, 17f);
            DLWMarketUi.SetAnchors(open.image.rectTransform, new Vector2(0.2f, 0.1f), new Vector2(0.8f, 0.53f));
            DLWObjectActionRuntime.Bind(prompt, open, uiRoot, station,
                "Вакуумный стекольный комплекс 35-А", "Плавка, вакуумная очистка и формование кварцестекла.");
            prompt.SetActive(false);

            Image overlay = DLWMarketUi.CreatePanel(uiRoot, "VacuumGlassWindow", Dark, Cyan);
            DLWMarketUi.Stretch(overlay.rectTransform, Vector2.zero, Vector2.zero);
            window = overlay.gameObject;
            DLWGameplayModalGuard.Attach(window);
            TMP_Text title = DLWMarketUi.CreateText(overlay.rectTransform, "Title",
                "ВАКУУМНЫЙ СТЕКОЛЬНЫЙ КОМПЛЕКС 35-А", 29f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.035f, 0.9f), new Vector2(0.79f, 0.965f));
            title.color = Pale;
            TMP_Text subtitle = DLWMarketUi.CreateText(overlay.rectTransform, "Subtitle",
                "ПЛАВКА · ВАКУУМНАЯ ОЧИСТКА · ФОРМОВАНИЕ КВАРЦЕСТЕКЛА", 15f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(subtitle.rectTransform, new Vector2(0.036f, 0.85f), new Vector2(0.82f, 0.9f));
            subtitle.color = Cyan;
            Button close = DLWMarketUi.CreateButton(overlay.rectTransform, "Close", "ЗАКРЫТЬ ×",
                new Color(0.16f, 0.045f, 0.045f, 1f), new Color(1f, 0.42f, 0.3f, 1f), Close, 17f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.83f, 0.905f), new Vector2(0.965f, 0.96f));

            stoneAmount = BuildCard(overlay.rectTransform, "Stone", "СТРОИТЕЛЬНЫЙ КАМЕНЬ",
                "DynastyLegacy/dlw_icon_construction_stone_v1", new Vector2(0.05f, 0.32f),
                new Vector2(0.27f, 0.78f), Gold);
            mineralAmount = BuildCard(overlay.rectTransform, "Mineral", "МИНЕРАЛЬНЫЙ КОНЦЕНТРАТ",
                "DynastyLegacy/dlw_icon_mineral_concentrate_v1", new Vector2(0.3f, 0.32f),
                new Vector2(0.52f, 0.78f), Cyan);
            TMP_Text arrow = DLWMarketUi.CreateText(overlay.rectTransform, "Arrow", "→", 68f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(arrow.rectTransform, new Vector2(0.535f, 0.47f), new Vector2(0.62f, 0.65f));
            arrow.color = Cyan;
            outputAmount = BuildCard(overlay.rectTransform, "Glass", "ВАКУУМНОЕ КВАРЦЕСТЕКЛО",
                "DynastyLegacy/dlw_icon_vacuum_quartz_glass_v1", new Vector2(0.65f, 0.32f),
                new Vector2(0.94f, 0.78f), Cyan);

            TMP_Text recipe = DLWMarketUi.CreateText(overlay.rectTransform, "Recipe",
                "ОДНА ПАРТИЯ: 60 КАМНЯ + 30 МИНЕРАЛЬНОГО КОНЦЕНТРАТА → 50 КВАРЦЕСТЕКЛА · ВРЕМЯ 01:00:00",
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
            DLWMarketUi.Stretch(progress.rectTransform, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            synchronization = DLWMarketUi.CreateText(overlay.rectTransform, "Synchronization", string.Empty,
                14f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(synchronization.rectTransform, new Vector2(0.05f, 0.055f), new Vector2(0.95f, 0.115f));
            synchronization.color = Gold;
            window.SetActive(false);
        }

        private static TMP_Text BuildCard(RectTransform parent, string id, string title, string iconPath,
            Vector2 min, Vector2 max, Color accent)
        {
            Image card = DLWMarketUi.CreatePanel(parent, id,
                new Color(0.012f, 0.048f, 0.065f, 1f), accent);
            DLWMarketUi.SetAnchors(card.rectTransform, min, max);
            Image icon = DLWMarketUi.CreateImage(card.rectTransform, "Icon", Color.white);
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(0.15f, 0.33f), new Vector2(0.85f, 0.9f));
            icon.sprite = global::DownloadedResources.Load<Sprite>(iconPath);
            icon.preserveAspect = true;
            TMP_Text caption = DLWMarketUi.CreateText(card.rectTransform, "Name", title, 14f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(caption.rectTransform, new Vector2(0.04f, 0.17f), new Vector2(0.96f, 0.33f));
            caption.color = accent;
            TMP_Text amount = DLWMarketUi.CreateText(card.rectTransform, "Amount", string.Empty,
                16f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(amount.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.17f));
            amount.color = Pale;
            return amount;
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
            Refresh();
        }

        private void Close()
        {
            if (player != null) player.SetMovementLocked(false);
            window.SetActive(false);
        }

        private void Refresh()
        {
            if (stoneAmount == null) return;
            if (!DLWOnlineVacuumGlassProductionRuntime.HasServerState)
            {
                stoneAmount.text = mineralAmount.text = outputAmount.text = "ОЖИДАНИЕ ДАННЫХ";
                processState.text = "СИНХРОНИЗАЦИЯ С ONLINE-МИРОМ";
                progress.fillAmount = 0f;
                synchronization.text = "СЕРВЕРНОЕ СОСТОЯНИЕ ПОКА НЕ ПОЛУЧЕНО";
                return;
            }
            int capacity = DLWOnlineVacuumGlassProductionRuntime.CapacityPerResource;
            stoneAmount.text = DLWOnlineVacuumGlassProductionRuntime.ConstructionStone.ToString("N0") +
                " / " + capacity.ToString("N0");
            mineralAmount.text = DLWOnlineVacuumGlassProductionRuntime.MineralConcentrate.ToString("N0") +
                " / " + capacity.ToString("N0");
            outputAmount.text = "ГОТОВО  " +
                DLWOnlineVacuumGlassProductionRuntime.VacuumQuartzGlassReady.ToString("N0") + " / " +
                DLWOnlineVacuumGlassProductionRuntime.OutputCapacity.ToString("N0");
            bool processing = !string.IsNullOrEmpty(DLWOnlineVacuumGlassProductionRuntime.ProcessingResourceId);
            if (processing)
            {
                int remaining = Mathf.Max(0, Mathf.CeilToInt((float)(
                    DLWOnlineVacuumGlassProductionRuntime.ProcessingEndsUnix -
                    DLWImperialWorldClock.UtcNowSeconds)));
                processState.text = "ФОРМОВАНИЕ КВАРЦЕСТЕКЛА · ОСТАЛОСЬ " +
                    string.Format("{0:00}:{1:00}:{2:00}", remaining / 3600, (remaining / 60) % 60, remaining % 60);
                progress.fillAmount = DLWOnlineVacuumGlassProductionRuntime.Progress01;
            }
            else
            {
                processState.text = "ОЖИДАНИЕ ПОЛНОГО КОМПЛЕКТА СЫРЬЯ";
                progress.fillAmount = 0f;
            }
            synchronization.text = "ONLINE · РЕВИЗИЯ " + DLWOnlineVacuumGlassProductionRuntime.Revision +
                " · ЗАВЕРШЕНО ПАРТИЙ: " + DLWOnlineVacuumGlassProductionRuntime.CompletedBatches +
                " · «СТЕКЛОВОЗ»: 35 → 11 → 3 → 11 → 35 · ХРАНЕНИЕ: СКЛАД СТРОЙМАТЕРИАЛОВ №3";
        }
    }
}
