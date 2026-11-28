using System;
using System.Collections;
using System.Collections.Generic;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Runtime editor for the verified developer account. It moves the existing
    /// functional RectTransform instead of creating a decorative copy, then saves
    /// that transform into the authoritative online world.
    /// </summary>
    internal sealed class DLWDeveloperObjectMover : MonoBehaviour
    {
        [Serializable]
        private sealed class SavePayload
        {
            public string token;
            public string locationId;
            public string objectId;
            public float x;
            public float y;
            public float angle;
        }

        [Serializable]
        private sealed class SaveResponse
        {
            public bool success;
            public string error;
            public long revision;
        }

        private const string SavePath = "/dynasty/world/developer/object-transform";
        private sealed class MoveRecord
        {
            internal string Session, Location, ObjectId;
            internal Vector3 Before, After;
        }

        // Value-only history survives scene changes, with no fixed step limit.
        private readonly Dictionary<string, Stack<MoveRecord>> history = new Dictionary<string, Stack<MoveRecord>>();
        private readonly Dictionary<Behaviour, bool> pausedMotion = new Dictionary<Behaviour, bool>();
        private MoveRecord pendingMove;
        private bool pendingUndo;
        private bool saving;
        private string historySession;
        private Vector2 dragStartLocal, dragStartPosition;
        private Vector3 dragBefore;
        private Button undoButton;
        private TMP_Text undoLabel;
        private readonly List<RectTransform> candidates = new List<RectTransform>();
        private readonly Dictionary<RectTransform, DLWOrbitalObstacle> candidateObstacles =
            new Dictionary<RectTransform, DLWOrbitalObstacle>();
        private RectTransform worldRoot;
        private RectTransform selected;
        private RectTransform editorPanel;
        private Image editorInputSurface;
        private RectTransform statusBubble;
        private float statusVisibleUntil;
        private string undoIconKey;
        private TMP_Text statusLabel;
        private Canvas editorCanvas;
        private Button editorLauncher;
        private RectTransform editorSafeArea;
        private Vector2 lastPointerScreenPosition;
        private bool editMode;
        private bool dragging;
        private bool suppressWorldClickUntilRelease;
        private bool playerLockWasActive;
        private bool capturedPlayerLock;
        private float nextRefreshAt;
        private int appliedLayoutRevision = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isBatchMode || FindAnyObjectByType<DLWDeveloperObjectMover>() != null)
                return;
            GameObject host = new GameObject("DLW_DeveloperObjectMover");
            PersistentObjectUtility.DontDestroyOnLoad(host);
            host.AddComponent<DLWDeveloperObjectMover>();
        }

        private void Awake()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            StartCoroutine(BindScene());
        }

        private void OnDestroy()
        {
            RestoreMotion();
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            CloseEditor();
            worldRoot = null;
            appliedLayoutRevision = -1;
            candidates.Clear();
            candidateObstacles.Clear();
            StartCoroutine(BindScene());
        }

        private IEnumerator BindScene()
        {
            for (int attempt = 0; attempt < 50 && worldRoot == null; attempt++)
            {
                RectTransform[] all = FindObjectsByType<RectTransform>(FindObjectsInactive.Exclude);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name == "WorldObjects" && all[i].gameObject.scene == SceneManager.GetActiveScene())
                    {
                        worldRoot = all[i];
                        break;
                    }
                }
                if (worldRoot == null) yield return new WaitForSecondsRealtime(0.1f);
            }

            if (worldRoot == null) yield break;
            RefreshCandidates();
            ApplySavedTransforms();
            if (IsVerifiedDeveloper()) BuildEditorUi();
        }

        private void Update()
        {
            if (worldRoot == null) return;

            if (!IsVerifiedDeveloper())
            {
                if (editMode) CloseEditor();
                string locationId = DLWOnlineWorldRuntime.CurrentLocationId;
                int revision = DLWDeveloperObjectTransformRegistry.Revision;
                if (!string.IsNullOrEmpty(locationId) && appliedLayoutRevision != revision)
                {
                    appliedLayoutRevision = revision;
                    var objects = worldRoot.GetComponentsInChildren<RectTransform>(true);
                    foreach (RectTransform rect in objects)
                    {
                        if (DLWDeveloperObjectTransformRegistry.TryGet(locationId, rect.name, out Vector3 saved))
                            SetObjectTransform(rect, new Vector2(saved.x, saved.y), saved.z);
                    }
                }
                return;
            }

            string session = ProfileService.I.CurrentSessionToken;
            if (!string.Equals(historySession, session, StringComparison.Ordinal))
            {
                if (editMode) CloseEditor();
                history.Clear();
                if (!saving) pendingMove = null;
                historySession = session;
            }

            if (Time.unscaledTime >= nextRefreshAt)
            {
                nextRefreshAt = Time.unscaledTime + 0.5f;
                RefreshCandidates();
                ApplySavedTransforms();
            }

            if (editorPanel == null)
                BuildEditorUi();
            if (editorSafeArea != null && Screen.width > 0 && Screen.height > 0)
            {
                Rect safe = Screen.safeArea;
                editorSafeArea.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
                editorSafeArea.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
                editorSafeArea.offsetMin = editorSafeArea.offsetMax = Vector2.zero;
            }
            if (!editMode) return;
            if (statusBubble != null) statusBubble.gameObject.SetActive(Time.unscaledTime < statusVisibleUntil);
            RefreshUndoButton();
            if (Keyboard.current != null && Keyboard.current.zKey.wasPressedThisFrame &&
                (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed)) UndoLastMove();
            LockPlayerForEditing();
            if (suppressWorldClickUntilRelease && !PointerIsPressed())
                suppressWorldClickUntilRelease = false;
            // Pointer input is handled by the full-screen editor surface. Using an
            // EventSystem surface is reliable both in the Unity Game view and builds;
            // polling Mouse.current here can report editor-desktop coordinates.
        }

        private static bool IsVerifiedDeveloper() =>
            ProfileService.I != null && ProfileService.I.HasVerifiedOzkullarDeveloperSession;

        private void RefreshCandidates()
        {
            candidates.Clear();
            candidateObstacles.Clear();
            if (worldRoot == null) return;
            HashSet<RectTransform> unique = new HashSet<RectTransform>();
            DLWOrbitalObstacle[] obstacles = worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(false);
            for (int i = 0; i < obstacles.Length; i++)
            {
                RectTransform rect = obstacles[i].transform as RectTransform;
                if (rect == null || IsDynamicObject(rect) || !HasVisibleSprite(rect) || !unique.Add(rect)) continue;
                candidates.Add(rect);
                candidateObstacles[rect] = obstacles[i];
                EnsureDragHandle(rect, obstacles[i]);
            }

            // Some locations keep the collision component on an inner child or build
            // decorative stations without DLWOrbitalObstacle. Resolve the functional
            // object root from its visible sprite so the editor works consistently.
            Image[] images = worldRoot.GetComponentsInChildren<Image>(false);
            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                if (image == null || image.sprite == null || HasDynamicAncestor(image.transform)) continue;
                RectTransform root = ResolveStaticObjectRoot(image.rectTransform);
                if (root == null || root == worldRoot || IsGroupingContainer(root) ||
                    IsDynamicObject(root) || IsNonEditableLayer(root) || !unique.Add(root)) continue;
                float width = Mathf.Abs(root.rect.width);
                float height = Mathf.Abs(root.rect.height);
                if (Mathf.Max(width, height) < 70f || width > 3000f || height > 3000f) continue;
                candidates.Add(root);
                EnsureDragHandle(root, root.GetComponent<DLWOrbitalObstacle>());
            }

            for (int i = 0; i < candidates.Count; i++)
                EnsureLinkedSiblingLabels(candidates[i]);
        }

        private static void EnsureLinkedSiblingLabels(RectTransform target)
        {
            if (target == null || target.parent == null) return;
            string targetName = target.name.ToLowerInvariant();
            TMP_Text[] texts = target.parent.GetComponentsInChildren<TMP_Text>(false);
            for (int i = 0; i < texts.Length; i++)
            {
                TMP_Text text = texts[i];
                if (text == null || text.transform.parent != target.parent) continue;
                string stem = text.name.ToLowerInvariant()
                    .Replace("label", string.Empty).Replace("status", string.Empty).Trim('_', ' ');
                if (stem.Length < 4 || !targetName.Contains(stem)) continue;
                DLWDeveloperLinkedLabelFollower follower =
                    text.GetComponent<DLWDeveloperLinkedLabelFollower>();
                if (follower == null)
                    follower = text.gameObject.AddComponent<DLWDeveloperLinkedLabelFollower>();
                follower.Configure(target);
            }
        }

        private RectTransform ResolveStaticObjectRoot(RectTransform source)
        {
            // A collider marks the actual functional station root. Prefer the nearest
            // such ancestor and never climb to a location-wide grouping container.
            for (RectTransform ancestor = source; ancestor != null && ancestor != worldRoot;
                 ancestor = ancestor.parent as RectTransform)
            {
                if (ancestor.GetComponent<DLWOrbitalObstacle>() != null)
                    return ancestor;
            }

            RectTransform current = source;
            RectTransform resolved = source;
            while (current != null && current.parent != null && current.parent != worldRoot)
            {
                RectTransform parent = current.parent as RectTransform;
                if (parent == null || IsGroupingContainer(parent)) break;
                resolved = parent;
                current = current.parent as RectTransform;
            }
            return resolved;
        }

        private static bool IsGroupingContainer(RectTransform rect)
        {
            if (rect == null) return false;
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
                if (IsDynamicName(current.name)) return true;
            }
            return false;
        }

        private static bool IsNonEditableLayer(RectTransform rect)
        {
            string name = rect.name.ToLowerInvariant();
            string parent = rect.parent != null ? rect.parent.name.ToLowerInvariant() : string.Empty;
            return name.Contains("background") || name.Contains("backdrop") || name.Contains("starfield") ||
                   name.Contains("label") || name.Contains("trail") || name.Contains("glow") ||
                   parent.Contains("background") || parent.Contains("backdrop") || parent.Contains("transit") ||
                   parent.Contains("transport") || parent.Contains("patrol") || parent.Contains("player");
        }

        private void EnsureDragHandle(RectTransform target, DLWOrbitalObstacle obstacle)
        {
            Transform existing = target.Find("DeveloperDragHitArea");
            DLWDeveloperObjectDragHandle handle;
            if (existing == null)
            {
                GameObject value = new GameObject("DeveloperDragHitArea", typeof(RectTransform),
                    typeof(CanvasRenderer), typeof(Image), typeof(DLWDeveloperObjectDragHandle));
                value.transform.SetParent(target, false);
                handle = value.GetComponent<DLWDeveloperObjectDragHandle>();
            }
            else
            {
                handle = existing.GetComponent<DLWDeveloperObjectDragHandle>();
                if (handle == null) handle = existing.gameObject.AddComponent<DLWDeveloperObjectDragHandle>();
            }
            Vector2 obstacleSize = obstacle != null ? obstacle.SelectionHalfSize * 2f : Vector2.zero;
            handle.Configure(this, target, new Vector2(
                Mathf.Max(target.rect.width, obstacleSize.x, 120f),
                Mathf.Max(target.rect.height, obstacleSize.y, 120f)), editMode);
        }

        private static bool IsDynamicObject(RectTransform rect)
        {
            return IsDynamicName(rect.name);
        }

        private static bool IsDynamicName(string name)
        {
            string value = (name ?? string.Empty).ToLowerInvariant();
            // These are stationary functional buildings despite "ship" being part
            // of their names. They must remain editable as complete object roots.
            if (value == "lantershipdealership" || value == "lantershipexchange" ||
                value.Contains("shipdealership") || value.Contains("shipexchange") ||
                value.Contains("industrialshipyard") || value.Contains("industrial_shipyard") ||
                value.Contains("patroloutpost") || value.Contains("patrol_outpost"))
                return false;
            return value.Contains("player") || value.Contains("capsule") || value.Contains("ship") ||
                   value.Contains("patrol") || value.Contains("transport") || value.Contains("convoy") ||
                   value.Contains("salvage") || value.Contains("debris") || value.Contains("projectile") ||
                   value.Contains("transitring") || value.Contains("gate_ring") ||
                   value.Contains("ringvisual") || value.Contains("ringcollision") ||
                   value.Contains("collisionstrip") || value.Contains("boundary") ||
                   value.Contains("worldedge") || value.Contains("engine") || value.Contains("speech");
        }

        private static bool HasVisibleSprite(RectTransform root)
        {
            Image[] images = root.GetComponentsInChildren<Image>(false);
            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                if (image != null && image.sprite != null && image.color.a > 0.02f &&
                    image.name != "DeveloperDragHitArea") return true;
            }
            return false;
        }

        private void ApplySavedTransforms()
        {
            string locationId = DLWOnlineWorldRuntime.CurrentLocationId;
            if (string.IsNullOrWhiteSpace(locationId)) return;
            for (int i = 0; i < candidates.Count; i++)
            {
                RectTransform rect = candidates[i];
                if (rect == null || (dragging && rect == selected) ||
                    (pendingMove != null && pendingMove.Location == locationId && pendingMove.ObjectId == rect.name)) continue;
                if (!DLWDeveloperObjectTransformRegistry.TryGet(locationId, rect.name, out Vector3 saved)) continue;
                SetObjectTransform(rect, new Vector2(saved.x, saved.y), saved.z);
            }
        }

        private void BeginDrag(Vector2 screenPoint)
        {
            if (saving || pendingMove != null) return;
            Canvas canvas = worldRoot.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            selected = null;
            float bestVisualScore = float.MaxValue;
            for (int i = candidates.Count - 1; i >= 0; i--)
            {
                RectTransform candidate = candidates[i];
                if (candidate == null) continue;
                if (TryGetVisibleHitScore(candidate, screenPoint, camera, out float score) &&
                    score < bestVisualScore)
                {
                    selected = candidate;
                    bestVisualScore = score;
                }
            }

            // Collision geometry is only a fallback for sprites whose visible bounds
            // cannot be resolved. Never pick the nearest unrelated object.
            if (selected == null)
            {
                float bestObstacleDistance = float.MaxValue;
                foreach (KeyValuePair<RectTransform, DLWOrbitalObstacle> pair in candidateObstacles)
                {
                    if (pair.Key == null || pair.Value == null ||
                        !pair.Value.ContainsScreenPoint(screenPoint, camera)) continue;
                    Vector2 center = RectTransformUtility.WorldToScreenPoint(camera,
                        pair.Key.TransformPoint(pair.Key.rect.center));
                    float distance = Vector2.SqrMagnitude(center - screenPoint);
                    if (distance >= bestObstacleDistance) continue;
                    selected = pair.Key;
                    bestObstacleDistance = distance;
                }
            }
            if (selected == null)
            {
                SetStatus("Нажмите по корпусу здания");
                return;
            }
            BeginDragExact(selected, screenPoint, camera);
        }

        private static bool TryGetVisibleHitScore(RectTransform candidate, Vector2 screenPoint,
            Camera eventCamera, out float bestScore)
        {
            bestScore = float.MaxValue;
            bool hit = false;
            Image[] visuals = candidate.GetComponentsInChildren<Image>(false);
            for (int i = 0; i < visuals.Length; i++)
            {
                Image visual = visuals[i];
                if (visual == null || visual.sprite == null || visual.color.a <= 0.02f ||
                    visual.name == "DeveloperDragHitArea" ||
                    visual.name.IndexOf("label", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                RectTransform visualRect = visual.rectTransform;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(visualRect, screenPoint,
                        eventCamera, out Vector2 local)) continue;

                Rect drawn = ResolveDrawnSpriteRect(visual);
                if (!drawn.Contains(local)) continue;
                if (!IsOpaqueSpritePoint(visual, drawn, local)) continue;

                float nx = (local.x - drawn.center.x) / Mathf.Max(1f, drawn.width * 0.5f);
                float ny = (local.y - drawn.center.y) / Mathf.Max(1f, drawn.height * 0.5f);
                // Prefer the visible object whose body is closest to the pointer.
                float score = nx * nx + ny * ny + drawn.width * drawn.height * 0.00000001f;
                if (score >= bestScore) continue;
                bestScore = score;
                hit = true;
            }
            return hit;
        }

        private static Rect ResolveDrawnSpriteRect(Image visual)
        {
            Rect rect = visual.rectTransform.rect;
            if (!visual.preserveAspect || visual.sprite == null) return rect;
            Vector2 spriteSize = visual.sprite.rect.size;
            if (spriteSize.x <= 0f || spriteSize.y <= 0f) return rect;
            float scale = Mathf.Min(rect.width / spriteSize.x, rect.height / spriteSize.y);
            Vector2 size = spriteSize * scale;
            return new Rect(rect.center - size * 0.5f, size);
        }

        private static bool IsOpaqueSpritePoint(Image visual, Rect drawn, Vector2 local)
        {
            Texture2D texture = visual.sprite != null ? visual.sprite.texture : null;
            if (texture == null || !texture.isReadable) return true;
            try
            {
                float u = Mathf.InverseLerp(drawn.xMin, drawn.xMax, local.x);
                float v = Mathf.InverseLerp(drawn.yMin, drawn.yMax, local.y);
                Rect textureRect = visual.sprite.textureRect;
                float textureU = (textureRect.x + u * textureRect.width) / texture.width;
                float textureV = (textureRect.y + v * textureRect.height) / texture.height;
                return texture.GetPixelBilinear(textureU, textureV).a * visual.color.a > 0.08f;
            }
            catch (UnityException)
            {
                return true;
            }
        }

        internal void BeginDragExact(RectTransform target, Vector2 screenPoint, Camera eventCamera)
        {
            if (!editMode || target == null || saving || pendingMove != null || dragging) return;
            selected = target;
            RectTransform parent = selected.parent as RectTransform;
            if (parent == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint,
                    eventCamera, out Vector2 local))
            {
                selected = null;
                return;
            }
            lastPointerScreenPosition = screenPoint;
            dragStartLocal = local;
            dragStartPosition = selected.anchoredPosition;
            dragBefore = ReadCanonicalTransform(selected);
            PauseMotion(selected);
            dragging = true;
            SetStatus("Двигайте объект · клик для установки");
        }

        private void ContinueDrag(Vector2 screenPoint)
        {
            Canvas canvas = worldRoot.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            ContinueDragExact(screenPoint, camera);
        }

        internal void ContinueDragExact(Vector2 screenPoint, Camera eventCamera)
        {
            if (!dragging || saving) return;
            RectTransform parent = selected != null ? selected.parent as RectTransform : null;
            if (parent == null ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint,
                    eventCamera, out Vector2 currentLocal)) return;

            // Never feed an animated position back into its origin. Use the fixed
            // drag-start pose so orbit offsets cannot accumulate on pointer events.
            Vector2 target = dragStartPosition + currentLocal - dragStartLocal;
            lastPointerScreenPosition = screenPoint;
            target.x = Mathf.Clamp(target.x, -5050f, 5050f);
            target.y = Mathf.Clamp(target.y, -2850f, 2850f);
            SetObjectTransform(selected, target, selected.localEulerAngles.z);
            SetStatus("X " + Mathf.RoundToInt(target.x) + " · Y " + Mathf.RoundToInt(target.y));
            FindAnyObjectByType<DLWPlayerCapsuleController>()?.RefreshObstacles();
        }

        private void EndDrag()
        {
            if (!dragging || selected == null) return;
            dragging = false;
            Vector2 delta = selected.anchoredPosition - dragStartPosition;
            Vector3 after = new Vector3(dragBefore.x + delta.x, dragBefore.y + delta.y, dragBefore.z);
            if (delta.sqrMagnitude < 0.01f)
            {
                SetObjectTransform(selected, new Vector2(dragBefore.x, dragBefore.y), dragBefore.z);
                selected = null;
                RestoreMotion();
                return;
            }
            pendingMove = new MoveRecord { Session = historySession,
                Location = DLWOnlineWorldRuntime.CurrentLocationId, ObjectId = selected.name,
                Before = dragBefore, After = after };
            pendingUndo = false;
            ApplyMoveTransform(pendingMove, after);
            selected = null;
            StartCoroutine(SavePendingMove());
        }

        internal void EndDragExact() => EndDrag();

        private Stack<MoveRecord> CurrentHistory()
        {
            string location = DLWOnlineWorldRuntime.CurrentLocationId ?? string.Empty;
            if (!history.TryGetValue(location, out Stack<MoveRecord> stack))
                history[location] = stack = new Stack<MoveRecord>();
            return stack;
        }

        private void UndoLastMove()
        {
            if (!editMode || !IsVerifiedDeveloper() || saving) return;
            if (pendingMove != null)
            {
                if (pendingMove.Session == historySession) StartCoroutine(SavePendingMove());
                return;
            }
            if (dragging)
            {
                SetObjectTransform(selected, new Vector2(dragBefore.x, dragBefore.y), dragBefore.z);
                dragging = false;
                selected = null;
                RestoreMotion();
                SetStatus("ПЕРЕМЕЩЕНИЕ ОТМЕНЕНО");
                return;
            }
            Stack<MoveRecord> stack = CurrentHistory();
            if (stack.Count == 0) return;
            MoveRecord move = stack.Peek();
            if (DLWDeveloperObjectTransformRegistry.TryGet(move.Location, move.ObjectId, out Vector3 current) &&
                ((new Vector2(current.x - move.After.x, current.y - move.After.y)).sqrMagnitude > 0.01f ||
                 Mathf.Abs(Mathf.DeltaAngle(current.z, move.After.z)) > 0.01f))
            {
                SetStatus("ОТМЕНА НЕДОСТУПНА: объект уже перемещён другим редактором");
                return;
            }
            pendingMove = move;
            pendingUndo = true;
            StartCoroutine(SavePendingMove());
        }

        private IEnumerator SavePendingMove()
        {
            MoveRecord move = pendingMove;
            if (saving || move == null || !IsVerifiedDeveloper() ||
                move.Session != ProfileService.I.CurrentSessionToken) yield break;
            bool undo = pendingUndo;
            Vector3 target = undo ? move.Before : move.After;
            SavePayload payload = new SavePayload { token = move.Session, locationId = move.Location,
                objectId = move.ObjectId, x = target.x, y = target.y, angle = target.z };
            saving = true;
            RefreshUndoButton();
            SetStatus((undo ? "ОТМЕНА: " : "СОХРАНЕНИЕ: ") + move.ObjectId);
            using UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, SavePath), "POST");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = 20;
            request.SetRequestHeader("Content-Type", "application/json");
            ProfileService.ApplySessionAuthorization(request);
            yield return request.SendWebRequest();
            SaveResponse response = null;
            try { response = JsonUtility.FromJson<SaveResponse>(request.downloadHandler.text); }
            catch (Exception) { }
            saving = false;
            RestoreMotion();
            if (ProfileService.I == null || move.Session != ProfileService.I.CurrentSessionToken)
            {
                pendingMove = null;
                yield break;
            }
            if (request.result == UnityWebRequest.Result.Success && response != null && response.success)
            {
                ApplyMoveTransform(move, target, response.revision);
                if (!history.TryGetValue(move.Location, out Stack<MoveRecord> stack))
                    history[move.Location] = stack = new Stack<MoveRecord>();
                if (undo) { if (stack.Count > 0 && ReferenceEquals(stack.Peek(), move)) stack.Pop(); }
                else stack.Push(move);
                pendingMove = null;
                SetStatus((undo ? "ОТМЕНЕНО: " : "СОХРАНЕНО: ") + move.ObjectId);
            }
            else if (request.responseCode >= 400 && request.responseCode < 500)
            {
                // A definite rejection must not leave an optimistic position in the world.
                ApplyMoveTransform(move, undo ? move.After : move.Before);
                pendingMove = null;
                SetStatus("СЕРВЕР ОТКЛОНИЛ ИЗМЕНЕНИЕ: " + (response?.error ?? request.responseCode.ToString()));
            }
            else
            {
                // Unknown network outcome: retry this exact absolute transform before allowing another edit.
                SetStatus("НЕТ ПОДТВЕРЖДЕНИЯ · нажмите ПОВТОРИТЬ");
            }
            RefreshUndoButton();
        }

        private void ApplyMoveTransform(MoveRecord move, Vector3 value, long revision = 0)
        {
            DLWDeveloperObjectTransformRegistry.Apply(move.Location, move.ObjectId, value.x, value.y, value.z, revision);
            if (DLWDeveloperObjectTransformRegistry.TryGet(move.Location, move.ObjectId, out Vector3 saved))
                value = saved;
            if (move.Location != DLWOnlineWorldRuntime.CurrentLocationId) return;
            foreach (RectTransform rect in candidates)
                if (rect != null && rect.name == move.ObjectId)
                    SetObjectTransform(rect, new Vector2(value.x, value.y), value.z);
            FindAnyObjectByType<DLWPlayerCapsuleController>()?.RefreshObstacles();
        }

        private void SetStatus(string text)
        {
            if (statusLabel != null) statusLabel.text = text;
            statusVisibleUntil = Time.unscaledTime + 3f;
            if (statusBubble != null) statusBubble.gameObject.SetActive(editMode);
        }

        private void RefreshUndoButton()
        {
            if (undoButton == null) return;
            int count = CurrentHistory().Count;
            undoButton.interactable = !saving && (dragging || pendingMove != null || count > 0);
            if (undoLabel != null) undoLabel.text = saving ? "…" : pendingMove != null ? "!" : count.ToString();
            string iconKey = pendingMove != null ? "refresh" : "undo";
            if (undoIconKey != iconKey)
            {
                undoIconKey = iconKey;
                CenterEditorIcon(undoButton, iconKey);
            }
        }

        private static Vector3 ReadCanonicalTransform(RectTransform rect)
        {
            if (DLWDeveloperObjectTransformRegistry.TryGet(DLWOnlineWorldRuntime.CurrentLocationId, rect.name, out Vector3 saved))
                return saved;
            Vector2 origin = rect.anchoredPosition;
            if (rect.TryGetComponent(out DLWStorageAnchoredDrift storage)) origin = storage.MovementOrigin;
            else if (rect.TryGetComponent(out DLWHiveHorizontalMotion hive)) origin = hive.MovementOrigin;
            else if (rect.TryGetComponent(out DLWFloatingObjectMotion floating)) origin = floating.MovementOrigin;
            else if (rect.TryGetComponent(out DLWIceObjectDrift ice)) origin = ice.MovementOrigin;
            else if (rect.TryGetComponent(out DLWEnvironmentDrift environment)) origin = environment.MovementOrigin;
            else if (rect.TryGetComponent(out DLWMarketModuleMotion market)) origin = market.MovementOrigin;
            return new Vector3(origin.x, origin.y, NormalizeAngle(rect.localEulerAngles.z));
        }

        private void PauseMotion(RectTransform rect)
        {
            RestoreMotion();
            foreach (Behaviour motion in rect.GetComponents<Behaviour>())
                if (motion is DLWStorageAnchoredDrift || motion is DLWHiveHorizontalMotion ||
                    motion is DLWFloatingObjectMotion || motion is DLWIceObjectDrift ||
                    motion is DLWEnvironmentDrift || motion is DLWMarketModuleMotion)
                {
                    pausedMotion[motion] = motion.enabled;
                    motion.enabled = false;
                }
        }

        private void RestoreMotion()
        {
            foreach (KeyValuePair<Behaviour, bool> item in pausedMotion)
                if (item.Key != null) item.Key.enabled = item.Value;
            pausedMotion.Clear();
        }

        private static void SetObjectTransform(RectTransform rect, Vector2 position, float angle)
        {
            DLWStorageAnchoredDrift drift = rect.GetComponent<DLWStorageAnchoredDrift>();
            DLWHiveHorizontalMotion hiveMotion = rect.GetComponent<DLWHiveHorizontalMotion>();
            DLWFloatingObjectMotion floatingMotion = rect.GetComponent<DLWFloatingObjectMotion>();
            DLWIceObjectDrift iceDrift = rect.GetComponent<DLWIceObjectDrift>();
            DLWEnvironmentDrift environmentDrift = rect.GetComponent<DLWEnvironmentDrift>();
            DLWMarketModuleMotion marketMotion = rect.GetComponent<DLWMarketModuleMotion>();
            if (drift != null) drift.Rebase(position);
            else if (hiveMotion != null) hiveMotion.Rebase(position);
            else if (floatingMotion != null) floatingMotion.Rebase(position);
            else if (iceDrift != null) iceDrift.Rebase(position);
            else if (environmentDrift != null) environmentDrift.Rebase(position);
            else if (marketMotion != null) marketMotion.Rebase(position);
            else rect.anchoredPosition = position;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void BuildEditorUi()
        {
            RectTransform safeArea = worldRoot != null && worldRoot.parent != null
                ? worldRoot.parent.Find("SafeArea") as RectTransform : null;
            if (safeArea == null) return;
            if (editorCanvas != null) Destroy(editorCanvas.gameObject);
            if (editorLauncher != null) Destroy(editorLauncher.gameObject);
            GameObject canvasObject = new GameObject("DLW_DeveloperObjectEditor", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            editorCanvas = canvasObject.GetComponent<Canvas>();
            editorCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            editorCanvas.sortingOrder = 32000;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844f, 390f);
            scaler.matchWidthOrHeight = 1f;

            editorInputSurface = new GameObject("ObjectEditorInputSurface", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image), typeof(DLWDeveloperObjectInputSurface)).GetComponent<Image>();
            editorInputSurface.transform.SetParent(canvasObject.transform, false);
            DLWMarketUi.Stretch(editorInputSurface.rectTransform, Vector2.zero, Vector2.zero);
            editorInputSurface.color = new Color(0f, 0f, 0f, 0.001f);
            editorInputSurface.raycastTarget = false;
            editorInputSurface.GetComponent<DLWDeveloperObjectInputSurface>().Configure(this);

            editorSafeArea = new GameObject("EditorSafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            editorSafeArea.SetParent(canvasObject.transform, false);
            DLWMarketUi.Stretch(editorSafeArea, Vector2.zero, Vector2.zero);
            editorPanel = new GameObject("CompactObjectEditor", typeof(RectTransform)).GetComponent<RectTransform>();
            editorPanel.SetParent(editorSafeArea, false);
            editorPanel.anchorMin = editorPanel.anchorMax = editorPanel.pivot = Vector2.one;
            editorPanel.anchoredPosition = new Vector2(-84f, -74f);
            editorPanel.sizeDelta = new Vector2(52f, 108f);

            undoButton = CreateEditorIconButton("UndoMove", "undo", 0f, UndoLastMove);
            CreateEditorIconButton("FinishEditing", "check", -56f, ToggleEditor);
            undoLabel = CreateCompactText(undoButton.transform, "UndoCount", 11f);
            undoLabel.rectTransform.anchorMin = undoLabel.rectTransform.anchorMax = new Vector2(1f, 0f);
            undoLabel.rectTransform.pivot = new Vector2(1f, 0f);
            undoLabel.rectTransform.anchoredPosition = new Vector2(-3f, 3f);
            undoLabel.rectTransform.sizeDelta = new Vector2(32f, 15f);
            undoLabel.alignment = TextAlignmentOptions.BottomRight;
            undoIconKey = null;
            RefreshUndoButton();

            Image hint = new GameObject("EditorHint", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            hint.transform.SetParent(editorPanel, false);
            hint.color = new Color(0.015f, 0.045f, 0.06f, 0.92f);
            hint.raycastTarget = false;
            statusBubble = hint.rectTransform;
            statusBubble.anchorMin = statusBubble.anchorMax = new Vector2(0f, 1f);
            statusBubble.pivot = Vector2.one;
            statusBubble.anchoredPosition = new Vector2(-8f, 0f);
            statusBubble.sizeDelta = new Vector2(200f, 44f);
            DLWPhoneHudStyle.Round(hint, 8f, new Color(0.2f, 0.43f, 0.48f));
            statusLabel = CreateCompactText(statusBubble, "EditorHintText", 12f);
            DLWMarketUi.Stretch(statusLabel.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            statusLabel.textWrappingMode = TextWrappingModes.Normal;
            statusLabel.overflowMode = TextOverflowModes.Ellipsis;
            statusBubble.gameObject.SetActive(false);
            editorLauncher = DLWCollapsibleHudColumns.RegisterDeveloperAction(safeArea, ToggleEditor);
            editorPanel.gameObject.SetActive(false);
        }

        private Button CreateEditorIconButton(string name, string key, float y, UnityEngine.Events.UnityAction action)
        {
            Button button = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
            button.transform.SetParent(editorPanel, false);
            button.targetGraphic = button.GetComponent<Image>();
            RectTransform rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(52f, 52f);
            button.onClick.AddListener(action);
            DLWPhoneHudStyle.Button(button, null, null, false);
            CenterEditorIcon(button, key);
            return button;
        }

        private static void CenterEditorIcon(Button button, string key)
        {
            Image icon = DLWPhoneHudStyle.Icon((RectTransform)button.transform, key,
                new Color(0.58f, 0.87f, 0.9f), 26f, 0f);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            icon.rectTransform.anchoredPosition = Vector2.zero;
        }

        private static TMP_Text CreateCompactText(Transform parent, string name, float fontSize)
        {
            TMP_Text label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            label.transform.SetParent(parent, false);
            MainLobbyButtonStyle.ApplyFont(label);
            label.fontSize = fontSize;
            label.enableAutoSizing = false;
            label.color = new Color(0.75f, 0.95f, 1f);
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private void ToggleEditor()
        {
            if (editMode && dragging) EndDrag();
            editMode = !editMode;
            if (editorInputSurface != null) editorInputSurface.raycastTarget = editMode;
            if (editMode)
            {
                LockPlayerForEditing();
                suppressWorldClickUntilRelease = true;
            }
            else RestorePlayerMovement();
            RefreshCandidates();
            editorPanel.gameObject.SetActive(editMode);
            SetStatus("Выберите объект · стрелка: отмена · галочка: готово");
        }

        private void CloseEditor()
        {
            if (dragging && selected != null)
                SetObjectTransform(selected, new Vector2(dragBefore.x, dragBefore.y), dragBefore.z);
            RestoreMotion();
            RestorePlayerMovement();
            editMode = false;
            dragging = false;
            selected = null;
            suppressWorldClickUntilRelease = false;
            editorInputSurface = null;
            if (editorLauncher != null) Destroy(editorLauncher.gameObject);
            editorLauncher = null;
            editorSafeArea = null;
            if (editorCanvas != null) Destroy(editorCanvas.gameObject);
            editorCanvas = null;
            editorPanel = null;
            statusLabel = null;
            statusBubble = null;
            undoButton = null;
            undoLabel = null;
        }

        private void LockPlayerForEditing()
        {
            DLWPlayerCapsuleController player = FindAnyObjectByType<DLWPlayerCapsuleController>();
            if (player == null) return;
            if (!capturedPlayerLock)
            {
                playerLockWasActive = player.IsMovementLocked;
                capturedPlayerLock = true;
            }
            player.HoldPosition();
            player.SetMovementLocked(true);
        }

        private void RestorePlayerMovement()
        {
            DLWPlayerCapsuleController player = FindAnyObjectByType<DLWPlayerCapsuleController>();
            if (player != null && capturedPlayerLock && !playerLockWasActive) player.SetMovementLocked(false);
            playerLockWasActive = false;
            capturedPlayerLock = false;
        }

        private bool PointerHitsEditor(Vector2 screenPoint) => editorPanel != null &&
            RectTransformUtility.RectangleContainsScreenPoint(editorPanel, screenPoint, null);

        internal void HandleEditorPointerMove(Vector2 screenPoint)
        {
            if (!editMode || !dragging || suppressWorldClickUntilRelease) return;
            ContinueDrag(screenPoint);
        }

        internal void HandleEditorPointerClick(Vector2 screenPoint)
        {
            if (!editMode) return;
            if (suppressWorldClickUntilRelease)
            {
                suppressWorldClickUntilRelease = false;
                return;
            }
            if (dragging)
            {
                ContinueDrag(screenPoint);
                EndDrag();
            }
            else
            {
                BeginDrag(screenPoint);
            }
        }

        private static Vector2 ReadPointerPosition()
        {
            if (Mouse.current != null) return Mouse.current.position.ReadValue();
            if (Touchscreen.current != null) return Touchscreen.current.primaryTouch.position.ReadValue();
            return Vector2.zero;
        }

        private static bool PointerPressedThisFrame() =>
            Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame ||
            Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;

        private static bool PointerIsPressed() =>
            Mouse.current != null && Mouse.current.leftButton.isPressed ||
            Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed;

        private static bool PointerReleasedThisFrame() =>
            Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame ||
            Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame;

        private static float NormalizeAngle(float value)
        {
            value %= 360f;
            return value > 180f ? value - 360f : value;
        }
    }

    internal sealed class DLWDeveloperLinkedLabelFollower : MonoBehaviour
    {
        private RectTransform target;
        private RectTransform label;
        private Vector2 offset;
        private bool configured;

        internal void Configure(RectTransform value)
        {
            if (configured || value == null) return;
            target = value;
            label = transform as RectTransform;
            if (label == null) return;
            offset = label.anchoredPosition - target.anchoredPosition;
            configured = true;
        }

        private void LateUpdate()
        {
            if (!configured || target == null || label == null) return;
            label.anchoredPosition = target.anchoredPosition + offset;
        }
    }

    internal sealed class DLWDeveloperObjectInputSurface : MonoBehaviour, IPointerClickHandler,
        IPointerMoveHandler
    {
        private DLWDeveloperObjectMover owner;

        internal void Configure(DLWDeveloperObjectMover value) => owner = value;

        public void OnPointerClick(PointerEventData eventData)
        {
            owner?.HandleEditorPointerClick(eventData.position);
            eventData.Use();
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            owner?.HandleEditorPointerMove(eventData.position);
        }
    }

    internal sealed class DLWDeveloperObjectDragHandle : MonoBehaviour, IPointerDownHandler,
        IDragHandler, IPointerUpHandler
    {
        private DLWDeveloperObjectMover owner;
        private RectTransform target;
        private Image image;

        internal void Configure(DLWDeveloperObjectMover editor, RectTransform objectTarget,
            Vector2 hitAreaSize, bool active)
        {
            owner = editor;
            target = objectTarget;
            RectTransform rect = transform as RectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = hitAreaSize;
            image = image != null ? image : GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.001f);
            image.raycastTarget = false;
            transform.SetAsLastSibling();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            owner?.BeginDragExact(target, eventData.position, eventData.pressEventCamera);
            eventData.Use();
        }

        public void OnDrag(PointerEventData eventData)
        {
            owner?.ContinueDragExact(eventData.position, eventData.pressEventCamera);
            eventData.Use();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            owner?.EndDragExact();
            eventData.Use();
        }
    }
}
