using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Mandatory local input lesson. No quest progress, rewards or server state are changed here.
    internal sealed class DLWFirstCameraLesson : MonoBehaviour
    {
        private static DLWFirstCameraLesson active;
        internal static GameObject ActiveOverlay => active != null && active.isActiveAndEnabled ? active.gameObject : null;
        internal static string SaveKey => "DynastyLegacy.FirstCameraLesson.v1." +
            ProfileService.I?.Current?.PublicPlayerId + "." + DLWOnlineCharacterRosterService.ActiveCharacterId;
        private DLWOrbitalZoomController zoom;
        private string key;
        private bool requestedOverview;
        private float phaseStarted;
        private RectTransform design, gesture, left, right;
        private TMP_Text heading, instructions, leftArrows, rightArrows;

        internal static void Show(RectTransform parent, DLWOrbitalZoomController camera, string savedKey)
        {
            if (active != null || parent == null || camera == null) return;
            var go = new GameObject("FirstCameraGestureLesson", typeof(RectTransform), typeof(Canvas),
                typeof(GraphicRaycaster), typeof(Image));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, parent.gameObject.scene);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.overrideSorting = true; canvas.sortingOrder = 32761;
            // Shield station/HUD clicks, but leave raw two-finger/wheel/keyboard input to the camera.
            go.GetComponent<Image>().color = new Color(0, 0, 0, .12f);
            DLWGameplayModalGuard.HoldFlight(go);
            FindAnyObjectByType<DLWPlayerCapsuleController>()?.HoldPosition();
            HideArrival();
            var lesson = go.AddComponent<DLWFirstCameraLesson>();
            active = lesson; lesson.zoom = camera; lesson.key = savedKey;
            // Old stage1 already proved a full overview. Resume that proof without
            // requiring the retired standalone zoom-in exercise.
            lesson.requestedOverview = PlayerPrefs.GetInt(savedKey, 0) > 0;
            camera.PrepareFirstCameraLesson(lesson.requestedOverview);
            camera.UserZoomChanged += lesson.OnUserZoom;
            lesson.Build(go.GetComponent<RectTransform>());
            lesson.RefreshCopy();
        }

        private static void HideArrival() => DLWCollapsibleHudColumns.HideArrivalForQuestLesson();
        internal static void CancelActive()
        {
            if (active == null) return;
            var overlay = active.gameObject;
            active = null;
            overlay.SetActive(false);
#if UNITY_EDITOR
            if (!Application.isPlaying) { DestroyImmediate(overlay); return; }
#endif
            Destroy(overlay);
        }

        private void Build(RectTransform root)
        {
            design = new GameObject("LandscapeDesign", typeof(RectTransform)).GetComponent<RectTransform>();
            design.SetParent(root, false); design.anchorMin = design.anchorMax = new Vector2(.5f, .5f);
            design.sizeDelta = new Vector2(1600, 900);
            // This layout uses centred coordinates, not the top-left window reflow.
            var fit = design.gameObject.AddComponent<DLWSemQuestFit>(); fit.Parent = root; fit.FillScreen = false;
            var card = new GameObject("GuideInstruction", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            card.transform.SetParent(design, false); card.raycastTarget = false;
            card.sprite = DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/panel");
            card.type = Image.Type.Sliced; card.color = new Color(1, 1, 1, .96f);
            Place(card.rectTransform, 0, -220, 1120, 360);
            heading = Label(card.rectTransform, "Heading", 44, new Color(1, .81f, .5f));
            heading.alignment = TextAlignmentOptions.MidlineLeft;
            Place(heading.rectTransform, -155, 118, 730, 60);
            instructions = Label(card.rectTransform, "Instruction", 38, new Color(.94f, .9f, .81f));
            instructions.alignment = TextAlignmentOptions.MidlineLeft;
            Place(instructions.rectTransform, -155, -30, 730, 220);
            gesture = new GameObject("GesturePreview", typeof(RectTransform)).GetComponent<RectTransform>();
            gesture.SetParent(card.transform, false); Place(gesture, 385, 0, 250, 260);
            Sprite fingerprint = DownloadedResources.Load<Sprite>("DynastyLegacy/UI/FirstCameraLesson/fingerprint");
            left = Finger("LeftFingerprint", fingerprint, -14);
            right = Finger("RightFingerprint", fingerprint, 14);
            leftArrows = Label(gesture, "LeftDirection", 32, new Color(.8f, .89f, .93f));
            rightArrows = Label(gesture, "RightDirection", 32, new Color(.8f, .89f, .93f));
        }

        private RectTransform Finger(string name, Sprite sprite, float rotation)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(gesture, false); image.sprite = sprite; image.preserveAspect = true;
            image.raycastTarget = false; image.rectTransform.localEulerAngles = new Vector3(0, 0, rotation);
            Place(image.rectTransform, 0, 20, 75, 125);
            return image.rectTransform;
        }

        private static TMP_Text Label(Transform parent, string name, float size, Color color)
        {
            var text = DLWObjectWindowUi.Label(parent, name, "", size, Vector2.zero, Vector2.one);
            text.enableAutoSizing = false; text.color = color; text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height);
        }

        private void RefreshCopy()
        {
            phaseStarted = Time.unscaledTime;
            heading.text = GameLocalization.Text("dlw.hud.first_camera_out_title");
            instructions.text = GameLocalization.Text("dlw.hud.first_camera_out");
            leftArrows.text = "›››";
            rightArrows.text = "‹‹‹";
        }

        private void OnUserZoom(int before, int after)
        {
            requestedOverview = after == 0 && before > after;
        }

        private bool CompleteOverviewIfReady()
        {
            if (!requestedOverview || zoom == null || zoom.CurrentLevel != 0 || !zoom.IsAtRequestedScale) return false;
            PlayerPrefs.SetInt(key, 2); PlayerPrefs.Save();
            gameObject.SetActive(false);
#if UNITY_EDITOR
            if (!Application.isPlaying) { DestroyImmediate(gameObject); return true; }
#endif
            Destroy(gameObject);
            return true;
        }

        private void Update()
        {
            if (zoom == null || key != SaveKey || !DLWMissingChildQuest.FirstStepPending)
            { gameObject.SetActive(false); Destroy(gameObject); return; }
            // Wait until the overview has actually appeared, rather than only setting its target.
            if (CompleteOverviewIfReady()) return;
            float cycle = Mathf.Repeat(Time.unscaledTime - phaseStarted, 3.2f);
            float motion = Mathf.SmoothStep(0, 1, Mathf.Clamp01((cycle - .35f) / 1.5f));
            float distance = Mathf.Lerp(78, 40, motion);
            left.anchoredPosition = new Vector2(-distance, 20);
            right.anchoredPosition = new Vector2(distance, 20);
            Place(leftArrows.rectTransform, -62, -85, 100, 50);
            Place(rightArrows.rectTransform, 62, -85, 100, 50);
            float alpha = cycle > 2.7f ? Mathf.Clamp01((3.2f - cycle) / .5f) : 1;
            left.GetComponent<Image>().color = right.GetComponent<Image>().color = new Color(1, 1, 1, alpha);
        }

        private void OnDisable()
        {
            if (zoom != null) zoom.UserZoomChanged -= OnUserZoom;
            if (active == this) active = null;
        }
    }
}
