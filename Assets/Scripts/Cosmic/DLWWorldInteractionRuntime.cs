using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal enum DLWInteractionTargetKind
    {
        Player,
        Npc
    }

    internal sealed class DLWWorldInteractionTarget : MonoBehaviour, IPointerDownHandler
    {
        internal DLWInteractionTargetKind Kind { get; private set; }
        internal string TargetId { get; private set; }
        internal string RemoteCharacterId { get; private set; }
        internal string RemoteOwnerPublicId { get; private set; }
        internal string RemoteControlState { get; private set; }
        internal bool CanReceiveContactRequests { get; private set; }
        internal string SocialCharacterId { get; private set; }
        internal string PersistentNpcId { get; private set; }
        internal string DisplayName { get; private set; }
        internal string Subtitle { get; private set; }
        internal RectTransform PositionRoot { get; private set; }
        internal Action PrimaryAction { get; private set; }
        internal Func<bool> OpenCustomInfo { get; private set; }
        internal Action OpenQuest { get; private set; }
        internal bool PlayerCombatEligible { get; private set; }
        internal string ModelName { get; private set; }
        internal string Description { get; private set; }

        private RectTransform selectionMarker;
        private Image[] markerBars;
        private Color markerColor;

        internal static DLWWorldInteractionTarget Attach(RectTransform root, DLWInteractionTargetKind kind,
            string targetId, string displayName, string subtitle, Vector2 hitSize, Action primaryAction = null,
            string modelName = null, string description = null)
        {
            if (root == null) return null;
            Transform existing = root.Find("InteractionHitArea");
            RectTransform hit = existing as RectTransform;
            if (hit == null)
            {
                Image image = DLWMarketUi.CreateImage(root, "InteractionHitArea", new Color(1f, 1f, 1f, 0f));
                image.raycastTarget = true;
                hit = image.rectTransform;
                hit.anchorMin = hit.anchorMax = hit.pivot = new Vector2(0.5f, 0.5f);
                hit.anchoredPosition = Vector2.zero;
            }
            hit.sizeDelta = hitSize;
            // The interaction surface must stay above the decorative ship images.
            // Otherwise their Graphics win the UI raycast and the transparent hit area
            // never receives the pointer event.
            hit.SetAsLastSibling();
            DLWWorldInteractionTarget target = hit.GetComponent<DLWWorldInteractionTarget>();
            if (target == null) target = hit.gameObject.AddComponent<DLWWorldInteractionTarget>();
            target.Kind = kind;
            target.TargetId = targetId ?? string.Empty;
            target.DisplayName = string.IsNullOrWhiteSpace(displayName) ? "ОБЪЕКТ" : displayName.Trim();
            target.Subtitle = subtitle ?? string.Empty;
            target.PositionRoot = root;
            target.PrimaryAction = primaryAction;
            target.PlayerCombatEligible = kind != DLWInteractionTargetKind.Player;
            target.ModelName = modelName ?? string.Empty;
            target.Description = description ?? string.Empty;
            target.EnsureSelectionMarker(hit);
            return target;
        }

        internal void UpdateIdentity(string displayName, string subtitle)
        {
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? DisplayName : displayName.Trim();
            Subtitle = subtitle ?? string.Empty;
        }

        internal void SetPrimaryAction(Action action) => PrimaryAction = action;
        internal void SetCustomInfo(Func<bool> open) => OpenCustomInfo = open;
        internal void SetQuestAction(Action open) => OpenQuest = open;

        internal void SetSocialCharacter(string characterId) => SocialCharacterId = characterId;
        internal void SetRemoteCharacter(string characterId) => RemoteCharacterId = characterId;
        internal void SetRemoteOwner(string publicId, string controlState, bool available)
        { RemoteOwnerPublicId=publicId; RemoteControlState=controlState; CanReceiveContactRequests=available; }

        internal void SetPersistentNpc(string npcId) => PersistentNpcId = npcId;

        internal void UpdateDetails(string modelName, string description)
        {
            ModelName = modelName ?? string.Empty;
            Description = description ?? string.Empty;
        }

        internal void SetPlayerCombatEligible(bool eligible) => PlayerCombatEligible = eligible;

        internal void UpdateTargetKind(DLWInteractionTargetKind kind, string targetId)
        {
            Kind = kind;
            TargetId = targetId ?? string.Empty;
            PlayerCombatEligible = kind != DLWInteractionTargetKind.Player;
            markerColor = kind == DLWInteractionTargetKind.Player
                ? new Color(0.2f, 0.95f, 1f, 1f)
                : new Color(1f, 0.72f, 0.16f, 1f);
        }

        internal void SetSelected(bool selected)
        {
            if (selectionMarker != null) selectionMarker.gameObject.SetActive(selected);
        }

        internal void SetCombatMarked(bool combatMarked)
        {
            markerColor = combatMarked && Kind == DLWInteractionTargetKind.Npc
                ? new Color(1f, 0.12f, 0.08f, 1f)
                : Kind == DLWInteractionTargetKind.Player
                    ? new Color(0.2f, 0.95f, 1f, 1f)
                    : new Color(1f, 0.72f, 0.16f, 1f);
            if (markerBars == null) return;
            for (int i = 0; i < markerBars.Length; i++)
                if (markerBars[i] != null) markerBars[i].color = markerColor;
        }

        private void EnsureSelectionMarker(RectTransform hit)
        {
            markerColor = Kind == DLWInteractionTargetKind.Player
                ? new Color(0.2f, 0.95f, 1f, 1f)
                : new Color(1f, 0.72f, 0.16f, 1f);
            if (selectionMarker == null)
            {
                selectionMarker = new GameObject("SelectionCorners", typeof(RectTransform)).GetComponent<RectTransform>();
                selectionMarker.SetParent(hit, false);
                selectionMarker.anchorMin = Vector2.zero;
                selectionMarker.anchorMax = Vector2.one;
                selectionMarker.offsetMin = new Vector2(7f, 7f);
                selectionMarker.offsetMax = new Vector2(-7f, -7f);
                markerBars = new Image[8];
                int index = 0;
                CreateCorner(selectionMarker, "TopLeft", new Vector2(0f, 1f), new Vector2(1f, -1f), ref index);
                CreateCorner(selectionMarker, "TopRight", new Vector2(1f, 1f), new Vector2(-1f, -1f), ref index);
                CreateCorner(selectionMarker, "BottomLeft", new Vector2(0f, 0f), new Vector2(1f, 1f), ref index);
                CreateCorner(selectionMarker, "BottomRight", new Vector2(1f, 0f), new Vector2(-1f, 1f), ref index);
            }
            if (markerBars != null)
                for (int i = 0; i < markerBars.Length; i++)
                    if (markerBars[i] != null) markerBars[i].color = markerColor;
            selectionMarker.gameObject.SetActive(false);
        }

        private void CreateCorner(RectTransform parent, string cornerName, Vector2 anchor,
            Vector2 direction, ref int index)
        {
            markerBars[index++] = CreateMarkerBar(parent, cornerName + "Horizontal", anchor,
                new Vector2(34f, 4f), new Vector2(direction.x * 17f, 0f));
            markerBars[index++] = CreateMarkerBar(parent, cornerName + "Vertical", anchor,
                new Vector2(4f, 34f), new Vector2(0f, direction.y * 17f));
        }

        private Image CreateMarkerBar(RectTransform parent, string barName, Vector2 anchor,
            Vector2 size, Vector2 offset)
        {
            Image bar = new GameObject(barName, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            bar.transform.SetParent(parent, false);
            bar.color = markerColor;
            bar.raycastTarget = false;
            RectTransform rect = bar.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
            return bar;
        }

        private void Update()
        {
            if (selectionMarker == null || !selectionMarker.gameObject.activeSelf || markerBars == null)
                return;
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
            Color pulse = markerColor;
            pulse.a = Mathf.Lerp(0.62f, 1f, wave);
            for (int i = 0; i < markerBars.Length; i++)
                if (markerBars[i] != null) markerBars[i].color = pulse;
            selectionMarker.localScale = Vector3.one * Mathf.Lerp(0.985f, 1.025f, wave);
        }

        private void OnDisable()
        {
            DLWWorldInteractionSelection.Clear(this);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
                return;
            if (DLWWorldInteractionSelection.Select(this))
                eventData?.Use();
        }
    }

    internal static class DLWWorldInteractionSelection
    {
        internal static DLWWorldInteractionTarget Current { get; private set; }
        internal static event Action<DLWWorldInteractionTarget> Selected;
        private static object interceptorOwner;
        private static Func<DLWWorldInteractionTarget, bool> interceptor;

        internal static bool SetInterceptor(object owner, Func<DLWWorldInteractionTarget, bool> handler)
        {
            if (owner == null || handler == null || (interceptorOwner != null && interceptorOwner != owner))
                return false;
            interceptorOwner = owner;
            interceptor = handler;
            return true;
        }

        internal static void ClearInterceptor(object owner)
        {
            if (owner == null || interceptorOwner != owner) return;
            interceptorOwner = null;
            interceptor = null;
        }

        internal static bool Select(DLWWorldInteractionTarget target)
        {
            if (target == null) return false;
            if (interceptor != null && interceptor(target)) return true;
            if (Current != target) Current?.SetSelected(false);
            Current = target;
            Current.SetSelected(true);
            Selected?.Invoke(target);
            return false;
        }

        internal static void Clear(DLWWorldInteractionTarget expected = null)
        {
            if (expected != null && Current != expected) return;
            if (ReferenceEquals(Current, null)) return;
            DLWWorldInteractionTarget previous = Current;
            // Commit before callbacks so a reentrant clear cannot emit another notification.
            Current = null;
            if (previous != null) previous.SetSelected(false);
            Selected?.Invoke(null);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWNpcInteractionAutoBinder : MonoBehaviour
    {
        // Dynamically created NPCs normally attach their interaction target directly.
        // Spread the compatibility sweep over frames; never collect every behaviour at once.
        private static readonly WaitForSecondsRealtime ScanDelay = new WaitForSecondsRealtime(10f);
        private const int MaxTraversalStepsPerFrame = 128;
        private const double ScanBudgetSeconds = 0.0005;
        private readonly System.Collections.Generic.List<GameObject> scanRoots = new System.Collections.Generic.List<GameObject>(32);
        private readonly System.Collections.Generic.List<MonoBehaviour> scanBehaviours = new System.Collections.Generic.List<MonoBehaviour>(8);
        private readonly System.Collections.Generic.List<TraversalFrame> traversal = new System.Collections.Generic.List<TraversalFrame>(32);
        private Coroutine scanRoutine;

        private struct TraversalFrame
        {
            internal Transform Node;
            // -1 means that this node's own components have not been inspected yet.
            internal int NextChild;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isBatchMode || FindAnyObjectByType<DLWNpcInteractionAutoBinder>() != null)
                return;
            GameObject host = new GameObject("DLW_NpcInteractionAutoBinder");
            PersistentObjectUtility.DontDestroyOnLoad(host);
            host.AddComponent<DLWNpcInteractionAutoBinder>();
        }

        private void Awake()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            scanRoutine = StartCoroutine(ScanLoop());
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scanRoutine != null) StopCoroutine(scanRoutine);
            scanRoutine = StartCoroutine(ScanLoop());
        }

        private IEnumerator ScanLoop()
        {
            // Let scene builders finish before looking for compatibility targets.
            yield return null;
            while (true)
            {
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    yield return ScanScene(SceneManager.GetSceneAt(i));
                // Persistent NPCs were included by FindObjectsByType as well.
                yield return ScanScene(gameObject.scene);
                scanRoots.Clear();
                scanBehaviours.Clear();
                traversal.Clear();
                yield return ScanDelay;
            }
        }

        private IEnumerator ScanScene(Scene scene)
        {
            traversal.Clear();
            scanRoots.Clear();
            if (!scene.IsValid() || !scene.isLoaded) yield break;
            // Unity requires spare capacity to avoid an internal root-array allocation.
            if (scanRoots.Capacity <= scene.rootCount) scanRoots.Capacity = scene.rootCount + 1;
            scene.GetRootGameObjects(scanRoots);
            int steps = 0;
            double deadline = Time.realtimeSinceStartupAsDouble + ScanBudgetSeconds;
            for (int rootIndex = 0; rootIndex < scanRoots.Count; rootIndex++)
            {
                GameObject rootObject = scanRoots[rootIndex];
                if (rootObject == null) continue;
                traversal.Add(new TraversalFrame { Node = rootObject.transform, NextChild = -1 });
                while (traversal.Count > 0)
                {
                    int last = traversal.Count - 1;
                    TraversalFrame frame = traversal[last];
                    Transform node = frame.Node;
                    if (node == null || !node.gameObject.activeInHierarchy || node.gameObject.scene != scene)
                        traversal.RemoveAt(last);
                    else if (frame.NextChild < 0)
                    {
                        frame.NextChild = 0;
                        traversal[last] = frame;
                        if (node is RectTransform) BindNpcShips(node);
                    }
                    else if (frame.NextChild < node.childCount)
                    {
                        Transform child = node.GetChild(frame.NextChild++);
                        traversal[last] = frame;
                        traversal.Add(new TraversalFrame { Node = child, NextChild = -1 });
                    }
                    else traversal.RemoveAt(last);

                    // Child enumeration is budgeted too, including very wide/deep hierarchies.
                    if (++steps >= MaxTraversalStepsPerFrame || Time.realtimeSinceStartupAsDouble >= deadline)
                    {
                        yield return null;
                        steps = 0;
                        deadline = Time.realtimeSinceStartupAsDouble + ScanBudgetSeconds;
                    }
                }
            }
            // Do not give each additive scene a fresh budget in the same rendered frame.
            yield return null;
        }

        private void BindNpcShips(Transform node)
        {
            node.GetComponents(scanBehaviours);
            for (int i = 0; i < scanBehaviours.Count; i++)
            {
                MonoBehaviour behaviour = scanBehaviours[i];
                if (behaviour == null || !(behaviour is IDLWCombatTarget combatTarget) ||
                    behaviour is DLWGateInfrastructureDamageable)
                    continue;

                RectTransform root = behaviour.transform as RectTransform;
                if (root == null || root.GetComponentInChildren<DLWWorldInteractionTarget>(true) != null)
                    continue;

                string typeName = behaviour.GetType().Name;
                string title = ResolveTitle(typeName, combatTarget.CombatEntityId);
                Vector2 hitSize = new Vector2(
                    Mathf.Max(230f, Mathf.Abs(root.rect.width) + 130f),
                    Mathf.Max(270f, Mathf.Abs(root.rect.height) + 150f));
                DLWWorldInteractionTarget.Attach(root, DLWInteractionTargetKind.Npc,
                    "npc-ship-" + typeName + "-" + combatTarget.CombatEntityId,
                    title, "NPC-КОРАБЛЬ · ВЫБЕРИТЕ ДЕЙСТВИЕ", hitSize);
            }
        }

        private static string ResolveTitle(string typeName, int entityId)
        {
            if (typeName.Contains("Patrol")) return "ИМПЕРСКИЙ ПАТРУЛЬ №" + entityId;
            if (typeName.Contains("Resource") || typeName.Contains("Ice"))
                return "ДОБЫВАЮЩИЙ КОРАБЛЬ №" + entityId;
            if (typeName.Contains("Storage")) return "СКЛАДСКОЙ КОРАБЛЬ №" + entityId;
            if (typeName.Contains("Craftsmen")) return "ПРОМЫШЛЕННЫЙ КОРАБЛЬ №" + entityId;
            if (typeName.Contains("Farmlands") || typeName.Contains("Agrarian"))
                return "АГРАРНЫЙ КОРАБЛЬ №" + entityId;
            return "NPC-КОРАБЛЬ №" + entityId;
        }
    }

    [Serializable]
    internal sealed class DLWBarterOfferSnapshot
    {
        public string[] resourceIds = new string[DLWSalvageInventoryState.MaximumCargoSlotCount];
        public int[] amounts = new int[DLWSalvageInventoryState.MaximumCargoSlotCount];
        public string[] personalItemIds = Array.Empty<string>();
        public long solars;

        internal DLWBarterOfferSnapshot Clone()
        {
            return new DLWBarterOfferSnapshot
            {
                resourceIds = resourceIds != null ? (string[])resourceIds.Clone() : new string[DLWSalvageInventoryState.MaximumCargoSlotCount],
                amounts = amounts != null ? (int[])amounts.Clone() : new int[DLWSalvageInventoryState.MaximumCargoSlotCount],
                personalItemIds = personalItemIds != null ? (string[])personalItemIds.Clone() : Array.Empty<string>(),
                solars = Math.Max(0L, solars)
            };
        }
    }

    [Serializable] internal sealed class DLWBarterPersonalItem
    {
        public string instanceId,itemId,title,category,iconResourcePath;
        public int quantity,slotIndex;
    }
    [Serializable] internal sealed class DLWBarterEquipment
    {
        public string instanceId;
    }
    [Serializable] internal sealed class DLWBarterPersonalInventory
    {
        public long revision;
        public int slotCount;
        public DLWBarterPersonalItem[] items;
        public DLWBarterEquipment[] equipment;
    }

    [Serializable]
    internal sealed class DLWBarterSessionSnapshot
    {
        public string sessionId;
        public string status;
        public long revision;
        public bool isRequester;
        public string selfPublicPlayerId;
        public string selfNickname;
        public string selfDynastyName;
        public string otherPublicPlayerId;
        public string otherCharacterId;
        public string otherNickname;
        public string otherDynastyName;
        public DLWBarterOfferSnapshot selfOffer;
        public DLWBarterOfferSnapshot otherOffer;
        public bool selfConfirmed;
        public bool otherConfirmed;
        public string expiresAt;
        public DLWBarterPersonalInventory selfInventory;
        public DLWBarterPersonalItem[] otherPersonalItems;
        public DLWOnlineCapsuleCargoSnapshot selfCargo;
        public bool selfHasShip;
        public bool otherHasShip;
    }

    [DisallowMultipleComponent]
    internal sealed class DLWBarterOnlineRuntime : MonoBehaviour
    {
        private const string StatePath = "/dynasty/world/barter/state";
        private const string ActionPath = "/dynasty/world/barter/action";
        private const float PollInterval = 0.65f;

        [Serializable]
        private sealed class StatePayload { public string token; }

        [Serializable]
        private sealed class ActionPayload
        {
            public string token;
            public string operation;
            public string transactionId;
            public string sessionId;
            public string targetPublicPlayerId;
            public DLWBarterOfferSnapshot offer;
        }

        [Serializable]
        private sealed class Response
        {
            public bool success;
            public string error;
            public string serverTime;
            public DLWBarterSessionSnapshot session;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
            public DLWOnlineImperialWalletSnapshot wallet;
        }

        internal static DLWBarterOnlineRuntime I { get; private set; }
        internal static DLWBarterSessionSnapshot CurrentSession { get; private set; }
        internal static string LastError { get; private set; } = string.Empty;
        internal static bool ActionInFlight => I != null && I.actionInFlight;
        internal static event Action Changed;

        private float nextPollAt;
        private bool pollInFlight;
        private bool actionInFlight;
        private int sceneGeneration;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isBatchMode || FindAnyObjectByType<DLWBarterOnlineRuntime>() != null)
                return;
            GameObject host = new GameObject("DLW_BarterOnlineRuntime");
            PersistentObjectUtility.DontDestroyOnLoad(host);
            host.AddComponent<DLWBarterOnlineRuntime>();
        }

        private void Awake()
        {
            I = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (I == this) I = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            sceneGeneration++;
            nextPollAt = 0f;
            // Never carry a terminal or half-rendered trade window into another sector.
            // The first fresh sector poll will restore a genuinely active session.
            CurrentSession = null;
            LastError = string.Empty;
            Changed?.Invoke();
        }

        private void Update()
        {
            if (pollInFlight || actionInFlight || Time.unscaledTime < nextPollAt ||
                string.IsNullOrWhiteSpace(DLWOnlineWorldRuntime.CurrentLocationId) || !DLWOnlineWorldRuntime.CanUseServerWorld)
                return;
            nextPollAt = Time.unscaledTime + PollInterval;
            StartCoroutine(PollState());
        }

        internal static bool RequestTrade(string targetPublicPlayerId, Action<bool, string> completed = null)
        {
            return StartAction("request", string.Empty, targetPublicPlayerId, null, completed);
        }

        internal static bool Respond(bool accept, Action<bool, string> completed = null)
        {
            return StartAction(accept ? "accept" : "decline", CurrentSession?.sessionId, string.Empty, null, completed);
        }

        internal static bool UpdateOffer(DLWBarterOfferSnapshot offer, Action<bool, string> completed = null)
        {
            return StartAction("offer", CurrentSession?.sessionId, string.Empty, offer, completed);
        }

        internal static bool Confirm(Action<bool, string> completed = null)
        {
            return StartAction("confirm", CurrentSession?.sessionId, string.Empty, null, completed);
        }

        internal static bool Cancel(Action<bool, string> completed = null)
        {
            return StartAction("cancel", CurrentSession?.sessionId, string.Empty, null, completed);
        }

        private static bool StartAction(string operation, string sessionId, string targetId,
            DLWBarterOfferSnapshot offer, Action<bool, string> completed)
        {
            if (I == null || I.actionInFlight || !DLWOnlineWorldRuntime.HasFreshServerSnapshot ||
                string.IsNullOrWhiteSpace(DLWOnlineWorldRuntime.CurrentLocationId) || ProfileService.I == null ||
                string.IsNullOrWhiteSpace(ProfileService.I.CurrentSessionToken))
                return false;
            I.actionInFlight = true;
            I.StartCoroutine(I.SendAction(new ActionPayload
            {
                token = ProfileService.I.CurrentSessionToken,
                operation = operation,
                transactionId = Guid.NewGuid().ToString("N"),
                sessionId = sessionId ?? string.Empty,
                targetPublicPlayerId = targetId ?? string.Empty,
                offer = offer
            }, completed));
            return true;
        }

        private IEnumerator PollState()
        {
            pollInFlight = true;
            int generation=sceneGeneration;
            string location=DLWOnlineWorldRuntime.CurrentLocationId;
            string character=DLWOnlineCharacterRosterService.ActiveCharacterId;
            string token=ProfileService.GetCurrentSessionToken();
            using (UnityWebRequest request = CreateRequest(StatePath,
                JsonUtility.ToJson(new StatePayload { token = ProfileService.I.CurrentSessionToken })))
            {
                yield return request.SendWebRequest();
                Response response = Parse(request);
                if (generation==sceneGeneration && location==DLWOnlineWorldRuntime.CurrentLocationId && character==DLWOnlineCharacterRosterService.ActiveCharacterId && token==ProfileService.GetCurrentSessionToken() &&
                    !BackendEndpoints.RequestFailed(request) && response != null && response.success)
                {
                    Apply(response, false);
                    LastError = string.Empty;
                }
            }
            pollInFlight = false;
        }

        private IEnumerator SendAction(ActionPayload payload, Action<bool, string> completed)
        {
            actionInFlight = true;
            int generation=sceneGeneration;
            string location=DLWOnlineWorldRuntime.CurrentLocationId;
            string character=DLWOnlineCharacterRosterService.ActiveCharacterId;
            bool accepted = false;
            string error = string.Empty;
            using (UnityWebRequest request = CreateRequest(ActionPath, JsonUtility.ToJson(payload)))
            {
                yield return request.SendWebRequest();
                if (generation!=sceneGeneration || location!=DLWOnlineWorldRuntime.CurrentLocationId || character!=DLWOnlineCharacterRosterService.ActiveCharacterId || payload.token!=ProfileService.GetCurrentSessionToken())
                { actionInFlight=false; yield break; }
                Response response = Parse(request);
                if (!BackendEndpoints.RequestFailed(request) && response != null && response.success)
                {
                    accepted = true;
                    Apply(response, true);
                }
                else
                {
                    error = response != null && !string.IsNullOrWhiteSpace(response.error)
                        ? response.error.Trim() : "HTTP " + request.responseCode;
                    if (request.result == UnityWebRequest.Result.ConnectionError) error = "connection-error";
                    LastError = error;
                    Changed?.Invoke();
                }
            }
            actionInFlight = false;
            nextPollAt = 0f;
            completed?.Invoke(accepted, error);
        }

        private static void Apply(Response response, bool fromAction)
        {
            if (response == null) return;
            DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
            if (response.capsuleCargo != null) DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
            if (response.wallet != null) DLWImperialCurrencyService.ApplyServer(response.wallet);
            DLWBarterSessionSnapshot incoming = response.session;
            if (incoming?.status == "completed" &&
                (CurrentSession?.sessionId != incoming.sessionId || CurrentSession.status != "completed"))
                DLWCharacterCharacteristicsRuntime.RefreshInventoryIfOpen();
            // A poll made immediately after entering sector 7 may still return a recently
            // cancelled/completed server record. It is history, not an invitation to open UI.
            bool incomingActive = incoming != null && (incoming.status == "requested" || incoming.status == "open");
            CurrentSession = !fromAction && CurrentSession == null && incoming != null && !incomingActive
                ? null : incoming;
            LastError = string.Empty;
            Changed?.Invoke();
        }

        private static Response Parse(UnityWebRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.downloadHandler?.text)) return null;
            try { return JsonUtility.FromJson<Response>(request.downloadHandler.text); }
            catch (ArgumentException) { return null; }
        }

        private static UnityWebRequest CreateRequest(string path, string json)
        {
            UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            request.timeout = 8;
            return request;
        }
    }
}
