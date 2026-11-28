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
    [Serializable] internal sealed class DLWCosmosPosition { public string sectorId; public float x, y; }
    [Serializable] internal sealed class DLWCosmosLayout
    {
        public bool success;
        public int revision;
        public DLWCosmosPosition[] positions;
    }

    // Created by the imperial map controller; no scene/Inspector setup required.
    internal sealed class DLWKnownCosmosMapView : MonoBehaviour
    {
        [Serializable] private sealed class RequestBody
        { public string token; public int expectedRevision; public DLWCosmosPosition[] positions; }
        private sealed class Marker
        {
            public string Id;
            public int Column, Row;
            public Vector2 Position, Default;
            public RectTransform Root;
            public DLWCosmosMesh Icon;
            public DynastyOrbitNodeDefinition Node;
        }
        private readonly List<Marker> markers = new List<Marker>();
        private readonly List<Vector2Int> links = new List<Vector2Int>();
        private RectTransform content;
        private ScrollRect scroll;
        private DLWCosmosMesh routes;
        private TMP_Text status;
        private Button editButton, saveButton, resetButton, reloadButton;
        private Action<DynastyOrbitNodeDefinition> selected;
        private Action empire;
        private bool editing, canEdit, dirty, busy, loaded, detail;
        private static bool HasEditorSession => ProfileService.I != null && ProfileService.I.HasVerifiedOzkullarDeveloperSession;
        private int revision;
        private int selection = -1;
        private const float DetailedWidth = 2350f;

        internal static GameObject Create(RectTransform parent, Action<DynastyOrbitNodeDefinition> onSelect,
            Action onEmpire, bool allowEditing = false)
        {
            RectTransform root = Rect(parent, "KnownCosmosMap");
            Stretch(root);
            var view = root.gameObject.AddComponent<DLWKnownCosmosMapView>();
            view.selected = onSelect;
            view.empire = onEmpire;
            view.Build();
            view.ConfigureEditing(allowEditing);
            return root.gameObject;
        }

        private void Build()
        {
            RectTransform viewport = Rect(transform, "StarfieldViewport");
            Stretch(viewport); viewport.offsetMin = new Vector2(0, 90);
            var backdrop = viewport.gameObject.AddComponent<Image>();
            backdrop.color = new Color(.006f,.013f,.031f,.48f);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = Rect(viewport, "CosmicSpace"); content.pivot = new Vector2(0, .5f); Stretch(content);
            var sky = content.gameObject.AddComponent<DLWCosmosMesh>(); sky.Mode = 0; sky.raycastTarget = false;
            var routeRoot = Rect(content, "ActualRoutes"); Stretch(routeRoot);
            routes = routeRoot.gameObject.AddComponent<DLWCosmosMesh>(); routes.Mode = 1; routes.raycastTarget = false;
            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = true; scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 45;
            Color tradeRoute = new Color(.44f, .95f, .77f, 1f);
            AddMarker("empire", 0, 0, default, GameLocalization.Text("dlw.atlas.solar_name"), tradeRoute);
            foreach (var definition in DLWOuterSectorCatalog.Sectors)
            {
                var node = new DynastyOrbitNodeDefinition(definition.Id.ToString(), definition.SceneName,
                    definition.Title, DynastyOrbitBelt.Meta, 0, DynastyOrbitStructure.Beacon,
                    GameLocalization.Text("dlw.atlas.outer_sector"));
                string sectorId = definition.Id.ToString();
                Color markerColor = DLWFreeMeridianCatalog.IsRouteLocation(sectorId)
                    ? tradeRoute : DLWFreeMeridianCatalog.IsDangerousLocation(sectorId)
                        ? new Color(1f, .3f, .24f, 1f) : new Color(.63f, .79f, .91f);
                AddMarker(sectorId, definition.Column, definition.Row, node,
                    sectorId, markerColor);
            }
            var nest = new DynastyOrbitNodeDefinition("36", DynastyDistrictCatalog.AntNestScene,
                GameLocalization.Text("dlw.atlas.nest_name"), DynastyOrbitBelt.Meta, 0, DynastyOrbitStructure.Shadow,
                GameLocalization.Text("dlw.atlas.nest_description"));
            AddMarker("36", 14, 0, nest, GameLocalization.Text("dlw.atlas.nest_name"), tradeRoute);
            for (int i = 0; i < markers.Count; i++)
                for (int j = i + 1; j < markers.Count; j++)
                    if (Math.Abs(markers[i].Column - markers[j].Column) + Math.Abs(markers[i].Row - markers[j].Row) == 1)
                        links.Add(new Vector2Int(i, j));
            // The aggregate Empire has exactly one exit: Stone Heart 16 -> 114.
            links.RemoveAll(pair => (pair.x == 0 || pair.y == 0) && markers[pair.x == 0 ? pair.y : pair.x].Id != "114");
            RectTransform toolbar = Rect(transform, "AtlasControls");
            toolbar.anchorMin = Vector2.zero; toolbar.anchorMax = Vector2.right;
            toolbar.pivot = new Vector2(.5f, 0); toolbar.sizeDelta = new Vector2(0, 78);
            var toolbarSurface = toolbar.gameObject.AddComponent<Image>();
            DLWPhoneHudStyle.GlassPanel(toolbarSurface, 18f);
            var glass = toolbar.Find("GlassSurface");
            if (glass != null) glass.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var layout = toolbar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 6, 6);
            layout.spacing = 8; layout.childControlWidth = true; layout.childForceExpandWidth = false;
            MakeButton(toolbar, GameLocalization.Text("dlw.atlas.cosmos_zoom"), () => { detail = !detail; ResizeContent(); }, 126);
            editButton = MakeButton(toolbar, GameLocalization.Text("dlw.atlas.cosmos_move"), () => SetEditing(!editing), 144);
            saveButton = MakeButton(toolbar, GameLocalization.Text("dlw.atlas.cosmos_save"), Save, 106);
            resetButton = MakeButton(toolbar, GameLocalization.Text("dlw.atlas.cosmos_reset"), ResetLayout, 100);
            reloadButton = MakeButton(toolbar, GameLocalization.Text("dlw.atlas.cosmos_reload"), () => { if (!busy) { dirty = false; StartCoroutine(Sync(false)); } }, 100);
            status = Label(toolbar, GameLocalization.Text("dlw.atlas.cosmos_choose"), 20);
            status.enableAutoSizing = true;
            status.fontSizeMin = 15; status.fontSizeMax = 23;
            status.textWrappingMode = TextWrappingModes.Normal;
            var element = status.gameObject.AddComponent<LayoutElement>(); element.flexibleWidth = 1;
            var legend = Label(toolbar, GameLocalization.Text("dlw.atlas.cosmos_legend"), 21);
            legend.richText = true;
            legend.enableAutoSizing = true; legend.fontSizeMin = 16; legend.fontSizeMax = 21;
            legend.gameObject.AddComponent<LayoutElement>().preferredWidth = 325;
            RebuildLines();
        }

        private void AddMarker(string id, int column, int row, DynastyOrbitNodeDefinition node, string caption, Color color)
        {
            float jitterX = column == 0 || id == "36" ? 0 : Mathf.Sin(column * 5.7f + row * 3.3f) * .011f;
            float jitterY = column == 0 || id == "36" ? 0 : Mathf.Sin(column * 2.4f + row * 4.7f) * .035f;
            Vector2 position = new Vector2(.065f + column * .062f + jitterX, .5f - row * .185f + jitterY);
            RectTransform root = Rect(content, "Sector_" + id);
            root.sizeDelta = new Vector2(82, 82); root.anchorMin = root.anchorMax = position;
            var hit = root.gameObject.AddComponent<Image>(); hit.color = Color.clear;
            RectTransform iconRoot = Rect(root, "Star"); Stretch(iconRoot);
            var icon = iconRoot.gameObject.AddComponent<DLWCosmosMesh>();
            icon.Mode = 2; icon.color = color; icon.raycastTarget = false;
            RectTransform textRoot = Rect(root, "Caption");
            textRoot.anchorMin = textRoot.anchorMax = new Vector2(.5f, 0);
            textRoot.sizeDelta = new Vector2(id == "36" || id == "empire" ? 184 : 72, 31);
            var text = Label(textRoot, caption, id == "36" || id == "empire" ? 23 : 21); Stretch(text.rectTransform);
            text.fontStyle = FontStyles.Bold;
            text.outlineWidth = .23f; text.outlineColor = new Color32(3, 9, 20, 255);
            text.color = color;
            int index = markers.Count;
            markers.Add(new Marker { Id = id, Column = column, Row = row, Node = node,
                Root = root, Icon = icon, Position = position, Default = position });
            var interaction = root.gameObject.AddComponent<DLWCosmosStarInteraction>();
            interaction.Click = () => Select(index);
            interaction.CanMove = () => editing && canEdit && !busy && HasEditorSession;
            interaction.Move = data => Move(index, data);
            interaction.Scroll = scroll; // assigned after the scroll component exists
        }

        private void Select(int index)
        {
            selection = index; RebuildLines();
            Marker marker = markers[index];
            if (editing) { status.text = GameLocalization.Text("dlw.atlas.cosmos_drag"); return; }
            if (marker.Id == "empire") empire?.Invoke(); else selected?.Invoke(marker.Node);
        }

        private void Move(int index, PointerEventData data)
        {
            if (!HasEditorSession || busy) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(content, data.position, data.pressEventCamera, out var point)) return;
            Rect rect = content.rect;
            var marker = markers[index];
            marker.Position = new Vector2(Mathf.Clamp((point.x - rect.xMin) / rect.width, .025f, .975f),
                Mathf.Clamp((point.y - rect.yMin) / rect.height, .06f, .94f));
            marker.Root.anchorMin = marker.Root.anchorMax = marker.Position;
            dirty = true; status.text = GameLocalization.Text("dlw.atlas.cosmos_dirty"); RebuildLines();
        }

        internal void ConfigureEditing(bool allowed)
        {
            canEdit = allowed; editButton.gameObject.SetActive(allowed);
            if (!allowed) editing = false;
            saveButton.gameObject.SetActive(allowed); resetButton.gameObject.SetActive(allowed); reloadButton.gameObject.SetActive(allowed);
        }

        private void SetEditing(bool enabled)
        {
            editing = enabled && canEdit && HasEditorSession;
            editButton.GetComponentInChildren<TMP_Text>().text = editing ? GameLocalization.Text("dlw.atlas.cosmos_done") : GameLocalization.Text("dlw.atlas.cosmos_move");
            status.text = editing ? GameLocalization.Text("dlw.atlas.cosmos_edit_hint") : dirty ? GameLocalization.Text("dlw.atlas.cosmos_dirty") : GameLocalization.Text("dlw.atlas.cosmos_choose");
        }
        private void ResetLayout()
        {
            if (busy) return;
            foreach (var marker in markers) { marker.Position = marker.Default; marker.Root.anchorMin = marker.Root.anchorMax = marker.Position; }
            dirty = true; status.text = GameLocalization.Text("dlw.atlas.cosmos_reset_dirty"); RebuildLines();
        }
        private void ResizeContent()
        {
            if (!content) return;
            float normalized = scroll.horizontalNormalizedPosition;
            content.anchorMin = Vector2.zero;
            content.anchorMax = detail ? Vector2.up : Vector2.one;
            content.sizeDelta = detail ? new Vector2(Mathf.Max(DetailedWidth, scroll.viewport.rect.width), 0) : Vector2.zero;
            content.anchoredPosition = Vector2.zero;
            if (detail) scroll.horizontalNormalizedPosition = normalized;
        }
        private void OnRectTransformDimensionsChange() { if (content) ResizeContent(); }
        private void OnEnable() { if (content && !loaded && !busy) StartCoroutine(Sync(false)); }
        private void Start() { if (!loaded && !busy) StartCoroutine(Sync(false)); }
        private void OnDisable() { StopAllCoroutines(); busy = false; }
        private void Save() { if (canEdit && !busy && ProfileService.I != null && ProfileService.I.HasVerifiedOzkullarDeveloperSession) StartCoroutine(Sync(true)); }
        private IEnumerator Sync(bool save)
        {
            string token = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrEmpty(token)) { status.text = GameLocalization.Text("dlw.atlas.cosmos_sign_in"); yield break; }
            busy = true;
            var body = new RequestBody { token = token, expectedRevision = revision };
            if (save)
            {
                body.positions = new DLWCosmosPosition[markers.Count];
                for (int i = 0; i < markers.Count; i++) body.positions[i] = new DLWCosmosPosition
                    { sectorId = markers[i].Id, x = markers[i].Position.x, y = markers[i].Position.y };
            }
            status.text = save ? GameLocalization.Text("dlw.atlas.cosmos_saving") : GameLocalization.Text("dlw.atlas.cosmos_loading");
            using (var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                save ? "/dynasty/world/developer/cosmos-layout" : "/dynasty/world/cosmos-layout"), "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
                request.downloadHandler = new DownloadHandlerBuffer(); request.SetRequestHeader("Content-Type", "application/json");
                BackendEndpoints.ApplyClientVersionHeaders(request); ProfileService.ApplySessionAuthorization(request, token);
                request.timeout = 12; yield return request.SendWebRequest();
                if (token != ProfileService.GetCurrentSessionToken()) { busy = false; yield break; }
                DLWCosmosLayout result = null;
                try { result = JsonUtility.FromJson<DLWCosmosLayout>(request.downloadHandler.text); } catch (ArgumentException) { }
                if (!BackendEndpoints.RequestFailed(request) && result != null && result.success)
                {
                    revision = result.revision; loaded = true;
                    if (save || !dirty) { Apply(result.positions); dirty = false; }
                    status.text = save ? GameLocalization.Text("dlw.atlas.cosmos_saved") : dirty ? GameLocalization.Text("dlw.atlas.cosmos_local_dirty") : GameLocalization.Text("dlw.atlas.cosmos_choose");
                }
                else if (request.responseCode == 409)
                    status.text = GameLocalization.Text("dlw.atlas.cosmos_conflict");
                else status.text = save ? GameLocalization.Text("dlw.atlas.cosmos_save_error") : GameLocalization.Text("dlw.atlas.cosmos_load_error");
            }
            busy = false;
        }
        private void Apply(DLWCosmosPosition[] positions)
        {
            if (positions == null) return;
            foreach (var marker in markers) { marker.Position = marker.Default; marker.Root.anchorMin = marker.Root.anchorMax = marker.Position; }
            foreach (var position in positions)
            {
                if (position == null || float.IsNaN(position.x) || float.IsNaN(position.y) || float.IsInfinity(position.x) || float.IsInfinity(position.y)) continue;
                foreach (var marker in markers) if (marker.Id == position.sectorId)
                { marker.Position = new Vector2(Mathf.Clamp01(position.x), Mathf.Clamp01(position.y)); marker.Root.anchorMin = marker.Root.anchorMax = marker.Position; break; }
            }
            RebuildLines();
        }
        private void RebuildLines()
        {
            routes.Points.Clear(); routes.Selected.Clear(); routes.TradeRoute.Clear();
            foreach (var pair in links)
            {
                routes.Points.Add(markers[pair.x].Position); routes.Points.Add(markers[pair.y].Position);
                routes.Selected.Add(pair.x == selection || pair.y == selection);
                string first = markers[pair.x].Id == "empire" ? "16" : markers[pair.x].Id;
                string second = markers[pair.y].Id == "empire" ? "16" : markers[pair.y].Id;
                routes.TradeRoute.Add(DLWFreeMeridianCatalog.IsRouteEdge(first, second));
            }
            for (int i = 0; i < markers.Count; i++)
            {
                markers[i].Icon.Focus = i == selection;
                markers[i].Icon.SetVerticesDirty();
            }
            routes.SetVerticesDirty();
        }
        private static RectTransform Rect(Transform parent, string name)
        { var value = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); value.SetParent(parent, false); return value; }
        private static void Stretch(RectTransform value)
        { value.anchorMin = Vector2.zero; value.anchorMax = Vector2.one; value.offsetMin = value.offsetMax = Vector2.zero; }
        private static TMP_Text Label(Transform parent, string value, float size)
        {
            var root = Rect(parent, "Text"); var text = root.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value; text.fontSize = size; text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(.72f, .85f, .92f); text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            MainLobbyButtonStyle.ApplyFont(text); return text;
        }
        private static Button MakeButton(Transform parent, string title, UnityEngine.Events.UnityAction action, float width)
        {
            var root = Rect(parent, title); var image = root.gameObject.AddComponent<Image>(); image.color = new Color(.055f, .13f, .19f, .95f);
            var element = root.gameObject.AddComponent<LayoutElement>(); element.preferredWidth = width + 24; element.minHeight = 50;
            var button = root.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
            DLWPhoneHudStyle.GlassPanel(image, 14f);
            var text = Label(root, title, 21);
            text.enableAutoSizing = true; text.fontSizeMin = 15; text.fontSizeMax = 21;
            Stretch(text.rectTransform); return button;
        }
    }

    internal sealed class DLWCosmosStarInteraction : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IInitializePotentialDragHandler
    {
        internal Action Click;
        internal Func<bool> CanMove;
        internal Action<PointerEventData> Move;
        internal ScrollRect Scroll;
        private bool moved, moving;
        public void OnInitializePotentialDrag(PointerEventData data) { moved = false; Scroll?.OnInitializePotentialDrag(data); }
        public void OnPointerClick(PointerEventData data) { if (!moved) Click?.Invoke(); }
        public void OnBeginDrag(PointerEventData data) { moved = true; moving = CanMove != null && CanMove(); if (!moving) Scroll?.OnBeginDrag(data); }
        public void OnDrag(PointerEventData data) { if (moving) Move?.Invoke(data); else Scroll?.OnDrag(data); }
        public void OnEndDrag(PointerEventData data) { if (!moving) Scroll?.OnEndDrag(data); moving = false; }
    }

    // One cached UGUI mesh each for the sky, route graph and each five-point star.
    // Rebuilds only on layout/selection changes; no Update, textures or per-frame allocations.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class DLWCosmosMesh : MaskableGraphic
    {
        internal int Mode;
        internal bool Focus;
        internal readonly List<Vector2> Points = new List<Vector2>();
        internal readonly List<bool> Selected = new List<bool>();
        internal readonly List<bool> TradeRoute = new List<bool>();
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Rect r = rectTransform.rect;
            if (Mode == 2)
            {
                Vector2 center = r.center;
                Color rim = Focus ? new Color(.98f,.79f,.40f,1f) : color;
                Disc(vh, center, new Vector2(29,29), new Color(rim.r,rim.g,rim.b,Focus ? .18f : .07f));
                Disc(vh, center, new Vector2(21,21), new Color(rim.r,rim.g,rim.b,Focus ? .96f : .55f));
                Disc(vh, center, new Vector2(18,18), new Color(.014f,.031f,.061f,1f));
                int start = vh.currentVertCount;
                vh.AddVert(center, new Color(.93f,.97f,1f), Vector2.zero);
                for (int i = 0; i < 10; i++)
                { float a = (90 + i * 36) * Mathf.Deg2Rad; float radius = i % 2 == 0 ? (Focus ? 15 : 13) : 5;
                    vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, color, Vector2.zero); }
                for (int i = 0; i < 10; i++) vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % 10);
            }
            else if (Mode == 1)
            {
                for (int i = 0; i + 1 < Points.Count; i += 2)
                {
                    bool active = Selected[i / 2];
                    bool trade = i / 2 < TradeRoute.Count && TradeRoute[i / 2];
                    Line(vh, At(r, Points[i]), At(r, Points[i + 1]), active ? 4f : trade ? 2f : 1f,
                        trade ? new Color(.34f,.84f,.69f,.56f)
                            : active ? new Color(.4f, .92f, 1, .95f) : new Color(.37f,.59f,.72f,.29f));
                }
            }
            else
            {
                var random = new System.Random(160912);
                for (int i = 0; i < 48; i++)
                {
                    float x = (float)random.NextDouble(); float y = .5f + Mathf.Sin(x * 9) * .22f + ((float)random.NextDouble() - .5f) * .35f;
                    var tint = x > .78f ? new Color(.55f, .10f, .12f, .08f) : new Color(.08f, .27f, .4f, .075f);
                    Disc(vh, At(r, new Vector2(x, y)), new Vector2(r.width * .085f, r.height * .3f), tint);
                }
                for (int i = 0; i < 500; i++)
                {
                    var point = At(r, new Vector2((float)random.NextDouble(), (float)random.NextDouble()));
                    float radius = (float)random.NextDouble() * 1.2f + .3f;
                    Line(vh, point - Vector2.right * radius, point + Vector2.right * radius, radius, new Color(.64f, .8f, 1, .16f + (float)random.NextDouble() * .48f));
                }
            }
        }
        private static Vector2 At(Rect rect, Vector2 p) => new Vector2(rect.xMin + p.x * rect.width, rect.yMin + p.y * rect.height);
        private static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 d = b - a; Vector2 n = new Vector2(-d.y, d.x).normalized * width * .5f; int start = vh.currentVertCount;
            vh.AddVert(a - n, tint, Vector2.zero); vh.AddVert(a + n, tint, Vector2.zero);
            vh.AddVert(b + n, tint, Vector2.zero); vh.AddVert(b - n, tint, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2); vh.AddTriangle(start, start + 2, start + 3);
        }
        private static void Disc(VertexHelper vh, Vector2 center, Vector2 radius, Color tint)
        {
            int start = vh.currentVertCount; vh.AddVert(center, tint, Vector2.zero);
            var edge = new Color(tint.r, tint.g, tint.b, 0);
            for (int i = 0; i < 24; i++)
            { float a = i * Mathf.PI / 12; vh.AddVert(center + new Vector2(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y), edge, Vector2.zero); }
            for (int i = 0; i < 24; i++) vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % 24);
        }
    }
}





