using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Presentation adapter only: the original prompt owns range, access and callbacks.</summary>
    [DisallowMultipleComponent]
    internal sealed partial class DLWObjectActionRuntime : MonoBehaviour
    {
        private sealed class ActionSlot
        {
            internal Button Source;
            internal Button Proxy;
            internal string Description;
            internal string IconKey;
            internal Func<bool> Visible;
            // Preserves provider/auth visibility before a story binder adds its proximity wrapper.
            internal Func<bool> RemoteVisible;
        }

        private static readonly List<DLWObjectActionRuntime> BoundActions = new List<DLWObjectActionRuntime>();
        private static GameObject currentInfo;
        private static readonly Color Cyan = new Color(.36f, .86f, .94f);
        private static readonly Color Gold = new Color(1f, .78f, .3f);
        private readonly List<ActionSlot> actions = new List<ActionSlot>(2);
        private Func<RectTransform> resolveTarget;
        private Func<bool> availability;
        private RectTransform uiRoot;
        private RectTransform row;
        private Button info;
        private GameObject infoWindow;
        private TMP_Text infoText, infoTitle;
        private RectTransform infoTarget;
        private TMP_Text[] originalText;
        private string title;
        private string description;
        private bool informationOnly;
        private Action questFromInformation;
        private Sprite questInformationPortrait;
        private DLWPlayerCapsuleController player;
        private float range;
        private Image progressSource;
        private Image progressDisplay;
        private string[] observedText;
        private float nextTextRefresh;
        private RectTransform displayedTarget;
        private string errorSnapshot;
        private string selectionFeedback;
        internal sealed class InformationCard
        {
            internal string Title, Description, IconKey, SpritePath, ElementSymbol, AtomicNumber;
        }
        private InformationCard[] informationCards;
        private InformationCard[] baseInformationCards, conditionalInformationCards;
        private Func<bool> showConditionalCards;
        private bool conditionalCardsVisible;
        internal static void SetConditionalInformationCards(GameObject prompt,Func<bool> visible,params InformationCard[] cards)
        {
            var runtime=prompt!=null?prompt.GetComponent<DLWObjectActionRuntime>():null;
            if(runtime==null) return;
            runtime.baseInformationCards=runtime.informationCards;
            runtime.conditionalInformationCards=cards;
            runtime.showConditionalCards=visible;
        }
        private void RefreshConditionalCards()
        {
            if(showConditionalCards==null) return;
            bool visible=showConditionalCards();
            if(conditionalCardsVisible==visible) return;
            conditionalCardsVisible=visible;
            var cards=new List<InformationCard>(baseInformationCards??Array.Empty<InformationCard>());
            if(visible) cards.AddRange(conditionalInformationCards??Array.Empty<InformationCard>());
            informationCards=cards.ToArray();
            CloseInfo();
            if(infoWindow!=null) Destroy(infoWindow);
            infoWindow=null; informationButtons.Clear(); selectedInformationIndex=-1;
        }
        private bool stationInformationLayout;
        private Func<Action, GameObject> buildCustomInformation;
        private Action refreshCustomInformation;

        internal static void BindInformationWindow(GameObject prompt, Func<Action, GameObject> build, Action refresh)
        {
            var runtime = prompt != null ? prompt.GetComponent<DLWObjectActionRuntime>() : null;
            if (runtime == null) return;
            runtime.buildCustomInformation = build;
            runtime.refreshCustomInformation = refresh;
        }
        private string informationBackgroundResource;
        private RectTransform infoPanel, informationPhone;
        private RectTransform informationViewport;
        private RectTransform selectedInformationViewport;
        private TMP_Text selectedInformationText;
        private int selectedInformationIndex = -1;
        private readonly List<Button> informationButtons = new List<Button>();
        private readonly RectTransform[] informationSideControls = new RectTransform[5];
        private readonly Vector3[] informationCorners = new Vector3[4];

        internal static void SetInformationCards(GameObject legacyPrompt, params InformationCard[] cards)
        {
            var runtime = legacyPrompt != null ? legacyPrompt.GetComponent<DLWObjectActionRuntime>() : null;
            if (runtime != null && runtime.infoWindow == null) runtime.informationCards = cards;
        }

        /// <summary>
        /// Canonical launcher for new object windows. It creates no visible legacy prompt:
        /// the shared row supplies the action and information icons above the target.
        /// Domain entry, exit and window state remain in the callbacks/predicate owned by the caller.
        /// </summary>
        internal static Button CreateWorldAction(RectTransform uiRoot, Func<RectTransform> target,
            string title, Action callback, Func<bool> available, string description = null,
            string icon = "enter", params InformationCard[] cards)
        {
            if (uiRoot == null || target == null || callback == null) return null;
            RectTransform initialTarget = target();
            string suffix = initialTarget != null ? initialTarget.name : "Object";
            var source = new GameObject("WorldActionSource_" + suffix,
                typeof(RectTransform), typeof(Image), typeof(Button));
            source.transform.SetParent(uiRoot, false);
            Button button = source.GetComponent<Button>();
            button.targetGraphic = source.GetComponent<Image>();
            button.onClick.AddListener(() => callback());
            Bind(source, button, uiRoot, target, title, description, icon);
            var runtime = source.GetComponent<DLWObjectActionRuntime>();
            runtime.availability = available;
            SetInformationCards(source, cards);
            return button;
        }

        internal static void BindQuestShipInformation(Button action, DLWWorldInteractionTarget ship, Action openQuest, Sprite portrait)
        {
            if (action == null || ship == null) return;
            var runtime = action.GetComponent<DLWObjectActionRuntime>();
            if (runtime == null) return;
            runtime.questFromInformation = openQuest;
            ship.SetQuestAction(openQuest);
            runtime.questInformationPortrait = portrait;
            ship.SetCustomInfo(() =>
            {
                runtime.OpenInfo();
                return runtime.infoWindow != null && runtime.infoWindow.activeSelf;
            });
        }

        internal static void SetPrimaryIcon(Button action, string key, Color color)
        {
            var runtime = action != null ? action.GetComponent<DLWObjectActionRuntime>() : null;
            if (runtime == null || runtime.actions.Count == 0) return;
            runtime.actions[0].IconKey = key;
            var icon = runtime.actions[0].Proxy.transform.Find("Icon")?.GetComponent<Image>();
            if (icon == null) return;
            icon.sprite = DLWPhoneHudStyle.GetIcon(key, simple: true);
            icon.color = color;
        }

        internal static Button CreateRestoreAction(RectTransform uiRoot, Func<RectTransform> target,
            string title, Action restore, Func<bool> available,
            string description = "Развернуть окно.")
        {
            var button=CreateWorldAction(uiRoot,target,title,restore,available,description,"expand");
            var runtime=button!=null?button.GetComponent<DLWObjectActionRuntime>():null;
            if(runtime!=null && UsesSlumsInformation(target?.Invoke()))
            {
                runtime.bottomStationRestore=true;runtime.LayoutRow();
            }
            return button;
        }

        internal static void Bind(GameObject legacyPrompt, Button primary, RectTransform uiRoot,
            RectTransform target, string title, string description = null, string icon = "enter") =>
            Bind(legacyPrompt, primary, uiRoot, () => target, title, description, icon);

        internal static void Bind(GameObject legacyPrompt, Button primary, RectTransform uiRoot,
            Func<RectTransform> target, string title, string description = null, string icon = "enter")
        {
            if (legacyPrompt == null || primary == null || uiRoot == null || target == null) return;
            if (legacyPrompt.GetComponent<DLWObjectActionRuntime>() != null) return;
            var runtime = legacyPrompt.AddComponent<DLWObjectActionRuntime>();
            runtime.uiRoot = uiRoot;
            runtime.resolveTarget = target;
            runtime.title = title;
            runtime.description = description;
            runtime.originalText = legacyPrompt.GetComponentsInChildren<TMP_Text>(true);
            runtime.observedText = new string[runtime.originalText.Length];
            for (int i = 0; i < runtime.originalText.Length; i++) runtime.observedText[i] = runtime.originalText[i].text;
            // Do not disable the source Button: its interactability remains authoritative.
            CanvasGroup hidden = legacyPrompt.GetComponent<CanvasGroup>();
            if (hidden == null) hidden = legacyPrompt.AddComponent<CanvasGroup>();
            hidden.alpha = 0f;
            hidden.blocksRaycasts = false;
            runtime.BuildRow();
            runtime.AddAction(primary, icon, null);
            Image[] images = legacyPrompt.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i].type != Image.Type.Filled ||
                    images[i].name.IndexOf("progress", StringComparison.OrdinalIgnoreCase) < 0) continue;
                runtime.progressSource = images[i];
                var progress = new GameObject("ActionProgress", typeof(RectTransform), typeof(Image));
                progress.transform.SetParent(runtime.row, false);
                runtime.progressDisplay = progress.GetComponent<Image>();
                runtime.progressDisplay.color = Gold;
                runtime.progressDisplay.raycastTarget = false;
                break;
            }
            RectTransform initialTarget = target();
            runtime.ConfigureInformationLayout(initialTarget);
            if (initialTarget != null) HideNameplates(initialTarget);
            BoundActions.Add(runtime);
        }

        internal static void BindAdditional(GameObject legacyPrompt, Button primary, string icon,
            string description = null, Func<bool> visible = null, Color? color = null)
        {
            if (legacyPrompt == null || primary == null) return;
            legacyPrompt.GetComponent<DLWObjectActionRuntime>()?.AddAction(primary, icon, description, visible, color);
        }

        // Shared object quest convention. Providers own character eligibility and quest state.
        // The two states are independent: an object may offer a new quest and host an active one.
        internal static void BindQuestTab(Button tab,Func<bool> available,Func<bool> activeQuest,bool nudge=false, bool rightAligned=false)
        {
            if(tab==null)return;
            if(!tab.TryGetComponent<DLWQuestTabIndicators>(out var indicators))
                indicators=tab.gameObject.AddComponent<DLWQuestTabIndicators>();
            indicators.Configure(tab,available,activeQuest,nudge,rightAligned);
        }

        internal static void BindActiveWorkCard(Button card, Func<bool> hasActiveWork)
        {
            if (card == null) return;
            if (!card.TryGetComponent<DLWQuestTabIndicators>(out var indicators))
                indicators = card.gameObject.AddComponent<DLWQuestTabIndicators>();
            indicators.ConfigureActiveWork(card, hasActiveWork);
        }

        internal static readonly Color WorkMarkerColor = new Color(.44f,.90f,.55f);
        internal static readonly Color DailyWorkMarkerColor = Gold;

        internal static void BindWorkTab(Button tab, Func<bool> hasWork, Func<bool> hasDailyBonus = null, string iconKey = "work-available", bool preserveLayout = false)
        {
            if (tab == null) return;
            if (!tab.TryGetComponent<DLWQuestTabIndicators>(out var indicators))
                indicators = tab.gameObject.AddComponent<DLWQuestTabIndicators>();
            indicators.ConfigureWork(tab, hasWork, hasDailyBonus, iconKey, preserveLayout);
        }

        internal static void BindQuests(GameObject legacyPrompt, Func<bool> available, Func<bool> activeQuest,
            Action openAvailable, Action openActive)
        {
            if(legacyPrompt==null || legacyPrompt.GetComponent<DLWObjectActionRuntime>()==null) return;
            void Bind(string name,string icon,Color color,string description,Func<bool> visible,Action open)
            {
                if(visible==null || open==null || legacyPrompt.transform.Find(name)!=null) return;
                var source=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button)).GetComponent<Button>();
                source.transform.SetParent(legacyPrompt.transform,false);
                source.targetGraphic=source.GetComponent<Image>();
                source.onClick.AddListener(()=> { if(visible()) open(); });
                BindAdditional(legacyPrompt,source,icon,description,visible,color);
            }
            Bind("AvailableObjectQuests","quest-available",Gold,"Можно взять задание",available,openAvailable);
            Bind("ActiveObjectQuests","quest-active",Gold,"Активное задание",activeQuest,openActive);
        }

        internal static bool TryBindStoryQuest(RectTransform target, string id, Func<bool> visible, Action open,
            Func<bool> available = null, string icon = "quest-active", string description = "Сюжетный разговор",
            Color? markerColor = null, bool extendAvailability = false)
        {
            bool bound = false;
            foreach (var runtime in BoundActions)
            {
                if (runtime == null || runtime.informationOnly || runtime.resolveTarget?.Invoke() != target)
                    continue;
                if (runtime.transform.Find(id) != null) { bound = true; continue; }
                if (extendAvailability && runtime.availability != null)
                {
                    // A surface service may be reachable before the station entrance.
                    // Keep existing actions gated by their original approach predicate.
                    Func<bool> entranceAvailable = runtime.availability;
                    foreach (var slot in runtime.actions)
                    {
                        Func<bool> previous = slot.Visible;
                        slot.Visible = () => entranceAvailable() && (previous == null || previous());
                    }
                    runtime.availability = () => entranceAvailable() || visible();
                }
                if (available != null)
                {
                    var marker = new GameObject(id + "Available", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
                    marker.transform.SetParent(runtime.transform, false);
                    marker.targetGraphic = marker.GetComponent<Image>();
                    marker.onClick.AddListener(() => open());
                    runtime.AddAction(marker, "quest-available", "Можно взять задание",
                        () => visible() && available(), Gold);
                }
                var source = new GameObject(id, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
                source.transform.SetParent(runtime.transform, false);
                source.targetGraphic = source.GetComponent<Image>();
                source.onClick.AddListener(() => open());
                runtime.AddAction(source, icon, description,
                    () => visible() && available?.Invoke() != true,
                    markerColor ?? (icon == "work-available" ? WorkMarkerColor : icon == "quest-active" ? Gold : Cyan));
                bound = true;
            }
            return bound;
        }

        internal static void BindWorkAction(Button primary, string icon, Func<bool> available, Func<bool> dailyBonus, Action open)
        {
            if (primary == null || !primary.TryGetComponent<DLWObjectActionRuntime>(out var runtime)) return;
            AddMarker("AvailableStationWork", () => available() && !dailyBonus(), WorkMarkerColor);
            AddMarker("DailyStationWork", () => available() && dailyBonus(), DailyWorkMarkerColor);

            void AddMarker(string name, Func<bool> visible, Color color)
            {
                if (runtime.transform.Find(name) != null) return;
                var source = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
                source.transform.SetParent(runtime.transform, false);
                source.targetGraphic = source.GetComponent<Image>();
                source.onClick.AddListener(() => { if (visible()) open(); });
                runtime.AddAction(source, icon, GameLocalization.Text("dlw.slums.ui.work"), visible, color);
            }
        }

        internal static void CreateInfoOnly(RectTransform uiRoot, RectTransform target,
            DLWPlayerCapsuleController player, float range, string title, string description)
        {
            if (uiRoot == null || target == null) return;
            var host = new GameObject("ObjectInfo_" + target.name);
            host.transform.SetParent(uiRoot, false);
            var runtime = host.AddComponent<DLWObjectActionRuntime>();
            runtime.informationOnly = true;
            runtime.uiRoot = uiRoot;
            runtime.resolveTarget = () => target;
            runtime.player = player;
            runtime.range = range;
            runtime.title = title;
            runtime.description = description;
            runtime.ConfigureInformationLayout(target);
            runtime.BuildRow();
            BoundActions.Add(runtime);
        }

        private static bool UsesSlumsInformation(RectTransform target) =>
            target != null && target.gameObject.scene.name == "DLW_ShadowsQuarter" &&
            (target.name.StartsWith("SlumsHive", StringComparison.Ordinal) ||
             target.name.StartsWith("DerelictHabitat_", StringComparison.Ordinal) ||
             target.name == "SpyGuildStation" || target.name == "ThievesGuildStation");

        private void ConfigureInformationLayout(RectTransform target)
        {
            bool slums = UsesSlumsInformation(target);
            stationInformationLayout = slums || target != null &&
                (target.name == "CrewHiringTavern" || target.name == "ResidentialHiveDormitory");
            informationBackgroundResource = slums ? null :
                target != null && target.name == "ResidentialHiveDormitory"
                    ? "DynastyLegacy/dlw_hive_info_window_v1" : "DynastyLegacy/dlw_tavern_info_window_v1";
        }

        private void BuildRow()
        {
            row = new GameObject("ObjectActions", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(uiRoot, false);
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(.5f, .5f);
            // Keep the row above the world branch, below subsequently created modal windows.
            info = IconButton(row, "Information", "info", Cyan, OpenInfo);
            LayoutRow();
            row.gameObject.SetActive(false);
            RectTransform target=resolveTarget?.Invoke();
            if(target!=null)DLWStationSelectionCoordinator.Register(this,target,uiRoot);
        }

        internal static string HideNameplates(RectTransform target)
        {
            if (target == null) return null;
            var text = new StringBuilder();
            TMP_Text[] labels = target.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < labels.Length; i++) HideLabel(labels[i], target, text);
            Transform sibling = target.parent != null ? target.parent.Find(target.name + "Label") : null;
            if (sibling != null)
            {
                TMP_Text[] siblingLabels = sibling.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < siblingLabels.Length; i++) HideLabel(siblingLabels[i], target, text);
            }
            return text.ToString();
        }

        private static void HideLabel(TMP_Text label, RectTransform target, StringBuilder description)
        {
            // Never hide an actual world button, actor HUD, resource progress or an interaction panel.
            if (label == null || label.GetComponentInParent<Button>() != null ||
                label.GetComponentInParent<DLWObjectActionRuntime>() != null) return;
            string name = label.name.ToLowerInvariant();
            if (!name.Contains("label") && !name.Contains("caption") && !name.Contains("title")) return;
            if (!string.IsNullOrWhiteSpace(label.text)) description.AppendLine(label.text);
            Transform presentation = label.transform;
            Transform parent = presentation.parent;
            if (parent != null && parent != target && parent.GetComponent<Button>() == null)
            {
                string parentName = parent.name.ToLowerInvariant();
                if (parentName.Contains("label") || parentName.Contains("nameplate")) presentation = parent;
            }
            CanvasGroup hidden = presentation.GetComponent<CanvasGroup>();
            if (hidden == null) hidden = presentation.gameObject.AddComponent<CanvasGroup>();
            hidden.alpha = 0f;
            hidden.blocksRaycasts = false;
        }

        private void AddAction(Button source, string icon, string actionDescription, Func<bool> visible = null, Color? color = null)
        {
            var slot = new ActionSlot { Source = source, Description = actionDescription, Visible = visible,
                RemoteVisible = visible, IconKey = icon };
            bool restoration = icon == "restore-available";
            slot.Proxy = IconButton(row, source.name + "Icon", restoration ? "quest-available" : icon,
                restoration ? new Color(.42f,.91f,.54f) : color ?? Gold, () =>
            {
                if (!SelectionAllows(slot)) return;
                RectTransform target=resolveTarget?.Invoke();
                if(!CanInvoke(slot.Source))
                {
                    if(slot.IconKey=="enter"&&DLWStationSelectionCoordinator.IsSelected(target))
                        DLWStationSelectionCoordinator.QueueRemoteEnter(this,target);
                    return;
                }
                DLWStationSelectionCoordinator.ReleaseFocusForAction(target);
                string previousError = CurrentError();
                slot.Source.onClick.Invoke();
                if (isActiveAndEnabled && CurrentError() != previousError && !string.IsNullOrEmpty(CurrentError()))
                    ShowError();
            });
            actions.Add(slot);
            LayoutRow();
        }

        private bool CanInvoke(Button source)
        {
            return isActiveAndEnabled && source != null && source.isActiveAndEnabled &&
                source.IsInteractable() && (availability == null || availability()) &&
                displayedTarget != null && resolveTarget() == displayedTarget &&
                DLWSpyContracts.AllowsObjectAction(displayedTarget);
        }

        internal RectTransform SelectionTarget=>resolveTarget?.Invoke();
        internal string SelectionTitle=>string.IsNullOrWhiteSpace(title)?SelectionTarget?.name:title;
        internal bool SelectionEligible=>!bottomStationRestore;
        internal bool SelectionIsNear=>SelectionEligible&&SelectionNear;
        internal int SelectionScore=>bottomStationRestore?int.MinValue:(informationOnly?-100:actions.Count*10+(availability?.Invoke()!=false?1:0));
        private bool SelectionNear=>isActiveAndEnabled&&(availability==null||availability());
        private bool SelectionAllows(ActionSlot slot)
        {
            if(slot==null)return false;
            if(SelectionNear)return slot.Visible==null||slot.Visible();
            return slot.IconKey=="enter"&&(slot.RemoteVisible==null||slot.RemoteVisible());
        }

        internal bool TryInvokeQueuedEnter(RectTransform expected)
        {
            if(!isActiveAndEnabled||expected==null||resolveTarget?.Invoke()!=expected||availability?.Invoke()==false||
                !DLWSpyContracts.AllowsObjectAction(expected))return false;
            foreach(var slot in actions)
            {
                if(slot.IconKey!="enter"||slot.Source==null||!slot.Source.isActiveAndEnabled||!slot.Source.IsInteractable()||
                    (slot.Visible!=null&&!slot.Visible()))continue;
                slot.Source.onClick.Invoke();return true;
            }
            return false;
        }

        internal void ShowSelectionFeedback(string localizationKey)
        {
            selectionFeedback=GameLocalization.Text(localizationKey);
            OpenInfo();
        }

        internal void RefreshSelectionPresentation(bool show)
        {
            if(row==null||bottomStationRestore)return;
            RectTransform target=resolveTarget?.Invoke();
            if(!show||target==null||!target.gameObject.activeInHierarchy||currentInfo!=null||
                DLWGameplayModalGuard.HasVisibleModalExcept(DLWQuestNavigationLesson.ActiveOverlay))
            {row.gameObject.SetActive(false);return;}
            displayedTarget=target;LayoutRow();row.gameObject.SetActive(true);
            Transform worldBranch=target;while(worldBranch.parent!=null&&worldBranch.parent!=uiRoot)worldBranch=worldBranch.parent;
            if(worldBranch.parent==uiRoot&&row.GetSiblingIndex()<=worldBranch.GetSiblingIndex())row.SetSiblingIndex(worldBranch.GetSiblingIndex()+1);
            Vector3 center=uiRoot.InverseTransformPoint(target.TransformPoint(target.rect.center));
            row.localPosition=new Vector3(center.x,center.y,0);
            for(int i=0;i<actions.Count;i++)actions[i].Proxy.interactable=SelectionAllows(actions[i])&&
                actions[i].Source!=null&&actions[i].Source.IsInteractable();
            TryStartFirstHiveActionLesson(target);
        }

        private string CurrentError()
        {
            if (originalText == null) return null;
            for (int i = 0; i < originalText.Length; i++)
            {
                TMP_Text label = originalText[i];
                if (label != null && !string.IsNullOrWhiteSpace(label.text) &&
                    label.color.r > .7f && label.color.g < .5f && label.color.b < .55f) return label.text;
            }
            return null;
        }

        private void ShowError()
        {
            OpenInfo();
            if (infoText != null) errorSnapshot = infoText.text;
        }

        private bool IsPreferredActionRow(RectTransform target)
        {
            if (informationOnly || bottomStationRestore) return true;
            foreach(var candidate in BoundActions)
                if(candidate!=null && candidate!=this && candidate.bottomStationRestore && candidate.isActiveAndEnabled &&
                    candidate.resolveTarget?.Invoke()==target && candidate.availability?.Invoke()!=false)return false;
            // Legacy stations can register more than one source for the same object.
            // Prefer the available row with the fullest current action set; ties are stable.
            DLWObjectActionRuntime preferred = null;
            int best = -1;
            foreach (var candidate in BoundActions)
            {
                if (candidate == null || !candidate.isActiveAndEnabled || candidate.informationOnly ||
                    candidate.resolveTarget?.Invoke() != target || !candidate.InRange(target) ||
                    candidate.availability?.Invoke() == false) continue;
                int count = 0;
                foreach (var action in candidate.actions)
                    if (action.Visible == null || action.Visible()) count++;
                if (count > best) { best = count; preferred = candidate; }
            }
            return preferred == null || preferred == this;
        }

        private void LayoutRow()
        {
            if(bottomStationRestore){LayoutBottomStationRestore();return;}
            if (UsesSlumsInformation(resolveTarget?.Invoke())) { LayoutSlumsStationActions(); return; }
            int count = 1;
            bool allowActions = DLWSpyContracts.AllowsObjectAction(resolveTarget?.Invoke());
            for (int i = 0; i < actions.Count; i++)
            {
                bool show = allowActions && (DLWStationSelectionCoordinator.IsSelected(resolveTarget?.Invoke())
                    ? SelectionAllows(actions[i]) : actions[i].Visible == null || actions[i].Visible());
                if (actions[i].Proxy.gameObject.activeSelf != show) actions[i].Proxy.gameObject.SetActive(show);
                if (show) count++;
            }
            row.sizeDelta = new Vector2(count * 88f + (count - 1) * 16f, 88f);
            int index = 0;
            for (int i = 0; i < actions.Count; i++)
                if (actions[i].Proxy.gameObject.activeSelf) PositionButton(actions[i].Proxy, index++, count);
            PositionButton(info, count - 1, count);
        }

        private static void PositionButton(Button button, int index, int count)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(88f, 88f);
            rect.anchoredPosition = new Vector2((index - (count - 1) * .5f) * 104f, 0f);
        }

        private bool InRange(RectTransform target)
        {
            if (!informationOnly) return true; // Existing runtime owns the interaction radius.
            if (player == null || !player.isActiveAndEnabled) return false;
            RectTransform playerRect = player.transform as RectTransform;
            Transform coordinates = playerRect != null ? playerRect.parent : null;
            if (coordinates == null) return false;
            return ((Vector2)coordinates.InverseTransformPoint(target.position) -
                (Vector2)coordinates.InverseTransformPoint(playerRect.position)).sqrMagnitude <= range * range;
        }

        private void LateUpdate()
        {
            RefreshConditionalCards();
            if (row == null || resolveTarget == null) return;
            if (DLWCollapsibleHudColumns.IsGuideTutorialActive || DLWCharacterQuickSlotsRuntime.IsMenuOverlayOpen)
            {
                row.gameObject.SetActive(false);
                return;
            }
            if (stationInformationLayout && infoWindow != null && infoWindow.activeSelf)
                LayoutStationInformation();
            RectTransform target = resolveTarget();
            if(target!=null)DLWStationSelectionCoordinator.Register(this,target,uiRoot);
            bool available = target != null && target.gameObject.activeInHierarchy && InRange(target) &&
                (availability == null || availability());
            if (informationOnly && available)
            {
                for (int i = 0; i < BoundActions.Count; i++)
                {
                    var bound = BoundActions[i];
                    if (bound != null && bound.resolveTarget != null && bound.resolveTarget() == target)
                    { available = false; break; }
                }
            }
            if (infoWindow != null && infoWindow.activeSelf && (!available || target != infoTarget)) CloseInfo();
            if (available && Time.unscaledTime >= nextTextRefresh)
            {
                nextTextRefresh = Time.unscaledTime + .25f;
                // Surface new error messages even though the old caption is no longer rendered.
                bool errorChanged = false;
                if (originalText != null)
                    for (int i = 0; i < originalText.Length; i++)
                    {
                        TMP_Text label = originalText[i];
                        if (label == null) continue;
                        if (label.text != observedText[i] && !string.IsNullOrWhiteSpace(label.text) &&
                            label.color.r > .7f && label.color.g < .5f && label.color.b < .55f) errorChanged = true;
                        observedText[i] = label.text;
                    }
                if (errorChanged && currentInfo == null) ShowError();
                if (infoWindow != null && infoWindow.activeSelf && errorSnapshot == null)
                    RefreshInformationText();
            }
            bool managed=!bottomStationRestore&&DLWStationSelectionCoordinator.IsManaged(target);
            bool visible = !managed&&available && IsPreferredActionRow(target) && questFromInformation == null && currentInfo == null && !DLWGameplayModalGuard.HasVisibleModalExcept(DLWQuestNavigationLesson.ActiveOverlay);
            if (row.gameObject.activeSelf != visible) row.gameObject.SetActive(visible);
            if (!visible) { slumsActionsExpanded = false; return; }
            LayoutRow();
            displayedTarget = target;
            Transform worldBranch=target;
            while(worldBranch.parent!=null && worldBranch.parent!=uiRoot) worldBranch=worldBranch.parent;
            if(worldBranch.parent==uiRoot && row.GetSiblingIndex()<=worldBranch.GetSiblingIndex())
                row.SetSiblingIndex(worldBranch.GetSiblingIndex()+1);
            if(bottomStationRestore)PositionBottomStationRestore();
            else
            {
                Vector3 center = uiRoot.InverseTransformPoint(target.TransformPoint(target.rect.center));
                row.localPosition = new Vector3(center.x, center.y, 0f);
            }
            if (progressDisplay != null && progressSource != null)
            {
                float value = Mathf.Clamp01(progressSource.fillAmount);
                progressDisplay.gameObject.SetActive(value > 0f);
                RectTransform progressRect = progressDisplay.rectTransform;
                progressRect.anchorMin = progressRect.anchorMax = new Vector2(0f, 0f);
                progressRect.pivot = new Vector2(0f, 1f);
                progressRect.anchoredPosition = new Vector2(0f, -8f);
                progressRect.sizeDelta = new Vector2(row.rect.width * value, 5f);
            }
            for (int i = 0; i < actions.Count; i++)
            {
                Button source = actions[i].Source;
                actions[i].Proxy.interactable = source != null && source.isActiveAndEnabled && source.IsInteractable();
            }
            TryStartFirstHiveActionLesson(target);
        }

        private void OpenInfo()
        {
            RefreshConditionalCards();
            RectTransform target = resolveTarget();
            bool selected=DLWStationSelectionCoordinator.IsSelected(target);
            string feedback=selectionFeedback;selectionFeedback=null;
            if (target == null || (!InRange(target)&&!selected&&string.IsNullOrWhiteSpace(feedback))) return;
            if(selected)DLWStationSelectionCoordinator.ReleaseFocusForAction(target);
            if (infoWindow == null) BuildInfoWindow();
            if (currentInfo != null && currentInfo != infoWindow)
            {
                foreach (var existing in BoundActions)
                    if (existing != null && existing.infoWindow == currentInfo) { existing.CloseInfo(); break; }
                if (currentInfo != null) currentInfo.SetActive(false);
            }
            infoTarget = target;
            errorSnapshot = feedback;
            RefreshInformationText();
            if(!string.IsNullOrWhiteSpace(feedback)&&infoText!=null)infoText.text=feedback;
            infoWindow.SetActive(true);
            if (selectedInformationText != null) SelectInformation(-1);
            if (stationInformationLayout) LayoutStationInformation();
            Canvas.ForceUpdateCanvases();
            var scroll = infoWindow.GetComponentInChildren<ScrollRect>(true);
            if (scroll != null) { scroll.StopMovement(); scroll.verticalNormalizedPosition = 1f; }
            infoWindow.transform.SetAsLastSibling();
            currentInfo = infoWindow;
            row.gameObject.SetActive(false);
        }

        private void RefreshInformationText()
        {
            if (refreshCustomInformation != null)
            {
                refreshCustomInformation();
                return;
            }
            string content = Information();
            if (infoText.text != content) infoText.text = content;
            if (infoTitle == null || !UsesSlumsInformation(infoTarget)) return;
            string localizedTitle = infoTarget.name == "DerelictHabitat_1"
                ? DLWCrewTavernRuntime.LastLightTitle : DLWMissingChildQuest.SlumsStationTitle(infoTarget.name);
            if (infoTitle.text != localizedTitle) infoTitle.text = localizedTitle;
        }

        private string Information()
        {
            var target = resolveTarget?.Invoke();
            if (UsesSlumsInformation(target))
            {
                return target.name == "DerelictHabitat_1"
                    ? DLWCrewTavernRuntime.LastLightLore : DLWMissingChildQuest.SlumsStationLore(target.name);
            }

            bool illustrated = questInformationPortrait != null || informationCards != null && informationCards.Length > 0;
            var text = new StringBuilder(illustrated ? "" : title ?? "Объект");
            if (!string.IsNullOrWhiteSpace(description))
            {
                if (text.Length > 0) text.Append("\n\n");
                text.Append(description);
            }
            if (originalText != null)
            {
                for (int i = 0; i < originalText.Length; i++)
                {
                    TMP_Text label = originalText[i];
                    if (label == null || string.IsNullOrWhiteSpace(label.text) || label.text == title) continue;
                    if (informationCards != null && informationCards.Length > 0 &&
                        !(label.color.r > .7f && label.color.g < .5f && label.color.b < .55f)) continue;
                    text.Append("\n\n").Append(label.text);
                }
            }
            for (int i = 0; i < actions.Count; i++)
                if (!string.IsNullOrWhiteSpace(actions[i].Description)) text.Append("\n\n").Append(actions[i].Description);
            return text.ToString();
        }

        private void BuildInfoWindow()
        {
            if (buildCustomInformation != null)
            {
                infoWindow = buildCustomInformation(CloseInfo);
                return;
            }
            var backdrop = new GameObject("ObjectInformation", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)backdrop.transform;
            rect.SetParent(uiRoot, false);
            Stretch(rect);
            backdrop.GetComponent<Image>().color = new Color(0f, .01f, .02f, .8f);
            if (stationInformationLayout)
            {
                // Only the central panel receives input; the surrounding HUD stays visible and usable.
                backdrop.GetComponent<Image>().color = Color.clear;
                backdrop.GetComponent<Image>().raycastTarget = false;
            }
            infoWindow = backdrop;
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            var panelRect = (RectTransform)panel.transform;
            infoPanel = panelRect;
            panelRect.SetParent(rect, false);
            panelRect.anchorMin = new Vector2(.16f, .15f);
            panelRect.anchorMax = new Vector2(.84f, .85f);
            panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;
            DLWPhoneHudStyle.ApplyGlass(panel.GetComponent<Image>());
            if (stationInformationLayout) BuildStationInfoBackdrop(panelRect);
            Button close = IconButton(panelRect, "Close", "close", new Color(1f, .4f, .3f), CloseInfo);
            RectTransform closeRect = (RectTransform)close.transform;
            closeRect.anchorMin = closeRect.anchorMax = new Vector2(.5f, 0f);
            closeRect.pivot = new Vector2(.5f, 0f);
            closeRect.anchoredPosition = new Vector2(0f, 16f);
            closeRect.sizeDelta = new Vector2(64f, 64f);
            if (questFromInformation != null)
            {
                closeRect.anchoredPosition = new Vector2(-42f, 16f);
                Button quest = IconButton(panelRect, "QuestDialogue", "quest-active", Gold, () =>
                {
                    CloseInfo();
                    questFromInformation();
                });
                var questRect = (RectTransform)quest.transform;
                questRect.anchorMin = questRect.anchorMax = new Vector2(.5f, 0f);
                questRect.pivot = new Vector2(.5f, 0f);
                questRect.anchoredPosition = new Vector2(42f, 16f);
                questRect.sizeDelta = new Vector2(64f, 64f);
            }
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            RectTransform view = (RectTransform)viewport.transform;
            informationViewport = view;
            view.SetParent(panelRect, false);
            Stretch(view);
            view.offsetMin = new Vector2(28f, 96f);
            view.offsetMax = new Vector2(-28f, -96f);
            if (questInformationPortrait != null)
            {
                DLWDialoguePortraitFrame.CreateImperialForPanel(panelRect, questInformationPortrait);
                view.anchorMin = new Vector2(.34f,0f);
                view.anchorMax = new Vector2(1f,.82f);
                view.offsetMax = new Vector2(-32f,0f);
                infoTitle = DLWObjectWindowUi.Label(panelRect, "QuestShipTitle", title, 42f,
                    new Vector2(.10f,.84f), new Vector2(.90f,.98f));
                infoTitle.color = Gold;
                infoTitle.fontStyle = FontStyles.Bold;
                infoTitle.alignment = TextAlignmentOptions.Center;
            }
            viewport.GetComponent<Image>().color = Color.clear;
            var content = new GameObject("Information", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(ContentSizeFitter));
            var contentRect = (RectTransform)content.transform;
            contentRect.SetParent(view, false);
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = Vector2.one;
            contentRect.pivot = new Vector2(.5f, 1f);
            contentRect.sizeDelta = Vector2.zero;
            infoText = content.GetComponent<TextMeshProUGUI>();
            infoText.fontSize = stationInformationLayout ? 44f : questInformationPortrait != null ? 36f : 26f;
            if (questInformationPortrait != null) MainLobbyButtonStyle.ApplyFont(infoText);
            if (stationInformationLayout)
            {
                MainLobbyButtonStyle.ApplyFont(infoText);
                infoText.lineSpacing = 12f;
                infoText.enableAutoSizing = false;
            }
            infoText.color = new Color(.85f, .93f, .95f);
            infoText.raycastTarget = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect scroll = viewport.GetComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = contentRect;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            if (UsesSlumsInformation(resolveTarget?.Invoke()) && (informationCards == null || informationCards.Length == 0))
            {
                var heading = DLWObjectWindowUi.Label(panelRect, "InformationTitle", title, 44f,
                    new Vector2(.08f,.85f), new Vector2(.92f,.98f));
                infoTitle = heading;
                heading.color = Gold;
                heading.alignment = TextAlignmentOptions.Center;
                heading.fontStyle = FontStyles.Bold;
                view.anchorMax = new Vector2(1f,.83f);
                view.offsetMax = new Vector2(-28f,0f);
                if (resolveTarget?.Invoke()?.name == DLWMissingChildQuest.PersonalHangarStationId)
                {
                    view.anchorMin = new Vector2(0f,.40f);
                    view.offsetMin = new Vector2(28f,0f);
                    DLWObjectWindowUi.AddAirlockBenefits(panelRect, new Vector2(.05f,.17f), new Vector2(.95f,.365f));
                }
            }
            if (informationCards != null && informationCards.Length > 0)
            {
                view.offsetMax = new Vector2(-28f, -250f);
                var heading = new GameObject("InformationTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
                heading.transform.SetParent(panelRect, false);
                var headingRect = (RectTransform)heading.transform;
                headingRect.anchorMin = new Vector2(0f, 1f);
                headingRect.anchorMax = Vector2.one;
                headingRect.pivot = new Vector2(.5f, 1f);
                headingRect.offsetMin = new Vector2(28f, -86f);
                headingRect.offsetMax = new Vector2(-28f, -20f);
                var headingText = heading.GetComponent<TextMeshProUGUI>();
                infoTitle = headingText;
                headingText.text = title;
                headingText.fontSize = 36f;
                headingText.enableAutoSizing = false;
                headingText.fontStyle = FontStyles.Bold;
                headingText.color = Gold;
                headingText.alignment = UsesSlumsInformation(resolveTarget?.Invoke())
                    ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
                headingText.raycastTarget = false;
                MainLobbyButtonStyle.ApplyFont(headingText);
                for (int i = 0; i < informationCards.Length; i++)
                {
                    var card = informationCards[i];
                    if (card == null) { informationButtons.Add(null); continue; }
                    var item = new GameObject("ServiceSymbol", typeof(RectTransform));
                    var itemRect = (RectTransform)item.transform;
                    itemRect.SetParent(panelRect, false);
                    float center = (i + .5f) / informationCards.Length;
                    itemRect.anchorMin = itemRect.anchorMax = new Vector2(center, 1f);
                    itemRect.pivot = new Vector2(.5f, 1f);
                    itemRect.anchoredPosition = new Vector2(0f, -98f);
                    itemRect.sizeDelta = new Vector2(210f, showConditionalCards!=null?152f:128f);
                    int cardIndex = i;
                    Button icon = IconButton(itemRect, "ServiceButton", card.IconKey ?? "info", Cyan,
                        () => SelectInformation(cardIndex));
                    var iconRect = (RectTransform)icon.transform;
                    iconRect.anchorMin = iconRect.anchorMax = new Vector2(.5f, 1f);
                    iconRect.pivot = new Vector2(.5f, 1f);
                    iconRect.anchoredPosition = Vector2.zero;
                    iconRect.sizeDelta = stationInformationLayout ? new Vector2(132f, 132f) : new Vector2(88f, 88f);
                    if(!string.IsNullOrEmpty(card.ElementSymbol))
                    {
                        var drawing=icon.transform.Find("Icon");
                        Image elementImage=drawing!=null?drawing.GetComponent<Image>():null;
                        if(elementImage==null || !DLWElementIconCatalog.Apply(elementImage,card.AtomicNumber))
                        {
                            if(drawing!=null) drawing.gameObject.SetActive(false);
                            var symbol=DLWIceStationWindow.Text(icon.transform,"ElementSymbol",card.ElementSymbol,40f,new Vector2(.15f,.12f),new Vector2(.9f,.78f));
                            symbol.alignment=TextAlignmentOptions.Center; symbol.color=Gold;
                            DLWIceStationWindow.Text(icon.transform,"AtomicNumber",card.AtomicNumber,17f,new Vector2(.12f,.68f),new Vector2(.45f,.94f));
                        }
                    }
                    if (stationInformationLayout)
                        ((RectTransform)icon.transform.Find("Icon")).sizeDelta = new Vector2(76f, 76f);
                    informationButtons.Add(icon);
                    if (stationInformationLayout) continue;
                    var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                    label.transform.SetParent(itemRect, false);
                    var labelRect = (RectTransform)label.transform;
                    Stretch(labelRect);
                    labelRect.offsetMin = Vector2.zero;
                    labelRect.offsetMax = new Vector2(0f, -96f);
                    var text = label.GetComponent<TextMeshProUGUI>();
                    text.text = card.Title;
                    text.fontSize = 32f;
                    if(showConditionalCards!=null)
                    {
                        labelRect.anchorMin=new Vector2(.5f,0); labelRect.anchorMax=new Vector2(.5f,1);
                        labelRect.sizeDelta=new Vector2(110f,-96f); labelRect.anchoredPosition=new Vector2(0,-48f);
                        text.fontSize=22f;
                    }
                    text.color = Cyan;
                    text.alignment = TextAlignmentOptions.Top;
                    text.raycastTarget = false;
                    MainLobbyButtonStyle.ApplyFont(text);
                }
                var selectedView = new GameObject("SelectedServiceViewport", typeof(RectTransform), typeof(Image),
                    typeof(RectMask2D), typeof(ScrollRect));
                selectedInformationViewport = (RectTransform)selectedView.transform;
                selectedInformationViewport.SetParent(panelRect, false);
                selectedInformationViewport.anchorMin = new Vector2(0f, 1f);
                selectedInformationViewport.anchorMax = Vector2.one;
                selectedInformationViewport.offsetMin = new Vector2(28f, -484f);
                selectedInformationViewport.offsetMax = new Vector2(-28f, -244f);
                selectedView.GetComponent<Image>().color = Color.clear;
                var selected = new GameObject("SelectedServiceDescription", typeof(RectTransform), typeof(TextMeshProUGUI),
                    typeof(ContentSizeFitter));
                selected.transform.SetParent(selectedInformationViewport, false);
                var selectedRect = (RectTransform)selected.transform;
                selectedRect.anchorMin = new Vector2(0f, 1f);
                selectedRect.anchorMax = Vector2.one;
                selectedRect.pivot = new Vector2(.5f, 1f);
                selectedRect.sizeDelta = Vector2.zero;
                selectedInformationText = selected.GetComponent<TextMeshProUGUI>();
                selectedInformationText.color = new Color(.85f, .93f, .95f);
                selectedInformationText.fontSize = 36f;
                selectedInformationText.enableAutoSizing = false;
                selectedInformationText.raycastTarget = false;
                selected.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                var selectedScroll = selectedView.GetComponent<ScrollRect>();
                selectedScroll.viewport = selectedInformationViewport;
                selectedScroll.content = selectedRect;
                selectedScroll.horizontal = false;
                selectedScroll.movementType = ScrollRect.MovementType.Clamped;
                MainLobbyButtonStyle.ApplyFont(selectedInformationText);
                selectedView.SetActive(false);
                infoText.fontSize = stationInformationLayout ? 44f : 36f;
                infoText.lineSpacing = stationInformationLayout ? 12f : 0f;
                infoText.enableAutoSizing = false;
                MainLobbyButtonStyle.ApplyFont(infoText);
            }
        }
        private void BuildStationInfoBackdrop(RectTransform parent)
        {
            if (string.IsNullOrEmpty(informationBackgroundResource)) return;
            Texture2D texture = global::DownloadedResources.Load<Texture2D>(informationBackgroundResource);
            if (texture == null) return;
            parent.GetComponent<Image>().color = Color.clear;
            var root = new GameObject("StationInfoBackdrop", typeof(RectTransform), typeof(Image), typeof(Mask));
            root.transform.SetParent(parent, false);
            Stretch((RectTransform)root.transform);
            Image silhouette = root.GetComponent<Image>();
            DLWPhoneHudStyle.Round(silhouette, 16f, Color.clear);
            silhouette.GetComponent<Outline>().enabled = false;
            silhouette.raycastTarget = false;
            root.GetComponent<Mask>().showMaskGraphic = false;
            var art = new GameObject("StationExterior", typeof(RectTransform), typeof(RawImage));
            art.transform.SetParent(root.transform, false);
            Stretch((RectTransform)art.transform);
            RawImage image = art.GetComponent<RawImage>();
            image.texture = texture;
            image.uvRect = new Rect(10f / 1672f, 14f / 941f, 1652f / 1672f, 917f / 941f);
            image.color = new Color(.6f, .6f, .6f, 1f);
            image.raycastTarget = false;
            DLWDialoguePortraitFrame.DecorateStationSurface(parent);
        }

        private void SelectInformation(int index)
        {
            selectedInformationIndex = index == selectedInformationIndex ? -1 : index;
            bool show = selectedInformationIndex >= 0 && informationCards != null &&
                selectedInformationIndex < informationCards.Length && informationCards[selectedInformationIndex] != null;
            selectedInformationViewport.gameObject.SetActive(show);
            if (show) selectedInformationText.text = (stationInformationLayout
                ? "<b>" + informationCards[selectedInformationIndex].Title + "</b>\n" : "") +
                informationCards[selectedInformationIndex].Description;
            informationViewport.offsetMax = new Vector2(-28f, show ? -500f : -250f);
            if (show)
            {
                Canvas.ForceUpdateCanvases();
                var selectedScroll = selectedInformationViewport.GetComponent<ScrollRect>();
                selectedScroll.StopMovement();
                selectedScroll.verticalNormalizedPosition = 1f;
            }
            for (int i = 0; i < informationButtons.Count; i++)
            {
                if (informationButtons[i] == null) continue;
                Image icon = informationButtons[i].transform.Find("Icon").GetComponent<Image>();
                icon.color = show && i == selectedInformationIndex ? Gold : Cyan;
            }
        }
        private void LayoutStationInformation()
        {
            if (uiRoot == null || infoPanel == null) return;
            if (informationPhone == null)
            {
                informationPhone = uiRoot.Find("MobileHudSafeArea/Phone390Layout") as RectTransform;
                if (informationPhone != null)
                {
                    informationSideControls[0] = informationPhone.Find("CharacterQuickSlotsLeft") as RectTransform;
                    informationSideControls[1] = informationPhone.Find("CharacterQuickSlotsRight") as RectTransform;
                    informationSideControls[2] = informationPhone.Find("HudLeftColumn/Drawer") as RectTransform;
                    informationSideControls[3] = informationPhone.Find("HudRightColumn/Drawer") as RectTransform;
                    informationSideControls[4] = informationPhone.Find("SystemDetail") as RectTransform;
                }
            }
            Rect available = uiRoot.rect;
            float gap = 12f;
            if (informationPhone != null && informationPhone.rect.height > 0f)
            {
                Rect phoneBounds = InformationBounds(informationPhone);
                available = Rect.MinMaxRect(Mathf.Max(available.xMin, phoneBounds.xMin),
                    Mathf.Max(available.yMin, phoneBounds.yMin), Mathf.Min(available.xMax, phoneBounds.xMax),
                    Mathf.Min(available.yMax, phoneBounds.yMax));
                gap = phoneBounds.height * (6f / 390f);
            }
            float left = available.xMin + gap, right = available.xMax - gap;
            for (int i = 0; i < informationSideControls.Length; i++)
            {
                RectTransform control = informationSideControls[i];
                if (control == null || !control.gameObject.activeInHierarchy) continue;
                Rect bounds = InformationBounds(control);
                if (bounds.yMax <= available.yMin || bounds.yMin >= available.yMax) continue;
                if (i == 0 || i == 2) left = Mathf.Max(left, bounds.xMax + gap);
                else right = Mathf.Min(right, bounds.xMin - gap);
            }
            // Rects are measured in the safe-area coordinate space, including the phone HUD scale.
            // Do not steal sibling order from HUD drawers that the player opens over this window.
            infoPanel.anchorMin = Vector2.zero;
            infoPanel.anchorMax = Vector2.one;
            infoPanel.offsetMin = new Vector2(left - uiRoot.rect.xMin, available.yMin + gap - uiRoot.rect.yMin);
            infoPanel.offsetMax = new Vector2(right - uiRoot.rect.xMax, available.yMax - gap - uiRoot.rect.yMax);
        }

        private Rect InformationBounds(RectTransform target)
        {
            target.GetWorldCorners(informationCorners);
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < informationCorners.Length; i++)
            {
                Vector2 point = uiRoot.InverseTransformPoint(informationCorners[i]);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        private void CloseInfo()
        {
            errorSnapshot = null;
            if (currentInfo == infoWindow) currentInfo = null;
            if (infoWindow != null) infoWindow.SetActive(false);
        }

        private void OnDisable()
        {
            if (row != null) row.gameObject.SetActive(false);
            CloseInfo();
        }

        private void OnDestroy()
        {
            BoundActions.Remove(this);
            CloseInfo();
            if (row != null) Destroy(row.gameObject);
            if (infoWindow != null) Destroy(infoWindow);
        }

        internal static Button IconButton(RectTransform parent, string name, string key, Color color,
            UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            var graphic = go.GetComponent<Image>();
            bool questMarker = key == "quest-available" || key == "quest-active";
            if (questMarker)
            {
                // Glass artwork has translucent pixels; keep a solid surface beneath it.
                graphic.color = new Color(.025f, .045f, .065f, 1f);
                DLWPhoneHudStyle.Round(graphic, 12f, new Color(.35f, .65f, .75f, 1f));
                var glass = new GameObject("GlassSurface", typeof(RectTransform), typeof(Image));
                glass.transform.SetParent(rect, false);
                Stretch((RectTransform)glass.transform);
                var surface = glass.GetComponent<Image>();
                DLWPhoneHudStyle.ApplyGlass(surface);
                surface.raycastTarget = false;
            }
            else DLWPhoneHudStyle.ApplyGlass(graphic);
            var button = go.GetComponent<Button>();
            button.targetGraphic = graphic;
            button.onClick.AddListener(action);
            Image icon = DLWPhoneHudStyle.Icon(rect, key, color, 42f, 0f, "Icon");
            icon.sprite = DLWPhoneHudStyle.GetIcon(key, simple: true);
            icon.color = color;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(.5f, .5f);
            icon.rectTransform.anchoredPosition = Vector2.zero;
            icon.raycastTarget = false;
            return button;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
    /// <summary>Shared tab markers: active quest left, available quest right.</summary>
    internal sealed class DLWQuestTabIndicators : MonoBehaviour
    {
        private Func<bool> available,activeQuest,workAvailable,workDailyBonus,activeWork;
        private Image activeIcon,availableIcon,workIcon,activeWorkIcon;
        private TMP_Text workLabel;
        internal bool CompactBadges;
        private bool nudge;
        private float nudgeCycleStartedAt;
        private bool hadMarker;
        private TMP_Text highlightedLabel;
        private Color restingLabelColor;
        internal void Configure(Button tab,Func<bool> canAccept,Func<bool> hasActive,bool animate,bool rightAligned)
        {
            available=canAccept;activeQuest=hasActive;
            nudge=animate;
            if (nudge && highlightedLabel == null)
            {
                highlightedLabel = tab.GetComponentInChildren<TMP_Text>(true);
                if (highlightedLabel != null) restingLabelColor = highlightedLabel.color;
            }
            if(activeIcon==null)
            {
                var gold = new Color(1f,.78f,.3f);
                activeIcon = rightAligned
                    ? Create(tab, "ActiveQuestRight", "quest-active", gold, .815f, .875f)
                    : Create(tab, "ActiveQuestLeft", "quest-active", gold, .035f, .17f);
                availableIcon = Create(tab, "AvailableQuestRight", "quest-available", gold,
                    rightAligned ? .89f : .83f, rightAligned ? .95f : .965f);
                if (!rightAligned)
                {
                    var label = tab.GetComponentInChildren<TMP_Text>(true);
                    if (label != null)
                    {
                        label.rectTransform.anchorMin = new Vector2(.18f,0f);
                        label.rectTransform.anchorMax = new Vector2(.82f,1f);
                        label.rectTransform.offsetMin = new Vector2(2f,3f);
                        label.rectTransform.offsetMax = new Vector2(-2f,-3f);
                    }
                }
            }
            Refresh();
        }
        internal void ConfigureWork(Button tab, Func<bool> hasWork, Func<bool> hasDailyBonus, string iconKey, bool preserveLayout)
        {
            workAvailable = hasWork;
            workDailyBonus = hasDailyBonus;
            workLabel = preserveLayout ? null : tab.GetComponentInChildren<TMP_Text>(true);
            if (workIcon == null)
                workIcon = Create(tab, "WorkAvailableRight", iconKey, DLWObjectActionRuntime.WorkMarkerColor, .83f, .965f);
            Refresh();
        }
        internal void ConfigureActiveWork(Button card, Func<bool> hasActiveWork)
        {
            activeWork = hasActiveWork;
            if (activeWorkIcon == null)
                activeWorkIcon = Create(card, "ActiveWorkRight", "quest-active", DLWObjectActionRuntime.WorkMarkerColor, .735f, .80f);
            Refresh();
        }
        private static Image Create(Button tab,string name,string key,Color color,float min,float max)
        {
            var icon=DLWPhoneHudStyle.Icon(tab.image.rectTransform,key,color,30,0,name);
            icon.rectTransform.anchorMin=new Vector2(min,.18f);icon.rectTransform.anchorMax=new Vector2(max,.82f);
            icon.rectTransform.offsetMin=icon.rectTransform.offsetMax=Vector2.zero;
            icon.preserveAspect=true;icon.raycastTarget=false;
            return icon;
        }
        private void LateUpdate()=>Refresh();
        private void Refresh()
        {
            bool showActive=activeQuest?.Invoke()==true,showAvailable=available?.Invoke()==true;
            if(activeIcon!=null&&activeIcon.gameObject.activeSelf!=showActive)activeIcon.gameObject.SetActive(showActive);
            if(availableIcon!=null&&availableIcon.gameObject.activeSelf!=showAvailable)availableIcon.gameObject.SetActive(showAvailable);
            if (activeWorkIcon != null)
            {
                bool visible = activeWork?.Invoke() == true;
                if (activeWorkIcon.gameObject.activeSelf != visible) activeWorkIcon.gameObject.SetActive(visible);
                if (visible)
                {
                    float x = showActive ? .735f : showAvailable ? .815f : .89f;
                    activeWorkIcon.rectTransform.anchorMin = new Vector2(x,.18f);
                    activeWorkIcon.rectTransform.anchorMax = new Vector2(x + .06f,.82f);
                }
            }
            bool showWork = workAvailable?.Invoke() == true;
            if (workIcon != null)
            {
                if (workIcon.gameObject.activeSelf != showWork) workIcon.gameObject.SetActive(showWork);
                if (showWork)
                {
                    workIcon.color = workDailyBonus?.Invoke() == true
                        ? DLWObjectActionRuntime.DailyWorkMarkerColor : DLWObjectActionRuntime.WorkMarkerColor;
                    workIcon.rectTransform.anchorMin = new Vector2(showAvailable ? .715f : .83f, .18f);
                    workIcon.rectTransform.anchorMax = new Vector2(showAvailable ? .825f : .965f, .82f);
                }
                if (workLabel != null)
                {
                    float left = activeIcon != null || showWork ? .18f : .035f;
                    float right = showWork && showAvailable ? .70f : activeIcon != null || showWork ? .82f : .965f;
                    workLabel.rectTransform.anchorMin = new Vector2(left, 0f);
                    workLabel.rectTransform.anchorMax = new Vector2(right, 1f);
                }
            }
            if (CompactBadges)
            {
                int slot = 0;
                PlaceBadge(activeIcon, ref slot);
                PlaceBadge(availableIcon, ref slot);
                PlaceBadge(activeWorkIcon, ref slot);
                PlaceBadge(workIcon, ref slot);
            }
            if (nudge)
            {
                const float interval = 3f;
                const float duration = .35f;
                bool hasMarker = showAvailable || showActive;
                if (hasMarker && !hadMarker) nudgeCycleStartedAt = Time.unscaledTime;
                hadMarker = hasMarker;
                float phase = (Time.unscaledTime - nudgeCycleStartedAt) % interval;
                float progress = Mathf.Clamp01((phase - (interval - duration)) / duration);
                float angle = 5f * Mathf.Sin(progress * 4f * Mathf.PI) * Mathf.Sin(progress * Mathf.PI);
                activeIcon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, showActive ? angle : 0f);
                availableIcon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, showAvailable ? angle : 0f);
                if (highlightedLabel != null)
                    highlightedLabel.color = hasMarker ? new Color(1f,.78f,.3f) : restingLabelColor;
            }
        }
        private static void PlaceBadge(Image marker, ref int slot)
        {
            if (marker == null || !marker.gameObject.activeSelf) return;
            var rect = marker.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.sizeDelta = new Vector2(26f, 26f);
            rect.anchoredPosition = new Vector2(2f - 28f * slot++, -3f);
        }
        private void OnDisable()
        {
            hadMarker = false;
            if (activeIcon != null) activeIcon.rectTransform.localRotation = Quaternion.identity;
            if (availableIcon != null) availableIcon.rectTransform.localRotation = Quaternion.identity;
        }
    }

    /// <summary>Resolves the canonical periodic-table artwork by atomic number.</summary>
    internal static class DLWElementIconCatalog
    {
        private const string Root = "DynastyLegacy/UI/ElementIcons/Sheets/";

        internal static bool TryGet(string atomicNumber, out Sprite sprite)
        {
            sprite = null;
            return int.TryParse(atomicNumber, System.Globalization.NumberStyles.Integer,
                       System.Globalization.CultureInfo.InvariantCulture, out int number) && TryGet(number, out sprite);
        }

        internal static bool TryGet(int atomicNumber, out Sprite sprite)
        {
            sprite = null;
            if (atomicNumber < 1 || atomicNumber > 118) return false;
            if (atomicNumber == 118)
            {
                sprite = global::DownloadedResources.Load<Sprite>(Root + "dlw_element_118_og_v1");
                return sprite != null;
            }

            int sheetStart = ((atomicNumber - 1) / 9) * 9 + 1;
            int sheetEnd = sheetStart + 8;
            int spriteIndex = atomicNumber - sheetStart;
            string sheetName = $"dlw_elements_{sheetStart:000}_{sheetEnd:000}_v1";
            string spriteName = sheetName + "_" + spriteIndex;
            Sprite[] sprites = global::DownloadedResources.LoadAll<Sprite>(Root + sheetName);
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] != null && sprites[i].name == spriteName)
                {
                    sprite = sprites[i];
                    return true;
                }
            }
            return false;
        }

        internal static bool Apply(Image image, string atomicNumber)
        {
            if (image == null || !TryGet(atomicNumber, out Sprite sprite)) return false;
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = true;
            return true;
        }

        internal static Image Create(Transform parent, string name, string atomicNumber)
        {
            if (parent == null || !TryGet(atomicNumber, out Sprite sprite)) return null;
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            root.transform.SetParent(parent, false);
            Image image = root.GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(.06f, .06f);
            rect.anchorMax = new Vector2(.94f, .94f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return image;
        }
    }

}
