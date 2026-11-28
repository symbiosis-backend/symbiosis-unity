using System.Collections.Generic;
using Dynasty.Legacy.CorrosionCollapse.Board;
using Dynasty.Legacy.CorrosionCollapse.Networking;
using Dynasty.Legacy.CorrosionCollapse.Players;
using Dynasty.Legacy.CorrosionCollapse.Pooling;
using Dynasty.Legacy.CorrosionCollapse.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dynasty.Legacy.CorrosionCollapse.Core
{
    public sealed class CorrosionCollapseBootstrap : MonoBehaviour
    {
        private const string SceneName = "CorrosionCollapse";

        [SerializeField] private Transform systemsRoot;
        [SerializeField] private Transform boardRoot;
        [SerializeField] private Transform playersRoot;
        [SerializeField] private Transform uiRoot;
        [SerializeField] private bool routeBuilderMode = false;

        private bool initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrapScene()
        {
            SceneManager.sceneLoaded += (_, _) => EnsureBootstrapForActiveScene();
            EnsureBootstrapForActiveScene();
        }

        private static void EnsureBootstrapForActiveScene()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.name != SceneName && GameObject.Find("CorrosionCollapseRoot") == null)
            {
                return;
            }

            if (FindAnyObjectByType<CorrosionCollapseBootstrap>() != null)
            {
                return;
            }

            GameObject root = GameObject.Find("CorrosionCollapseRoot") ?? new GameObject("CorrosionCollapseRoot");
            root.AddComponent<CorrosionCollapseBootstrap>();
        }

        private void Awake()
        {
            if (initialized)
            {
                return;
            }

            initialized = true;
            EnsureHierarchy();
            EnsureCamera();
            EnsureLighting();

            ObjectPoolManager pool = systemsRoot.gameObject.GetComponent<ObjectPoolManager>() ?? systemsRoot.gameObject.AddComponent<ObjectPoolManager>();
            LocalServerAuthority authority = systemsRoot.gameObject.GetComponent<LocalServerAuthority>() ?? systemsRoot.gameObject.AddComponent<LocalServerAuthority>();
            BoardBuilder builder = boardRoot.gameObject.GetComponent<BoardBuilder>() ?? boardRoot.gameObject.AddComponent<BoardBuilder>();
            TurnManager turnManager = systemsRoot.gameObject.GetComponent<TurnManager>() ?? systemsRoot.gameObject.AddComponent<TurnManager>();
            ArenaBackdropBuilder backdrop = boardRoot.gameObject.GetComponent<ArenaBackdropBuilder>() ?? boardRoot.gameObject.AddComponent<ArenaBackdropBuilder>();
            BullEventView bullEventView = systemsRoot.gameObject.GetComponent<BullEventView>() ?? systemsRoot.gameObject.AddComponent<BullEventView>();

            Transform templatesRoot = EnsureChild(systemsRoot, "PoolTemplates");
            templatesRoot.gameObject.SetActive(false);
            RegisterPools(pool, templatesRoot);
            builder.Initialize(boardRoot, pool);
            backdrop.Build(boardRoot);

            Canvas canvas = EnsureCanvas();
            EnsureEventSystem();
            EnsureBackButton(canvas);
            if (routeBuilderMode)
            {
                Transform existingHud = canvas.transform.Find("CorrosionHUD");
                if (existingHud != null)
                {
                    existingHud.gameObject.SetActive(false);
                }
            }

            bool matchStarted = false;
            void StartConfiguredMatch()
            {
                if (matchStarted)
                {
                    return;
                }

                matchStarted = true;
                CorrosionCollapseHud hud = CorrosionCollapseHud.Create(canvas);
                hud.transform.SetParent(canvas.transform, false);
                hud.gameObject.SetActive(true);
                EnsureBackButton(canvas);
                IReadOnlyList<PlayerView> playerViews = CreatePlayers(pool, builder.Graph);
                turnManager.Initialize(builder, playerViews, hud, authority, bullEventView);
                turnManager.StartMatch();
            }

            if (routeBuilderMode)
            {
                RuntimeRouteBuilder routeBuilder = systemsRoot.gameObject.GetComponent<RuntimeRouteBuilder>() ?? systemsRoot.gameObject.AddComponent<RuntimeRouteBuilder>();
                routeBuilder.Initialize(builder, StartConfiguredMatch);
            }
            else
            {
                StartConfiguredMatch();
            }
        }

        private void EnsureHierarchy()
        {
            gameObject.name = "CorrosionCollapseRoot";
            systemsRoot = EnsureChild(transform, "Systems");
            boardRoot = EnsureChild(transform, "Board");
            playersRoot = EnsureChild(transform, "Players");
            uiRoot = EnsureChild(transform, "UI");
        }

        private static Transform EnsureChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null)
            {
                return child;
            }

            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            return obj.transform;
        }

        private void RegisterPools(ObjectPoolManager pool, Transform templatesRoot)
        {
            GameObject gridPrefab = CreatePrimitiveTemplate("GridTileTemplate", PrimitiveType.Cube, templatesRoot, new Color(0.66f, 0.56f, 0.39f, 1f));
            DiamondTileMesh.Ensure(gridPrefab);
            gridPrefab.AddComponent<GridCellView>();
            gridPrefab.transform.localScale = new Vector3(0.69f, 1f, 0.69f);

            GameObject nodePrefab = CreatePrimitiveTemplate("BoardNodeTemplate", PrimitiveType.Cube, templatesRoot, new Color(0.74f, 0.58f, 0.36f, 1f));
            DiamondTileMesh.Ensure(nodePrefab);
            nodePrefab.AddComponent<BoardNodeView>();
            nodePrefab.transform.localScale = new Vector3(0.72f, 1f, 0.72f);

            GameObject playerPrefab = CreatePrimitiveTemplate("PlayerTemplate", PrimitiveType.Sphere, templatesRoot, Color.white);
            playerPrefab.AddComponent<PlayerView>();
            playerPrefab.transform.localScale = new Vector3(0.58f, 0.58f, 0.58f);

            GameObject effectPrefab = CreatePrimitiveTemplate("CorrosionEffectTemplate", PrimitiveType.Sphere, templatesRoot, new Color(0.23f, 0f, 0.35f, 0.8f));
            effectPrefab.transform.localScale = Vector3.one * 0.6f;

            pool.RegisterPool("GridTile", gridPrefab, 1, boardRoot);
            pool.RegisterPool("BoardNode", nodePrefab, 160, boardRoot);
            pool.RegisterPool("Player", playerPrefab, 4, playersRoot);
            pool.RegisterPool("CorrosionEffect", effectPrefab, 16, systemsRoot);
        }

        private static GameObject CreatePrimitiveTemplate(string name, PrimitiveType type, Transform parent, Color color)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                return existing.gameObject;
            }

            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            if (obj.TryGetComponent(out Collider collider))
            {
                collider.enabled = false;
            }

            var renderer = obj.GetComponent<Renderer>();
            Material material = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard"));
            material.color = color;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            renderer.sharedMaterial = material;
            obj.SetActive(false);
            return obj;
        }

        private IReadOnlyList<PlayerView> CreatePlayers(ObjectPoolManager pool, BoardGraph graph)
        {
            var views = new List<PlayerView>(4);
            string[] names = { "Anima", "Chronos Bot", "Aether Bot", "Lumen Bot" };
            Color[] colors =
            {
                new Color(0.95f, 0.82f, 0.28f, 1f),
                new Color(0.18f, 0.62f, 0.95f, 1f),
                new Color(0.58f, 0.32f, 0.92f, 1f),
                new Color(0.25f, 0.9f, 0.48f, 1f)
            };

            for (int i = 0; i < 4; i++)
            {
                GameObject playerObject = pool.Get("Player", playersRoot);
                if (playerObject == null)
                {
                    continue;
                }

                var state = new PlayerState
                {
                    playerId = i,
                    nickname = names[i],
                    currentNode = graph.startNode,
                    score = 0,
                    isBot = i != 0
                };

                PlayerView view = playerObject.GetComponent<PlayerView>() ?? playerObject.AddComponent<PlayerView>();
                view.Bind(state, colors[i]);
                views.Add(view);
            }

            return views;
        }

        private Canvas EnsureCanvas()
        {
            const string gameplayCanvasName = "CorrosionGameplayCanvas";
            Transform existing = uiRoot.Find(gameplayCanvasName);
            GameObject canvasObject = existing != null
                ? existing.gameObject
                : new GameObject(gameplayCanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(uiRoot, false);
            canvasObject.SetActive(true);

            Canvas canvas = canvasObject.GetComponent<Canvas>() ?? canvasObject.AddComponent<Canvas>();
            canvas.enabled = true;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 5000;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>() ?? canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GraphicRaycaster raycaster = canvasObject.GetComponent<GraphicRaycaster>() ?? canvasObject.AddComponent<GraphicRaycaster>();
            raycaster.enabled = true;

            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.anchorMin = Vector2.zero;
            canvasRect.anchorMax = Vector2.one;
            canvasRect.offsetMin = Vector2.zero;
            canvasRect.offsetMax = Vector2.zero;
            canvasRect.localScale = Vector3.one;
            canvasRect.localRotation = Quaternion.identity;
            return canvas;
        }

        private static void EnsureEventSystem()
        {
            EventSystem eventSystem = FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
                eventSystemObject.transform.SetParent(FindAnyObjectByType<CorrosionCollapseBootstrap>().transform, false);
                eventSystem = eventSystemObject.GetComponent<EventSystem>();
            }

            StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (legacyModule != null)
            {
                legacyModule.enabled = false;
            }

            if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            {
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static void EnsureBackButton(Canvas canvas)
        {
            if (canvas == null)
            {
                return;
            }

            Transform existing = canvas.transform.Find("CorrosionBackButton");
            GameObject buttonObject = existing != null
                ? existing.gameObject
                : new GameObject("CorrosionBackButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(canvas.transform, false);
            buttonObject.transform.SetAsLastSibling();

            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            Rect safe = Screen.safeArea;
            Vector2 safeMin = new Vector2(safe.xMin / Mathf.Max(1f, Screen.width), safe.yMin / Mathf.Max(1f, Screen.height));
            Vector2 safeMax = new Vector2(safe.xMax / Mathf.Max(1f, Screen.width), safe.yMax / Mathf.Max(1f, Screen.height));
            rect.anchorMin = new Vector2(
                Mathf.Lerp(safeMin.x, safeMax.x, 0.015f),
                Mathf.Lerp(safeMin.y, safeMax.y, 0.025f));
            rect.anchorMax = new Vector2(
                Mathf.Lerp(safeMin.x, safeMax.x, 0.16f),
                Mathf.Lerp(safeMin.y, safeMax.y, 0.095f));
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.025f, 0.025f, 0.04f, 0.94f);

            Button button = buttonObject.GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => SceneManager.LoadScene("DynastyLegacy"));

            Transform labelTransform = buttonObject.transform.Find("Label");
            GameObject labelObject = labelTransform != null
                ? labelTransform.gameObject
                : new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelObject.transform.SetParent(buttonObject.transform, false);

            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(10f, 2f);
            labelRect.offsetMax = new Vector2(-10f, -2f);

            Text label = labelObject.GetComponent<Text>();
            label.text = "НАЗАД В MAIN";
            label.alignment = TextAnchor.MiddleCenter;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 22;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = 24;
            label.color = new Color(0.95f, 0.82f, 0.34f, 1f);
            label.raycastTarget = false;
        }

        private static void EnsureCamera()
        {
            Camera camera = Camera.main ?? FindAnyObjectByType<Camera>();
            if (camera == null)
            {
                Debug.LogWarning("[Game] Corrosion Collapse requires an existing scene camera.");
                return;
            }

            Vector3 target = new Vector3(15.5f, 0.6f, 15.5f);
            camera.transform.rotation = Quaternion.Euler(35.264f, 45f, 0f);
            camera.transform.position = target - camera.transform.forward * 48f;
            camera.orthographic = true;
            camera.orthographicSize = 17f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.38f, 0.27f, 0.17f, 1f);
        }

        private void EnsureLighting()
        {
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.72f, 0.68f, 0.6f, 1f);

            Transform existing = systemsRoot.Find("ArenaKeyLight");
            GameObject lightObject = existing != null
                ? existing.gameObject
                : new GameObject("ArenaKeyLight", typeof(Light));
            lightObject.transform.SetParent(systemsRoot, false);
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            Light keyLight = lightObject.GetComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1f, 0.86f, 0.68f, 1f);
            keyLight.intensity = 1.25f;
            keyLight.shadows = LightShadows.Soft;
        }
    }
}
