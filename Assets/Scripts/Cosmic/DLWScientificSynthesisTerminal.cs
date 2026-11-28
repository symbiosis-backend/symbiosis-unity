using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWScientificSynthesisTerminal : MonoBehaviour
    {
        private const float InteractionDistance = 920f;
        private static readonly Color Cyan = new Color(0.24f, 0.9f, 1f, 1f);
        private static readonly Color Green = new Color(0.38f, 0.94f, 0.72f, 1f);
        private static readonly Color Gold = new Color(0.96f, 0.72f, 0.28f, 1f);
        private static readonly Color Pale = new Color(0.92f, 0.96f, 0.98f, 1f);
        private static readonly Color Dark = new Color(0.006f, 0.022f, 0.038f, 0.995f);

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

        internal static void Create(RectTransform uiRoot, RectTransform laboratory)
        {
            if (uiRoot == null || laboratory == null)
                return;
            GameObject host = new GameObject("ScientificSynthesisTerminal");
            host.transform.SetParent(uiRoot, false);
            DLWScientificSynthesisTerminal terminal = host.AddComponent<DLWScientificSynthesisTerminal>();
            terminal.station = laboratory;
            terminal.Build(uiRoot);
        }

        private void OnEnable() => DLWOnlineAcademySynthesisStorageRuntime.Changed += Refresh;

        private void OnDisable()
        {
            DLWOnlineAcademySynthesisStorageRuntime.Changed -= Refresh;
            if (window != null && window.activeSelf)
                player?.SetMovementLocked(false);
        }

        private void Update()
        {
            if (player == null)
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                if (canvas != null)
                    player = canvas.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            }
            RectTransform capsule = player != null ? player.transform as RectTransform : null;
            bool near = capsule != null && station != null &&
                Vector2.Distance(capsule.anchoredPosition, station.anchoredPosition) <= InteractionDistance;
            if (prompt != null)
                prompt.SetActive(near && (window == null || !window.activeSelf));
            if (window != null && window.activeSelf && Time.unscaledTime >= nextRefreshAt)
            {
                nextRefreshAt = Time.unscaledTime + 0.25f;
                Refresh();
            }
            if (window != null && window.activeSelf && Input.GetKeyDown(KeyCode.Escape))
                Close();
        }

        private void Build(RectTransform uiRoot)
        {
            Image promptPanel = DLWMarketUi.CreatePanel(uiRoot, "SynthesisLaboratoryPrompt", Dark, Green);
            DLWMarketUi.SetAnchors(promptPanel.rectTransform, new Vector2(0.29f, 0.055f), new Vector2(0.71f, 0.205f));
            prompt = promptPanel.gameObject;
            TMP_Text promptTitle = DLWMarketUi.CreateText(promptPanel.rectTransform, "Title",
                "ЛАБОРАТОРИЯ НАУЧНОГО СИНТЕЗА · СЕКТОР 8", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(promptTitle.rectTransform, new Vector2(0.03f, 0.62f), new Vector2(0.97f, 0.91f));
            promptTitle.color = Green;
            Button open = DLWMarketUi.CreateButton(promptPanel.rectTransform, "Open",
                "ОТКРЫТЬ СИНТЕЗАТОР", new Color(0.025f, 0.15f, 0.13f, 1f), Green, Open, 17f);
            DLWMarketUi.SetAnchors(open.image.rectTransform, new Vector2(0.2f, 0.1f), new Vector2(0.8f, 0.53f));
            DLWObjectActionRuntime.Bind(prompt, open, uiRoot, station,
                "Лаборатория научного синтеза", "Производство дронового нитридного композита.");
            prompt.SetActive(false);

            Image overlay = DLWMarketUi.CreatePanel(uiRoot, "ScientificSynthesisWindow", Dark, Green);
            DLWMarketUi.Stretch(overlay.rectTransform, Vector2.zero, Vector2.zero);
            window = overlay.gameObject;
            DLWGameplayModalGuard.Attach(window);
            TMP_Text title = DLWMarketUi.CreateText(overlay.rectTransform, "Title",
                "ИМПЕРСКАЯ ЛАБОРАТОРИЯ НАУЧНОГО СИНТЕЗА", 29f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.035f, 0.9f), new Vector2(0.79f, 0.965f));
            title.color = Pale;
            TMP_Text subtitle = DLWMarketUi.CreateText(overlay.rectTransform, "Subtitle",
                "СЕКТОР 8 · АВТОМАТИЧЕСКОЕ ПРОИЗВОДСТВО ДРОНОВОГО НИТРИДНОГО КОМПОЗИТА", 15f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(subtitle.rectTransform, new Vector2(0.036f, 0.85f), new Vector2(0.82f, 0.9f));
            subtitle.color = Green;
            Button close = DLWMarketUi.CreateButton(overlay.rectTransform, "Close", "ЗАКРЫТЬ ×",
                new Color(0.16f, 0.045f, 0.045f, 1f), new Color(1f, 0.42f, 0.3f, 1f), Close, 17f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.83f, 0.905f), new Vector2(0.965f, 0.96f));

            BuildInputCard(overlay.rectTransform, 0, "АММИАЧНЫЙ ВОДОРОД", "DynastyLegacy/dlw_icon_ammonia_refrigerant_manual_v31",
                new Vector2(0.035f, 0.32f), new Vector2(0.19f, 0.78f), Cyan);
            BuildInputCard(overlay.rectTransform, 1, "МЕТАЛЛИЧЕСКИЙ КОНЦЕНТРАТ", "DynastyLegacy/dlw_icon_metal_concentrate_v1",
                new Vector2(0.205f, 0.32f), new Vector2(0.36f, 0.78f), Gold);
            BuildInputCard(overlay.rectTransform, 2, "МИНЕРАЛЬНЫЙ КОНЦЕНТРАТ", "DynastyLegacy/dlw_icon_mineral_concentrate_v1",
                new Vector2(0.375f, 0.32f), new Vector2(0.53f, 0.78f), Cyan);

            TMP_Text arrow = DLWMarketUi.CreateText(overlay.rectTransform, "Arrow", "→", 68f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(arrow.rectTransform, new Vector2(0.545f, 0.47f), new Vector2(0.63f, 0.65f));
            arrow.color = Green;
            Image outputCard = DLWMarketUi.CreatePanel(overlay.rectTransform, "CompositeOutput",
                new Color(0.012f, 0.06f, 0.065f, 1f), Green);
            DLWMarketUi.SetAnchors(outputCard.rectTransform, new Vector2(0.65f, 0.32f), new Vector2(0.94f, 0.78f));
            Image outputIcon = DLWMarketUi.CreateImage(outputCard.rectTransform, "Icon", Color.white);
            DLWMarketUi.SetAnchors(outputIcon.rectTransform, new Vector2(0.16f, 0.31f), new Vector2(0.84f, 0.9f));
            outputIcon.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_drone_nitride_composite_v1");
            outputIcon.preserveAspect = true;
            TMP_Text outputName = DLWMarketUi.CreateText(outputCard.rectTransform, "Name",
                "ДРОНОВЫЙ НИТРИДНЫЙ КОМПОЗИТ", 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(outputName.rectTransform, new Vector2(0.04f, 0.17f), new Vector2(0.96f, 0.31f));
            outputName.color = Green;
            outputAmount = DLWMarketUi.CreateText(outputCard.rectTransform, "Amount", string.Empty,
                18f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(outputAmount.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.17f));
            outputAmount.color = Pale;

            TMP_Text recipe = DLWMarketUi.CreateText(overlay.rectTransform, "Recipe",
                "ОДНА ПАРТИЯ: 200 NH₃-H + 80 МЕТАЛЛА + 120 МИНЕРАЛОВ → 50 КОМПОЗИТА · ВРЕМЯ 02:00:00",
                17f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(recipe.rectTransform, new Vector2(0.05f, 0.235f), new Vector2(0.95f, 0.3f));
            recipe.color = Pale;
            processState = DLWMarketUi.CreateText(overlay.rectTransform, "State", string.Empty,
                18f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(processState.rectTransform, new Vector2(0.05f, 0.165f), new Vector2(0.77f, 0.225f));
            processState.color = Green;
            Image track = DLWMarketUi.CreatePanel(overlay.rectTransform, "ProgressTrack",
                new Color(0.018f, 0.045f, 0.055f, 1f), new Color(0.35f, 0.55f, 0.62f, 0.7f));
            DLWMarketUi.SetAnchors(track.rectTransform, new Vector2(0.05f, 0.13f), new Vector2(0.77f, 0.153f));
            progress = DLWMarketUi.CreateImage(track.rectTransform, "Progress", Green);
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Horizontal;
            progress.fillOrigin = (int)Image.OriginHorizontal.Left;
            DLWMarketUi.Stretch(progress.rectTransform, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            Button automatic = DLWMarketUi.CreateButton(overlay.rectTransform, "Automatic",
                "АВТОМАТИЧЕСКИЙ РЕЖИМ", new Color(0.025f, 0.15f, 0.13f, 1f), Green, () => { }, 16f);
            DLWMarketUi.SetAnchors(automatic.image.rectTransform, new Vector2(0.79f, 0.13f), new Vector2(0.95f, 0.22f));
            automatic.interactable = false;
            synchronization = DLWMarketUi.CreateText(overlay.rectTransform, "Synchronization", string.Empty,
                14f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(synchronization.rectTransform, new Vector2(0.05f, 0.055f), new Vector2(0.95f, 0.115f));
            synchronization.color = Cyan;
            window.SetActive(false);
        }

        private void BuildInputCard(RectTransform parent, int index, string name, string iconPath,
            Vector2 min, Vector2 max, Color accent)
        {
            Image card = DLWMarketUi.CreatePanel(parent, "Input_" + index,
                new Color(0.012f, 0.048f, 0.06f, 1f), accent);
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
                Vector2.Distance(capsule.anchoredPosition, station.anchoredPosition) > InteractionDistance)
                return;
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
            if (inputAmounts[0] == null || outputAmount == null)
                return;
            if (!DLWOnlineAcademySynthesisStorageRuntime.HasServerState)
            {
                for (int i = 0; i < inputAmounts.Length; i++) inputAmounts[i].text = "ОЖИДАНИЕ ДАННЫХ";
                outputAmount.text = "ОЖИДАНИЕ ДАННЫХ";
                processState.text = "СИНХРОНИЗАЦИЯ С ONLINE-МИРОМ";
                progress.fillAmount = 0f;
                synchronization.text = "СЕРВЕРНОЕ СОСТОЯНИЕ ПОКА НЕ ПОЛУЧЕНО";
                return;
            }
            int capacity = DLWOnlineAcademySynthesisStorageRuntime.CapacityPerResource;
            inputAmounts[0].text = DLWOnlineAcademySynthesisStorageRuntime.AmmoniaRefrigerant.ToString("N0") +
                " / " + capacity.ToString("N0");
            inputAmounts[1].text = DLWOnlineAcademySynthesisStorageRuntime.MetalConcentrate.ToString("N0") +
                " / " + capacity.ToString("N0");
            inputAmounts[2].text = DLWOnlineAcademySynthesisStorageRuntime.MineralConcentrate.ToString("N0") +
                " / " + capacity.ToString("N0");
            outputAmount.text = "НА СКЛАДЕ  " +
                DLWOnlineAcademySynthesisStorageRuntime.DroneNitrideComposite.ToString("N0") + " / " +
                DLWOnlineAcademySynthesisStorageRuntime.OutputCapacity.ToString("N0");
            bool processing = !string.IsNullOrEmpty(DLWOnlineAcademySynthesisStorageRuntime.ProcessingResourceId);
            if (processing)
            {
                int remaining = Mathf.Max(0, Mathf.CeilToInt((float)(
                    DLWOnlineAcademySynthesisStorageRuntime.ProcessingEndsUnix -
                    DLWImperialWorldClock.UtcNowSeconds)));
                processState.text = "СИНТЕЗ ДРОНОВОГО КОМПОЗИТА · ОСТАЛОСЬ " +
                    string.Format("{0:00}:{1:00}:{2:00}", remaining / 3600, (remaining / 60) % 60, remaining % 60);
                progress.fillAmount = DLWOnlineAcademySynthesisStorageRuntime.Progress01;
            }
            else
            {
                bool full = DLWOnlineAcademySynthesisStorageRuntime.DroneNitrideComposite >=
                    DLWOnlineAcademySynthesisStorageRuntime.OutputCapacity;
                processState.text = full ? "СКЛАД ГОТОВОГО КОМПОЗИТА ЗАПОЛНЕН" : "ОЖИДАНИЕ ПОЛНОГО КОМПЛЕКТА СЫРЬЯ";
                progress.fillAmount = full ? 1f : 0f;
            }
            synchronization.text = "ONLINE · РЕВИЗИЯ " + DLWOnlineAcademySynthesisStorageRuntime.Revision +
                " · ЗАВЕРШЕНО ПАРТИЙ: " + DLWOnlineAcademySynthesisStorageRuntime.CompletedBatches +
                " · СЫРЬЁ ДОСТАВЛЯЕТ ТРАНСПОРТ «СИНТЕЗ» ПО МАРШРУТУ 8 → 37 → 13/30 → 3 → 13/30 → 37 → 8";
        }
    }
}
