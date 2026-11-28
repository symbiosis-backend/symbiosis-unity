using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal readonly struct DLWImperialTeleportNode
    {
        internal readonly string EntryId;
        internal readonly string SceneName;
        internal readonly string Title;

        internal DLWImperialTeleportNode(string entryId, string sceneName, string title)
        {
            EntryId = entryId;
            SceneName = sceneName;
            Title = title;
        }
    }

    internal static class DLWImperialTeleportNetwork
    {
        private const string ArrivalEntryKey = "DynastyLegacy.ImperialTeleport.ArrivalEntry";
        private const string PlatformResourcePath = "DynastyLegacy/dlw_imperial_teleport_platform_v1";

        private static readonly DLWImperialTeleportNode[] Nodes =
        {
            new DLWImperialTeleportNode("1", DynastyDistrictCatalog.ImperialPalaceScene, "ИМПЕРСКАЯ ЦИТАДЕЛЬ"),
            new DLWImperialTeleportNode(DynastyOrbitCatalog.LeftGuardEntryId, DynastyDistrictCatalog.GateGuardScene, DynastyOrbitCatalog.LeftGuardDisplayName),
            new DLWImperialTeleportNode(DynastyOrbitCatalog.RightGuardEntryId, DynastyDistrictCatalog.GateGuardScene, DynastyOrbitCatalog.RightGuardDisplayName),
            new DLWImperialTeleportNode(DynastyOrbitCatalog.MainGateEntryId, DynastyDistrictCatalog.GateScene, DynastyOrbitCatalog.MainGateDisplayName),
            new DLWImperialTeleportNode(DynastyOrbitCatalog.NorthGateEntryId, DynastyDistrictCatalog.GateScene, DynastyOrbitCatalog.NorthGateDisplayName)
        };

        internal static void Create(RectTransform worldRoot, RectTransform safeAreaRoot, string currentEntryId,
            Vector2 platformPosition, float platformSize = 1120f)
        {
            if (worldRoot == null || safeAreaRoot == null || !TryGetNode(currentEntryId, out _))
                return;
            if (worldRoot.Find("ImperialTeleportPlatform") != null)
                return;

            Sprite sprite = global::DownloadedResources.Load<Sprite>(PlatformResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Imperial teleport platform is missing: " + PlatformResourcePath);
                return;
            }

            DLWPlayerCapsuleController capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (capsule == null)
            {
                Debug.LogError("[DynastyLegacy] Imperial teleport requires a player capsule in " + SceneManager.GetActiveScene().name);
                return;
            }

            RectTransform platform = new GameObject("ImperialTeleportPlatform", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            platform.SetParent(worldRoot, false);
            platform.anchorMin = platform.anchorMax = new Vector2(0.5f, 0.5f);
            platform.pivot = new Vector2(0.5f, 0.5f);
            platform.anchoredPosition = platformPosition;
            float size = Mathf.Max(720f, platformSize);
            platform.sizeDelta = new Vector2(size, size);

            Image body = platform.GetComponent<Image>();
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            DLWImperialTeleportV13Art.Apply(platform, body, capsule.transform as RectTransform);

            RectTransform capsuleRect = capsule.transform as RectTransform;
            if (capsuleRect != null)
                platform.SetSiblingIndex(Mathf.Max(1, capsuleRect.GetSiblingIndex()));

            TMP_Text worldLabel = CreateText(platform, "PlatformLabel", "ИМПЕРСКАЯ ТЕЛЕПОРТ-СЕТЬ  ·  " + currentEntryId,
                15f, FontStyles.Bold, TextAlignmentOptions.Center);
            worldLabel.rectTransform.anchorMin = worldLabel.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            worldLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            worldLabel.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            worldLabel.rectTransform.sizeDelta = new Vector2(720f, 42f);
            worldLabel.color = new Color(0.38f, 0.9f, 1f, 0.9f);

            DLWImperialTeleportController controller = platform.gameObject.AddComponent<DLWImperialTeleportController>();
            controller.Configure(platform, safeAreaRoot, capsule, currentEntryId, Nodes);

            if (string.Equals(PlayerPrefs.GetString(ArrivalEntryKey, string.Empty), currentEntryId,
                StringComparison.Ordinal))
            {
                PlayerPrefs.DeleteKey(ArrivalEntryKey);
                PlayerPrefs.Save();
                capsule.SetInitialSpawnPosition(platformPosition + new Vector2(0f, -125f));
                controller.DelayPrompt(0.65f);
            }
        }

        internal static void Travel(DLWImperialTeleportNode destination)
        {
            if (string.IsNullOrWhiteSpace(destination.SceneName) ||
                !Application.CanStreamedLevelBeLoaded(destination.SceneName))
            {
                Debug.LogError("[DynastyLegacy] Teleport destination is missing from Build Settings: " + destination.SceneName);
                return;
            }

            DLWTransitArrivalMemory.Clear();
            PlayerPrefs.SetString(DynastyOrbitCatalog.SelectedEntryNodeKey, destination.EntryId);
            PlayerPrefs.SetString(ArrivalEntryKey, destination.EntryId);
            PlayerPrefs.Save();
            SceneManager.LoadScene(destination.SceneName);
        }

        internal static void PrepareServerArrival(string destinationEntryId)
        {
            if (!TryGetNode(destinationEntryId, out _))
                return;
            DLWTransitArrivalMemory.Clear();
            PlayerPrefs.SetString(DynastyOrbitCatalog.SelectedEntryNodeKey, destinationEntryId);
            PlayerPrefs.SetString(ArrivalEntryKey, destinationEntryId);
            PlayerPrefs.Save();
        }

        private static bool TryGetNode(string entryId, out DLWImperialTeleportNode node)
        {
            for (int i = 0; i < Nodes.Length; i++)
            {
                if (!string.Equals(Nodes[i].EntryId, entryId, StringComparison.Ordinal))
                    continue;
                node = Nodes[i];
                return true;
            }
            node = default;
            return false;
        }

        internal static TMP_Text CreateText(Transform parent, string name, string value, float size,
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
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            return text;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWImperialTeleportController : MonoBehaviour
    {
        private const float ActivationRadius = 470f;
        private RectTransform platform;
        private RectTransform capsule;
        private GameObject panel;
        private GameObject approachPrompt;
        private string currentEntryId;
        private float promptDelay;
        private bool travelling;
        private bool menuOpen;

        internal void Configure(RectTransform platformRoot, RectTransform safeAreaRoot,
            DLWPlayerCapsuleController capsuleController, string entryId,
            IReadOnlyList<DLWImperialTeleportNode> nodes)
        {
            platform = platformRoot;
            capsule = capsuleController.transform as RectTransform;
            currentEntryId = entryId;
            panel = BuildPanel(safeAreaRoot, nodes);
            approachPrompt = BuildApproachPrompt(platformRoot);
            DLWObjectActionRuntime.Bind(approachPrompt, approachPrompt.GetComponent<Button>(), safeAreaRoot,
                platformRoot, "ИМПЕРСКАЯ ТЕЛЕПОРТ-СЕТЬ", "Выберите доступную площадку назначения в меню телепорта.");
            panel.SetActive(false);
            approachPrompt.SetActive(false);
        }

        internal void DelayPrompt(float seconds)
        {
            promptDelay = Mathf.Max(promptDelay, seconds);
        }

        private void Update()
        {
            if (platform == null || capsule == null || panel == null || approachPrompt == null)
                return;

            if (DLWOnlineWorldRuntime.IsObservingContract)
            {
                menuOpen = false;
                panel.SetActive(false);
                approachPrompt.SetActive(false);
                return;
            }

            if (promptDelay > 0f)
                promptDelay -= Time.unscaledDeltaTime;
            bool nearby = promptDelay <= 0f &&
                (capsule.anchoredPosition - platform.anchoredPosition).sqrMagnitude <= ActivationRadius * ActivationRadius;
            if (!nearby || travelling)
            {
                menuOpen = false;
                panel.SetActive(false);
                approachPrompt.SetActive(false);
                return;
            }

            panel.SetActive(menuOpen);
            approachPrompt.SetActive(!menuOpen);
        }

        private GameObject BuildApproachPrompt(RectTransform platformRoot)
        {
            Image image = CreateImage(platformRoot, "ImperialTeleportApproach",
                new Color(0.025f, 0.105f, 0.145f, 0.97f));
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            image.rectTransform.anchoredPosition = new Vector2(0f, -285f);
            image.rectTransform.sizeDelta = new Vector2(360f, 82f);
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.28f, 0.9f, 1f, 0.92f);
            outline.effectDistance = new Vector2(2f, -2f);
            Button button = image.gameObject.AddComponent<Button>();
            image.gameObject.AddComponent<DLWImperialTeleportApproachMarker>();
            button.targetGraphic = image;
            DLWPhoneHudStyle.ApplyGlass(image);
            image.pixelsPerUnitMultiplier /= 2.7f;
            button.onClick.AddListener(OpenMenu);
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.72f, 0.95f, 1f, 1f);
            colors.pressedColor = new Color(0.46f, 0.75f, 0.86f, 1f);
            button.colors = colors;

            TMP_Text label = DLWImperialTeleportNetwork.CreateText(image.rectTransform, "Label",
                "ТЕЛЕПОРТ", 16f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(label.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f));
            label.color = new Color(0.96f, 0.9f, 0.68f, 1f);
            return image.gameObject;
        }

        private GameObject BuildPanel(RectTransform safeAreaRoot, IReadOnlyList<DLWImperialTeleportNode> nodes)
        {
            Image background = CreateImage(safeAreaRoot, "ImperialTeleportMenu",
                new Color(0.012f, 0.025f, 0.045f, 0.975f));
            RectTransform root = background.rectTransform;
            root.anchorMin = new Vector2(0.20f, 0.10f);
            root.anchorMax = new Vector2(0.80f, 0.90f);
            root.offsetMin = root.offsetMax = Vector2.zero;
            Outline outline = background.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.24f, 0.82f, 1f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);
            DLWPhoneHudStyle.GlassPanel(background, 34f);

            TMP_Text title = DLWImperialTeleportNetwork.CreateText(root, "Title", "ИМПЕРСКИЕ ТЕЛЕПОРТ-ВРАТА",
                40f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.04f, 0.845f), new Vector2(0.85f, 0.955f));
            title.color = new Color(0.95f, 0.9f, 0.72f, 1f);

            Button close = CreateCloseButton(root);
            SetAnchors(close.image.rectTransform, new Vector2(0.87f, 0.84f), new Vector2(0.975f, 0.98f));

            TMP_Text hint = DLWImperialTeleportNetwork.CreateText(root, "Hint",
                DLWImperialTransitAccess.CanUseImperialTeleport()
                    ? "Выберите связанный узел Империи"
                    : DLWImperialTransitAccess.ImperialTeleportRequirement,
                30f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(hint.rectTransform, new Vector2(0.08f, 0.755f), new Vector2(0.92f, 0.84f));
            hint.color = new Color(0.62f, 0.84f, 0.94f, 0.9f);

            int destinationIndex = 0;
            for (int i = 0; i < nodes.Count; i++)
            {
                DLWImperialTeleportNode node = nodes[i];
                if (string.Equals(node.EntryId, currentEntryId, StringComparison.Ordinal))
                    continue;

                float top = 0.72f - destinationIndex * 0.155f;
                Button button = CreateButton(root, "TeleportTo_" + node.EntryId,
                    node.EntryId + "  ·  " + node.Title, node);
                button.interactable = DLWImperialTransitAccess.CanUseImperialTeleport();
                SetAnchors(button.image.rectTransform, new Vector2(0.075f, top - 0.13f), new Vector2(0.925f, top));
                destinationIndex++;
            }

            TMP_Text status = DLWImperialTeleportNetwork.CreateText(root, "CurrentNode",
                "ТЕКУЩИЙ УЗЕЛ  ·  " + currentEntryId, 28f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(status.rectTransform, new Vector2(0.08f, 0.035f), new Vector2(0.92f, 0.105f));
            status.color = new Color(0.72f, 0.5f, 1f, 0.95f);
            return background.gameObject;
        }

        private Button CreateCloseButton(Transform parent)
        {
            Image image = CreateImage(parent, "Close", new Color(0.08f, 0.12f, 0.16f, 0.96f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            DLWPhoneHudStyle.ApplyGlass(image);
            image.pixelsPerUnitMultiplier /= 2.7f;
            button.onClick.AddListener(CloseMenu);
            TMP_Text text = DLWImperialTeleportNetwork.CreateText(image.rectTransform, "Label", "×",
                38f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(text.rectTransform, Vector2.zero, Vector2.one);
            text.color = new Color(0.65f, 0.9f, 1f, 1f);
            return button;
        }

        private void OpenMenu()
        {
            if (travelling || DLWOnlineWorldRuntime.IsObservingContract)
                return;
            menuOpen = true;
            approachPrompt.SetActive(false);
            panel.SetActive(true);
        }

        private void CloseMenu()
        {
            menuOpen = false;
            panel.SetActive(false);
            if (!travelling)
                approachPrompt.SetActive(true);
        }

        private Button CreateButton(Transform parent, string name, string label,
            DLWImperialTeleportNode destination)
        {
            Image image = CreateImage(parent, name, new Color(0.035f, 0.11f, 0.16f, 0.98f));
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.25f, 0.82f, 1f, 0.76f);
            outline.effectDistance = new Vector2(1f, -1f);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            DLWPhoneHudStyle.ApplyGlass(image);
            image.pixelsPerUnitMultiplier /= 2.7f;
            button.onClick.AddListener(() => Travel(destination));
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.72f, 0.93f, 1f, 1f);
            colors.pressedColor = new Color(0.48f, 0.72f, 0.86f, 1f);
            button.colors = colors;
            TMP_Text text = DLWImperialTeleportNetwork.CreateText(image.rectTransform, "Label", label,
                32f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(text.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f));
            text.color = new Color(0.92f, 0.95f, 0.98f, 1f);
            return button;
        }

        private void Travel(DLWImperialTeleportNode destination)
        {
            if (travelling || DLWOnlineWorldRuntime.IsObservingContract)
                return;
            if (!DLWImperialTransitAccess.CanUseImperialTeleport())
            {
                Debug.LogWarning("[DynastyLegacy] " + DLWImperialTransitAccess.ImperialTeleportRequirement);
                return;
            }
            travelling = true;
            menuOpen = false;
            approachPrompt.SetActive(false);
            panel.SetActive(false);
            DLWImperialTeleportNetwork.Travel(destination);
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }

    // Система орбитальных переходов скрывает устаревшие кнопки, найденные в мировом слое.
    // Этот маркер сохраняет интерактивную кнопку, являющуюся частью телепорт-платформы.
    internal sealed class DLWImperialTeleportApproachMarker : MonoBehaviour
    {
    }
}
