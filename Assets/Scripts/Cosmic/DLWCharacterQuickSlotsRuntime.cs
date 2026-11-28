using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWCharacterQuickSlotsResponse
    {
        public bool success;
        public string error;
        public string characterId;
        public long revision;
        public string[] slots;
        public bool pendingSave;
        public int tutorialRewardSolars;
        public string tutorialStage;
        public int tutorialStageReward;
        public DLWOnlineImperialWalletSnapshot wallet;
    }

    [Serializable]
    internal sealed class DLWCharacterQuickSlotsRequest
    {
        public string token;
        public string characterId;
        public long expectedRevision;
        public string tutorialStage;
        public string[] slots;
    }

    /// <summary>Landscape shortcuts: corner menu actions and eleven slots per horizontal row.</summary>
    [DisallowMultipleComponent]
    internal sealed class DLWCharacterQuickSlotsRuntime : MonoBehaviour
    {
        private const string QuickSlotsPath = "/dynasty/world/characters/quick-slots";
        private const int SlotCount = 36;
        // Append new IDs rather than renumbering saved 28-slot layouts.
        private static readonly int[] TopSlots = { 28, 29, 14, 15, 16, 17, 18, 19, 20, 30, 31 };
        private static readonly int[] BottomSlots = { 32, 33, 21, 22, 23, 24, 25, 26, 27, 34, 35 };
        private readonly List<RectTransform> horizontalRows = new List<RectTransform>();
        private float lastRowWidth = -1f;
        private bool deferredDragEnd;
        private Transform raisedDragRoot;
        private int raisedDragRootIndex;
        private bool menuOverlayOpen;
        private bool? rowsVisible;
        private bool rowsRaisedForDrag;
        private static bool HasVisibleShortcut(string id)
        {
            if (current == null) return false;
            int index = Array.IndexOf(current.assignments, id);
            return index >= 0 && current.targets[index] != null;
        }
        internal static bool HasCameraShortcut => false;

        internal static bool IsCameraShortcutAt(RectTransform slot)
        {
            return false;
        }

        internal static RectTransform WorkspaceRoot => current != null ? current.phone : null;
        internal static bool IsDraggingShortcut => current!=null&&!string.IsNullOrEmpty(current.draggedTabId);
        internal static bool IsMenuOverlayOpen => current != null && current.menuOverlayOpen;
        internal static bool HasVoiceShortcut => HasVisibleShortcut(DLWProximityVoiceRuntime.ShortcutId);
        private readonly List<CanvasGroup> rowVisibility = new List<CanvasGroup>();
        internal static void SetMenuOverlay(bool open)
        {
            if(current==null)return;
            current.menuOverlayOpen=open;
            current.RefreshRowVisibility();
        }
        private void RefreshRowVisibility()
        {
            bool draggingNow=!string.IsNullOrEmpty(draggedTabId);
            bool visible=!(menuOverlayOpen||DLWGameplayModalGuard.HasVisibleModal)||draggingNow;
            if(rowsVisible==visible && rowsRaisedForDrag==draggingNow)return;
            rowsVisible=visible;
            foreach(CanvasGroup row in rowVisibility)
            {
                row.alpha=visible?1f:0f;row.interactable=visible;row.blocksRaycasts=visible;
                if(draggingNow && !rowsRaisedForDrag)row.transform.SetAsLastSibling();
            }
            rowsRaisedForDrag=draggingNow;
        }
        private RectTransform leftRow, rightRow;
        private RectTransform bottomRow, topRow;

        internal static float FlightReadoutOffset(RectTransform parent)
        {
            if (parent == null || current == null || current.bottomRow == null ||
                current.gameObject.scene != parent.gameObject.scene) return 160f;
            var row = current.bottomRow;
            float top = parent.InverseTransformPoint(row.TransformPoint(new Vector3(0f,row.rect.yMax,0f))).y
                - parent.rect.yMin;
            return Mathf.Max(160f,top + 48f);
        }
        internal static bool TryGetFlightReadoutBounds(RectTransform parent, out Rect bounds)
        {
            bounds = default;
            if (parent == null || current == null || current.leftRow == null || current.rightRow == null ||
                current.bottomRow == null || current.topRow == null ||
                current.gameObject.scene != parent.gameObject.scene) return false;
            Vector3 Point(RectTransform row, float x, float y) =>
                parent.InverseTransformPoint(row.TransformPoint(new Vector3(x, y, 0f)));
            RectTransform top = current.topRow;
            // Side columns are retired. The workspace spans the full HUD width
            // between the top character row and bottom skill row.
            float left = Point(current.phone, current.phone.rect.xMin, 0f).x + 12f;
            float right = Point(current.phone, current.phone.rect.xMax, 0f).x - 12f;
            float bottom = Point(current.bottomRow, 0f, current.bottomRow.rect.yMax).y + 12f;
            float upper = Point(top, 0f, top.rect.yMin).y - 12f;
            bounds = Rect.MinMaxRect(left, bottom, right, upper);
            return right > left && upper > bottom;
        }

        private Canvas hudCanvas;
        private void LateUpdate()
        {
            if (deferredDragEnd) EndDrag();
            if (phone == null) return;
            RefreshRowVisibility();
            AlignSideRowsToScreen();
            AnimateShortcutRows();
            if (Mathf.Approximately(lastRowWidth, phone.rect.width)) return;
            lastRowWidth = phone.rect.width;
            // Leave both 48-unit side columns and a gap clear on narrow landscape screens.
            float scale = Mathf.Clamp((lastRowWidth - 128f) / 568f, .1f, 1f);
            foreach (RectTransform row in horizontalRows) row.localScale = Vector3.one * scale;
        }
        private void AlignSideRowsToScreen()
        {
            if (leftRow == null || rightRow == null || Screen.width <= 0 || Screen.height <= 0) return;
            if (hudCanvas == null) hudCanvas = phone.GetComponentInParent<Canvas>();
            if (hudCanvas == null) return;
            Camera camera = hudCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : hudCanvas.worldCamera;
            Rect safe = LandscapeUiFrame.SymmetricSafeArea(Screen.safeArea);
            // Convert physical edges directly: ancestor composition frames must not
            // add their own horizontal gutter to the gameplay shortcuts.
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(phone,
                new Vector2(safe.xMin + 4f, safe.center.y), camera, out Vector2 left) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(phone,
                new Vector2(safe.xMax - 4f, safe.center.y), camera, out Vector2 right)) return;
            leftRow.anchoredPosition = new Vector2(left.x - phone.rect.xMin, leftRow.anchoredPosition.y);
            rightRow.anchoredPosition = new Vector2(right.x - phone.rect.xMax, rightRow.anchoredPosition.y);
        }
        private static bool IsTopSlot(int index) => index >= 14 && index < 21 || index >= 28 && index < 32;
        private static bool IsBottomSlot(int index) => index >= 21 && index < 28 || index >= 32 && index < SlotCount;
        private static string LockKey => "DynastyLegacy.QuickSlots.Locked." + DLWOnlineCharacterRosterService.ActiveCharacterId;
        internal static bool LayoutLocked => PlayerPrefs.GetInt(LockKey, 0) != 0;
        internal static void ToggleLayoutLock()
        {
            bool locked = !LayoutLocked;
            if (current != null) current.EndDrag();
            PlayerPrefs.SetInt(LockKey, locked ? 1 : 0);
            PlayerPrefs.Save();
        }
        // Stable IDs: character:<id>, item:<instanceId>, skill:<skillId>.
        // Item/skill actions are registered by their owning gameplay services when implemented.
        internal static bool CanPlaceShortcut(string id, int index)
        {
            if (string.IsNullOrEmpty(id)) return true;
            if (index < 0 || index >= SlotCount) return false;
            if (id == "menu") return index == 0;
            if (id == "systems") return index == 7;
            if (index < 14) return false;
            if (id.StartsWith("item:", StringComparison.Ordinal) || id.StartsWith("skill:", StringComparison.Ordinal)) return IsBottomSlot(index);
            return !IsTopSlot(index) || id.StartsWith("character:", StringComparison.Ordinal);
        }
        private RectTransform trash;
        private int draggedSlot = -1;
        private int generation;

        internal static bool TryGetEffectsColumnTop(out Vector3 position)
        {
            position = Vector3.zero;
            if (current == null || current.targets[0] == null || current.targets[TopSlots[0]] == null ||
                !current.targets[0].gameObject.activeInHierarchy) return false;
            RectTransform menu = (RectTransform)current.targets[0].transform;
            RectTransform firstCharacter = (RectTransform)current.targets[TopSlots[0]].transform;
            Vector3 menuRight = menu.TransformPoint(new Vector3(menu.rect.xMax, menu.rect.yMax));
            Vector3 slotsLeft = firstCharacter.TransformPoint(new Vector3(firstCharacter.rect.xMin, firstCharacter.rect.yMax));
            position = new Vector3((menuRight.x + slotsLeft.x) * .5f, menuRight.y, menuRight.z);
            return true;
        }

        internal static void RegisterDock(Button button, string id, string title, string icon)
        {
            if (current == null) return;
            current.tabs[id] = new TabEntry { Id = id, Title = title, IconKey = icon, Button = button };
            current.RefreshVisuals();
        }

        private void Defaults()
        {
            Array.Clear(assignments, 0, assignments.Length);
            assignments[0] = "menu";
            assignments[7] = "systems";
            EnsureDefaultCharacter();
        }

        private bool EnsureDefaultCharacter()
        {
            foreach (int i in TopSlots) if (!string.IsNullOrEmpty(assignments[i])) return false;
            string id = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (string.IsNullOrEmpty(id)) return false;
            assignments[14] = "character:" + id;
            return true;
        }
        private static readonly Color Gold = new Color(0.86f, 0.73f, 0.45f, 1f);
        private static readonly Color Cyan = new Color(0.47f, 0.86f, 0.9f, 1f);

        private sealed class TabEntry
        {
            internal string Id;
            internal string Title;
            internal string IconKey;
            internal Button Button;
            internal Action Action;
            internal Sprite Portrait;
            internal Sprite Frame, Background;
        }

        private static DLWCharacterQuickSlotsRuntime current;
        internal static event Action Ready;
        private readonly Dictionary<string, TabEntry> tabs = new Dictionary<string, TabEntry>();
        private readonly string[] assignments = new string[SlotCount];
        private readonly DLWCharacterQuickSlotDropTarget[] targets = new DLWCharacterQuickSlotDropTarget[SlotCount];
        private RectTransform phone;
        private RectTransform dragGhost;
        private DLWProfessionsPanel minimizedDragPanel;
        private string draggedTabId = string.Empty;
        private string loadedCharacterId = string.Empty;
        private long revision = 1;
        private bool refreshInFlight;
        private bool saveInFlight;
        private bool saveQueued;
        internal static void RegisterAction(string id, string title, string icon, Action action, Sprite portrait = null,
            Sprite frame = null, Sprite background = null)
        {
            if (current == null) return;
            current.tabs[id] = new TabEntry { Id = id, Title = title, IconKey = icon, Action = action,
                Portrait = portrait, Frame = frame, Background = background };
            current.RefreshVisuals();
        }
        internal static void BindSource(Button button, string id)
        {
            if (current == null || button == null) return;
            var source = button.GetComponent<DLWCharacterQuickTabDragSource>();
            if (source == null) source = button.gameObject.AddComponent<DLWCharacterQuickTabDragSource>();
            source.Configure(current, id);
        }

        internal static void BindAbility(Button button, string abilityId, string title)
        {
            if (current == null || button == null) return;
            current.EnsureAbilityTab("ability-view:" + abilityId, title);
            BindSource(button, "ability-view:" + abilityId);
        }

        private void EnsureAbilityTab(string id, string title = null)
        {
            if (!id.StartsWith("ability-view:", StringComparison.Ordinal)) return;
            string abilityId = id.Substring("ability-view:".Length);
            tabs[id] = new TabEntry { Id = id, Title = title ?? (abilityId == "echo-return" ? "Телепорт" : "Навык"),
                IconKey = "abilities", Action = () =>
                {
                    if (DLWOnlineCharacterRosterService.TryGetActive(out var active))
                        DLWCharacterCharacteristicsRuntime.Open(phone, active, openAbilities: true, abilityId: abilityId);
                } };
        }
        private bool pendingLocal;
        private static string CacheKey(string characterId) => "DynastyLegacy.CharacterQuickSlots.V2." + characterId;

        private void Cache(bool pending)
        {
            if (string.IsNullOrEmpty(loadedCharacterId)) return;
            pendingLocal = pending;
            PlayerPrefs.SetString(CacheKey(loadedCharacterId), JsonUtility.ToJson(new DLWCharacterQuickSlotsResponse
            { success = true, characterId = loadedCharacterId, revision = revision,
                slots = (string[])assignments.Clone(), pendingSave = pending }));
            PlayerPrefs.Save();
        }

        private void RestoreCache()
        {
            string id = DLWOnlineCharacterRosterService.ActiveCharacterId;
            pendingLocal = false;
            if (string.IsNullOrEmpty(id)) return;
            loadedCharacterId = id;
            try
            {
                var saved = JsonUtility.FromJson<DLWCharacterQuickSlotsResponse>(PlayerPrefs.GetString(CacheKey(id), ""));
                if (saved == null || saved.characterId != id || saved.slots == null ||
                    (saved.slots.Length != 14 && saved.slots.Length != 28 && saved.slots.Length != SlotCount)) return;
                Array.Copy(saved.slots, assignments, saved.slots.Length);
                revision = Math.Max(1, saved.revision);
                pendingLocal = saved.pendingSave;
                if (EnsureDefaultCharacter()) Cache(true);
            }
            catch (ArgumentException) { }
            RefreshVisuals();
        }

        internal static void Create(RectTransform phoneRoot)
        {
            if (phoneRoot == null || phoneRoot.GetComponent<DLWCharacterQuickSlotsRuntime>() != null) return;
            DLWCharacterQuickSlotsRuntime runtime = phoneRoot.gameObject.AddComponent<DLWCharacterQuickSlotsRuntime>();
            runtime.phone = phoneRoot;
            runtime.Build();
            Ready?.Invoke();
        }

        internal static void RegisterTab(RectTransform tabRoot)
        {
            if (current == null || tabRoot == null || current.gameObject.scene != tabRoot.gameObject.scene) return;
            if (!TryDescribe(tabRoot.name, out string id, out string title, out string iconKey)) return;
            Button button = tabRoot.GetComponent<Button>();
            if (button == null) button = tabRoot.GetComponentInChildren<Button>(true);
            if (button == null) return;
            current.tabs[id] = new TabEntry { Id = id, Title = title, IconKey = iconKey, Button = button };
            DLWCharacterQuickTabDragSource source = button.GetComponent<DLWCharacterQuickTabDragSource>();
            if (source == null) source = button.gameObject.AddComponent<DLWCharacterQuickTabDragSource>();
            source.Configure(current, id);
            current.RefreshVisuals();
        }

        private static bool TryDescribe(string name, out string id, out string title, out string iconKey)
        {
            id = title = iconKey = string.Empty;
            if (name == "GameProfileShortcut") { id = "game-profile"; title = "Профиль"; iconKey = "profile"; }
            else if (name == "CharacterAbilitiesShortcut") { id = "character-abilities"; title = "Способности"; iconKey = "abilities"; }
            else if (name == "RadioLauncher") { id = "radio"; title = "Radio"; iconKey = "radio"; }
            else if (name == "ProximityVoiceShortcut") { id = DLWProximityVoiceRuntime.ShortcutId; title = "Микрофон"; iconKey = "microphone"; }
            else if (name == "ProfessionsLauncher") { id = "professions"; title = GameLocalization.Text("dlw.professions.title"); iconKey = "professions"; }
            else if (name == "Closed") { id = "world-message"; title = "Сообщение"; iconKey = "message"; }
            else if (name == "DeveloperEditorLauncher") { id = "object-editor"; title = "Редактор объектов"; iconKey = "move"; }
            else if (name.Contains("CharacterSwitcher")) { id = "characters"; title = "Персонажи"; iconKey = "characters"; }
            else if (name.Contains("LineageAchievements")) { id = "lineage"; title = "Род"; iconKey = "lineage"; }
            else if (name.Contains("QuestLog")) { id = "quests"; title = "Задания"; iconKey = "quest"; }
            else if (name == "ChronologyPanelLauncher") { id = "chronology"; title = "Хронология"; iconKey = "chronology"; }
            else if (name == "ContactsLauncher") { id = "contacts"; title = GameLocalization.Text("dlw.contact.contacts"); iconKey = "contacts"; }
            else if (name == "ReputationLauncher") { id = "reputation"; title = GameLocalization.Text("dlw.hud.reputation"); iconKey = "reputation"; }
            else if (name == "ExpansionLauncher") { id = "expansion"; title = GameLocalization.Text("dlw.hud.expansion"); iconKey = "achievements"; }
            else if (name.Contains("ImperialMap")) { id = "imperial-map"; title = "Карта империи"; iconKey = "map"; }
            else if (name.Contains("DynastyOverview")) { id = "dynasty"; title = "Династия"; iconKey = "crown"; }
            else if (name.Contains("ObjectsNavigation")) { id = "objects"; title = GameLocalization.Text("dlw.hud.objects"); iconKey = "scan"; }
            else if (name.Contains("LocationInfo")) { id = "location-info"; title = "О секторе"; iconKey = "sector-info"; }
            else if (name == "StatusTab") { id = "status"; title = "Состояние"; iconKey = "ship-status"; }
            else if (name.Contains("CargoStorage")) { id = "cargo"; title = "Грузовой отсек"; iconKey = "ship-hold"; }
            else if (name.Contains("ShipModes")) { id = "ship-modes"; title = "Режим корабля"; iconKey = "ship-modes"; }
            else if (name.Contains("Wallet")) { id = "wallet"; title = "Кошелёк"; iconKey = "wallet"; }
            return id.Length > 0;
        }

        private void OnEnable()
        {
            current = this;
            DLWOnlineCharacterRosterService.Changed += OnCharacterChanged;
        }

        private void OnDisable()
        {
            if (pendingHeaderClick != null) StopCoroutine(pendingHeaderClick);
            pendingHeaderClick = null;
            pendingHeaderSlot = -1;
            EndDrag();
            DLWOnlineCharacterRosterService.Changed -= OnCharacterChanged;
            if (current == this) current = null;
        }

        private void OnApplicationFocus(bool focused) { if(!focused)EndDrag(); }

        private void Start()
        {
            RestoreCache();
            RefreshForActiveCharacter();
            DLWGeologyRuntime.RegisterShortcut();
        }

        private void Build()
        {
            Defaults();
            BuildSide("CharacterQuickSlotsLeft", false, 0);
            BuildSide("CharacterQuickSlotsRight", true, 7);
            BuildSide("CharacterQuickSlotsTop", false, 14);
            BuildSide("CharacterQuickSlotsBottom", true, 21);
            Image bin = MakeRect(phone, "RemoveQuickTab").gameObject.AddComponent<Image>();
            trash = bin.rectTransform;
            trash.anchorMin = trash.anchorMax = trash.pivot = new Vector2(.5f, .5f);
            trash.sizeDelta = new Vector2(110f, 90f);
            bin.color = new Color(.65f, .06f, .08f, .28f);
            DLWPhoneHudStyle.Round(bin, 16f, new Color(1f, .25f, .25f, .7f));
            Image binIcon = DLWPhoneHudStyle.Icon(trash, "trash", new Color(1f,.72f,.63f), 56f, 0f, "TrashIcon");
            binIcon.rectTransform.anchorMin = binIcon.rectTransform.anchorMax = binIcon.rectTransform.pivot = new Vector2(.5f,.5f);
            binIcon.rectTransform.anchoredPosition = Vector2.zero;
            binIcon.raycastTarget = false;
            trash.gameObject.SetActive(false);
            RefreshVisuals();
        }

        private void BuildSide(string name, bool right, int firstSlot)
        {
            RectTransform side = MakeRect(phone, name);
            rowVisibility.Add(side.gameObject.AddComponent<CanvasGroup>());
            Vector2 anchor = right ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
            side.anchorMin = side.anchorMax = side.pivot = anchor;
            side.anchoredPosition = new Vector2(right ? -8f : 8f, -8f);
            side.sizeDelta = new Vector2(48f, 48f);
            bool horizontal = firstSlot >= 14;
            if (!horizontal) { if (right) rightRow = side; else leftRow = side; }
            if (horizontal)
            {
                side.anchorMin = side.anchorMax = side.pivot = new Vector2(.5f, firstSlot == 14 ? 1f : 0f);
                side.anchoredPosition = new Vector2(0f, firstSlot == 14 ? -8f : 8f);
                side.sizeDelta = new Vector2(568f, 48f);
                horizontalRows.Add(side);
                if (firstSlot == 21) bottomRow = side;
                else if (firstSlot == 14) topRow = side;
            }
            int[] rowSlots = firstSlot == 14 ? TopSlots : BottomSlots;
            for (int localIndex = 0; localIndex < (horizontal ? rowSlots.Length : 1); localIndex++)
            {
                int slotIndex = horizontal ? rowSlots[localIndex] : firstSlot + localIndex;
                Image background = MakeRect(side, "QuickSlot_" + slotIndex).gameObject.AddComponent<Image>();
                background.color = new Color(0.025f, 0.06f, 0.082f, 0.48f);
                background.rectTransform.anchorMin = background.rectTransform.anchorMax =
                    background.rectTransform.pivot = new Vector2(0.5f, 1f);
                background.rectTransform.anchoredPosition = new Vector2(0f, -localIndex * 52f);
                background.rectTransform.sizeDelta = new Vector2(48f, 48f);
                if (horizontal)
                {
                    background.rectTransform.anchorMin = background.rectTransform.anchorMax =
                        background.rectTransform.pivot = new Vector2(.5f,.5f);
                    background.rectTransform.anchoredPosition = new Vector2((localIndex - 5) * 52f, 0f);
                }
                DLWPhoneHudStyle.Round(background, 11f, new Color(
                    (right ? Cyan : Gold).r, (right ? Cyan : Gold).g, (right ? Cyan : Gold).b, 0.46f));
                Button button = background.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                int captured = slotIndex;
                button.onClick.AddListener(() => Open(captured));

                TMP_Text empty = MakeRect(background.transform, "Empty").gameObject.AddComponent<TextMeshProUGUI>();
                Stretch(empty.rectTransform);
                empty.text = "+";
                empty.fontSize = 25f;
                empty.alignment = TextAlignmentOptions.Center;
                empty.color = new Color(0.66f, 0.75f, 0.79f, 0.58f);
                empty.raycastTarget = false;
                MainLobbyButtonStyle.ApplyFont(empty);

                DLWCharacterQuickSlotDropTarget target = background.gameObject.AddComponent<DLWCharacterQuickSlotDropTarget>();
                target.Configure(this, captured, background, empty, right ? Cyan : Gold);
                targets[captured] = target;
                shortcutFadeGroups[captured] = background.gameObject.AddComponent<CanvasGroup>();
                background.gameObject.AddComponent<DLWCharacterQuickTabDragSource>().Configure(this, "", captured);
            }
        }

        private void OnCharacterChanged()
        {
            string activeId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (!string.Equals(activeId, loadedCharacterId, StringComparison.Ordinal))
            {
                loadedCharacterId = string.Empty;
                generation++;
                saveQueued = false;
                EndDrag();
                revision = 1;
                Defaults();
                RestoreCache();
                RefreshVisuals();
                RefreshForActiveCharacter();
            }
        }

        private void RefreshForActiveCharacter()
        {
            if (!isActiveAndEnabled || refreshInFlight) return;
            StartCoroutine(RefreshRoutine());
        }

        private IEnumerator RefreshRoutine()
        {
            refreshInFlight = true;
            int requestedGeneration = generation;
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, QuickSlotsPath);
            using UnityWebRequest request = UnityWebRequest.Get(url);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            request.timeout = 8;
            yield return request.SendWebRequest();
            DLWCharacterQuickSlotsResponse response = Parse(request);
            if (requestedGeneration == generation && !BackendEndpoints.RequestFailed(request) && response != null && response.success)
            {
                loadedCharacterId = response.characterId ?? string.Empty;
                revision = Math.Max(1, response.revision);
                if (!pendingLocal)
                {
                Defaults();
                if (response.slots != null && response.slots.Length == 6)
                {
                    Array.Copy(response.slots, 0, assignments, 1, 3);
                    Array.Copy(response.slots, 3, assignments, 8, 3);
                }
                else if (response.slots != null)
                    Array.Copy(response.slots, assignments, Mathf.Min(SlotCount, response.slots.Length));
                bool addedDefaultCharacter = EnsureDefaultCharacter();
                Cache(addedDefaultCharacter);
                }
                RefreshVisuals();
                if (pendingLocal && !saveInFlight) QueueSave();
            }
            refreshInFlight = false;
            if (requestedGeneration != generation) RefreshForActiveCharacter();
        }

        internal void BeginDrag(string tabId, PointerEventData eventData, int sourceSlot = -1, DLWProfessionsPanel sourcePanel = null)
        {
            if (LayoutLocked) return;
            if (sourceSlot >= 0) tabId = assignments[sourceSlot];
            if (string.IsNullOrEmpty(tabId) || tabId == "menu" || tabId == "systems") return;
            if (!tabs.TryGetValue(tabId, out TabEntry tab)) return;
            EndDrag();
            draggedSlot = sourceSlot;
            draggedTabId = tabId;
            // Resolve before building drag visuals: the source may have been rebound or reparented.
            if(sourcePanel==null&&phone!=null)sourcePanel=phone.GetComponentInChildren<DLWProfessionsPanel>();
            if(sourcePanel!=null&&sourcePanel.isActiveAndEnabled)
            {
                minimizedDragPanel=sourcePanel;
                sourcePanel.MinimizeForQuickSlotDrag();
            }
            raisedDragRoot=phone.parent;raisedDragRootIndex=raisedDragRoot.GetSiblingIndex();
            raisedDragRoot.SetAsLastSibling();
            Image ghost = MakeRect(phone, "QuickSlotDragGhost").gameObject.AddComponent<Image>();
            ghost.color = new Color(0.025f, 0.06f, 0.082f, 0.94f);
            ghost.rectTransform.sizeDelta = new Vector2(52f, 52f);
            ghost.rectTransform.anchorMin = ghost.rectTransform.anchorMax = Vector2.zero;
            DLWPhoneHudStyle.Round(ghost, 12f, Cyan);
            CanvasGroup canvasGroup = ghost.gameObject.AddComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;
            Image ghostIcon = DLWPhoneHudStyle.Icon(ghost.rectTransform, tab.IconKey, Gold, 27f, 0f);
            ghostIcon.rectTransform.anchorMin = ghostIcon.rectTransform.anchorMax = ghostIcon.rectTransform.pivot = new Vector2(.5f,.5f);
            if (tab.Portrait != null) { ghostIcon.sprite = tab.Portrait; ghostIcon.color = Color.white; }
            dragGhost = ghost.rectTransform;
            MoveDrag(eventData);
            SetDropHighlight(true);
            trash.gameObject.SetActive(sourceSlot >= 0 && tabId != "menu" && tabId != "systems");
            trash.SetAsLastSibling(); dragGhost.SetAsLastSibling();

        }

        internal void MoveDrag(PointerEventData eventData)
        {
            if (dragGhost == null || eventData == null) return;
            Canvas canvas = phone.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(phone, eventData.position, camera, out Vector2 local))
                dragGhost.anchoredPosition = local;
        }

        internal void EndDrag(PointerEventData eventData = null)
        {
            deferredDragEnd = false;
            var restorePanel=minimizedDragPanel;minimizedDragPanel=null;
            if (eventData != null && draggedSlot >= 0 && trash != null && trash.gameObject.activeSelf &&
                RectTransformUtility.RectangleContainsScreenPoint(trash, eventData.position, eventData.pressEventCamera))
            {
                assignments[draggedSlot] = "";
                QueueSave();
            }
            draggedTabId = string.Empty;
            draggedSlot = -1;
            if (dragGhost != null) Destroy(dragGhost.gameObject);
            dragGhost = null;
            SetDropHighlight(false);
            if (trash != null) trash.gameObject.SetActive(false);
            if(raisedDragRoot!=null)raisedDragRoot.SetSiblingIndex(raisedDragRootIndex);
            raisedDragRoot=null;
            if(restorePanel!=null)restorePanel.RestoreAfterQuickSlotDrag();
        }

        internal void DeferDragEnd()
        {
            // OnDisable runs inside SetActive. Never rebuild/reorder children there.
            if (!string.IsNullOrEmpty(draggedTabId)) deferredDragEnd = true;
        }

        internal void Drop(int slotIndex)
        {
            if (LayoutLocked) return;
            if (slotIndex < 0 || slotIndex >= SlotCount || string.IsNullOrWhiteSpace(draggedTabId)) return;
            int origin = Array.IndexOf(assignments, draggedTabId);
            string displaced = assignments[slotIndex];
            if (!CanPlaceShortcut(draggedTabId, slotIndex) || origin >= 0 && !CanPlaceShortcut(displaced, origin)) return;
            if (origin < 0 && (displaced == "menu" || displaced == "systems")) return;
            if (origin >= 0) assignments[origin] = displaced;
            assignments[slotIndex] = draggedTabId;
            if (draggedTabId == "imperial-map" && string.IsNullOrEmpty(displaced))
                DLWCollapsibleHudColumns.NotifyGuideMapPlacedLocally();
            draggedSlot = -1;
            RefreshVisuals();
            QueueSave();
        }

        private readonly bool[] collapsedShortcutRows = new bool[4];
        private readonly float[] shortcutRowProgress = new float[4];
        private readonly CanvasGroup[] shortcutFadeGroups = new CanvasGroup[SlotCount];

        private static int ShortcutRow(int index) => index < 14 ? index / 7 : IsTopSlot(index) ? 2 : 3;

        private Vector2 ShortcutRestPosition(int index)
        {
            if (index < 14) return new Vector2(0f, -(index % 7) * 52f);
            int column = Array.IndexOf(IsTopSlot(index) ? TopSlots : BottomSlots, index);
            return new Vector2((column - 5) * 52f, 0f);
        }

        private void AnimateShortcutRows()
        {
            bool dragging = !string.IsNullOrEmpty(draggedTabId);
            for (int row = 0; row < 4; row++)
            {
                int headerIndex = -1;
                for (int i = 0; i < assignments.Length; i++)
                    if (ShortcutRow(i) == row && (assignments[i] == "menu" || assignments[i] == "systems"))
                    { headerIndex = i; break; }
                float goal = headerIndex >= 0 && collapsedShortcutRows[row] && !dragging ? 1f : 0f;
                shortcutRowProgress[row] = dragging ? 0f : Mathf.MoveTowards(shortcutRowProgress[row], goal, Time.unscaledDeltaTime / .36f);
                float t = Mathf.SmoothStep(0f, 1f, shortcutRowProgress[row]);
                for (int i = 0; i < targets.Length; i++)
                {
                    if (targets[i] == null || ShortcutRow(i) != row) continue;
                    bool header = assignments[i] == "menu" || assignments[i] == "systems";
                    RectTransform rect = (RectTransform)targets[i].transform;
                    if (shortcutFadeGroups[i] == null)
                    {
                        // Unity may return a missing-component wrapper: use its overloaded null check, not ??.
                        CanvasGroup group = targets[i].GetComponent<CanvasGroup>();
                        if (group == null) group = targets[i].gameObject.AddComponent<CanvasGroup>();
                        shortcutFadeGroups[i] = group;
                    }
                    CanvasGroup fade = shortcutFadeGroups[i];
                    if (fade == null) continue;
                    float amount = header ? 0f : t;
                    Vector2 rest = ShortcutRestPosition(i);
                    Vector2 destination = headerIndex >= 0 ? ShortcutRestPosition(headerIndex) : rest;
                    // Do not repeatedly write settled UI state into native Canvas components.
                    // Exact comparisons preserve even the last small animation step.
                    Vector2 position = Vector2.LerpUnclamped(rest, destination, amount);
                    Vector3 scale = Vector3.one * Mathf.Lerp(1f, .12f, amount);
                    float alpha = 1f - amount;
                    bool interactive = header || (goal == 0f && amount < .1f) || dragging;
                    if (!rect.anchoredPosition.Equals(position)) rect.anchoredPosition = position;
                    if (!rect.localScale.Equals(scale)) rect.localScale = scale;
                    if (fade.alpha != alpha) fade.alpha = alpha;
                    if (fade.interactable != interactive) fade.interactable = interactive;
                    if (fade.blocksRaycasts != interactive) fade.blocksRaycasts = interactive;
                    bool assigned = !string.IsNullOrEmpty(assignments[i]);
                    bool active = (assigned || dragging) && (header || amount < .999f);
                    if (targets[i].gameObject.activeSelf != active) targets[i].gameObject.SetActive(active);
                }
            }
        }
        private Coroutine pendingHeaderClick;
        private int pendingHeaderSlot = -1;
        private float pendingHeaderTime;

        private void Open(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= assignments.Length) return;
            string id = assignments[slotIndex];
            if (id != "menu" && id != "systems") { OpenNow(slotIndex); return; }
            if (pendingHeaderClick != null && pendingHeaderSlot == slotIndex &&
                Time.unscaledTime - pendingHeaderTime <= .30f)
            {
                StopCoroutine(pendingHeaderClick);
                pendingHeaderClick = null;
                pendingHeaderSlot = -1;
                int row = slotIndex < 14 ? slotIndex / 7 : IsTopSlot(slotIndex) ? 2 : 3;
                collapsedShortcutRows[row] = !collapsedShortcutRows[row];
                RefreshVisuals();
                return;
            }
            if (pendingHeaderClick != null)
            {
                StopCoroutine(pendingHeaderClick);
                OpenNow(pendingHeaderSlot);
            }
            pendingHeaderSlot = slotIndex;
            pendingHeaderTime = Time.unscaledTime;
            pendingHeaderClick = StartCoroutine(OpenHeaderAfterDoubleClickWindow(slotIndex));
        }

        private IEnumerator OpenHeaderAfterDoubleClickWindow(int slotIndex)
        {
            yield return new WaitForSecondsRealtime(.30f);
            pendingHeaderClick = null;
            pendingHeaderSlot = -1;
            OpenNow(slotIndex);
        }

        private void OpenNow(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= assignments.Length) return;
            string tabId = assignments[slotIndex];
            if (tabId == DLWProximityVoiceRuntime.ShortcutId)
            {
                DLWProximityVoiceRuntime.ToggleShortcut();
                return;
            }
            if (string.IsNullOrWhiteSpace(tabId) || !tabs.TryGetValue(tabId, out TabEntry tab)) return;
            if (tab.Action != null) { tab.Action(); return; }
            if (tab.Button == null) return;
            if (tabId == "menu" || tabId == "systems" || tab.Button.interactable) tab.Button.onClick.Invoke();
        }

        internal static void RefreshVoiceShortcut()
        {
            if (current != null) current.RefreshVisuals();
        }

        private string pendingTutorialStage;

        internal static void SaveTutorialStage(string stage)
        {
            if (current == null) return;
            current.pendingTutorialStage = stage;
            current.QueueSave();
        }

        private void QueueSave()
        {
            if (string.IsNullOrWhiteSpace(loadedCharacterId))
                loadedCharacterId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (string.IsNullOrWhiteSpace(loadedCharacterId)) return;
            Cache(true);
            saveQueued = true;
            if (!saveInFlight) StartCoroutine(SaveRoutine());
        }

        private IEnumerator SaveRoutine()
        {
            saveInFlight = true;
            while (saveQueued)
            {
                saveQueued = false;
                int sentGeneration = generation;
                string characterAtSend = loadedCharacterId;
                string[] snapshot = (string[])assignments.Clone();
                DLWCharacterQuickSlotsRequest payload = new DLWCharacterQuickSlotsRequest
                {
                    token = ProfileService.GetCurrentSessionToken(),
                    characterId = characterAtSend,
                    expectedRevision = revision,
                    tutorialStage = pendingTutorialStage,
                    slots = snapshot
                };
                string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, QuickSlotsPath);
                using UnityWebRequest request = new UnityWebRequest(url, "POST");
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
                request.timeout = 8;
                yield return request.SendWebRequest();
                if (sentGeneration != generation) continue;
                DLWCharacterQuickSlotsResponse response = Parse(request);
                if (!BackendEndpoints.RequestFailed(request) && response != null && response.success &&
                    string.Equals(response.characterId, characterAtSend, StringComparison.Ordinal) &&
                    string.Equals(loadedCharacterId, characterAtSend, StringComparison.Ordinal))
                {
                    revision = Math.Max(revision, response.revision);
                    DLWImperialCurrencyService.ApplyServer(response.wallet, playCreditSound: false);
                    Cache(saveQueued);
                    if (!string.IsNullOrEmpty(payload.tutorialStage) && response.tutorialStage == payload.tutorialStage)
                    {
                        pendingTutorialStage = null;
                        DLWCollapsibleHudColumns.NotifyGuideStageSaved(response.tutorialStage, response.tutorialStageReward);
                    }
                    if (Array.IndexOf(response.slots ?? snapshot, "imperial-map") >= 0)
                        DLWCollapsibleHudColumns.NotifyGuideMapSaved(response.tutorialRewardSolars);
                }
                else
                {
                    Cache(true);
                    if (request.responseCode == 409)
                    {
                        saveQueued = false;
                        yield return RefreshRoutine();
                        saveQueued = pendingLocal && sentGeneration == generation;
                    }
                    else
                    {
                        yield return new WaitForSecondsRealtime(4f);
                        if (sentGeneration == generation) saveQueued = true;
                    }
                }
            }
            saveInFlight = false;
        }

        private static DLWCharacterQuickSlotsResponse Parse(UnityWebRequest request)
        {
            string json = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonUtility.FromJson<DLWCharacterQuickSlotsResponse>(json); }
            catch (ArgumentException) { return null; }
        }

        private void RefreshVisuals()
        {
            if (ClearRetiredCameraAssignments())
                QueueSave();
            // Migrate layouts saved while the two navigation controls were movable.
            RestoreFixedDock("menu", 0);
            RestoreFixedDock("systems", 7);
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) continue;
                string id = assignments[i] ?? string.Empty;
                if (!tabs.ContainsKey(id)) EnsureAbilityTab(id);
                tabs.TryGetValue(id, out TabEntry tab);
                string iconKey = tab != null ? tab.IconKey : string.Empty;
                string title = tab != null ? tab.Title : string.Empty;
                if (tab == null) TryDescribeId(id, out title, out iconKey);
                targets[i].Show(iconKey, title, string.IsNullOrWhiteSpace(id) || tab != null, tab?.Portrait, tab?.Frame, tab?.Background,
                    id.StartsWith("character:", StringComparison.Ordinal), id == "character:" + DLWOnlineCharacterRosterService.ActiveCharacterId,
                    id == DLWProximityVoiceRuntime.ShortcutId ? DLWProximityVoiceRuntime.State : DLWProximityVoiceRuntime.ShortcutState.None,
                    keepButtonSurface: false);
                bool header = id == "menu" || id == "systems";
                targets[i].gameObject.SetActive(id.Length > 0 || draggedTabId.Length > 0);
                if (i >= 14)
                {
                    // Keep the saved slot's position, including gaps. Dragging and
                    // adding/removing another shortcut must never shift this icon.
                    int column = Array.IndexOf(IsTopSlot(i) ? TopSlots : BottomSlots, i);
                    ((RectTransform)targets[i].transform).anchoredPosition = new Vector2((column - 5) * 52f, 0f);
                }
            }
        }

        private void RestoreFixedDock(string id, int fixedSlot)
        {
            int oldSlot = Array.IndexOf(assignments, id);
            if (oldSlot == fixedSlot) return;
            string displaced = assignments[fixedSlot];
            if (oldSlot >= 0) assignments[oldSlot] = displaced;
            else if (!string.IsNullOrEmpty(displaced))
            {
                for (int i = 0; i < assignments.Length; i++)
                    if (i != fixedSlot && string.IsNullOrEmpty(assignments[i]) && CanPlaceShortcut(displaced, i))
                    { assignments[i] = displaced; break; }
            }
            assignments[fixedSlot] = id;
        }

        private static bool TryDescribeId(string id, out string title, out string iconKey)
        {
            title = iconKey = string.Empty;
            switch (id)
            {
                case "menu": title = "Меню"; iconKey = "menu"; break;
                case "systems": title = "Системы"; iconKey = "settings-hub"; break;
                case "game-profile": title = "Профиль"; iconKey = "profile"; break;
                case "characters": title = "Персонажи"; iconKey = "characters"; break;
                case "lineage": title = "Род"; iconKey = "lineage"; break;
                case "expansion": title = GameLocalization.Text("dlw.hud.expansion"); iconKey = "achievements"; break;
                case "quests": title = "Задания"; iconKey = "quest"; break;
                case "chronology": title = "Хронология"; iconKey = "chronology"; break;
                case "imperial-map": title = "Карта империи"; iconKey = "map"; break;
                case "dynasty": title = "Династия"; iconKey = "crown"; break;
                case "objects": title = GameLocalization.Text("dlw.hud.objects"); iconKey = "scan"; break;
                case "location-info": title = "О секторе"; iconKey = "sector-info"; break;
                case "status": title = "Состояние"; iconKey = "ship-status"; break;
                case "cargo": title = "Грузовой отсек"; iconKey = "ship-hold"; break;
                case "ship-modes": title = "Режим корабля"; iconKey = "ship-modes"; break;
                case "wallet": title = "Кошелёк"; iconKey = "wallet"; break;
                case "professions": title = GameLocalization.Text("dlw.professions.title"); iconKey = "professions"; break;
                case "reputation": title = GameLocalization.Text("dlw.hud.reputation"); iconKey = "reputation"; break;
                case "contacts": title = GameLocalization.Text("dlw.contact.contacts"); iconKey = "contacts"; break;
                case "world-message": title = "Сообщение"; iconKey = "message"; break;
                case "object-editor": title = "Редактор объектов"; iconKey = "move"; break;
                case "character-inventory": title = GameLocalization.Text("dlw.hud.inventory"); iconKey = "backpack"; break;
                case "character-abilities": title = "Способности"; iconKey = "abilities"; break;
                case "radio": title = "Radio"; iconKey = "radio"; break;
                case DLWProximityVoiceRuntime.ShortcutId: title = "Микрофон"; iconKey = "microphone"; break;
            }
            if (id.StartsWith("character:", StringComparison.Ordinal)) { title = "Персонаж"; iconKey = "profile"; }
            if (id.StartsWith("item:", StringComparison.Ordinal)) { title = "Предмет"; iconKey = "package"; }
            if (id.StartsWith("skill:", StringComparison.Ordinal)) { title = "Навык"; iconKey = "activity"; }
            return iconKey.Length > 0;
        }

        private bool ClearRetiredCameraAssignments()
        {
            bool changed = false;
            for (int i = 0; i < assignments.Length; i++)
            {
                if (!string.Equals(assignments[i], "camera", StringComparison.Ordinal)) continue;
                assignments[i] = string.Empty;
                changed = true;
            }
            return changed;
        }

        private void SetDropHighlight(bool active)
        {
            RefreshRowVisibility();
            RefreshVisuals();
            for (int i = 0; i < targets.Length; i++) if (targets[i] != null) targets[i].SetDragActive(active);
        }

        private static RectTransform MakeRect(Transform parent, string name)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }

    internal sealed class DLWCharacterQuickTabDragSource : MonoBehaviour, IInitializePotentialDragHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerDownHandler, IPointerUpHandler
    {
        private DLWCharacterQuickSlotsRuntime owner;
        private string tabId;
        private int sourceSlot = -1;
        private float pressedAt;
        private bool dragging;
        private PointerEventData held;

        internal void Configure(DLWCharacterQuickSlotsRuntime runtime, string id, int slot = -1)
        {
            owner = runtime;
            tabId = id;
            sourceSlot = slot;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (DLWCharacterQuickSlotsRuntime.LayoutLocked || eventData.button != PointerEventData.InputButton.Left) return;
            held = eventData; pressedAt = Time.unscaledTime;
        }
        private void Update()
        {
            if (DLWCharacterQuickSlotsRuntime.LayoutLocked || held == null || dragging || Time.unscaledTime - pressedAt < .35f) return;
            dragging = true;
            held.eligibleForClick = false;
            owner?.BeginDrag(tabId, held, sourceSlot,GetComponentInParent<DLWProfessionsPanel>());
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            held = null;
            if (!dragging) return;
            eventData.eligibleForClick = false;
            // Unity sends pointer-up before drop/end-drag when an actual drag is in progress.
            if (!eventData.dragging) { dragging = false; owner?.EndDrag(eventData); }
        }
        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = true;
        public void OnBeginDrag(PointerEventData eventData) { eventData.eligibleForClick = false; }
        public void OnDrag(PointerEventData eventData) { if (dragging) owner?.MoveDrag(eventData); }
        public void OnEndDrag(PointerEventData eventData)
        {
            bool wasDragging = dragging;
            dragging = false; held = null;
            if (wasDragging) owner?.EndDrag(eventData);
        }
        private void OnDisable()
        {
            bool wasDragging = dragging;
            dragging = false; held = null;
            if (wasDragging) owner?.DeferDragEnd();
        }
    }

    internal sealed class DLWCharacterQuickSlotDropTarget : MonoBehaviour, IDropHandler,
        IPointerEnterHandler, IPointerExitHandler
    {
        private DLWCharacterQuickSlotsRuntime owner;
        private int slotIndex;
        private Image background;
        private TMP_Text empty;
        private Color accent;
        private Image icon;
        private Image avatarFrame, avatarBackground;
        private Image activeDot;
        private bool iconOnly;
        private bool dragActive;

        internal void Configure(DLWCharacterQuickSlotsRuntime runtime, int index, Image image,
            TMP_Text emptyLabel, Color accentColor)
        {
            owner = runtime;
            slotIndex = index;
            background = image;
            empty = emptyLabel;
            accent = accentColor;
        }

        internal void Show(string iconKey, string title, bool available, Sprite portrait = null,
            Sprite frame = null, Sprite backdrop = null, bool isCharacter = false, bool isActive = false,
            DLWProximityVoiceRuntime.ShortcutState voiceState = DLWProximityVoiceRuntime.ShortcutState.None,
            bool keepButtonSurface = false)
        {
            bool assigned = !string.IsNullOrWhiteSpace(iconKey);
            iconOnly = assigned && !keepButtonSurface;
            ApplySurface();
            bool voiceSlot = voiceState != DLWProximityVoiceRuntime.ShortcutState.None;
            Color voiceColor = voiceState == DLWProximityVoiceRuntime.ShortcutState.Transmitting ? new Color(0.35f, 1f, 0.6f) :
                voiceState == DLWProximityVoiceRuntime.ShortcutState.Unavailable ? new Color(1f, 0.69f, 0.33f) : Color.white;
            empty.text = voiceState switch
            {
                DLWProximityVoiceRuntime.ShortcutState.Transmitting => "ВКЛ",
                DLWProximityVoiceRuntime.ShortcutState.Muted => "ВЫКЛ",
                DLWProximityVoiceRuntime.ShortcutState.Unavailable => "НЕТ СВЯЗИ",
                _ => assigned ? string.Empty : "+"
            };
            empty.fontSize = voiceSlot ? 8f : 25f;
            empty.alignment = voiceSlot ? TextAlignmentOptions.Bottom : TextAlignmentOptions.Center;
            empty.rectTransform.offsetMin = voiceSlot ? new Vector2(0f, 4f) : Vector2.zero;
            empty.color = voiceSlot ? voiceColor : new Color(0.66f, 0.75f, 0.79f, 0.58f);
            if (assigned)
            {
                if (voiceSlot && voiceState != DLWProximityVoiceRuntime.ShortcutState.Transmitting) iconKey = "microphone-off";
                icon = DLWPhoneHudStyle.Icon(background.rectTransform, iconKey, voiceSlot ? voiceColor :
                    available ? accent : new Color(0.36f, 0.4f, 0.42f, 0.7f), 32f, 0f, "QuickSlotIcon");
                if (iconKey == "menu" || iconKey == "settings-hub")
                    icon.rectTransform.sizeDelta = new Vector2(48f,48f);
                icon.gameObject.SetActive(true);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot =
                    new Vector2(0.5f, 0.5f);
                icon.rectTransform.anchoredPosition = voiceSlot ? new Vector2(0f, 4f) : Vector2.zero;
                if (portrait != null) { icon.sprite = portrait; icon.color = Color.white; icon.rectTransform.sizeDelta = new Vector2(34f,34f); }
            }
            else if (icon != null) icon.gameObject.SetActive(false);
            AvatarLayer(ref avatarBackground, "AvatarBackground", portrait != null ? backdrop : null, 34f);
            AvatarLayer(ref avatarFrame, "AvatarFrame", portrait != null ? frame : null, 46f);
            if (avatarBackground != null) avatarBackground.transform.SetAsFirstSibling();
            if (avatarFrame != null) avatarFrame.transform.SetAsLastSibling();
            if (isCharacter && activeDot == null)
            {
                activeDot = DLWPhoneHudStyle.Icon(background.rectTransform, "dot", new Color(1f,.82f,.12f), 12f, 0f, "ActiveCharacterDot");
                activeDot.rectTransform.anchorMin = activeDot.rectTransform.anchorMax = new Vector2(.5f, 0f);
                activeDot.rectTransform.pivot = new Vector2(.5f,.5f);
                activeDot.rectTransform.anchoredPosition = new Vector2(0f,-4f);
            }
            if (activeDot != null) activeDot.gameObject.SetActive(isCharacter && isActive);
            background.gameObject.name = string.IsNullOrWhiteSpace(title)
                ? "QuickSlot_" + slotIndex : "QuickSlot_" + slotIndex + "_" + title;
        }

        private void AvatarLayer(ref Image layer, string name, Sprite sprite, float size)
        {
            if (layer == null && sprite != null)
            {
                layer = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                layer.transform.SetParent(transform, false);
                layer.raycastTarget = false; layer.preserveAspect = true;
                layer.rectTransform.anchorMin = layer.rectTransform.anchorMax = layer.rectTransform.pivot = new Vector2(.5f,.5f);
                layer.rectTransform.sizeDelta = new Vector2(size,size);
            }
            if (layer == null) return;
            layer.sprite = sprite; layer.gameObject.SetActive(sprite != null);
        }

        internal void SetDragActive(bool active)
        {
            dragActive = active;
            ApplySurface();
        }

        private void ApplySurface()
        {
            var button = background.GetComponent<Button>();
            if (button != null) button.transition = iconOnly && !dragActive ? Selectable.Transition.None : Selectable.Transition.ColorTint;
            var outline = background.GetComponent<Outline>();
            if (outline != null) outline.enabled = !iconOnly || dragActive;
            if (iconOnly && !dragActive) { background.color = Color.clear; return; }
            DLWPhoneHudStyle.ApplyGlass(background);
            background.color = dragActive ? new Color(accent.r, accent.g, accent.b, .65f) : Color.white;
        }

        public void OnDrop(PointerEventData eventData) => owner?.Drop(slotIndex);
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (dragActive) background.color = new Color(accent.r, accent.g, accent.b, 1f);
        }
        public void OnPointerExit(PointerEventData eventData)
        {
            if (dragActive) background.color = new Color(accent.r, accent.g, accent.b, .65f);
        }
    }
}
