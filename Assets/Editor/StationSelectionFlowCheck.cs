#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using MahjongGame;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class StationSelectionFlowCheck
{
    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

    public static void ValidateAll()
    {
        Validate();
        StationSilhouetteCollisionCheck.Validate();
    }

    [MenuItem("Tools/Dynasty Legacy/Navigation/Validate station selection")]
    public static void Validate()
    {
        const string zoomPreference = "DynastyLegacy.OrbitalZoomLevel.V2";
        bool hadPreference = PlayerPrefs.HasKey(zoomPreference);
        int savedPreference = PlayerPrefs.GetInt(zoomPreference);
        var assembly = typeof(GameLocalization).Assembly;
        Type coordinator = assembly.GetType("MahjongGame.Cosmic.DLWStationSelectionCoordinator", true);
        Type actionType = assembly.GetType("MahjongGame.Cosmic.DLWObjectActionRuntime", true);
        Type obstacleType = assembly.GetType("MahjongGame.Cosmic.DLWOrbitalObstacle", true);
        Type zoomType = assembly.GetType("MahjongGame.Cosmic.DLWOrbitalZoomController", true);
        var ui = new GameObject("SelectionFixture", typeof(RectTransform), typeof(Canvas));
        ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var world = new GameObject("WorldObjects", typeof(RectTransform));
        world.transform.SetParent(ui.transform, false);
        var worldRect = world.GetComponent<RectTransform>(); worldRect.sizeDelta = new Vector2(1600,900);
        var zoom = world.AddComponent(zoomType);
        zoomType.GetField("worldRoot", Flags).SetValue(zoom, worldRect);
        zoomType.GetField("level", Flags).SetValue(zoom, 0);
        zoomType.GetField("currentScale", Flags).SetValue(zoom, .1f);
        Type playerType = assembly.GetType("MahjongGame.Cosmic.DLWPlayerCapsuleController", true);
        var ship = new GameObject("QueueFixtureShip", typeof(RectTransform)); ship.transform.SetParent(world.transform, false);
        var shipRect = ship.GetComponent<RectTransform>(); shipRect.anchoredPosition = new Vector2(4000,-2000);
        var player = ship.AddComponent(playerType);
        void SetPlayer(string name, object value) => playerType.GetField(name, Flags).SetValue(player, value);
        SetPlayer("capsuleRoot", shipRect); SetPlayer("movementArea", worldRect);
        zoomType.GetField("playerCapsule", Flags).SetValue(zoom, shipRect);
        try
        {
            object Selected() => coordinator.GetProperty("SelectedStation", Flags).GetValue(null);
            bool Expanded() => (bool)coordinator.GetProperty("ActionsExpanded", Flags).GetValue(null);
            void Select(RectTransform target) => coordinator.GetMethod("Select", Flags).Invoke(null, new object[] {target});
            void Clear() => coordinator.GetMethod("ClearFromBlankTap", Flags).Invoke(null, null);
            object Focus() => zoomType.GetProperty("SelectedStationFocus", Flags).GetValue(zoom);
            var bind = actionType.GetMethods(Flags).Single(method => method.Name == "Bind" &&
                method.GetParameters().Length == 7 && method.GetParameters()[3].ParameterType == typeof(RectTransform));
            Sprite art = DownloadedResources.Load<Sprite>("DynastyLegacy/MobileRaster/SlumsHive01/dlw_slums_hive_01_sector_palette_art4_v01");
            Require(art != null, "Fixture station art missing.");
            (RectTransform station, Component runtime, Button source) Make(string suffix, float x)
            {
                var station = new GameObject(suffix=="A"?"SlumsHive01":"SelectionStation"+suffix, typeof(RectTransform), typeof(Image));
                station.transform.SetParent(world.transform, false);
                var rect = station.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(600,600); rect.anchoredPosition = new Vector2(x,0);
                station.GetComponent<Image>().sprite = art; station.GetComponent<Image>().preserveAspect = true;
                var obstacle = station.AddComponent(obstacleType);
                obstacleType.GetMethod("Configure", Flags).Invoke(obstacle, new object[] {Vector2.zero, Vector2.one * 250});
                var legacy = new GameObject("SelectionAction" + suffix, typeof(RectTransform), typeof(Image), typeof(Button));
                legacy.transform.SetParent(ui.transform, false);
                var source = legacy.GetComponent<Button>();
                bind.Invoke(null, new object[] {legacy, source, ui.GetComponent<RectTransform>(), rect, "Station " + suffix, "", "enter"});
                return (rect, legacy.GetComponent(actionType), source);
            }
            RectTransform Row(Component value) => (RectTransform)actionType.GetField("row", Flags).GetValue(value);
            var a = Make("A", -300); var b = Make("B", 300);
            actionType.GetMethod("LateUpdate", Flags).Invoke(a.runtime, null);
            actionType.GetMethod("LateUpdate", Flags).Invoke(b.runtime, null);
            Require(Selected() == null && !Expanded() && !Row(a.runtime).gameObject.activeSelf && !Row(b.runtime).gameObject.activeSelf,
                "Proximity alone revealed station actions.");

            // Use the actual world hit Button, also used by the first-hive tutorial.
            var hit = a.station.Find("StationSelectionHit").GetComponent<Button>();
            hit.onClick.Invoke();
            Require(ReferenceEquals(Selected(), a.station) && Expanded(), "One station tap did not select and reveal actions together.");
            Require(ReferenceEquals(Focus(), a.station), "Selection did not focus the camera.");
            Require(Row(a.runtime).gameObject.activeSelf, "Selected station actions remain hidden.");
            Require(!(bool)playerType.GetProperty("IsAutoNavigating", Flags).GetValue(player),
                "Merely selecting a distant station started a flight before Enter.");
            var hitFilter = hit.GetComponent(assembly.GetType("MahjongGame.Cosmic.DLWStationSelectionHit", true)) as ICanvasRaycastFilter;
            Require(hitFilter != null, "Station hit surface has no silhouette raycast filter.");
            Vector2 transparentCorner = RectTransformUtility.WorldToScreenPoint(null,
                a.station.TransformPoint(new Vector2(-299,-299)));
            Require(!hitFilter.IsRaycastLocationValid(transparentCorner, null), "Transparent station padding blocks clicks on empty space.");
            float fittedScale = (float)zoomType.GetMethod("GetTargetScale", Flags).Invoke(zoom, null);
            int fittedLevel = (int)zoomType.GetField("level", Flags).GetValue(zoom);
            zoomType.GetMethod("SetLevel", Flags).Invoke(zoom, new object[] {fittedLevel-1});
            float manualScale = (float)zoomType.GetMethod("GetTargetScale", Flags).Invoke(zoom, null);
            Require(manualScale < fittedScale, "Automatic station framing prevents manual zoom-out.");
            Select(b.station);
            Require(ReferenceEquals(Selected(), b.station) && !Row(a.runtime).gameObject.activeSelf && Row(b.runtime).gameObject.activeSelf,
                "Switching stations left the old row visible.");
            Clear();
            Require(Selected() == null && Focus() == null && !Expanded() && !Row(b.runtime).gameObject.activeSelf,
                "Blank-space cancellation did not clear selection, row and camera focus.");
            Require((int)zoomType.GetField("level", Flags).GetValue(zoom) == 0, "Blank cancellation lost the prior overview zoom.");
            hit.OnPointerClick(new PointerEventData(null) {button = PointerEventData.InputButton.Left,
                pressPosition = Vector2.zero, position = new Vector2(30,0)});
            Require(Selected() == null, "Dragging across a station selected it.");
            zoomType.GetField("gestureOwner", Flags).SetValue(null, zoom);
            zoomType.GetField("pinchLatched", Flags).SetValue(zoom, true);
            hit.OnPointerClick(new PointerEventData(null) {button = PointerEventData.InputButton.Left,
                pressPosition = Vector2.zero, position = Vector2.zero});
            Require(Selected() == null, "Pinch release selected a station.");
            zoomType.GetField("pinchLatched", Flags).SetValue(zoom, false);
            zoomType.GetField("gestureOwner", Flags).SetValue(null, null);

            // Legacy proximity adapters deactivate the host and may wrap the visible
            // predicate with Near(). Remote entry must still be offered by its owner.
            var slots = (System.Collections.IList)actionType.GetField("actions", Flags).GetValue(a.runtime);
            object entrySlot = slots[0];
            FieldInfo visible = entrySlot.GetType().GetField("Visible", Flags);
            visible.SetValue(entrySlot, (Func<bool>)(() => false));
            actionType.GetField("availability", Flags).SetValue(a.runtime, (Func<bool>)(() => false));
            a.source.gameObject.SetActive(false);
            var localService = new GameObject("SelectionNearbyService", typeof(RectTransform), typeof(Image), typeof(Button));
            localService.transform.SetParent(a.source.transform, false);
            actionType.GetMethod("BindAdditional", Flags).Invoke(null, new object[] {
                a.source.gameObject, localService.GetComponent<Button>(), "work", "", null, null
            });
            Select(a.station);
            var distantProxy = Row(a.runtime).GetComponentsInChildren<Button>(true).Single(button => button.name == a.source.name + "Icon");
            Require(Row(a.runtime).gameObject.activeSelf && distantProxy.gameObject.activeSelf && distantProxy.interactable,
                "Inactive legacy proximity host hid the remote entry proposal.");
            Require(ReferenceEquals(coordinator.GetProperty("FirstStationTutorialButton", Flags).GetValue(null), hit),
                "First-station tutorial requires arrival instead of exposing its distant real hit target.");
            actionType.GetField("availability", Flags).SetValue(a.runtime, null);
            coordinator.GetMethod("LateUpdate", Flags).Invoke(world.GetComponent(coordinator), null);
            var localProxy = Row(a.runtime).GetComponentsInChildren<Button>(true).Single(button => button.name == "SelectionNearbyServiceIcon");
            Require(!localProxy.gameObject.activeSelf, "Inactive range-gated host exposed a nearby-only service as a remote action.");
            Clear();
            visible.SetValue(entrySlot, null);
            actionType.GetField("availability", Flags).SetValue(a.runtime, null);
            a.source.gameObject.SetActive(true);

            int callbacks = 0;
            a.source.onClick.AddListener(() => {
                Require(Selected() == null && Focus() == null, "Action ran before returning camera ownership to the ship.");
                callbacks++;
            });
            Select(a.station);
            var proxy = Row(a.runtime).GetComponentsInChildren<Button>(true).Single(button => button.name == a.source.name + "Icon");
            proxy.onClick.Invoke();
            Require(callbacks == 1 && Selected() == null && Focus() == null, "A ready action did not invoke once and release station focus.");
            Require((int)zoomType.GetField("level", Flags).GetValue(zoom) == 3,
                "Choosing an action left the camera on the whole-sector overview instead of the ship.");
            Require(PlayerPrefs.HasKey(zoomPreference) == hadPreference && PlayerPrefs.GetInt(zoomPreference) == savedPreference,
                "Temporary station framing overwrote the saved camera preference.");

            shipRect.anchoredPosition = new Vector2(120,80);
            SetPlayer("navigationTarget", a.station); SetPlayer("navigationTargetName", "OwnedFixtureRoute");
            SetPlayer("targetPosition", new Vector2(9000,9000)); SetPlayer("velocity", new Vector2(5,5));
            var owner = world.GetComponent(coordinator);
            coordinator.GetField("queuedRuntime", Flags).SetValue(owner, a.runtime);
            Require(!(bool)coordinator.GetMethod("ShowFirstStationLesson", Flags).Invoke(null,new object[]{world.GetComponent<RectTransform>(),null}),
                "The station lesson reopened during an active approach and could hold/cancel its flight.");
            Require((bool)playerType.GetProperty("IsAutoNavigating", Flags).GetValue(player),
                "Rejecting a repeated station hint cancelled the approach.");
            coordinator.GetField("queuedPlayer", Flags).SetValue(owner, player);
            coordinator.GetField("queuedNavigationName", Flags).SetValue(owner, "OwnedFixtureRoute");
            coordinator.GetMethod("CancelQueue", Flags).Invoke(owner, new object[] {true});
            Require(!(bool)playerType.GetProperty("IsAutoNavigating", Flags).GetValue(player) &&
                (Vector2)playerType.GetField("targetPosition", Flags).GetValue(player) == shipRect.anchoredPosition &&
                ((Vector2)playerType.GetField("velocity", Flags).GetValue(player)).sqrMagnitude < .001f,
                "Cancelling the owned approach left the ship moving toward an old waypoint.");
            SetPlayer("navigationTarget", b.station); SetPlayer("navigationTargetName", "NewFixtureRoute");
            coordinator.GetField("queuedPlayer", Flags).SetValue(owner, player);
            coordinator.GetField("queuedNavigationName", Flags).SetValue(owner, "OldFixtureRoute");
            coordinator.GetMethod("CancelQueue", Flags).Invoke(owner, new object[] {true});
            Require((bool)playerType.GetProperty("IsAutoNavigating", Flags).GetValue(player), "Cancelling an old request cancelled a newer route.");
            SetPlayer("navigationTarget", null); SetPlayer("navigationTargetName", "");
            var roster = assembly.GetTypes().Single(type => type.Name == "DLWOnlineCharacterRosterService");
            a.source.onClick.AddListener(() => Require(coordinator.GetField("queuedRuntime", Flags).GetValue(owner) == null,
                "Arrival callback ran before its pending request was consumed."));
            coordinator.GetField("queuedRuntime", Flags).SetValue(owner, a.runtime);
            coordinator.GetField("queuedTarget", Flags).SetValue(owner, a.station);
            coordinator.GetField("queuedPlayer", Flags).SetValue(owner, player);
            coordinator.GetField("queuedCharacter", Flags).SetValue(owner, roster.GetProperty("ActiveCharacterId", Flags).GetValue(null));
            coordinator.GetField("queueDeadline", Flags).SetValue(owner, Time.unscaledTime+180);
            coordinator.GetField("queueArrived", Flags).SetValue(owner, true);
            coordinator.GetMethod("TickQueue", Flags).Invoke(owner, null);
            coordinator.GetMethod("TickQueue", Flags).Invoke(owner, null);
            Require(callbacks == 2, "A ready arrival callback was missed or executed twice.");
            Debug.Log("[StationSelectionFlowCheck] PASS: no proximity icons, one-tap hit/tutorial callback, camera ownership, switch, blank cancellation/overview restore, ready-action ordering. Physical gestures and server-backed remote docking need Play/device QA.");
        }
        finally
        {
            coordinator.GetMethod("CancelSelection", Flags).Invoke(null, null);
            zoomType.GetField("gestureOwner", Flags).SetValue(null, null);
            UnityEngine.Object.DestroyImmediate(ui);
            if (hadPreference) PlayerPrefs.SetInt(zoomPreference, savedPreference); else PlayerPrefs.DeleteKey(zoomPreference);
            PlayerPrefs.Save();
        }
    }
    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }
}
#endif
