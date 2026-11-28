using System;
using System.Collections;
using System.Globalization;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWCivilizationLiveMetric
    {
        public string label;
        public string value;
        public string status;
        public double progress;
        public bool hasProgress;
        public string progressLabel;
    }

    [Serializable]
    internal sealed class DLWCivilizationLiveSection
    {
        public string id;
        public string label;
        public DLWCivilizationLiveMetric[] items;
    }

    [Serializable]
    internal sealed class DLWCivilizationLiveDomain
    {
        public string label;
        public DLWCivilizationLiveSection[] sections;
        public DLWCivilizationLiveMetric[] physical;
        public DLWCivilizationLiveMetric[] production;
        public DLWCivilizationLiveMetric[] transport;
        public DLWCivilizationLiveMetric[] wBarter;
        public DLWCivilizationLiveMetric[] needsHealth;
        public DLWCivilizationLiveMetric[] incidentsBlockers;
        public DLWCivilizationLiveMetric[] population;
        public DLWCivilizationLiveMetric[] reinvestment;

        internal DLWCivilizationLiveMetric[] Rows(string sectionId)
        {
            if (sections != null)
            {
                string wanted = Normalize(sectionId);
                for (int index = 0; index < sections.Length; index++)
                {
                    DLWCivilizationLiveSection section = sections[index];
                    if (section != null && Normalize(section.id) == wanted)
                        return section.items;
                }
            }

            switch (Normalize(sectionId))
            {
                case "physical": return physical;
                case "production": return production;
                case "transport": return transport;
                case "wbarter": return wBarter;
                case "needshealth": return needsHealth;
                case "incidentsblockers": return incidentsBlockers;
                case "population": return population;
                case "reinvestment": return reinvestment;
                default: return null;
            }
        }

        private static string Normalize(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Replace("-", string.Empty).Replace("_", string.Empty).Replace("/", string.Empty)
                    .Trim().ToLowerInvariant();
        }
    }

    [Serializable]
    internal sealed class DLWCivilizationLiveStatusResponse
    {
        public bool success;
        public bool authoritative;
        public string serverTime;
        public DLWCivilizationLiveDomain empire;
        public DLWCivilizationLiveDomain shadows;
        public DLWCivilizationLiveDomain world;
    }

    /// <summary>
    /// Developer-only, read-only observer of the server-authoritative civilization snapshot.
    /// It owns no world entities and never substitutes client-side counters for unavailable data.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class DLWCivilizationLiveObserverRuntime : MonoBehaviour
    {
        private const string StatusPath = "/dynasty/world/civilization/live-status";
        private const float RefreshIntervalSeconds = 15f;
        private const string Unavailable = "SERVER DATA UNAVAILABLE";

        private static readonly TabDefinition[] Tabs =
        {
            new TabDefinition("physical", "PHYSICAL"),
            new TabDefinition("production", "PRODUCTION"),
            new TabDefinition("transport", "TRANSPORT"),
            new TabDefinition("w-barter", "W-BARTER"),
            new TabDefinition("needs-health", "NEEDS/HEALTH"),
            new TabDefinition("incidents-blockers", "INCIDENTS/BLOCKERS"),
            new TabDefinition("population", "POPULATION"),
            new TabDefinition("reinvestment", "REINVESTMENT")
        };

        private RectTransform safeArea;
        private GameObject frame;
        private Button launcher;
        private TMP_Text authorityLabel;
        private TMP_Text body;
        private UnityWebRequest pending;
        private DLWCivilizationLiveStatusResponse snapshot;
        private int selectedTab;
        private float nextRefreshAt;
        private bool initialized;

        private readonly struct TabDefinition
        {
            internal readonly string Id;
            internal readonly string Caption;

            internal TabDefinition(string id, string caption)
            {
                Id = id;
                Caption = caption;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureForScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureForScene(scene);

        private static void EnsureForScene(Scene scene)
        {
            if (!IsDynastyScene(scene.name) ||
                FindAnyObjectByType<DLWCivilizationLiveObserverRuntime>(FindObjectsInactive.Include) != null)
                return;

            GameObject host = new GameObject("DLWCivilizationLiveObserverRuntime");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<DLWCivilizationLiveObserverRuntime>();
        }

        internal static bool IsDynastyScene(string sceneName)
        {
            return !string.IsNullOrWhiteSpace(sceneName) &&
                   (sceneName.StartsWith("DLW_", StringComparison.Ordinal) ||
                    string.Equals(sceneName, "DynastyLegacy", StringComparison.Ordinal) ||
                    string.Equals(sceneName, "DynastyLegacyWorld", StringComparison.Ordinal));
        }

        private void OnEnable()
        {
            ProfileService.ProfileChanged -= OnProfileChanged;
            ProfileService.ProfileChanged += OnProfileChanged;
            StartCoroutine(InitializeWhenReady());
        }

        private void OnDisable()
        {
            ProfileService.ProfileChanged -= OnProfileChanged;
        }

        private void OnDestroy()
        {
            ProfileService.ProfileChanged -= OnProfileChanged;
            if (pending == null) return;
            pending.Abort();
            pending.Dispose();
            pending = null;
        }

        private IEnumerator InitializeWhenReady()
        {
            for (int attempt = 0; attempt < 360 && !initialized; attempt++)
            {
                TryInitialize();
                if (initialized) yield break;
                yield return null;
            }
        }

        private void OnProfileChanged()
        {
            if (!IsVerifiedDeveloper())
            {
                snapshot = null;
                if (launcher != null) launcher.gameObject.SetActive(false);
                if (frame != null) frame.SetActive(false);
                return;
            }

            TryInitialize();
            if (launcher != null) launcher.gameObject.SetActive(true);
        }

        private void TryInitialize()
        {
            if (initialized || !IsVerifiedDeveloper()) return;

            foreach (RectTransform candidate in Resources.FindObjectsOfTypeAll<RectTransform>())
            {
                if (candidate != null && candidate.gameObject.scene == gameObject.scene && candidate.name == "SafeArea")
                {
                    safeArea = candidate;
                    break;
                }
            }

            if (safeArea == null) return;

            launcher = DLWObjectWindowUi.Button(safeArea, "CivilizationLiveObserverLauncher",
                "ЖИВАЯ ЦИВИЛИЗАЦИЯ", Open, new Vector2(.82f, .02f), new Vector2(.98f, .1f));
            DLWCollapsibleHudColumns.Create(safeArea);
            DLWCollapsibleHudColumns.Register(launcher.image.rectTransform,
                DLWCollapsibleHudColumns.Side.Right, 58f, true);
            initialized = true;
        }

        private void Update()
        {
            if (frame != null && frame.activeSelf && pending == null && Time.unscaledTime >= nextRefreshAt)
                StartCoroutine(Fetch());
        }

        private void Open()
        {
            if (!IsVerifiedDeveloper()) return;
            if (frame == null) BuildWindow();
            frame.SetActive(true);
            frame.transform.SetAsLastSibling();
            nextRefreshAt = 0f;
        }

        private void Close()
        {
            if (frame != null) frame.SetActive(false);
        }

        private void BuildWindow()
        {
            RectTransform root = DLWObjectWindowUi.Frame(safeArea, "CivilizationLiveObserverWindow",
                "ЖИВАЯ ЦИВИЛИЗАЦИЯ · SERVER OBSERVER", Close, Close);
            frame = root.gameObject;

            authorityLabel = DLWObjectWindowUi.Label(root, "Authority", Unavailable, 18f,
                new Vector2(.035f, .84f), new Vector2(.79f, .89f));
            authorityLabel.enableAutoSizing = false;
            authorityLabel.fontSize = 18f;

            Button refresh = DLWObjectWindowUi.Button(root, "Refresh", "ОБНОВИТЬ", () =>
            {
                if (pending == null) StartCoroutine(Fetch());
            }, new Vector2(.80f, .84f), new Vector2(.965f, .89f));
            refresh.GetComponent<Image>().color = new Color(.055f, .16f, .2f, .98f);

            for (int index = 0; index < Tabs.Length; index++)
            {
                int tabIndex = index;
                int column = index % 4;
                int row = index / 4;
                float left = .035f + column * .2325f;
                float top = row == 0 ? .825f : .76f;
                Button tab = DLWObjectWindowUi.Button(root, "CivilizationTab_" + Tabs[index].Caption,
                    Tabs[index].Caption, () => SelectTab(tabIndex), new Vector2(left, top - .055f),
                    new Vector2(left + .2225f, top));
                tab.GetComponent<Image>().color = new Color(.045f, .105f, .14f, .98f);
                TMP_Text label = tab.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.fontSizeMin = 13f;
                    label.fontSizeMax = 20f;
                }
            }

            Image content = new GameObject("CivilizationLiveScrollHost", typeof(RectTransform), typeof(Image))
                .GetComponent<Image>();
            content.transform.SetParent(root, false);
            SetAnchors(content.rectTransform, .035f, .045f, .965f, .69f);
            content.color = new Color(.012f, .035f, .052f, .96f);
            body = DLWObjectWindowUi.ScrollText(content.rectTransform, "CivilizationLiveBody", 21f);
            body.enableAutoSizing = false;
            body.fontSize = 21f;
            body.alignment = TextAlignmentOptions.TopLeft;
            ShowUnavailable();
        }

        private void SelectTab(int index)
        {
            selectedTab = Mathf.Clamp(index, 0, Tabs.Length - 1);
            Render();
        }

        private IEnumerator Fetch()
        {
            if (pending != null || !IsVerifiedDeveloper()) yield break;

            UnityWebRequest request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, StatusPath));
            pending = request;
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request);
            request.timeout = 8;
            yield return request.SendWebRequest();

            bool failed = BackendEndpoints.RequestFailed(request);
            string json = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
            request.Dispose();
            pending = null;
            nextRefreshAt = Time.unscaledTime + RefreshIntervalSeconds;

            if (failed || string.IsNullOrWhiteSpace(json))
            {
                snapshot = null;
                ShowUnavailable();
                yield break;
            }

            try
            {
                DLWCivilizationLiveStatusResponse response =
                    JsonUtility.FromJson<DLWCivilizationLiveStatusResponse>(json);
                if (response == null || !response.success || !response.authoritative)
                {
                    snapshot = null;
                    ShowUnavailable();
                    yield break;
                }

                snapshot = response;
                Render();
            }
            catch (ArgumentException)
            {
                snapshot = null;
                ShowUnavailable();
            }
        }

        private void Render()
        {
            if (body == null || authorityLabel == null) return;
            if (snapshot == null || !snapshot.success || !snapshot.authoritative)
            {
                ShowUnavailable();
                return;
            }

            authorityLabel.text = "AUTHORITATIVE · " +
                                  (string.IsNullOrWhiteSpace(snapshot.serverTime)
                                      ? "SERVER TIME NOT PROVIDED"
                                      : Escape(snapshot.serverTime));

            TabDefinition selected = Tabs[Mathf.Clamp(selectedTab, 0, Tabs.Length - 1)];
            StringBuilder text = new StringBuilder(1800);
            text.Append("<b>").Append(selected.Caption).Append("</b>\n\n");
            AppendDomain(text, "ИМПЕРИЯ СОЛАРИС", snapshot.empire, selected.Id);
            AppendDomain(text, "СОЮЗ ВЕЧНЫХ ТЕНЕЙ", snapshot.shadows, selected.Id);
            AppendDomain(text, "МИР", snapshot.world, selected.Id);
            body.text = text.ToString();
        }

        private void ShowUnavailable()
        {
            if (authorityLabel != null) authorityLabel.text = Unavailable;
            if (body != null)
                body.text = "<b>" + Unavailable + "</b>\n\n" +
                            "Локальные сущности, запасы и расчётные значения не подставляются.";
        }

        private static void AppendDomain(StringBuilder text, string fallbackLabel,
            DLWCivilizationLiveDomain domain, string sectionId)
        {
            string heading = domain != null && !string.IsNullOrWhiteSpace(domain.label)
                ? domain.label
                : fallbackLabel;
            text.Append("<b>").Append(Escape(heading)).Append("</b>\n");

            DLWCivilizationLiveMetric[] rows = domain != null ? domain.Rows(sectionId) : null;
            if (rows == null || rows.Length == 0)
            {
                text.Append("Нет строк в серверном снимке.\n\n");
                return;
            }

            for (int index = 0; index < rows.Length; index++)
            {
                DLWCivilizationLiveMetric row = rows[index];
                if (row == null) continue;
                text.Append("• ").Append(Escape(row.label));
                if (!string.IsNullOrWhiteSpace(row.value))
                    text.Append(": ").Append(Escape(row.value));
                if (!string.IsNullOrWhiteSpace(row.status))
                    text.Append(" · ").Append(Escape(row.status));
                if (!string.IsNullOrWhiteSpace(row.progressLabel))
                    text.Append(" · ").Append(Escape(row.progressLabel));
                else if (row.hasProgress)
                    text.Append(" · progress ").Append(row.progress.ToString("0.###", CultureInfo.InvariantCulture));
                text.Append('\n');
            }
            text.Append('\n');
        }

        private static bool IsVerifiedDeveloper()
        {
            return ProfileService.I != null && ProfileService.I.HasVerifiedOzkullarDeveloperSession;
        }

        private static string Escape(string value)
        {
            return string.IsNullOrEmpty(value)
                ? string.Empty
                : value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }

        private static void SetAnchors(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
