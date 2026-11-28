using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWShadowsQuarterBootstrap : MonoBehaviour
    {
        private const string SceneName = "DLW_ShadowsQuarter";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureForScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureForScene(scene);
        }

        private static void EnsureForScene(Scene scene)
        {
            if (scene.name != SceneName || FindAnyObjectByType<DLWShadowsQuarterBootstrap>(FindObjectsInactive.Include) != null)
                return;

            GameObject root = new GameObject("DLW_ShadowsQuarterRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWShadowsQuarterBootstrap>().Initialize();
        }

        private void Initialize()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            gameObject.AddComponent<DLWShadowsQuarterController>();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWShadowsQuarterController : MonoBehaviour
    {
        private const string BackgroundResourcePath = DLWOrbitalSceneLayout.SpaceBackgroundResourcePath;
        private const string SpyGuildStationResourcePath = "DynastyLegacy/dlw_spy_guild_station_top_v1";
        private const string ThievesGuildStationResourcePath = "DynastyLegacy/MobileRaster/QuietDrain/dlw_quiet_drain_v1_runtime";
        private const string ShadowSmugglerResourcePath = "DynastyLegacy/dlw_resource_cargo_ship_v1";
        private const string SpyGuildScene = "DLW_SpyGuild";
        private const string ThievesGuildScene = "DLW_ThievesGuild";

        private static readonly Color Violet = new Color(0.69f, 0.3f, 0.92f, 1f);
        private static readonly Color ThievesAccent = new Color(0.92f, 0.28f, 0.58f, 1f);
        private static readonly Color Amber = new Color(1f, 0.58f, 0.16f, 1f);
        private static readonly Color Toxic = new Color(0.48f, 0.72f, 0.2f, 1f);

        private RectTransform safeAreaRoot;
        private RectTransform worldObjectsRoot;
        private RectTransform spyGuildStation;
        private RectTransform thievesGuildStation;
        private RectTransform shadowSmuggler;
        private RectTransform playerCapsule;
        private Image undercityPulse;
        private GameObject detailPanel;
        private TMP_Text detailTitle;
        private TMP_Text detailBody;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void Awake()
        {
            BuildLocation();
            ApplySafeArea(true);
        }

        private void Update()
        {
            if (undercityPulse != null)
            {
                Color color = undercityPulse.color;
                color.a = 0.06f + Mathf.PingPong(Time.unscaledTime * 0.065f, 0.1f);
                undercityPulse.color = color;
            }

            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplySafeArea(false);
        }

        private void BuildLocation()
        {
            GameObject canvasObject = new GameObject("DLWShadowsQuarterCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            Stretch(canvasRect);
            Image backdrop = CreateImage(canvasRect, "ShadowsQuarterBackdrop", Color.white);
            backdrop.sprite = global::DownloadedResources.Load<Sprite>(BackgroundResourcePath);
            DLWOrbitalSceneLayout.ApplySharedBackground(backdrop);
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = false;

            Image lowerShade = CreateImage(canvasRect, "LowerShade", new Color(0.004f, 0.005f, 0.009f, 0.5f));
            SetAnchors(lowerShade.rectTransform, Vector2.zero, new Vector2(1f, 0.23f));
            lowerShade.raycastTarget = false;
            undercityPulse = CreateImage(canvasRect, "UndercityPulse", new Color(Toxic.r, Toxic.g, Toxic.b, 0.1f));
            SetAnchors(undercityPulse.rectTransform, new Vector2(0f, 0f), new Vector2(0.2f, 0.34f));
            undercityPulse.raycastTarget = false;

            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(canvasRect, false);
            Stretch(safeAreaRoot);
            worldObjectsRoot = DLWOrbitalSceneLayout.CreateWorldObjectsRoot(canvasRect, safeAreaRoot);
            BuildHeader();
            BuildHotspots();
            BuildSpyGuildStation();
            BuildThievesGuildStation();
            // The distant antagonist is now reached through Stone Heart and the outer sectors.
            BuildShadowSmuggler();
            bool hasObjectArrival = TryResolveObjectArrivalSpawn(out Vector2 objectArrivalPosition);
            DLWOrbitalSceneLayout.InstallNavigation(worldObjectsRoot, safeAreaRoot);
            StartCoroutine(FlyBackgroundCapsules(worldObjectsRoot));
            DLWPlayerCapsuleController capsuleController = worldObjectsRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            playerCapsule = capsuleController != null ? capsuleController.transform as RectTransform : null;
            ApplyObjectArrivalSpawn(capsuleController, hasObjectArrival, objectArrivalPosition);
            DLWSlumsController.InstallColony(worldObjectsRoot, safeAreaRoot, capsuleController);
            StartCoroutine(FlyWorkshopCollectors(worldObjectsRoot));
            BuildDetailPanel();
            DLWProfessionDutyRuntime.CreateMany(spyGuildStation, safeAreaRoot, worldObjectsRoot,
                "ТЕНЕВЫЕ ДОПУСКИ ГИЛЬДИИ ШПИОНОВ",
                new[] { "intelligence", "hacking", "stealth", "covert-guidance" },
                new[] { "РАЗВЕДКА", "ВЗЛОМ", "СКРЫТНОСТЬ", "СКРЫТЫЙ ПРОВОДНИК" },
                new[]
                {
                    "Успешно созданный серверный снимок груза допустимой цели после проверки дистанции и присутствия.",
                    "Фактический перенос ресурса из просканированной цели в груз активного персонажа.",
                    "Фактический перенос ресурса во время подтверждённого сервером активного Покрова Пустоты.",
                    "Прибытие к курьеру после серверного старта маршрута для доставленного груза с фиктивным манифестом."
                });
            DLWProfessionDutyRuntime.CreateMany(thievesGuildStation, safeAreaRoot, worldObjectsRoot,
                "ТЕНЕВЫЕ ДОПУСКИ ГИЛЬДИИ ВОРОВ",
                new[] { "smuggling", "forgery" },
                new[] { "КОНТРАБАНДА", "ПОДДЕЛКА" },
                new[]
                {
                    "Передача курьеру одной единицы реального груза, заранее помещённой в серверный тайник.",
                    "Создание отдельного фиктивного манифеста только для уже подтверждённой доставки."
                });
            DLWShadowCraftRuntime.Create(thievesGuildStation, spyGuildStation, shadowSmuggler,
                safeAreaRoot, worldObjectsRoot);

        }

        private bool TryResolveObjectArrivalSpawn(out Vector2 spawnPosition)
        {
            spawnPosition = Vector2.zero;
            if (!DLWTransitArrivalMemory.TryConsume(SceneManager.GetActiveScene().name, out string sourceScene, out _))
                return false;
            if (string.Equals(sourceScene, SpyGuildScene, System.StringComparison.Ordinal) && spyGuildStation != null)
            {
                spawnPosition = ResolveGuildExit(spyGuildStation, 900f);
                return true;
            }
            if (string.Equals(sourceScene, ThievesGuildScene, System.StringComparison.Ordinal) && thievesGuildStation != null)
            {
                spawnPosition = ResolveGuildExit(thievesGuildStation, 980f);
                return true;
            }
            return false;
        }

        private static Vector2 ResolveGuildExit(RectTransform station, float distance)
        {
            Vector2 offset = Vector2.down * distance;
            if (DLWDeveloperObjectTransformRegistry.TryGet("34", station.name, out Vector3 saved))
                return (Vector2)saved + (Vector2)(Quaternion.Euler(0f, 0f, saved.z) * offset);
            return station.anchoredPosition + (Vector2)(station.localRotation * offset);
        }

        private static void ApplyObjectArrivalSpawn(DLWPlayerCapsuleController capsuleController, bool hasObjectArrival, Vector2 spawnPosition)
        {
            if (capsuleController == null || !hasObjectArrival)
                return;
            capsuleController.SetInitialSpawnPosition(spawnPosition);
            DLWTransitArrivalMemory.Clear();
        }

        private void BuildHeader()
        {
            Image header = CreatePanel(safeAreaRoot, "ShadowsQuarterHeader", new Color(0.011f, 0.009f, 0.018f, 0.93f), new Color(0.42f, 0.2f, 0.52f, 0.86f));
            SetAnchors(header.rectTransform, new Vector2(0.018f, 0.9f), new Vector2(0.982f, 0.982f));
            TMP_Text title = CreateText(header.rectTransform, "Title", "ТРУЩОБЫ", 24f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.28f, 0.12f), new Vector2(0.72f, 0.88f));
            title.color = new Color(0.92f, 0.9f, 0.96f, 1f);
            TMP_Text cluster = CreateText(header.rectTransform, "Cluster", "СЕКТОР 34  ·  DLW.SHADOWS_QUARTER", 14f, FontStyles.Bold, TextAlignmentOptions.Right);
            SetAnchors(cluster.rectTransform, new Vector2(0.69f, 0.12f), new Vector2(0.98f, 0.88f));
            cluster.color = Violet;
        }

        private void BuildHotspots()
        {
            Button totalizator = CreateButton(worldObjectsRoot, "Totalizator", "ТОТАЛИЗАТОР", new Color(0.075f, 0.035f, 0.09f, 0.91f), Violet, InspectTotalizator, 17f);
            RectTransform marker = totalizator.image.rectTransform;
            marker.anchorMin = marker.anchorMax = new Vector2(.335f, .51f);
            marker.sizeDelta = new Vector2(220f, 220f);
            marker.anchoredPosition = Vector2.zero;
            totalizator.GetComponentInChildren<TMP_Text>(true).gameObject.SetActive(false);
            totalizator.enabled = false;
            totalizator.image.raycastTarget = false;
            // This location is still an information-only placeholder, not a playable gambling service.
            Image emblem = DLWPhoneHudStyle.Icon(marker, "wallet", Violet, 110f, 0f, "TotalizatorEmblem");
            emblem.rectTransform.anchorMin = emblem.rectTransform.anchorMax = new Vector2(.5f, .5f);
            emblem.rectTransform.anchoredPosition = Vector2.zero;
            emblem.raycastTarget = false;
            DLWNavigationTarget.Attach(marker, "ТОТАЛИЗАТОР", 0f,
                "Центр Трущоб: ставки, слухи, подпольные бои и сделки преступных сил. Здесь начинается теневая репутация династии.\nИгровые услуги этого объекта пока не реализованы.");
        }

        private void BuildSpyGuildStation()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(SpyGuildStationResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Spy Guild station sprite is missing: " + SpyGuildStationResourcePath);
                return;
            }

            Image station = CreateImage(worldObjectsRoot, "SpyGuildStation", Color.white);
            station.sprite = sprite;
            station.preserveAspect = true;
            station.raycastTarget = false;
            spyGuildStation = station.rectTransform;
            spyGuildStation.anchorMin = new Vector2(0.5f, 0.5f);
            spyGuildStation.anchorMax = new Vector2(0.5f, 0.5f);
            spyGuildStation.pivot = new Vector2(0.5f, 0.5f);
            spyGuildStation.anchoredPosition = new Vector2(1250f, 420f);
            spyGuildStation.sizeDelta = new Vector2(1500f, 1000f);
            DLWWarmCircuitExteriorArt.Apply(spyGuildStation, station);

            TMP_Text label = CreateText(spyGuildStation, "ObjectLabel", GameLocalization.Text("dlw.slums.info.spy"), 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            label.rectTransform.sizeDelta = new Vector2(720f, 44f);
            label.color = new Color(Violet.r, Violet.g, Violet.b, 0.9f);

            spyGuildStation.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(new Vector2(-310f, 20f), new Vector2(344f, 400f));
            spyGuildStation.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(new Vector2(260f, 80f), new Vector2(312f, 288f));
            spyGuildStation.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(12f, 0.075f, 1.7f);
        }

        private void BuildThievesGuildStation()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(ThievesGuildStationResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Thieves Guild station sprite is missing: " + ThievesGuildStationResourcePath);
                return;
            }

            Image station = CreateImage(worldObjectsRoot, "ThievesGuildStation", Color.white);
            station.sprite = sprite;
            station.preserveAspect = true;
            station.raycastTarget = false;
            thievesGuildStation = station.rectTransform;
            thievesGuildStation.anchorMin = new Vector2(0.5f, 0.5f);
            thievesGuildStation.anchorMax = new Vector2(0.5f, 0.5f);
            thievesGuildStation.pivot = new Vector2(0.5f, 0.5f);
            thievesGuildStation.anchoredPosition = new Vector2(-1700f, -700f);
            thievesGuildStation.sizeDelta = new Vector2(1600f, 1066.667f);

            TMP_Text label = CreateText(thievesGuildStation, "ObjectLabel", GameLocalization.Text("dlw.slums.info.thieves"), 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            label.rectTransform.sizeDelta = new Vector2(680f, 44f);
            label.color = new Color(ThievesAccent.r, ThievesAccent.g, ThievesAccent.b, 0.92f);

            thievesGuildStation.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(new Vector2(0f, 50f), new Vector2(480f, 330f));
            thievesGuildStation.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(new Vector2(-620f, 45f), new Vector2(150f, 100f));
            thievesGuildStation.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(new Vector2(330f, 225f), new Vector2(190f, 235f));
            thievesGuildStation.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(new Vector2(-50f, -340f), new Vector2(105f, 165f));
            thievesGuildStation.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(10f, 0.065f, 4.2f);
        }

        private void BuildShadowSmuggler()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(ShadowSmugglerResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Shadow smuggler sprite is missing: " + ShadowSmugglerResourcePath);
                return;
            }

            Image ship = CreateImage(worldObjectsRoot, "ShadowSmuggler3401", new Color(0.72f, 0.66f, 0.82f, 1f));
            ship.sprite = sprite;
            ship.preserveAspect = true;
            ship.raycastTarget = false;
            RectTransform shipRoot = ship.rectTransform;
            shadowSmuggler = shipRoot;
            shipRoot.anchorMin = shipRoot.anchorMax = shipRoot.pivot = new Vector2(0.5f, 0.5f);
            shipRoot.anchoredPosition = thievesGuildStation.anchoredPosition;
            shipRoot.sizeDelta = new Vector2(390f, 520f);
            shipRoot.localRotation = Quaternion.Euler(0f, 0f, -18f);

            Image signal = CreateImage(shipRoot, "MaskedSignal", new Color(Violet.r, Violet.g, Violet.b, 0.16f));
            signal.sprite = sprite;
            signal.preserveAspect = true;
            signal.raycastTarget = false;
            SetCentered(signal.rectTransform, new Vector2(430f, 565f), Vector2.zero);
            signal.rectTransform.SetAsFirstSibling();

            TMP_Text label = CreateText(shipRoot, "ObjectLabel", "ТЕНЕВОЙ КУРЬЕР №3401", 14f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            label.rectTransform.sizeDelta = new Vector2(420f, 42f);
            label.color = new Color(Violet.r, Violet.g, Violet.b, 0.9f);

            // The courier occupies a separate flight layer: selectable for scanning, never a solid obstacle.
            DLWWorldInteractionTarget.Attach(shipRoot, DLWInteractionTargetKind.Npc,
                "shadow-smuggler-3401", "ТЕНЕВОЙ КУРЬЕР №3401",
                "КОНТРАБАНДА · ЦЕЛЬ СКАНИРОВАНИЯ", new Vector2(390f, 520f));
            StartCoroutine(FlyShadowCourier(shipRoot));
        }

        private System.Collections.IEnumerator FlyShadowCourier(RectTransform ship)
        {
            const float speed = 280f;
            var delay = new WaitForSecondsRealtime(10f);
            Vector2 bounds = DLWOrbitalSceneLayout.ResolveWorldHalfSize(worldObjectsRoot) * .68f;
            var router = new DLWOrbitalAutopilotRoute();
            Vector2 Clamp(Vector2 p) => new Vector2(
                Mathf.Clamp(p.x, -bounds.x, bounds.x), Mathf.Clamp(p.y, -bounds.y, bounds.y));
            System.Func<Vector2, Vector2> clamp = Clamp;
            ship.SetSiblingIndex(thievesGuildStation.GetSiblingIndex());
            while (ship != null && thievesGuildStation != null)
            {
                ship.gameObject.SetActive(false);
                yield return delay;
                if (ship == null || thievesGuildStation == null) yield break;

                var obstacles = new System.Collections.Generic.List<DLWOrbitalObstacle>(
                    worldObjectsRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true));
                obstacles.RemoveAll(obstacle => obstacle.transform == ship);
                var guildObstacle = thievesGuildStation.GetComponent<DLWOrbitalObstacle>();
                obstacles.Remove(guildObstacle);
                ship.anchoredPosition = thievesGuildStation.anchoredPosition;
                ship.gameObject.SetActive(true);
                float clearance = ship.rect.size.magnitude * .5f;

                float returnAt = Time.unscaledTime + 60f;
                while (ship != null && thievesGuildStation != null && Time.unscaledTime < returnAt)
                {
                    if (guildObstacle != null && !obstacles.Contains(guildObstacle) &&
                        (ship.anchoredPosition - thievesGuildStation.anchoredPosition).magnitude >
                        thievesGuildStation.rect.size.magnitude * .5f + clearance + 48f)
                        obstacles.Add(guildObstacle);
                    Vector2 destination = new Vector2(UnityEngine.Random.Range(-bounds.x, bounds.x),
                        UnityEngine.Random.Range(-bounds.y, bounds.y));
                    yield return FlyLeg(() => destination, Mathf.Min(returnAt, Time.unscaledTime + 10f));
                    yield return null;
                }

                if (ship == null || thievesGuildStation == null) yield break;
                obstacles.Remove(guildObstacle);
                yield return FlyLeg(() => thievesGuildStation.anchoredPosition, float.PositiveInfinity);

                System.Collections.IEnumerator FlyLeg(System.Func<Vector2> destination, float deadline)
                {
                    router.Reset();
                    while (ship != null && thievesGuildStation != null && Time.unscaledTime < deadline)
                    {
                        Vector2 position = ship.anchoredPosition;
                        if (router.Update(position, destination(), 0f, obstacles, Vector2.one * clearance,
                            clamp, Time.unscaledTime, out Vector2 waypoint))
                            yield break;
                        Vector2 direction = waypoint - position;
                        if (direction.sqrMagnitude > .01f)
                        {
                            ship.localRotation = Quaternion.Euler(0f, 0f,
                                Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg);
                            ship.anchoredPosition = Vector2.MoveTowards(position, waypoint, speed * Time.unscaledDeltaTime);
                        }
                        yield return null;
                    }
                }
            }
        }

        private void BuildContextPanel()
        {
            Image panel = CreatePanel(safeAreaRoot, "QuarterContext", new Color(0.009f, 0.009f, 0.015f, 0.91f), Violet);
            SetAnchors(panel.rectTransform, new Vector2(0.19f, 0.025f), new Vector2(0.81f, 0.185f));
            TMP_Text label = CreateText(panel.rectTransform, "Label", "ТРУЩОБЫ  ·  ВНЕ ИМПЕРСКОГО ЗАКОНА", 14f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(label.rectTransform, new Vector2(0.05f, 0.66f), new Vector2(0.95f, 0.9f));
            label.color = Violet;
            TMP_Text body = CreateText(panel.rectTransform, "Body", "Станции без опознавательных огней дрейфуют в туманности. Деньги, долги и сведения сходятся у Тотализатора.", 18f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(body.rectTransform, new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.66f));
            body.color = new Color(0.87f, 0.88f, 0.92f, 1f);
            TMP_Text hint = CreateText(panel.rectTransform, "Hint", "Зелёное свечение снизу не принадлежит городской магии", 13f, FontStyles.Italic, TextAlignmentOptions.Center);
            SetAnchors(hint.rectTransform, new Vector2(0.08f, 0.03f), new Vector2(0.92f, 0.23f));
            hint.color = new Color(Toxic.r, Toxic.g, Toxic.b, 0.88f);
        }

        private System.Collections.IEnumerator FlyBackgroundCapsules(RectTransform world)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_slums_scrap_capsule_v4");
            if (sprite == null) yield break;
            var layer = new GameObject("BackgroundCapsules", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(world, false);
            layer.SetSiblingIndex(1);
            for (int i = 0; i < 3; i++)
                StartCoroutine(FlyBackgroundCapsule(world, layer, sprite, 1f + i * 4f));
        }

        private System.Collections.IEnumerator FlyBackgroundCapsule(
            RectTransform world, RectTransform layer, Sprite sprite, float firstDelay)
        {
            var capsule = CreateImage(layer, "PassingCapsule", new Color(.84f,.9f,1f,.9f));
            capsule.sprite = sprite;
            capsule.preserveAspect = true;
            capsule.raycastTarget = false;
            SetCentered(capsule.rectTransform, DLWPlayerCapsuleController.StandardCapsuleWorldSize, Vector2.zero);
            DLWScrapCapsuleV33Visual.TryCreate(capsule.rectTransform, capsule);
            AddDecorativeTrail(world, capsule.rectTransform);
            capsule.gameObject.SetActive(false);

            yield return new WaitForSecondsRealtime(firstDelay);
            while (world != null && capsule != null)
            {
                Vector2 bounds = DLWOrbitalSceneLayout.ResolveWorldHalfSize(world) + Vector2.one * 120f;
                int entry = UnityEngine.Random.Range(0, 4);
                Vector2 start = BackgroundCapsuleEdge(bounds, entry);
                Vector2 exit = BackgroundCapsuleEdge(bounds, entry ^ 1);
                capsule.rectTransform.anchoredPosition = start;
                capsule.gameObject.SetActive(true);

                RectTransform station = null;
                if (UnityEngine.Random.value < .4f)
                    station = world.Find("SlumsHive0" + UnityEngine.Random.Range(1, 4)) as RectTransform;
                if (station != null)
                {
                    yield return FlyBackgroundLeg(capsule.rectTransform, station.anchoredPosition);
                    capsule.gameObject.SetActive(false);
                }
                else
                {
                    Vector2 crossing = new Vector2(bounds.x * UnityEngine.Random.Range(-.2f,.2f),
                        bounds.y * UnityEngine.Random.Range(-.2f,.2f));
                    yield return FlyBackgroundLeg(capsule.rectTransform, crossing);
                    yield return FlyBackgroundLeg(capsule.rectTransform, exit);
                    capsule.gameObject.SetActive(false);
                }
                yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(4f, 9f));
            }
        }

        private System.Collections.IEnumerator FlyWorkshopCollectors(RectTransform world)
        {
            Texture2D texture = global::DownloadedResources.Load<Texture2D>("DynastyLegacy/dlw_slums_hive_scrap_collector_v1");
            var station = world.Find("SlumsHive03") as RectTransform;
            if (texture == null || station == null) yield break;

            var layer = new GameObject("WorkshopCollectors", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(world, false);
            layer.SetSiblingIndex(1);
            for (int i = 0; i < 3; i++)
            {
                var ship = new GameObject("ScrapCollector", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                ship.rectTransform.SetParent(layer, false);
                SetCentered(ship.rectTransform, new Vector2(210f * texture.width / texture.height, 210f), Vector2.zero);
                ship.texture = texture;
                ship.raycastTarget = false;
                AddDecorativeTrail(world, ship.rectTransform);
                ship.gameObject.SetActive(false);
                StartCoroutine(FlyWorkshopCollector(world, station, ship.rectTransform,
                    2f + i * 3f));
            }
        }

        private float nextCollectorLaunchAt;

        private System.Collections.IEnumerator FlyWorkshopCollector(
            RectTransform world, RectTransform station, RectTransform ship, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            while (station != null && ship != null)
            {
                while (station != null && ship != null && Time.unscaledTime < nextCollectorLaunchAt)
                    yield return null;
                if (station == null || ship == null) yield break;
                nextCollectorLaunchAt = Time.unscaledTime + 3f;
                Vector2 origin = ship.parent.InverseTransformPoint(station.position);
                ship.anchoredPosition = origin;
                ship.gameObject.SetActive(true);
                float until = Time.unscaledTime + 10f;
                while (Time.unscaledTime < until && station != null && ship != null)
                {
                    Vector2 bounds = DLWOrbitalSceneLayout.ResolveWorldHalfSize(world) * .85f;
                    Vector2 waypoint = ship.anchoredPosition +
                        UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(1000f, 2400f);
                    waypoint.x = Mathf.Clamp(waypoint.x, -bounds.x, bounds.x);
                    waypoint.y = Mathf.Clamp(waypoint.y, -bounds.y, bounds.y);
                    yield return FlyBackgroundLeg(ship, waypoint, until, speed: 400f);
                }
                if (station == null || ship == null) yield break;
                yield return FlyBackgroundLeg(ship, ship.parent.InverseTransformPoint(station.position), speed: 400f);
                if (ship == null) yield break;
                ship.gameObject.SetActive(false);
                yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(7f, 18f));
            }
        }

        private static void AddDecorativeTrail(RectTransform world, RectTransform ship)
        {
            var trail = new GameObject("DecorativeLightTrail", typeof(RectTransform), typeof(DLWCapsuleLightTrail))
                .GetComponent<DLWCapsuleLightTrail>();
            var rect = trail.rectTransform;
            rect.SetParent(ship.parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = DLWOrbitalSceneLayout.ResolveWorldHalfSize(world) * 2f;
            rect.SetSiblingIndex(ship.GetSiblingIndex());
            trail.Configure(ship, visibleTargetOnly: true);
        }

        private static Vector2 BackgroundCapsuleEdge(Vector2 bounds, int edge)
        {
            float along = UnityEngine.Random.Range(-.9f, .9f);
            return edge switch
            {
                0 => new Vector2(-bounds.x, bounds.y * along),
                1 => new Vector2(bounds.x, bounds.y * along),
                2 => new Vector2(bounds.x * along, -bounds.y),
                _ => new Vector2(bounds.x * along, bounds.y)
            };
        }

        private static System.Collections.IEnumerator FlyBackgroundLeg(RectTransform capsule, Vector2 destination, float deadline = float.PositiveInfinity, float speed = 850f)
        {
            Vector2 direction = destination - capsule.anchoredPosition;
            capsule.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg);
            while (capsule != null && Time.unscaledTime < deadline && (capsule.anchoredPosition - destination).sqrMagnitude > 1f)
            {
                capsule.anchoredPosition = Vector2.MoveTowards(capsule.anchoredPosition, destination,
                    speed * Time.unscaledDeltaTime);
                yield return null;
            }
        }

        private void BuildDetailPanel()
        {
            Image panel = CreatePanel(safeAreaRoot, "LocationDetail", new Color(0.009f, 0.008f, 0.016f, 0.98f), Violet);
            SetAnchors(panel.rectTransform, new Vector2(0.31f, 0.28f), new Vector2(0.69f, 0.72f));
            detailTitle = CreateText(panel.rectTransform, "Title", string.Empty, 24f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(detailTitle.rectTransform, new Vector2(0.08f, 0.68f), new Vector2(0.92f, 0.86f));
            detailTitle.color = Violet;
            detailBody = CreateText(panel.rectTransform, "Body", string.Empty, 18f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(detailBody.rectTransform, new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.67f));
            detailBody.color = new Color(0.88f, 0.9f, 0.94f, 1f);
            Button close = CreateButton(panel.rectTransform, "Close", "ЗАКРЫТЬ", new Color(0.065f, 0.035f, 0.085f, 1f), Violet, CloseDetail, 16f);
            SetAnchors(close.image.rectTransform, new Vector2(0.29f, 0.08f), new Vector2(0.71f, 0.24f));
            detailPanel = panel.gameObject;
            detailPanel.SetActive(false);
        }

        private void InspectTotalizator()
        {
            ShowDetail("ТОТАЛИЗАТОР", "Центр Трущоб: ставки, слухи, подпольные бои и сделки преступных сил. Здесь начинается теневая репутация династии.", Violet);
        }

        private void ShowDetail(string title, string body, Color accent)
        {
            if (detailPanel == null)
                return;
            detailTitle.text = title;
            detailTitle.color = accent;
            detailBody.text = body;
            detailPanel.SetActive(true);
        }

        private void CloseDetail()
        {
            if (detailPanel != null)
                detailPanel.SetActive(false);
        }

        internal static void EnterThievesGuild()
        {
            if (DLWSpyContracts.ThievesUnlocked) LoadScene(ThievesGuildScene);
        }

        private static void LoadScene(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError("[DynastyLegacy] Scene is missing from Build Settings: " + sceneName);
                return;
            }
            DLWTransitArrivalMemory.LoadScene(sceneName);
        }

        private void ApplySafeArea(bool force)
        {
            if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0)
                return;
            Rect safe = Screen.safeArea;
            Vector2Int size = new Vector2Int(Screen.width, Screen.height);
            if (!force && safe == lastSafeArea && size == lastScreenSize)
                return;
            lastSafeArea = safe;
            lastScreenSize = size;
            DLWLandscapeSafeArea.Apply(safeAreaRoot, safe);
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Color outlineColor)
        {
            Image panel = CreateImage(parent, name, color);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;
            DLWPhoneHudStyle.LegacyPanel(panel); return panel;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            gameObject.transform.SetParent(parent, false);
            TextMeshProUGUI text = gameObject.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color background, Color foreground, UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = CreatePanel(parent, name, background, new Color(foreground.r, foreground.g, foreground.b, 0.75f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            button.colors = colors;
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(10f, 5f), new Vector2(-10f, -5f));
            text.color = foreground;
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetCentered(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            Stretch(rect, Vector2.zero, Vector2.zero);
        }

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}


