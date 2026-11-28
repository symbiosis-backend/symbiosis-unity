using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Shared visual objects for cosmic sectors. Their exact composition is added
    /// only for the authenticated layout review; no sector composition is embedded
    /// in the client and these objects have no mining logic.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class DLWCosmicResourceObjectsRuntime : MonoBehaviour
    {
        [Serializable] private sealed class Request { public string token; }
        [Serializable] private sealed class Sector
        {
            public string sectorId, title, main, minor, trace, randomFinds, notes;
        }
        [Serializable] private sealed class Response
        {
            public bool ok;
            public string version;
            public Sector[] sectors, plannedSectors;
        }

        private enum ModelKind
        {
            Stone, Metal, Carbonaceous, Ice, Comet, Debris, OreVeins,
            RareCrystals, Gas, Radioactive
        }

        private readonly struct ModelSpec
        {
            internal readonly string Elements;
            internal ModelSpec(string elements) { Elements = elements; }
        }

        private sealed class ObjectView
        {
            internal int Index;
            internal ModelKind Kind;
            internal RectTransform Root;
        }

        private const string Endpoint = "/dynasty/world/developer/cosmos-resources";
        private const string ResourceRoot = "DynastyLegacy/CosmicResourceObjects/";
        private static readonly Vector2[] Positions =
        {
            new Vector2(-6200f, 3150f), new Vector2(0f, 4250f), new Vector2(6200f, 3000f),
            new Vector2(-3900f, -3550f), new Vector2(4100f, -3450f)
        };
        private static readonly ModelKind[] ModelCatalog =
        {
            ModelKind.Stone, ModelKind.Metal, ModelKind.Carbonaceous, ModelKind.Ice,
            ModelKind.Comet, ModelKind.Debris, ModelKind.OreVeins, ModelKind.RareCrystals,
            ModelKind.Gas, ModelKind.Radioactive
        };
        private RectTransform worldRoot;
        private RectTransform mockupRoot;
        private readonly List<ObjectView> objectViews = new List<ObjectView>(5);
        private string sectorId;
        private string observedToken;
        private float layoutScale = 1f;
        private UnityWebRequest pendingRequest;
        private bool configured;
        private bool detailsApplied;

        private static bool Allowed => ProfileService.I != null &&
            ProfileService.I.HasVerifiedOzkullarDeveloperSession;

        internal static DLWCosmicResourceObjectsRuntime Create(RectTransform world, string id,
            float scale = 1f)
        {
            if (world == null || string.IsNullOrWhiteSpace(id)) return null;
            var runtime = world.GetComponent<DLWCosmicResourceObjectsRuntime>();
            if (runtime == null) runtime = world.gameObject.AddComponent<DLWCosmicResourceObjectsRuntime>();
            runtime.Configure(world, id.Trim(), scale);
            return runtime;
        }

        private void Configure(RectTransform world, string id, float scale)
        {
            worldRoot = world;
            sectorId = id;
            layoutScale = Mathf.Clamp(scale, .25f, 1f);
            configured = true;
            BuildPublicMockups();
            RefreshAccess();
        }

        private void OnEnable() => ProfileService.ProfileChanged += RefreshAccess;

        private void OnDisable()
        {
            ProfileService.ProfileChanged -= RefreshAccess;
            CancelRequest();
            ClearMockups();
        }

        private void Update()
        {
            if (!configured) return;
            string token = Allowed ? ProfileService.GetCurrentSessionToken() : null;
            if (!string.Equals(token, observedToken, StringComparison.Ordinal)) RefreshAccess();
        }

        private void RefreshAccess()
        {
            if (!configured) return;
            string token = Allowed ? ProfileService.GetCurrentSessionToken() : null;
            if (string.IsNullOrEmpty(token))
            {
                observedToken = null;
                CancelRequest();
                ClearDeveloperDetails();
                return;
            }
            if (string.Equals(token, observedToken, StringComparison.Ordinal) &&
                (detailsApplied || pendingRequest != null)) return;
            observedToken = token;
            CancelRequest();
            ClearDeveloperDetails();
            StartCoroutine(Load(token, sectorId));
        }

        private IEnumerator Load(string token, string requestedSector)
        {
            using (var request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, Endpoint), "POST"))
            {
                pendingRequest = request;
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(
                    JsonUtility.ToJson(new Request { token = token })));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request, token);
                request.timeout = 12;
                yield return request.SendWebRequest();
                pendingRequest = null;
                if (!Allowed || token != ProfileService.GetCurrentSessionToken() ||
                    requestedSector != sectorId) yield break;

                Response response = null;
                if (!BackendEndpoints.RequestFailed(request))
                {
                    try { response = JsonUtility.FromJson<Response>(request.downloadHandler.text); }
                    catch (ArgumentException) { }
                }
                if (response == null || !response.ok || response.sectors == null) yield break;
                Sector sector = Array.Find(response.sectors,
                    row => row != null && row.sectorId == requestedSector);
                if (sector == null || !HasComposition(sector)) yield break;
                ApplyDeveloperDetails(sector);
            }
        }

        private void BuildPublicMockups()
        {
            ClearMockups();
            if (sectorId == "140" || sectorId == "141") return;
            mockupRoot = new GameObject("CosmicResourceObjects", typeof(RectTransform))
                .GetComponent<RectTransform>();
            mockupRoot.SetParent(worldRoot, false);
            mockupRoot.anchorMin = mockupRoot.anchorMax = mockupRoot.pivot = new Vector2(.5f, .5f);
            mockupRoot.anchoredPosition = Vector2.zero;
            mockupRoot.sizeDelta = worldRoot.sizeDelta;
            mockupRoot.SetSiblingIndex(Mathf.Min(1, worldRoot.childCount - 1));

            int seed = int.TryParse(sectorId, out int parsed) ? parsed : 16;
            int catalogStart = Mathf.Abs(seed * 3) % ModelCatalog.Length;
            for (int i = 0; i < Positions.Length; i++)
            {
                ModelKind kind = ModelCatalog[(catalogStart + i * 2) % ModelCatalog.Length];
                RectTransform root = CreateObject(mockupRoot, kind, Positions[i] * layoutScale,
                    seed, i, layoutScale);
                objectViews.Add(new ObjectView { Index = i, Kind = kind, Root = root });
            }
        }

        private void ApplyDeveloperDetails(Sector sector)
        {
            List<string> main = Tokens(sector.main);
            List<string> minor = Tokens(sector.minor);
            List<string> trace = Tokens(sector.trace);
            List<string> random = Tokens(sector.randomFinds);
            List<ModelSpec> specs = BuildSpecs(main, minor, trace, random);
            for (int i = 0; i < specs.Count && i < objectViews.Count; i++)
                AddDeveloperDetails(objectViews[i], specs[i].Elements, layoutScale);
            detailsApplied = objectViews.Count > 0;
        }

        private static List<ModelSpec> BuildSpecs(List<string> main, List<string> minor,
            List<string> trace, List<string> random)
        {
            var all = new List<string>(main);
            all.AddRange(minor); all.AddRange(trace);
            var result = new List<ModelSpec>(5)
            {
                new ModelSpec(Display(main, 0, 3)),
                new ModelSpec(Display(main.Count > 3 ? main : minor, main.Count > 3 ? 3 : 0, 3)),
                new ModelSpec(Display(all, 0, 3)),
                new ModelSpec(Display(minor.Count > 0 ? minor : all, 0, 3)),
                new ModelSpec(Display(random.Count > 0 ? random : trace.Count > 0 ? trace : all, 0, 3))
            };
            return result;
        }

        private static List<string> Tokens(string value)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(value)) return result;
            string[] split = value.Split(new[] { ' ', ',', ';', '/', '|', '\n', '\r', '\t', '·' },
                StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < split.Length; i++)
            {
                string symbol = split[i].Trim('.', ':', '(', ')', '[', ']');
                if (symbol.Length > 0 && !result.Contains(symbol)) result.Add(symbol);
            }
            return result;
        }

        private static string Display(List<string> symbols, int start, int count)
        {
            if (symbols == null || symbols.Count == 0 || start >= symbols.Count) return "состав уточняется";
            var text = new StringBuilder();
            for (int i = start; i < symbols.Count && i < start + count; i++)
            {
                if (text.Length > 0) text.Append(" · ");
                text.Append(symbols[i]);
            }
            return text.ToString();
        }

        private static RectTransform CreateObject(RectTransform parent, ModelKind kind, Vector2 basePosition,
            int seed, int index, float layoutScale)
        {
            Vector2 baseSize = Size(kind) * layoutScale;
            float scale = .86f + Mathf.Abs(Mathf.Sin((seed * 17f + index * 31f) * .173f)) * .3f;
            Vector2 size = baseSize * scale;
            float jitterX = Mathf.Sin(seed * 1.73f + index * 2.1f) * 310f * layoutScale;
            float jitterY = Mathf.Cos(seed * 1.19f + index * 1.7f) * 220f * layoutScale;

            RectTransform root = new GameObject("CosmicObject_" + index,
                typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f);
            root.anchoredPosition = basePosition + new Vector2(jitterX, jitterY);
            root.sizeDelta = size;

            Image body = new GameObject("Body", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
                .GetComponent<Image>();
            body.transform.SetParent(root, false);
            body.rectTransform.anchorMin = Vector2.zero;
            body.rectTransform.anchorMax = Vector2.one;
            body.rectTransform.offsetMin = body.rectTransform.offsetMax = Vector2.zero;
            body.sprite = global::DownloadedResources.Load<Sprite>(ResourceRoot + FileName(kind));
            body.preserveAspect = true;
            body.raycastTarget = false;
            body.color = Color.white;
            body.rectTransform.localEulerAngles = new Vector3(0f, 0f,
                Mathf.Repeat(seed * 23f + index * 47f, 34f) - 17f);

            DLWNavigationTarget.Attach(root, "НЕИССЛЕДОВАННЫЙ ОБЪЕКТ " + (index + 1),
                Mathf.Max(size.x, size.y) * .62f,
                "Состав не определён. Для анализа объекта требуется исследование.");
            return root;
        }

        private static void AddDeveloperDetails(ObjectView view, string elements, float layoutScale)
        {
            if (view?.Root == null) return;
            RectTransform root = view.Root;
            Vector2 size = root.sizeDelta;
            TextMeshProUGUI label = new GameObject("ResourceObjectLabel", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(root, false);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, 0f);
            label.rectTransform.pivot = new Vector2(.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -38f * layoutScale);
            label.rectTransform.sizeDelta = new Vector2(Mathf.Max(1450f * layoutScale, size.x * 1.15f),
                260f * layoutScale);
            label.text = Title(view.Kind) + "\n" + elements;
            label.fontSize = 66f * Mathf.Max(.6f, layoutScale);
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Top;
            label.color = Accent(view.Kind);
            label.outlineColor = new Color(0f, 0f, 0f, .95f);
            label.outlineWidth = .22f;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            MainLobbyButtonStyle.ApplyFont(label);

            string description = "Тип: " + Title(view.Kind) +
                "\nЭлементы сектора: " + elements + "\nДобыча пока не подключена.";
            DLWNavigationTarget.Attach(root, Title(view.Kind) + " · " + elements,
                Mathf.Max(size.x, size.y) * .62f, description);
        }

        private static string FileName(ModelKind kind)
        {
            switch (kind)
            {
                case ModelKind.Metal: return "dlw_cosmos_object_metal_v1";
                case ModelKind.Carbonaceous: return "dlw_cosmos_object_carbonaceous_v1";
                case ModelKind.Ice: return "dlw_cosmos_object_ice_v1";
                case ModelKind.Comet: return "dlw_cosmos_object_comet_v1";
                case ModelKind.Debris: return "dlw_cosmos_object_debris_v1";
                case ModelKind.OreVeins: return "dlw_cosmos_object_ore_veins_v1";
                case ModelKind.RareCrystals: return "dlw_cosmos_object_rare_crystals_v1";
                case ModelKind.Gas: return "dlw_cosmos_object_gas_v1";
                case ModelKind.Radioactive: return "dlw_cosmos_object_radioactive_v1";
                default: return "dlw_cosmos_object_stone_v1";
            }
        }

        private static string Title(ModelKind kind)
        {
            switch (kind)
            {
                case ModelKind.Metal: return "МЕТАЛЛИЧЕСКИЙ АСТЕРОИД";
                case ModelKind.Carbonaceous: return "УГЛЕРОДИСТЫЙ АСТЕРОИД";
                case ModelKind.Ice: return "ЛЕДЯНОЕ ТЕЛО";
                case ModelKind.Comet: return "ЯДРО КОМЕТЫ";
                case ModelKind.Debris: return "ПОЛЕ ОБЛОМКОВ";
                case ModelKind.OreVeins: return "АСТЕРОИД С РУДНЫМИ ЖИЛАМИ";
                case ModelKind.RareCrystals: return "РЕДКОКРИСТАЛЛИЧЕСКИЙ ОБЪЕКТ";
                case ModelKind.Gas: return "ГАЗОСОДЕРЖАЩИЙ ОБЪЕКТ";
                case ModelKind.Radioactive: return "РАДИОАКТИВНАЯ АНОМАЛИЯ";
                default: return "КАМЕННЫЙ АСТЕРОИД";
            }
        }

        private static Vector2 Size(ModelKind kind)
        {
            switch (kind)
            {
                case ModelKind.Debris: return new Vector2(1950f, 1950f);
                case ModelKind.Ice: return new Vector2(1750f, 1750f);
                case ModelKind.Comet: return new Vector2(1800f, 1450f);
                case ModelKind.RareCrystals: return new Vector2(1480f, 1480f);
                case ModelKind.Radioactive: return new Vector2(1560f, 1560f);
                case ModelKind.Metal: return new Vector2(1450f, 1450f);
                case ModelKind.Gas: return new Vector2(1650f, 1650f);
                default: return new Vector2(1580f, 1580f);
            }
        }

        private static Color Accent(ModelKind kind)
        {
            switch (kind)
            {
                case ModelKind.Ice: case ModelKind.Comet: return new Color(.45f, .9f, 1f, 1f);
                case ModelKind.RareCrystals: return new Color(.83f, .56f, 1f, 1f);
                case ModelKind.Radioactive: return new Color(.75f, 1f, .25f, 1f);
                case ModelKind.Gas: return new Color(.45f, 1f, .75f, 1f);
                case ModelKind.Metal: case ModelKind.OreVeins: return new Color(1f, .73f, .3f, 1f);
                default: return new Color(.78f, .88f, .94f, 1f);
            }
        }

        private static bool HasComposition(Sector sector) =>
            !string.IsNullOrWhiteSpace(sector.main) || !string.IsNullOrWhiteSpace(sector.minor) ||
            !string.IsNullOrWhiteSpace(sector.trace) || !string.IsNullOrWhiteSpace(sector.randomFinds);

        private void CancelRequest()
        {
            var request = pendingRequest;
            pendingRequest = null;
            if (request != null) request.Abort();
            StopAllCoroutines();
            if (request != null) request.Dispose();
        }

        private void ClearMockups()
        {
            detailsApplied = false;
            objectViews.Clear();
            if (mockupRoot == null) return;
            Destroy(mockupRoot.gameObject);
            mockupRoot = null;
        }

        private void ClearDeveloperDetails()
        {
            detailsApplied = false;
            for (int i = 0; i < objectViews.Count; i++)
            {
                ObjectView view = objectViews[i];
                if (view?.Root == null) continue;
                Transform label = view.Root.Find("ResourceObjectLabel");
                if (label != null) Destroy(label.gameObject);
                DLWNavigationTarget.Attach(view.Root, "НЕИССЛЕДОВАННЫЙ ОБЪЕКТ " + (view.Index + 1),
                    Mathf.Max(view.Root.sizeDelta.x, view.Root.sizeDelta.y) * .62f,
                    "Состав не определён. Для анализа объекта требуется исследование.");
            }
        }
    }
}
