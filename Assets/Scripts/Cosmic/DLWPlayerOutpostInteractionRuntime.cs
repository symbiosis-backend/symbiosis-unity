using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWPlayerOutpostSnapshot
    {
        internal string EntityId;
        internal RectTransform Root;
        internal string OwnerPublicPlayerId;
        internal string OwnerNickname;
        internal string OwnerDynastyName;
        internal string ConstructionProjectId;
        internal bool Commissioned;
    }

    internal static class DLWPlayerOutpostRegistry
    {
        private static readonly Dictionary<string, DLWPlayerOutpostSnapshot> Entries =
            new Dictionary<string, DLWPlayerOutpostSnapshot>(StringComparer.Ordinal);

        internal static void Register(string entityId, RectTransform root, string ownerPublicPlayerId,
            string ownerNickname, string ownerDynastyName, string constructionProjectId, bool commissioned)
        {
            if (string.IsNullOrWhiteSpace(entityId) || root == null)
                return;
            Entries[entityId] = new DLWPlayerOutpostSnapshot
            {
                EntityId = entityId,
                Root = root,
                OwnerPublicPlayerId = ownerPublicPlayerId ?? string.Empty,
                OwnerNickname = ownerNickname ?? string.Empty,
                OwnerDynastyName = ownerDynastyName ?? string.Empty,
                ConstructionProjectId = constructionProjectId ?? string.Empty,
                Commissioned = commissioned
            };
        }

        internal static void Unregister(string entityId)
        {
            if (!string.IsNullOrWhiteSpace(entityId))
                Entries.Remove(entityId);
        }

        internal static void Clear()
        {
            Entries.Clear();
        }

        internal static bool TryGet(string entityId, out DLWPlayerOutpostSnapshot snapshot)
        {
            if (!string.IsNullOrWhiteSpace(entityId) && Entries.TryGetValue(entityId, out snapshot) &&
                snapshot?.Root != null)
                return true;
            snapshot = null;
            return false;
        }

        internal static bool TryFindNearest(Vector2 position, float maximumDistance,
            out DLWPlayerOutpostSnapshot nearest)
        {
            nearest = null;
            float nearestDistance = maximumDistance;
            foreach (DLWPlayerOutpostSnapshot candidate in Entries.Values)
            {
                if (candidate?.Root == null || !candidate.Root.gameObject.activeInHierarchy)
                    continue;
                float distance = Vector2.Distance(position, candidate.Root.anchoredPosition);
                if (distance > nearestDistance)
                    continue;
                nearestDistance = distance;
                nearest = candidate;
            }
            return nearest != null;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWPlayerOutpostInteractionRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 900f;
        private const float DestroyConfirmationSeconds = 5f;

        private RectTransform safeArea;
        private RectTransform layer;
        private DLWPlayerCapsuleController capsule;
        private RectTransform capsuleRect;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private GameObject prompt;
        private TMP_Text promptTitle;
        private GameObject hangarWindow;
        private TMP_Text hangarTitle;
        private TMP_Text hangarOwner;
        private TMP_Text hangarStatus;
        private TMP_Text hangarBayLabel;
        private Button commissionButton;
        private Button destroyButton;
        private TMP_Text destroyButtonLabel;
        private DLWPlayerOutpostSnapshot nearbyOutpost;
        private string dockedEntityId = string.Empty;
        private Vector2 dockedPosition;
        private bool docked;
        private bool destroyPending;
        private bool commissionPending;
        private float destroyConfirmationUntil;
        private bool previousZoomEnabled;
        private bool previousTransitEnabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isBatchMode || FindAnyObjectByType<DLWPlayerOutpostInteractionRuntime>() != null)
                return;
            GameObject host = new GameObject("DLW_PlayerOutpostInteractionRuntime");
            PersistentObjectUtility.DontDestroyOnLoad(host);
            host.AddComponent<DLWPlayerOutpostInteractionRuntime>();
        }

        private void Awake()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            BeginSceneBinding(SceneManager.GetActiveScene());
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            RestoreControls(false);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            BeginSceneBinding(scene);
        }

        private void BeginSceneBinding(Scene scene)
        {
            StopAllCoroutines();
            RestoreControls(false);
            safeArea = null;
            layer = null;
            capsule = null;
            capsuleRect = null;
            zoom = null;
            transit = null;
            prompt = null;
            hangarWindow = null;
            nearbyOutpost = null;
            dockedEntityId = string.Empty;
            docked = false;
            destroyPending = false;
            commissionPending = false;
            StartCoroutine(BindWhenReady(scene.name));
        }

        private IEnumerator BindWhenReady(string targetScene)
        {
            for (int attempt = 0; attempt < 240; attempt++)
            {
                DLWPlayerCapsuleController[] capsules = FindObjectsByType<DLWPlayerCapsuleController>(
                    FindObjectsInactive.Exclude);
                for (int i = 0; i < capsules.Length; i++)
                {
                    if (capsules[i] != null && capsules[i].gameObject.scene.name == targetScene)
                    {
                        capsule = capsules[i];
                        break;
                    }
                }
                safeArea = FindSafeArea(targetScene);
                if (capsule != null && safeArea != null)
                    break;
                yield return null;
            }
            if (capsule == null || safeArea == null)
                yield break;

            capsuleRect = capsule.transform as RectTransform;
            RectTransform worldRoot = capsuleRect != null ? capsuleRect.parent as RectTransform : null;
            zoom = worldRoot != null ? worldRoot.GetComponent<DLWOrbitalZoomController>() : null;
            transit = worldRoot != null ? worldRoot.GetComponent<DLWOrbitalTransitSystem>() : null;
            BuildInterface();
        }

        private void Update()
        {
            if (prompt == null || hangarWindow == null || capsuleRect == null)
                return;

            if (DLWOnlineWorldRuntime.IsObservingContract)
            {
                nearbyOutpost = null;
                prompt.SetActive(false);
                return;
            }

            if (docked)
            {
                if (!DLWPlayerOutpostRegistry.TryGet(dockedEntityId, out _))
                    RestoreControls(true);
                if (!destroyPending && destroyConfirmationUntil > 0f && Time.unscaledTime > destroyConfirmationUntil)
                    ResetDestroyConfirmation();
                return;
            }

            nearbyOutpost = DLWPlayerOutpostRegistry.TryFindNearest(capsuleRect.anchoredPosition,
                InteractionDistance, out DLWPlayerOutpostSnapshot found) ? found : null;
            prompt.SetActive(nearbyOutpost != null);
            if (nearbyOutpost != null)
            {
                string owner = string.IsNullOrWhiteSpace(nearbyOutpost.OwnerNickname)
                    ? "ИГРОК" : nearbyOutpost.OwnerNickname.Trim();
                promptTitle.text = "ФОРПОСТ  ·  " + owner;
            }
        }

        private void BuildInterface()
        {
            layer = CreateRect(safeArea, "PlayerOutpostInteractionLayer");
            Stretch(layer);
            Canvas canvas = layer.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 320;
            layer.gameObject.AddComponent<GraphicRaycaster>();

            Image promptPanel = CreatePanel(layer, "OutpostApproachPrompt", new Color(0.008f, 0.04f, 0.05f, 0.97f),
                new Color(0.25f, 1f, 0.67f, 0.92f));
            prompt = promptPanel.gameObject;
            SetAnchors(promptPanel.rectTransform, new Vector2(0.34f, 0.72f), new Vector2(0.66f, 0.88f));
            promptTitle = CreateText(promptPanel.rectTransform, "Title", "ФОРПОСТ", 18f, FontStyles.Bold,
                TextAlignmentOptions.Center, new Color(0.52f, 1f, 0.76f, 1f));
            SetAnchors(promptTitle.rectTransform, new Vector2(0.05f, 0.58f), new Vector2(0.95f, 0.9f));
            Button enter = CreateButton(promptPanel.rectTransform, "EnterHangar", "ЗАЛЕТЕТЬ В АНГАР",
                new Color(0.035f, 0.27f, 0.17f, 1f), EnterHangar);
            SetAnchors(enter.image.rectTransform, new Vector2(0.14f, 0.1f), new Vector2(0.86f, 0.52f));
            DLWObjectActionRuntime.Bind(prompt, enter, layer, () => nearbyOutpost?.Root, "ФОРПОСТ",
                "Личный форпост с ангаром. Вход сохраняет текущие проверки расстояния и доступа.");
            prompt.SetActive(false);

            Image overlay = CreatePanel(layer, "OutpostHangarWindow", new Color(0.004f, 0.018f, 0.025f, 0.995f),
                new Color(0.2f, 0.86f, 1f, 0.95f));
            hangarWindow = overlay.gameObject;
            DLWGameplayModalGuard.Attach(hangarWindow);
            SetAnchors(overlay.rectTransform, new Vector2(0.025f, 0.035f), new Vector2(0.975f, 0.965f));
            hangarTitle = CreateText(overlay.rectTransform, "Title", "ВНУТРЕННИЙ АНГАР ФОРПОСТА", 30f,
                FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.82f, 0.95f, 1f, 1f));
            SetAnchors(hangarTitle.rectTransform, new Vector2(0.045f, 0.86f), new Vector2(0.72f, 0.95f));
            Button exit = CreateButton(overlay.rectTransform, "ExitHangar", "ПОКИНУТЬ ФОРПОСТ  ×",
                new Color(0.04f, 0.2f, 0.25f, 1f), ExitHangar);
            SetAnchors(exit.image.rectTransform, new Vector2(0.76f, 0.87f), new Vector2(0.95f, 0.95f));

            Image bay = CreatePanel(overlay.rectTransform, "HangarBay", new Color(0.018f, 0.055f, 0.065f, 0.98f),
                new Color(0.25f, 1f, 0.67f, 0.64f));
            SetAnchors(bay.rectTransform, new Vector2(0.05f, 0.24f), new Vector2(0.95f, 0.82f));
            hangarBayLabel = CreateText(bay.rectTransform, "BayLabel",
                "АНГАРНЫЙ ОТСЕК\n\nКОРАБЛЬ ПРИНЯТ ВО ВНУТРЕННИЙ ПЕРИМЕТР\nСИСТЕМЫ ФОРПОСТА РАБОТАЮТ В ШТАТНОМ РЕЖИМЕ",
                23f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.56f, 0.9f, 0.92f, 1f));
            SetAnchors(hangarBayLabel.rectTransform, new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.75f));
            hangarOwner = CreateText(bay.rectTransform, "Owner", string.Empty, 18f, FontStyles.Normal,
                TextAlignmentOptions.Center, new Color(0.68f, 0.82f, 0.84f, 1f));
            SetAnchors(hangarOwner.rectTransform, new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.3f));

            hangarStatus = CreateText(overlay.rectTransform, "Status", string.Empty, 17f, FontStyles.Bold,
                TextAlignmentOptions.Left, new Color(1f, 0.68f, 0.28f, 1f));
            SetAnchors(hangarStatus.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.52f, 0.2f));
            commissionButton = CreateButton(overlay.rectTransform, "CommissionOutpost", "ПРИНЯТЬ",
                new Color(0.035f, 0.27f, 0.17f, 1f), RequestCommission);
            SetAnchors(commissionButton.image.rectTransform, new Vector2(0.54f, 0.085f), new Vector2(0.73f, 0.19f));
            destroyButton = CreateButton(overlay.rectTransform, "DestroyOutpost", "УНИЧТОЖИТЬ ФОРПОСТ",
                new Color(0.34f, 0.055f, 0.035f, 1f), RequestDestruction);
            destroyButtonLabel = destroyButton.GetComponentInChildren<TMP_Text>(true);
            SetAnchors(destroyButton.image.rectTransform, new Vector2(0.75f, 0.085f), new Vector2(0.95f, 0.19f));
            hangarWindow.SetActive(false);
        }

        private void EnterHangar()
        {
            if (docked || nearbyOutpost?.Root == null || capsule == null || capsuleRect == null)
                return;
            if (Vector2.Distance(capsuleRect.anchoredPosition, nearbyOutpost.Root.anchoredPosition) > InteractionDistance)
                return;

            docked = true;
            DLWWorldAudioRuntime.PlayAirlock();
            dockedEntityId = nearbyOutpost.EntityId;
            dockedPosition = nearbyOutpost.Root.anchoredPosition;
            previousZoomEnabled = zoom != null && zoom.enabled;
            previousTransitEnabled = transit != null && transit.enabled;
            capsule.HoldPosition();
            capsule.SetMovementLocked(true);
            capsule.SetInitialSpawnPosition(dockedPosition);
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
            capsuleRect.gameObject.SetActive(false);

            string owner = string.IsNullOrWhiteSpace(nearbyOutpost.OwnerNickname)
                ? "ИГРОК" : nearbyOutpost.OwnerNickname.Trim();
            string dynasty = string.IsNullOrWhiteSpace(nearbyOutpost.OwnerDynastyName)
                ? string.Empty : "  ·  " + nearbyOutpost.OwnerDynastyName.Trim();
            hangarOwner.text = "ВЛАДЕЛЕЦ: " + owner + dynasty;
            bool isOwner = IsCurrentPlayerOwner(nearbyOutpost);
            bool requiresCommission = RequiresCommission(nearbyOutpost);
            hangarBayLabel.text = requiresCommission
                ? "АНГАРНЫЙ ОТСЕК\n\nКОРПУС СОБРАН И ОЖИДАЕТ ТЕХНИЧЕСКОЙ ПРИЁМКИ\nПРОЕКТ: " + nearbyOutpost.ConstructionProjectId
                : "АНГАРНЫЙ ОТСЕК\n\nКОРАБЛЬ ПРИНЯТ ВО ВНУТРЕННИЙ ПЕРИМЕТР\nСИСТЕМЫ ФОРПОСТА РАБОТАЮТ В ШТАТНОМ РЕЖИМЕ";
            commissionButton.gameObject.SetActive(isOwner && requiresCommission);
            commissionButton.interactable = isOwner && requiresCommission;
            destroyButton.gameObject.SetActive(isOwner);
            hangarStatus.text = isOwner && requiresCommission
                ? "Для ввода в эксплуатацию сервер проверит проект, корпус и навык пусконаладки."
                : isOwner ? "Уничтожение необратимо и требует повторного подтверждения."
                : "УПРАВЛЕНИЕ УНИЧТОЖЕНИЕМ ДОСТУПНО ТОЛЬКО ВЛАДЕЛЬЦУ";
            ResetDestroyConfirmation(false);
            prompt.SetActive(false);
            hangarWindow.SetActive(true);
            hangarWindow.transform.SetAsLastSibling();
        }

        private void ExitHangar()
        {
            if (!destroyPending && !commissionPending)
            {
                if (docked) DLWWorldAudioRuntime.PlayAirlock();
                RestoreControls(true);
            }
        }

        private void RestoreControls(bool placeOutside)
        {
            if (!docked && capsuleRect == null)
                return;
            if (capsuleRect != null)
            {
                capsuleRect.gameObject.SetActive(true);
                if (placeOutside && capsule != null)
                    capsule.SetInitialSpawnPosition(dockedPosition + new Vector2(0f, -980f));
            }
            if (capsule != null)
            {
                capsule.HoldPosition();
                capsule.SetMovementLocked(false);
            }
            if (zoom != null) zoom.enabled = previousZoomEnabled;
            if (transit != null) transit.enabled = previousTransitEnabled;
            docked = false;
            dockedEntityId = string.Empty;
            destroyPending = false;
            commissionPending = false;
            destroyConfirmationUntil = 0f;
            hangarWindow?.SetActive(false);
        }

        private void RequestDestruction()
        {
            if (!docked || destroyPending || commissionPending || string.IsNullOrWhiteSpace(dockedEntityId))
                return;
            if (!DLWPlayerOutpostRegistry.TryGet(dockedEntityId, out DLWPlayerOutpostSnapshot outpost) ||
                !IsCurrentPlayerOwner(outpost))
            {
                hangarStatus.text = "ОТКАЗ: УНИЧТОЖИТЬ ФОРПОСТ МОЖЕТ ТОЛЬКО ВЛАДЕЛЕЦ";
                return;
            }
            if (Time.unscaledTime > destroyConfirmationUntil)
            {
                destroyConfirmationUntil = Time.unscaledTime + DestroyConfirmationSeconds;
                destroyButtonLabel.text = "ПОДТВЕРДИТЬ УНИЧТОЖЕНИЕ";
                hangarStatus.text = "ЗАЩИТА ОТ ОШИБКИ: НАЖМИТЕ ЕЩЁ РАЗ В ТЕЧЕНИЕ 5 СЕКУНД";
                return;
            }

            destroyPending = true;
            destroyButton.interactable = false;
            destroyButtonLabel.text = "УНИЧТОЖЕНИЕ...";
            hangarStatus.text = "СЕРВЕР УДАЛЯЕТ ФОРПОСТ ИЗ ОБЩЕГО МИРА...";
            if (!DLWOnlineWorldRuntime.TryDestroyPlayerOutpost(dockedEntityId, FinishDestruction))
                FinishDestruction(false, "request-not-started");
        }

        private void RequestCommission()
        {
            if (!docked || destroyPending || commissionPending || string.IsNullOrWhiteSpace(dockedEntityId))
                return;
            if (!DLWPlayerOutpostRegistry.TryGet(dockedEntityId, out DLWPlayerOutpostSnapshot outpost) ||
                !IsCurrentPlayerOwner(outpost) || !RequiresCommission(outpost))
            {
                hangarStatus.text = "ПРИЁМКА НЕДОСТУПНА ДЛЯ ЭТОГО АВАНПОСТА";
                return;
            }

            commissionPending = true;
            commissionButton.interactable = false;
            hangarStatus.text = "СЕРВЕР ПРОВЕРЯЕТ ПРОЕКТ И СОСТОЯНИЕ КОРПУСА…";
            StartCoroutine(DLWProfessionConstructionService.Commission(dockedEntityId, FinishCommission));
        }

        private void FinishCommission(DLWProfessionConstructionService.MutationResponse response)
        {
            if (this == null) return;
            commissionPending = false;
            if (response != null && response.success)
            {
                if (DLWPlayerOutpostRegistry.TryGet(dockedEntityId, out DLWPlayerOutpostSnapshot outpost))
                    outpost.Commissioned = true;
                commissionButton.gameObject.SetActive(false);
                hangarBayLabel.text = "АНГАРНЫЙ ОТСЕК\n\nАВАНПОСТ ПРИНЯТ И ВВЕДЁН В ЭКСПЛУАТАЦИЮ\nСИСТЕМЫ РАБОТАЮТ В ШТАТНОМ РЕЖИМЕ";
                hangarStatus.text = "ПРИЁМКА ЗАВЕРШЕНА И ПОДТВЕРЖДЕНА СЕРВЕРОМ";
                return;
            }
            commissionButton.interactable = true;
            hangarStatus.text = ResolveCommissionError(response?.error);
        }

        private void FinishDestruction(bool accepted, string error)
        {
            if (this == null)
                return;
            destroyPending = false;
            if (accepted)
            {
                RestoreControls(true);
                return;
            }
            destroyButton.interactable = true;
            ResetDestroyConfirmation(false);
            hangarStatus.text = ResolveDestroyError(error);
        }

        private void ResetDestroyConfirmation(bool resetStatus = true)
        {
            destroyConfirmationUntil = 0f;
            if (destroyButtonLabel != null)
                destroyButtonLabel.text = "УНИЧТОЖИТЬ ФОРПОСТ";
            if (destroyButton != null)
                destroyButton.interactable = !destroyPending && !commissionPending;
            if (resetStatus && hangarStatus != null)
                hangarStatus.text = "Уничтожение необратимо и требует повторного подтверждения.";
        }

        private static bool IsCurrentPlayerOwner(DLWPlayerOutpostSnapshot outpost)
        {
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            return outpost != null && profile != null && !string.IsNullOrWhiteSpace(profile.PublicPlayerId) &&
                string.Equals(profile.PublicPlayerId.Trim(), outpost.OwnerPublicPlayerId?.Trim(),
                    StringComparison.OrdinalIgnoreCase);
        }

        private static bool RequiresCommission(DLWPlayerOutpostSnapshot outpost) => outpost != null &&
            !outpost.Commissioned && !string.IsNullOrWhiteSpace(outpost.ConstructionProjectId);

        private static string ResolveCommissionError(string error)
        {
            switch (string.IsNullOrWhiteSpace(error) ? string.Empty : error.Trim())
            {
                case "construction-object-damaged": return "ПРИЁМКА НЕВОЗМОЖНА: КОРПУС ПОВРЕЖДЁН";
                case "construction-object-out-of-range": return "СЕРВЕР НЕ ПОДТВЕРДИЛ ПРИБЛИЖЕНИЕ К АВАНПОСТУ";
                case "construction-object-already-commissioned": return "АВАНПОСТ УЖЕ ВВЕДЁН В ЭКСПЛУАТАЦИЮ";
                case "construction-project-not-assembled": return "ПРОЕКТ ЕЩЁ НЕ ДОСТИГ ЭТАПА СБОРКИ";
                case "construction-project-not-owned": return "ПРОЕКТ НЕ ПРИНАДЛЕЖИТ ТЕКУЩЕМУ ИГРОКУ";
                case "skill-locked": return "НЕ ОТКРЫТ НАВЫК ПУСКОНАЛАДКИ";
                case "connection-error": return "ОШИБКА: НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ";
                default: return "ПРИЁМКА ОТКЛОНЕНА: " +
                    (string.IsNullOrWhiteSpace(error) ? "НЕИЗВЕСТНАЯ ОШИБКА" : error);
            }
        }

        private static string ResolveDestroyError(string error)
        {
            switch (string.IsNullOrWhiteSpace(error) ? string.Empty : error.Trim())
            {
                case "Only the owner can destroy this outpost":
                    return "ОТКАЗ: УНИЧТОЖИТЬ ФОРПОСТ МОЖЕТ ТОЛЬКО ВЛАДЕЛЕЦ";
                case "Outpost not found":
                    return "ФОРПОСТ УЖЕ ОТСУТСТВУЕТ В ОБЩЕМ МИРЕ";
                case "Enter this outpost hangar first":
                    return "ОТКАЗ: СЕРВЕР НЕ ПОДТВЕРДИЛ ВХОД КОРАБЛЯ В АНГАР";
                case "Invalid session":
                    return "ОТКАЗ: СЕССИЯ ИГРОКА НЕ АВТОРИЗОВАНА";
                case "connection-error":
                    return "ОШИБКА: НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ";
                case "request-not-started":
                    return "ОШИБКА: ОНЛАЙН-МИР ЕЩЁ НЕ СИНХРОНИЗИРОВАН";
                default:
                    return "УНИЧТОЖЕНИЕ ОТКЛОНЕНО: " +
                        (string.IsNullOrWhiteSpace(error) ? "НЕИЗВЕСТНАЯ ОШИБКА" : error);
            }
        }

        private static RectTransform FindSafeArea(string sceneName)
        {
            RectTransform[] rects = FindObjectsByType<RectTransform>(FindObjectsInactive.Include);
            for (int i = 0; i < rects.Length; i++)
            {
                if (rects[i] != null && rects[i].name == "SafeArea" && rects[i].gameObject.scene.name == sceneName)
                    return rects[i];
            }
            return null;
        }

        private static Image CreatePanel(Transform parent, string name, Color fill, Color outlineColor)
        {
            Image image = CreateImage(parent, name, fill);
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(2f, -2f);
            DLWPhoneHudStyle.LegacyPanel(image); return image;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            root.transform.SetParent(parent, false);
            Image image = root.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            TextMeshProUGUI text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            MainLobbyButtonStyle.ApplyFont(text);
            text.rectTransform.SetParent(parent, false);
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color color,
            UnityEngine.Events.UnityAction action)
        {
            Image image = CreateImage(parent, name, color);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            TMP_Text text = CreateText(image.rectTransform, "Label", label, 18f, FontStyles.Bold,
                TextAlignmentOptions.Center, Color.white);
            Stretch(text.rectTransform);
            button.onClick.AddListener(action);
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetAnchors(RectTransform rect, Vector2 minimum, Vector2 maximum)
        {
            rect.anchorMin = minimum;
            rect.anchorMax = maximum;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
