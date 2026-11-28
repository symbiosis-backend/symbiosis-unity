using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Optional explicit marker for an important location object. Objects without a
    /// marker are still discovered from their visible, stationary world roots.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class DLWNavigationTarget : MonoBehaviour
    {
        internal string DisplayName { get; private set; }
        internal float StopDistance { get; private set; }
        internal string Description { get; private set; }

        internal static DLWNavigationTarget Attach(RectTransform root, string displayName,
            float stopDistance = 0f, string description = null)
        {
            if (root == null)
                return null;
            DLWNavigationTarget target = root.GetComponent<DLWNavigationTarget>();
            if (target == null)
                target = root.gameObject.AddComponent<DLWNavigationTarget>();
            target.DisplayName = string.IsNullOrWhiteSpace(displayName) ? root.name : displayName.Trim();
            target.StopDistance = Mathf.Max(0f, stopDistance);
            if (description != null) target.Description = description;
            return target;
        }
    }

    /// <summary>
    /// Sector-wide technical object navigator. Created from the shared orbital HUD,
    /// so every DLW location receives the same object list and autopilot behaviour.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class DLWObjectNavigationRuntime : MonoBehaviour
    {
        private sealed class Entry
        {
            internal RectTransform Target;
            internal string DisplayName;
            internal float StopDistance;
        }

        private readonly List<Entry> entries = new List<Entry>(24);
        private readonly HashSet<RectTransform> uniqueTargets = new HashSet<RectTransform>();
        private RectTransform worldRoot;
        private RectTransform uiRoot;
        private RectTransform listContent;
        private GameObject panel;
        private DLWPlayerCapsuleController player;
        private TMP_Text launcherLabel;
        private TMP_Text statusLabel;
        private float nextStatusRefresh;
        private bool wasAutoNavigating;
        private bool arrivedThisFrame;
        private float nextObjectRefresh;
        private readonly HashSet<RectTransform> describedTargets = new HashSet<RectTransform>();

        internal static void Create(RectTransform orbitalWorldRoot, RectTransform safeArea)
        {
            if (orbitalWorldRoot == null || safeArea == null ||
                safeArea.GetComponent<DLWObjectNavigationRuntime>() != null)
                return;

            DLWObjectNavigationRuntime runtime = safeArea.gameObject.AddComponent<DLWObjectNavigationRuntime>();
            runtime.worldRoot = orbitalWorldRoot;
            runtime.uiRoot = safeArea;
            runtime.player = orbitalWorldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            runtime.BuildLauncher();
            runtime.BuildPanel();
            runtime.BindPlayer();
        }

        private void BuildLauncher()
        {
            Button launcher = CreateButton(uiRoot, "ObjectsNavigationButton", "ОБЪЕКТЫ",
                new Color(0.13f, 0.09f, 0.025f, 0.98f), new Color(1f, 0.75f, 0.32f, 1f), 15f);
            launcherLabel = launcher.GetComponentInChildren<TMP_Text>();
            launcher.onClick.AddListener(OpenPanel);
            DLWCollapsibleHudColumns.RegisterPersistentShortcut(launcher.image.rectTransform,
                DLWCollapsibleHudColumns.Side.Left, 1, true);
        }

        private void BuildPanel()
        {
            Image frame = CreatePanel(uiRoot, "ObjectNavigationPanel",
                new Color(0.006f, 0.022f, 0.034f, 0.985f), new Color(1f, 0.66f, 0.18f, 0.9f));
            RectTransform root = frame.rectTransform;
            root.anchorMin = new Vector2(0.025f, 0.035f);
            root.anchorMax = new Vector2(0.65f, 0.965f);
            root.offsetMin = root.offsetMax = Vector2.zero;
            panel = root.gameObject;

            TMP_Text title = CreateText(root, "Title", "Объекты локации", 42f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(title.rectTransform, new Vector2(0.055f, 0.89f), new Vector2(0.74f, 0.975f));
            title.color = new Color(.82f, .72f, .49f, 1f);

            Button close = CreateButton(root, "Close", "Закрыть ×", new Color(0.12f, 0.055f, 0.025f, 1f),
                new Color(.84f, .89f, .91f, 1f), 36f);
            SetAnchors(close.image.rectTransform, new Vector2(0.76f, 0.85f), new Vector2(0.955f, 0.975f));
            close.onClick.AddListener(ClosePanel);

            statusLabel = CreateText(root, "Status", "Выберите объект — корабль полетит к нему автоматически.",
                36f, FontStyles.Normal, TextAlignmentOptions.Left);
            SetAnchors(statusLabel.rectTransform, new Vector2(0.055f, 0.745f), new Vector2(0.945f, 0.845f));
            statusLabel.color = new Color(0.72f, 0.9f, 1f, 1f);

            Image viewportImage = CreatePanel(root, "Viewport", new Color(0.01f, 0.04f, 0.06f, 0.84f),
                new Color(0.2f, 0.7f, 0.82f, 0.5f));
            RectTransform viewport = viewportImage.rectTransform;
            SetAnchors(viewport, new Vector2(0.04f, 0.19f), new Vector2(0.96f, 0.73f));
            viewport.gameObject.AddComponent<RectMask2D>();

            listContent = new GameObject("ObjectList", typeof(RectTransform), typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            listContent.SetParent(viewport, false);
            listContent.anchorMin = new Vector2(0f, 1f);
            listContent.anchorMax = new Vector2(1f, 1f);
            listContent.pivot = new Vector2(0.5f, 1f);
            listContent.anchoredPosition = Vector2.zero;
            listContent.sizeDelta = Vector2.zero;
            VerticalLayoutGroup layout = listContent.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.spacing = 14f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            ContentSizeFitter fitter = listContent.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = listContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 34f;

            Button cancel = CreateButton(root, "CancelRoute", "Отменить автополёт",
                new Color(0.16f, 0.055f, 0.035f, 1f), new Color(.95f, .69f, .62f, 1f), 36f);
            SetAnchors(cancel.image.rectTransform, new Vector2(0.055f, 0.035f), new Vector2(0.945f, 0.165f));
            cancel.onClick.AddListener(CancelRoute);
            panel.SetActive(false);
        }

        private void BindPlayer()
        {
            if (player != null)
                player.NavigationArrived += OnNavigationArrived;
        }

        private void Update()
        {
            if (player == null && worldRoot != null)
            {
                player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
                BindPlayer();
            }
            if (player == null || Time.unscaledTime < nextStatusRefresh)
                return;
            nextStatusRefresh = Time.unscaledTime + 0.2f;

            // Also register objects created after the sector bootstrap (no scene-wide scan per frame).
            if (Time.unscaledTime >= nextObjectRefresh)
            {
                nextObjectRefresh = Time.unscaledTime + 5f;
                RefreshEntries();
                for (int i = 0; i < entries.Count; i++)
                {
                    Entry entry = entries[i];
                    if (!describedTargets.Add(entry.Target)) continue;
                    string details = DLWObjectActionRuntime.HideNameplates(entry.Target);
                    DLWNavigationTarget metadata = entry.Target.GetComponent<DLWNavigationTarget>();
                    if (metadata != null && !string.IsNullOrWhiteSpace(metadata.Description))
                        details = metadata.Description + "\n\n" + details;
                    DLWObjectActionRuntime.CreateInfoOnly(uiRoot, entry.Target, player,
                        Mathf.Max(760f, entry.StopDistance + 160f), entry.DisplayName, details);
                }
            }

            bool navigating = player.IsAutoNavigating;
            if (navigating)
            {
                int distance = Mathf.RoundToInt(player.GetAutoNavigationDistance());
                SetStatus("АВТОПОЛЁТ: " + player.NavigationTargetName + " · " + distance + " ед.");
                if (launcherLabel != null)
                    launcherLabel.text = GameLocalization.Text("dlw.hud.objects_travelling");
            }
            else if (wasAutoNavigating && !arrivedThisFrame)
            {
                SetStatus("Автополёт отменён. Выберите новый объект.");
                if (launcherLabel != null)
                    launcherLabel.text = GameLocalization.Text("dlw.hud.objects");
            }
            wasAutoNavigating = navigating;
            arrivedThisFrame = false;
        }

        private void OpenPanel()
        {
            if (panel == null)
                return;
            RefreshEntries();
            RebuildList();
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            if (player != null && player.IsAutoNavigating)
                SetStatus("АВТОПОЛЁТ: " + player.NavigationTargetName + " · выберите другой объект или отмените маршрут.");
            else
                SetStatus(entries.Count > 0
                    ? "Выберите объект — корабль полетит к нему автоматически."
                    : "В этой локации пока не найдено доступных объектов.");
        }

        private void ClosePanel()
        {
            if (panel != null)
                panel.SetActive(false);
        }

        private void CancelRoute()
        {
            if (DLWGlobalNavigationService.IsActive || DLWGlobalNavigationService.CompletedRouteSerial != 0)
                DLWGlobalNavigationService.Cancel("Глобальный маршрут отменён игроком.");
            if (player != null)
            {
                player.CancelAutoNavigation();
                player.HoldPosition();
            }
            wasAutoNavigating = false;
            SetStatus("Автополёт отменён. Выберите новый объект.");
            if (launcherLabel != null)
                launcherLabel.text = GameLocalization.Text("dlw.hud.objects");
        }

        private void StartRoute(Entry entry)
        {
            if (player == null || entry == null || entry.Target == null)
            {
                SetStatus("Корабль или объект сейчас недоступен.");
                return;
            }
            if (!player.NavigateTo(entry.Target, entry.DisplayName, entry.StopDistance))
            {
                SetStatus("Невозможно начать автополёт: движение корабля заблокировано.");
                return;
            }

            wasAutoNavigating = true;
            if (launcherLabel != null)
                launcherLabel.text = GameLocalization.Text("dlw.hud.objects_travelling");
            ClosePanel();
        }

        private void OnNavigationArrived(string displayName)
        {
            arrivedThisFrame = true;
            wasAutoNavigating = false;
            SetStatus("ПРИБЫТИЕ: " + displayName);
            if (launcherLabel != null)
                launcherLabel.text = GameLocalization.Text("dlw.hud.objects_arrived");
        }

        internal void PopulateSectorObjects(RectTransform list, Action close)
        {
            RefreshEntries();
            if (worldRoot == null)
                return;
            foreach (RectTransform target in worldRoot.GetComponentsInChildren<RectTransform>(false))
                if (IsSectorStation(target))
                    AddEntry(target, ResolveDisplayName(target), 0f);
            foreach (Entry entry in entries)
            {
                if (!IsSectorStation(entry.Target))
                    continue;
                string name = SectorStationName(entry.Target, entry.DisplayName);
                Button button = DLWObjectWindowUi.Button(list, "Station", name, () =>
                {
                    if (player != null && entry.Target != null && entry.Target.gameObject.activeInHierarchy &&
                        player.NavigateTo(entry.Target, name, entry.StopDistance))
                        close();
                }, Vector2.zero, Vector2.one);
                button.gameObject.AddComponent<LayoutElement>().preferredHeight = 72f;
                if (worldRoot.gameObject.scene.name == "DLW_ShadowsQuarter")
                    DLWSector34InformationContent.DecorateStation(button, entry.Target, name);
            }
        }

        private static bool IsSectorStation(RectTransform target)
        {
            string id = target.name;
            return id == DLWMissingChildQuest.BlindBeaconStationId || id == DLWMissingChildQuest.PersonalHangarStationId ||
                id == "SlumsHive01" || id == "SlumsHive02" || id == "SlumsHive03" ||
                id == "SpyGuildStation" || id == "ThievesGuildStation" ||
                (target.parent != null && target.parent.name == "Stations" && HasVisibleSprite(target)) ||
                (target.GetComponent<DLWStationEntryRuntime>() != null &&
                 !id.StartsWith("Geology", StringComparison.OrdinalIgnoreCase));
        }

        internal int? SectorScrapCount => worldRoot != null
            ? worldRoot.GetComponent<DLWSalvageDebrisField>()?.VisibleScrapCount : null;

        private static string SectorStationName(RectTransform target, string fallback)
        {
            if (target.gameObject.scene.name == "DLW_ShadowsQuarter")
                fallback = DLWSector34InformationContent.StationTitle(target.name, fallback);
            if (target.name == DLWMissingChildQuest.BlindBeaconStationId || target.name == DLWMissingChildQuest.PersonalHangarStationId)
                return DLWMissingChildQuest.SlumsStationTitle(target.name);
            if (target.gameObject.scene.name == "DLW_ShadowsQuarter" &&
                (target.name == "SlumsHive01" || target.name == "SlumsHive02" || target.name == "SlumsHive03" ||
                 target.name == "SpyGuildStation" || target.name == "ThievesGuildStation"))
                return fallback;
            string key = "dlw.sector.station." + target.name;
            string translated = GameLocalization.Text(key);
            return translated == key ? fallback : translated;
        }

        internal void CollectSectorQuests(List<(string key, RectTransform target, bool available)> quests)
        {
            if (worldRoot == null)
                return;

            var targets = worldRoot.GetComponentsInChildren<RectTransform>(false);
            void Add(string key, RectTransform target, bool available)
            {
                if (target != null)
                    quests.Add((key, target, available));
            }

            if (DLWMissingChildQuest.TryGetSectorObjective(worldRoot, out string storyKey, out string storyStation, out bool storyOffer))
                Add(storyKey, Array.Find(targets, item => item.name == storyStation), storyOffer);
            if (DLWMissingChildQuest.TryGetLogisticsObjective(worldRoot, out string logisticsKey, out string logisticsStation, out bool logisticsOffer))
                Add(logisticsKey, Array.Find(targets, item => item.name == logisticsStation), logisticsOffer);
            if (DLWSpyContracts.TryGetSectorObjective(worldRoot, out var spyTarget, out bool spyOffer))
                Add("dlw.sector.quest.spy", spyTarget, spyOffer);
            string oldSignStation = DLWMissingChildQuest.OldSignStation;
            if (oldSignStation != null && worldRoot.gameObject.scene.name == DynastyDistrictCatalog.SlumsScene)
                Add("dlw.slums.old_sign.title", Array.Find(targets, item => item.name == oldSignStation),
                    DLWMissingChildQuest.OldSignStage == 0);
            string asyaTarget = DLWMissingChildQuest.AsyaRangeTargetId;
            if (asyaTarget != null && worldRoot.gameObject.scene.name == DynastyDistrictCatalog.SlumsScene)
                Add("dlw.slums.asya_range.title", Array.Find(targets, item => item.name == asyaTarget),
                    DLWMissingChildQuest.AsyaRangeStage == 0);

            foreach (RectTransform target in targets)
            {
                string id = target.name;
                AddTraining("dlw.sector.quest.geology", DLWGeologyService.AvailableAt(id), DLWGeologyService.ActiveAt(id));
                AddTraining("dlw.sector.quest.ice", DLWIceTrainingService.HasAvailableQuestAt(id), DLWIceTrainingService.HasActiveQuestAt(id));
                AddTraining("dlw.sector.quest.ore", DLWOreTrainingService.HasAvailableQuestAt(id), DLWOreTrainingService.HasActiveQuestAt(id));
                AddTraining("dlw.sector.quest.agrarian", DLWAgrarianTrainingService.HasAvailableQuestAt(id), DLWAgrarianTrainingService.HasActiveQuestAt(id));

                void AddTraining(string key, bool available, bool active)
                {
                    if (available || active)
                        Add(key, target, available);
                }
            }
        }

        internal bool NavigateToSectorQuest(RectTransform target)
        {
            if (player == null || target == null || !target.gameObject.activeInHierarchy)
                return false;
            float stopDistance = Mathf.Max(target.rect.width, target.rect.height) * .5f + 55f;
            return player.NavigateTo(target, SectorStationName(target, ResolveDisplayName(target)), stopDistance);
        }

        private void RefreshEntries()
        {
            entries.Clear();
            uniqueTargets.Clear();
            if (worldRoot == null)
                return;

            DLWNavigationTarget[] marked = worldRoot.GetComponentsInChildren<DLWNavigationTarget>(false);
            for (int i = 0; i < marked.Length; i++)
            {
                DLWNavigationTarget marker = marked[i];
                RectTransform rect = marker != null ? marker.transform as RectTransform : null;
                AddEntry(rect, marker != null ? marker.DisplayName : null,
                    marker != null ? marker.StopDistance : 0f);
            }

            Image[] images = worldRoot.GetComponentsInChildren<Image>(false);
            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                if (image == null || image.sprite == null || image.color.a <= 0.02f ||
                    image.name.StartsWith("FlyingMetalScrap_", StringComparison.Ordinal) ||
                    HasDynamicAncestor(image.transform))
                    continue;
                RectTransform root = ResolveStaticObjectRoot(image.rectTransform);
                if (!IsCandidate(root))
                    continue;
                AddEntry(root, ResolveDisplayName(root), 0f);
            }

            entries.Sort((a, b) =>
            {
                float da = DistanceFromPlayer(a.Target);
                float db = DistanceFromPlayer(b.Target);
                int result = da.CompareTo(db);
                return result != 0 ? result : string.Compare(a.DisplayName, b.DisplayName,
                    StringComparison.CurrentCultureIgnoreCase);
            });
        }

        private void AddEntry(RectTransform target, string displayName, float requestedStopDistance)
        {
            if (target == null || target == worldRoot || !target.gameObject.activeInHierarchy ||
                !uniqueTargets.Add(target))
                return;
            string resolvedName = string.IsNullOrWhiteSpace(displayName) ? Humanize(target.name) : displayName.Trim();
            float visualRadius = Mathf.Max(Mathf.Abs(target.rect.width), Mathf.Abs(target.rect.height)) * 0.5f;
            float stopDistance = requestedStopDistance > 0f
                ? requestedStopDistance
                : Mathf.Clamp(visualRadius + 90f, 120f, 760f);
            entries.Add(new Entry { Target = target, DisplayName = resolvedName, StopDistance = stopDistance });
        }

        private void RebuildList()
        {
            if (listContent == null)
                return;
            for (int i = listContent.childCount - 1; i >= 0; i--)
                Destroy(listContent.GetChild(i).gameObject);

            for (int i = 0; i < entries.Count; i++)
            {
                Entry captured = entries[i];
                int distance = Mathf.RoundToInt(DistanceFromPlayer(captured.Target));
                Button button = CreateButton(listContent, "Object_" + i,
                    captured.DisplayName + "\n<color=#8BC4D8>Расстояние: " + distance + "</color>",
                    new Color(0.025f, 0.10f, 0.13f, 0.98f), new Color(.84f, .89f, .91f, 1f), 36f);
                LayoutElement element = button.gameObject.AddComponent<LayoutElement>();
                element.minHeight = 168f;
                element.preferredHeight = 168f;
                button.onClick.AddListener(() => StartRoute(captured));
            }
        }

        private bool IsCandidate(RectTransform rect)
        {
            if (rect == null || rect == worldRoot || IsGroupingContainer(rect) || IsDynamicName(rect.name) ||
                IsNonNavigableLayer(rect) || !HasVisibleSprite(rect))
                return false;
            float width = Mathf.Abs(rect.rect.width);
            float height = Mathf.Abs(rect.rect.height);
            return Mathf.Max(width, height) >= 70f && width <= 3000f && height <= 3000f;
        }

        private RectTransform ResolveStaticObjectRoot(RectTransform source)
        {
            for (RectTransform ancestor = source; ancestor != null && ancestor != worldRoot;
                 ancestor = ancestor.parent as RectTransform)
            {
                if (ancestor.GetComponent<DLWOrbitalObstacle>() != null)
                    return ancestor;
                if (ancestor.GetComponent<DLWNavigationTarget>() != null)
                    return ancestor;
            }

            RectTransform current = source;
            RectTransform resolved = source;
            while (current != null && current.parent != null && current.parent != worldRoot)
            {
                RectTransform parent = current.parent as RectTransform;
                if (parent == null || IsGroupingContainer(parent) || IsNonNavigableLayer(parent))
                    break;
                resolved = parent;
                current = parent;
            }
            return resolved;
        }

        private static bool IsGroupingContainer(RectTransform rect)
        {
            if (rect == null)
                return false;
            string value = rect.name.ToLowerInvariant();
            bool namedGroup = value.EndsWith("layer", StringComparison.Ordinal) ||
                              value.EndsWith("structures", StringComparison.Ordinal) ||
                              value == "stations" || value == "objects";
            bool fullStretch = rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one &&
                               rect.childCount > 1 && rect.GetComponent<Image>() == null;
            return namedGroup || fullStretch;
        }

        private static bool HasDynamicAncestor(Transform source)
        {
            for (Transform current = source; current != null && current.name != "WorldObjects";
                 current = current.parent)
            {
                if (current.name.StartsWith("SpyCinematic", StringComparison.Ordinal) || IsDynamicName(current.name))
                    return true;
            }
            return false;
        }

        private static bool IsDynamicName(string objectName)
        {
            string value = (objectName ?? string.Empty).ToLowerInvariant();
            if (value.Contains("shipdealership") || value.Contains("shipexchange") ||
                value.Contains("shipyard") || value.StartsWith("caravancargohub", StringComparison.Ordinal))
                return false;
            return value == "bobotavernfreighter" || value == "thieveswaterfreighter" ||
                   value.Contains("player") || value.Contains("capsule") || value.Contains("ship") ||
                   value.Contains("patrol") ||
                   value.Contains("transport") || value.Contains("convoy") || value.Contains("projectile") ||
                   value.Contains("debris") || value.Contains("trail") || value.Contains("engine") ||
                   value.Contains("speech") || value.Contains("onlineplayers") || value.Contains("npc") ||
                   value.Contains("cargo") || value.Contains("merchantship") || value.Contains("guardship");
        }

        private static bool IsNonNavigableLayer(RectTransform rect)
        {
            string value = rect != null ? rect.name.ToLowerInvariant() : string.Empty;
            return value.Contains("background") || value.Contains("backdrop") || value.Contains("starfield") ||
                   value.Contains("particle") || value.Contains("glow") || value.Contains("aura") ||
                   value.Contains("label") || value.Contains("selection") || value.Contains("hitarea") ||
                   value.Contains("collision") || value.Contains("boundary") || value.Contains("worldedge") ||
                   value.Contains("lighttrail");
        }

        private static bool HasVisibleSprite(RectTransform root)
        {
            Image[] images = root.GetComponentsInChildren<Image>(false);
            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                if (image != null && image.sprite != null && image.color.a > 0.02f &&
                    image.name != "DeveloperDragHitArea")
                    return true;
            }
            return false;
        }

        private static string ResolveDisplayName(RectTransform root)
        {
            Transform siblingLabel = root.parent != null ? root.parent.Find(root.name + "Label") : null;
            TMP_Text siblingText = siblingLabel != null ? siblingLabel.GetComponent<TMP_Text>() : null;
            if (siblingText != null && !string.IsNullOrWhiteSpace(siblingText.text))
            {
                string resolvedSibling = CleanLabel(siblingText.text);
                if (resolvedSibling.Length >= 2 && resolvedSibling.Length <= 80)
                    return resolvedSibling;
            }

            TMP_Text[] labels = root.GetComponentsInChildren<TMP_Text>(false);
            TMP_Text fallback = null;
            for (int i = 0; i < labels.Length; i++)
            {
                TMP_Text label = labels[i];
                if (label == null || string.IsNullOrWhiteSpace(label.text))
                    continue;
                string text = CleanLabel(label.text);
                if (text.Length < 2 || text.Length > 80)
                    continue;
                if (label.name.IndexOf("title", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    label.name.IndexOf("label", StringComparison.OrdinalIgnoreCase) >= 0)
                    return text;
                fallback ??= label;
            }
            return fallback != null ? CleanLabel(fallback.text) : Humanize(root.name);
        }

        private static string CleanLabel(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;
            string firstLine = value.Replace("\r", string.Empty).Split('\n')[0].Trim();
            int tagStart = firstLine.IndexOf('<');
            if (tagStart >= 0)
                firstLine = firstLine.Substring(0, tagStart).Trim();
            return firstLine;
        }

        private static string Humanize(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "ОБЪЕКТ";
            StringBuilder result = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '_' || c == '-')
                {
                    if (result.Length > 0 && result[result.Length - 1] != ' ')
                        result.Append(' ');
                    continue;
                }
                if (i > 0 && char.IsUpper(c) && char.IsLower(value[i - 1]))
                    result.Append(' ');
                result.Append(c);
            }
            return result.ToString().Trim().ToUpperInvariant();
        }

        private float DistanceFromPlayer(RectTransform target)
        {
            if (player == null || target == null || worldRoot == null)
                return 0f;
            Vector3 worldCenter = target.TransformPoint(target.rect.center);
            Vector3 local = worldRoot.InverseTransformPoint(worldCenter);
            return Vector2.Distance(player.CurrentPosition, new Vector2(local.x, local.y));
        }

        private void SetStatus(string value)
        {
            if (statusLabel != null)
                statusLabel.text = value;
        }

        private void OnDestroy()
        {
            if (player != null)
                player.NavigationArrived -= OnNavigationArrived;
        }

        private static Image CreatePanel(Transform parent, string name, Color fill, Color border)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
                .GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = fill;
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = border;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            if (name == "ObjectNavigationPanel") DLWPhoneHudStyle.GlassPanel(image, 34f);
            else
            {
                image.color = new Color(.025f, .045f, .065f, 1f);
                DLWPhoneHudStyle.Round(image, 26f, new Color(.26f, .36f, .43f, .65f));
            }
            return image;
        }

        private static Button CreateButton(Transform parent, string name, string caption, Color fill,
            Color foreground, float fontSize)
        {
            Image image = CreatePanel(parent, name, fill, foreground);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            DLWPhoneHudStyle.StationButton(button);
            TMP_Text label = CreateText(image.rectTransform, "Label", caption, fontSize,
                FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(10f, 4f);
            label.rectTransform.offsetMax = new Vector2(-10f, -4f);
            label.color = foreground;
            if (name.StartsWith("Object_", StringComparison.Ordinal))
            {
                label.alignment = TextAlignmentOptions.Left;
                label.rectTransform.offsetMin = new Vector2(28f, 12f);
                label.rectTransform.offsetMax = new Vector2(-28f, -12f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 32f;
                label.fontSizeMax = 36f;
            }
            return button;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float fontSize,
            FontStyles style, TextAlignmentOptions alignment)
        {
            TMP_Text text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            MainLobbyButtonStyle.ApplyFont(text);
            return text;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
