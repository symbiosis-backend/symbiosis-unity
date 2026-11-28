using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWScientificSynthesisConvoySceneRuntime : MonoBehaviour
    {
        private const int ResearchTransportShipId = 803;
        private const string TransportSpritePath = "DynastyLegacy/dlw_academy_research_transport_v1";

        private RectTransform worldRoot;
        private RectTransform shipRoot;
        private DLWPatrolEngineTrailGraphic trail;
        private TMP_Text label;
        private Vector2 smoothVelocity;
        private float turnVelocity;
        private float nextLabelRefreshAt;
        private string sceneName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure(scene);

        private static void Ensure(Scene scene)
        {
            if (!IsRouteScene(scene.name) ||
                FindAnyObjectByType<DLWScientificSynthesisConvoySceneRuntime>(FindObjectsInactive.Include) != null)
                return;
            GameObject host = new GameObject("DLWScientificSynthesisConvoyRuntime");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<DLWScientificSynthesisConvoySceneRuntime>();
        }

        private static bool IsRouteScene(string candidate) =>
            candidate == DynastyDistrictCatalog.AcademiesScene ||
            candidate == DynastyDistrictCatalog.SolarCrownScene ||
            candidate == DynastyDistrictCatalog.RecreationZoneScene ||
            candidate == DynastyDistrictCatalog.ImperialStorageScene;

        private void Start()
        {
            sceneName = gameObject.scene.name;
            StartCoroutine(FindWorldRoot());
        }

        private IEnumerator FindWorldRoot()
        {
            for (int attempt = 0; attempt < 180 && worldRoot == null; attempt++)
            {
                RectTransform[] candidates = Resources.FindObjectsOfTypeAll<RectTransform>();
                for (int i = 0; i < candidates.Length; i++)
                {
                    RectTransform candidate = candidates[i];
                    if (candidate != null && candidate.name == "WorldObjects" &&
                        candidate.gameObject.scene == gameObject.scene)
                    {
                        worldRoot = candidate;
                        break;
                    }
                }
                if (worldRoot == null)
                    yield return null;
            }
        }

        private void Update()
        {
            if (worldRoot == null)
                return;
            DLWOnlineFuelTransportSnapshot state = FindResearchTransport();
            if (state == null || !state.Visible || !BelongsToScene(state.LocationId))
            {
                ClearVisual();
                return;
            }
            if (shipRoot == null && !BuildVisual(state))
                return;

            float snapshotAge = Mathf.Clamp((float)(DLWImperialWorldClock.UtcNowSeconds -
                state.LastMovementUnix), 0f, 1.25f);
            Vector2 predicted = state.Position + state.Velocity * snapshotAge;
            shipRoot.anchoredPosition = Vector2.SmoothDamp(shipRoot.anchoredPosition,
                predicted, ref smoothVelocity, 0.22f, 1050f, Time.unscaledDeltaTime);
            float angle = Mathf.SmoothDampAngle(shipRoot.localEulerAngles.z, state.Angle,
                ref turnVelocity, 0.18f, 180f, Time.unscaledDeltaTime);
            shipRoot.localEulerAngles = new Vector3(0f, 0f, angle);

            bool moving = state.Status == "in_transit" && state.Velocity.sqrMagnitude > 1f;
            trail?.SetThrust(moving ? 0.78f : 0f);
            if (label != null && Time.unscaledTime >= nextLabelRefreshAt)
            {
                nextLabelRefreshAt = Time.unscaledTime + 0.25f;
                label.text = "НАУЧНЫЙ ТРАНСПОРТ «СИНТЕЗ»  ·  " +
                    state.CargoAmount.ToString("N0") + " / " + state.CargoCapacity.ToString("N0") +
                    "  ·  " + RouteLabel(state.RouteStage);
                label.color = state.CargoAmount > 0
                    ? new Color(0.44f, 1f, 0.74f, 1f)
                    : new Color(0.35f, 0.86f, 1f, 1f);
            }
        }

        private static DLWOnlineFuelTransportSnapshot FindResearchTransport()
        {
            return DLWOnlineFuelTransportRuntime.TryGet(ResearchTransportShipId, out var state) &&
                state != null && state.HomeLocationId == "8" ? state : null;
        }

        private bool BelongsToScene(string locationId)
        {
            if (sceneName == DynastyDistrictCatalog.AcademiesScene) return locationId == "8";
            if (sceneName == DynastyDistrictCatalog.SolarCrownScene) return locationId == "37";
            if (sceneName == DynastyDistrictCatalog.RecreationZoneScene) return locationId == "13/30";
            return sceneName == DynastyDistrictCatalog.ImperialStorageScene && locationId == "3";
        }

        private bool BuildVisual(DLWOnlineFuelTransportSnapshot state)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(TransportSpritePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Academy research transport sprite is missing: " +
                    TransportSpritePath);
                return false;
            }
            shipRoot = new GameObject("AcademyResearchTransport_803", typeof(RectTransform))
                .GetComponent<RectTransform>();
            shipRoot.SetParent(worldRoot, false);
            shipRoot.anchorMin = shipRoot.anchorMax = shipRoot.pivot = new Vector2(0.5f, 0.5f);
            shipRoot.sizeDelta = new Vector2(365f, 336f);
            shipRoot.anchoredPosition = state.Position;
            shipRoot.localEulerAngles = new Vector3(0f, 0f, state.Angle);

            RectTransform trailRect = new GameObject("EngineTrail", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(DLWPatrolEngineTrailGraphic)).GetComponent<RectTransform>();
            trailRect.SetParent(shipRoot, false);
            trailRect.anchorMin = trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 18f);
            trailRect.sizeDelta = new Vector2(66f, 150f);
            trail = trailRect.GetComponent<DLWPatrolEngineTrailGraphic>();
            trail.raycastTarget = false;
            trail.color = new Color(0.16f, 0.9f, 1f, 0f);

            Image body = new GameObject("Body", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            body.transform.SetParent(shipRoot, false);
            Stretch(body.rectTransform);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;

            label = CreateText(worldRoot, "AcademyResearchTransportLabel");
            label.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(shipRoot, new Vector2(0f, -205f));
            shipRoot.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(Vector2.zero, new Vector2(135f, 122f));
            shipRoot.SetAsLastSibling();
            DLWPlayerCapsuleController player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            player?.RefreshObstacles();
            if (player != null)
                player.transform.SetAsLastSibling();
            return true;
        }

        private void ClearVisual()
        {
            if (shipRoot != null)
                Destroy(shipRoot.gameObject);
            if (label != null)
                Destroy(label.gameObject);
            shipRoot = null;
            trail = null;
            label = null;
            smoothVelocity = Vector2.zero;
            turnVelocity = 0f;
        }

        private static string RouteLabel(string stage)
        {
            switch (stage)
            {
                case "departing_laboratory": return "АКАДЕМИИ → СОЛНЕЧНЫЙ ВЕНЕЦ";
                case "outbound_solar_crown": return "СОЛНЕЧНЫЙ ВЕНЕЦ → БЕЛЫЙ КРУГ";
                case "outbound_white_circle": return "13/30 → 3";
                case "approaching_storage": return "ПОДХОД К ХРАНИЛИЩУ №3";
                case "loading_storage": return "ЗАГРУЗКА В СЕКТОРЕ 3";
                case "departing_storage": return "3 → 13/30";
                case "return_white_circle": return "БЕЛЫЙ КРУГ → СОЛНЕЧНЫЙ ВЕНЕЦ";
                case "return_solar_crown": return "СОЛНЕЧНЫЙ ВЕНЕЦ → АКАДЕМИИ";
                case "delivering_laboratory": return "ПОДХОД К ЛАБОРАТОРИИ";
                case "unloading_laboratory": return "ПЕРЕДАЧА МАТЕРИАЛОВ";
                default: return "ДОК ЛАБОРАТОРИИ";
            }
        }

        private static TMP_Text CreateText(Transform parent, string name)
        {
            TextMeshProUGUI text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.fontSize = 12f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot =
                new Vector2(0.5f, 0.5f);
            text.rectTransform.sizeDelta = new Vector2(720f, 42f);
            MainLobbyButtonStyle.ApplyFont(text);
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWScientificSynthesisStorageLabel : MonoBehaviour
    {
        private TMP_Text label;
        private string title;
        private float nextRefreshAt;

        internal void Configure(TMP_Text target, string stationTitle)
        {
            label = target;
            title = stationTitle;
            Refresh();
        }

        private void OnEnable() => DLWOnlineAcademySynthesisStorageRuntime.Changed += Refresh;
        private void OnDisable() => DLWOnlineAcademySynthesisStorageRuntime.Changed -= Refresh;

        private void Update()
        {
            if (Time.unscaledTime < nextRefreshAt)
                return;
            nextRefreshAt = Time.unscaledTime + 0.5f;
            Refresh();
        }

        private void Refresh()
        {
            if (label == null)
                return;
            if (!DLWOnlineAcademySynthesisStorageRuntime.HasServerState)
            {
                label.text = title + "\nСКЛАД СИНТЕЗА · ОЖИДАНИЕ ДАННЫХ";
                return;
            }
            string production = string.IsNullOrEmpty(
                DLWOnlineAcademySynthesisStorageRuntime.ProcessingResourceId)
                ? "ОЖИДАНИЕ СЫРЬЯ"
                : "СИНТЕЗ " + Mathf.RoundToInt(
                    DLWOnlineAcademySynthesisStorageRuntime.Progress01 * 100f) + "%";
            label.text = title + " · " + production + "\nNH₃-H  " +
                DLWOnlineAcademySynthesisStorageRuntime.AmmoniaRefrigerant.ToString("N0") +
                "  ·  МЕТАЛЛ  " + DLWOnlineAcademySynthesisStorageRuntime.MetalConcentrate.ToString("N0") +
                "  ·  МИНЕРАЛЫ  " + DLWOnlineAcademySynthesisStorageRuntime.MineralConcentrate.ToString("N0") +
                "  ·  КОМПОЗИТ  " +
                DLWOnlineAcademySynthesisStorageRuntime.DroneNitrideComposite.ToString("N0") + "/" +
                DLWOnlineAcademySynthesisStorageRuntime.OutputCapacity.ToString("N0");
        }
    }
}
