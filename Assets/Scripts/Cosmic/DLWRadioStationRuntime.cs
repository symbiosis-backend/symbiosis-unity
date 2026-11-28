using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWRadioStationBootstrap
    {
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
            if (!scene.IsValid() || !scene.isLoaded || scene.name != DynastyDistrictCatalog.ArenaScene)
                return;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == "DLWRadioStationBootstrap") return;
            GameObject host = new GameObject("DLWRadioStationBootstrap");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<DLWRadioStationRuntime>();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWRadioStationRuntime : MonoBehaviour
    {
        private const string StationName = "ImperialRadioStation14";
        private const string Title = "РАДИОСТАНЦИЯ СОЛАРИС";
        private const string Description = "Орбитальный передатчик сектора 14. Внутри дежурит оператор эфира.";
        private static readonly Vector2 StationSize = new Vector2(1700f, 1700f);
        private RectTransform station, safeArea, world, interior;
        private DLWPlayerCapsuleController capsule;
        private DLWStationEntryRuntime entry;
        private bool minimized;

        private IEnumerator Start()
        {
            RectTransform structures = null;
            for (int frame = 0; frame < 360; frame++)
            {
                structures = FindRect("LocationStructures");
                safeArea = FindRect("SafeArea");
                world = structures != null ? structures.parent as RectTransform : null;
                capsule = world != null ? world.GetComponentInChildren<DLWPlayerCapsuleController>(true) : null;
                if (safeArea != null && capsule != null) break;
                yield return null;
            }

            if (structures == null || safeArea == null || capsule == null || structures.Find(StationName) != null)
                yield break;

            station = Section(structures, StationName, new Vector2(.5f, .5f), new Vector2(.5f, .5f));
            station.anchoredPosition = new Vector2(-3300f, 100f);
            station.sizeDelta = StationSize;
            var art = station.gameObject.AddComponent<Image>();
            art.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_station_radio_solaris_v10") ??
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_station_radio_solaris_v1");
            art.preserveAspect = true;
            art.raycastTarget = false;
            station.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, StationSize * .34f);
            capsule.RefreshObstacles();
            DLWNavigationTarget.Attach(station, Title, 1050f, Description);

            entry = DLWStationEntryRuntime.Get(station);
            entry.OmnidirectionalEntrance = true;
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => station, Title,
                Enter, CanEnter, Description);
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => station, Title,
                ShowInterior, () => entry.Docked && minimized);
        }

        private bool CanEnter() =>
            capsule.isActiveAndEnabled && !capsule.IsMovementLocked && !entry.Busy &&
            DLWOnlineWorldRuntime.CanUseServerWorld &&
            ((Vector2)station.InverseTransformPoint(capsule.transform.position)).sqrMagnitude <= 1050f * 1050f;

        private void Enter()
        {
            if (CanEnter()) entry.Begin(capsule, station, world, null, ShowInterior, HideInterior);
        }

        private void ShowInterior()
        {
            if (!entry.Docked) return;
            if (interior == null) BuildInterior();
            minimized = false;
            interior.SetAsLastSibling();
            interior.gameObject.SetActive(true);
        }

        private void HideInterior()
        {
            minimized = false;
            if (interior != null) interior.gameObject.SetActive(false);
        }

        private void Leave()
        {
            if (entry.Exit()) HideInterior();
        }

        private void BuildInterior()
        {
            interior = DLWObjectWindowUi.Frame(safeArea, "RadioStationInteriorWindow", Title, Leave, () =>
            {
                minimized = true;
                interior.gameObject.SetActive(false);
            });
            var operatorPage = Section(interior, "Operator", new Vector2(.035f, .045f), new Vector2(.965f, .755f));
            var offers = Section(interior, "WaveOffers", new Vector2(.035f, .045f), new Vector2(.965f, .755f));
            var info = Section(interior, "StationInfo", new Vector2(.035f, .045f), new Vector2(.965f, .755f));
            RectTransform[] pages = { operatorPage, offers, info };
            string[] captions = { "ОПЕРАТОР", "СВОЯ РАДИОВОЛНА", "О СТАНЦИИ" };
            var tabs = new Button[pages.Length];
            void SelectTab(int selected)
            {
                for (int i = 0; i < pages.Length; i++)
                {
                    bool active = i == selected;
                    pages[i].gameObject.SetActive(active);
                    DLWPhoneHudStyle.Tab(tabs[i], active);
                }
            }
            for (int i = 0; i < pages.Length; i++)
            {
                int index = i;
                float left = .035f + .315f * i;
                tabs[i] = DLWObjectWindowUi.Button(interior, pages[i].name + "Tab", captions[i],
                    () => SelectTab(index), new Vector2(left, .785f), new Vector2(left + .30f, .875f));
            }
            SelectTab(0);
            BuildOperator(operatorPage);
            BuildWaveOffers(offers);
            DLWObjectWindowUi.ScrollText(info, "StationDescription").text =
                "Орбитальный передатчик Солариса обслуживает сектор Имперской арены. " +
                "В аппаратной следят за сигналом и ведут эфир. Действующие волны можно слушать через Radio в HUD.";
        }
        private static void BuildOperator(RectTransform parent)
        {
            var area = Section(parent, "PortraitArea", new Vector2(.015f, .29f), new Vector2(.31f, .99f));
            var square = Section(area, "Avatar", Vector2.zero, Vector2.one);
            var aspect = square.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            var picture = Section(square, "PictureWindow", Vector2.zero, Vector2.one);
            picture.gameObject.AddComponent<RectMask2D>();
            AddPortraitLayer(picture, "Background", ProfileAvatarBuilderCatalog.GetBackgroundSprite("fleet"));
            AddPortraitLayer(picture, "Portrait", ProfileAvatarBuilderCatalog.GetPortraitSprite("female_18"));
            DLWDialoguePortraitFrame.Decorate(square);
            var operatorName = DLWObjectWindowUi.Label(parent, "OperatorName", "Мира Вей", 28,
                new Vector2(.015f, .16f), new Vector2(.31f, .28f));
            operatorName.alignment = TextAlignmentOptions.Center;
            var operatorRole = DLWObjectWindowUi.Label(parent, "OperatorRole", "Оператор эфира", 22,
                new Vector2(.015f, .04f), new Vector2(.31f, .16f));
            operatorRole.alignment = TextAlignmentOptions.Center;
            var body = Section(parent, "DialogueBody", new Vector2(.34f, .25f), new Vector2(.98f, .98f));
            TMP_Text dialogue = DLWObjectWindowUi.ScrollText(body, "Dialogue");
            const string greeting = "Добро пожаловать на радиостанцию Соларис. Я Мира Вей, оператор эфира. Мы держим связь с кораблями у Арены и следим, чтобы сигнал не терялся за её корпусом.";
            dialogue.text = greeting;
            void Reply(string line)
            {
                dialogue.text = line;
                Canvas.ForceUpdateCanvases();
                body.GetComponent<ScrollRect>().verticalNormalizedPosition = 1f;
            }
            var greetingButton = DLWObjectWindowUi.Button(parent, "Greeting", "ПРИВЕТСТВИЕ", () => Reply(greeting),
                new Vector2(.34f, .045f), new Vector2(.64f, .20f));
            var frequenciesButton = DLWObjectWindowUi.Button(parent, "Frequencies", "О ВОЛНАХ", () => Reply(
                "Radio Solaris и Radio Turkiye уже в эфире. Откройте приёмник через HUD. Если хотите вести собственную передачу, загляните во вкладку «Своя радиоволна»."),
                new Vector2(.66f, .045f), new Vector2(.98f, .20f));
        }

        private static void BuildWaveOffers(RectTransform parent)
        {
            var body = Section(parent, "OfferDetails", new Vector2(.05f, .10f), new Vector2(.95f, .66f));
            TMP_Text details = DLWObjectWindowUi.ScrollText(body, "OfferText");
            details.text = "Выберите, как хотите получить собственную радиоволну. Оформление договоров пока закрыто.";
            void ShowOffer(string value)
            {
                details.text = value;
                Canvas.ForceUpdateCanvases();
                body.GetComponent<ScrollRect>().verticalNormalizedPosition = 1f;
            }
            DLWObjectWindowUi.Button(parent, "RentWave", "АРЕНДА ВОЛНЫ", () => ShowOffer(
                "Аренда даёт доступ к собственной частоте на срок договора. Стоимость и срок появятся при открытии регистрации."),
                new Vector2(.05f, .73f), new Vector2(.48f, .94f));
            DLWObjectWindowUi.Button(parent, "BuyWave", "ВЫКУП ВОЛНЫ", () => ShowOffer(
                "Выкуп закрепляет частоту за владельцем. Цена и условия появятся при открытии регистрации."),
                new Vector2(.52f, .73f), new Vector2(.95f, .94f));
        }

        private RectTransform FindRect(string name)
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                foreach (RectTransform candidate in root.GetComponentsInChildren<RectTransform>(true))
                    if (candidate.name == name) return candidate;
            return null;
        }

        private static RectTransform Section(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            DLWMarketUi.SetAnchors(rect, min, max);
            return rect;
        }

        private static void AddPortraitLayer(RectTransform parent, string name, Sprite sprite)
        {
            if (sprite == null) return;
            var image = Section(parent, name, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }
    }
}
