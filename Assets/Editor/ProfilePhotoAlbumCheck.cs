#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using MahjongGame;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Small isolated render/regression gate for the tablet photo-album page.</summary>
public static class ProfilePhotoAlbumCheck
{
    private const int Width = 1600;
    private const int Height = 900;
    private const string PreviewPath = "Builds/Android/photo-album-tablet-preview-20261118.png";
    private const string RequestPath = "Temp/ProfilePhotoAlbumCheck.request";
    private const string ResultPath = "Temp/ProfilePhotoAlbumCheck.result";
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static bool requestedRunQueued;

    [MenuItem("Tools/Dynasty Legacy/Checks/Profile Photo Album Tablet")]
    public static void Run()
    {
        Scene previousScene = SceneManager.GetActiveScene();
        Scene checkScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        GameObject root = null;
        RenderTexture target = null;
        Texture2D capture = null;
        Camera camera = null;
        try
        {
            SceneManager.SetActiveScene(checkScene);
            root = new GameObject("ProfilePhotoAlbumCheckRoot", typeof(RectTransform));
            GameObject canvasObject = new GameObject("TabletCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(root.transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(Width, Height);

            GameObject cameraObject = new GameObject("AlbumPreviewCamera", typeof(Camera));
            cameraObject.transform.SetParent(root.transform, false);
            camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.004f, .011f, .02f, 1f);
            camera.orthographic = true;
            camera.orthographicSize = Height * .5f;
            camera.transform.position = new Vector3(0f, 0f, -100f);
            camera.nearClipPlane = .01f;
            camera.farClipPlane = 200f;
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
            {
                name = "ProfilePhotoAlbumCheckTarget"
            };
            camera.targetTexture = target;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10f;

            AddTabletBackdrop(canvasRect);
            RectTransform parent = CreateRect(canvasRect, "AlbumParent");
            Stretch(parent);
            RectTransform profilePage = CreateRect(parent, "ProfilePage");
            Stretch(profilePage);
            CanvasGroup profileGroup = profilePage.gameObject.AddComponent<CanvasGroup>();
            profileGroup.alpha = .72f;
            profileGroup.interactable = true;
            profileGroup.blocksRaycasts = true;

            ProfilePhotoAlbumRuntime album = new GameObject("AlbumRuntime").AddComponent<ProfilePhotoAlbumRuntime>();
            Invoke(album, "BuildUi", parent, true);
            SetFakeState(album);
            SetField(album, "nextSessionCheckAt", float.MaxValue);
            RectTransform overlay = (RectTransform)GetField(album, "overlay");
            overlay.gameObject.SetActive(true);
            Invoke(album, "RefreshUi");
            Canvas.ForceUpdateCanvases();

            RectTransform window = (RectTransform)GetField(album, "window");
            Assert(window.anchorMin == Vector2.zero && window.anchorMax == Vector2.one &&
                   window.offsetMin.sqrMagnitude < .01f && window.offsetMax.sqrMagnitude < .01f,
                "Tablet album window must fill its parent without a second framed panel.");
            Assert(window.Find("GlassSurface") == null,
                "Tablet album window unexpectedly has a GlassSurface frame.");
            AssertSquareSlots((IList)GetField(album, "slotButtons"));
            TMP_Text title = (TMP_Text)GetField(album, "titleText");
            title.ForceMeshUpdate();
            Assert(!title.isTextTruncated, "Tablet album title is clipped.");

            // This calls the conditional input path with the album active; it must remain safe in editor/input-system builds.
            Invoke(album, "Update");

            // Verify the close path restores the obscured profile page, not merely the album overlay.
            SetField(album, "profilePageGroup", profileGroup);
            SetField(album, "profilePageAlpha", .72f);
            SetField(album, "profilePageInteractable", true);
            SetField(album, "profilePageRaycasts", true);
            profileGroup.alpha = 0f;
            profileGroup.interactable = profileGroup.blocksRaycasts = false;
            Invoke(album, "CloseAlbum");
            Assert(Mathf.Abs(profileGroup.alpha - .72f) < .001f && profileGroup.interactable && profileGroup.blocksRaycasts,
                "Closing the album must restore the profile CanvasGroup.");

            overlay.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            camera.Render();
            capture = ReadPixels(target);
            string output = Path.GetFullPath(Path.Combine(Directory.GetParent(Application.dataPath).FullName, PreviewPath));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllBytes(output, capture.EncodeToPNG());
            Debug.Log("[ProfilePhotoAlbumCheck] PASS: tablet shell has four square slots, no duplicate glass frame, input-safe back check; preview: " + output);
        }
        finally
        {
            if (camera != null) camera.targetTexture = null;
            if (target != null) UnityEngine.Object.DestroyImmediate(target);
            if (capture != null) UnityEngine.Object.DestroyImmediate(capture);
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            if (checkScene.IsValid()) EditorSceneManager.CloseScene(checkScene, true);
            if (previousScene.IsValid() && previousScene.isLoaded) SceneManager.SetActiveScene(previousScene);
        }
    }

    // CI or a human can create Temp/ProfilePhotoAlbumCheck.request before an assembly reload.
    // Delaying until the editor is idle keeps this independent from script compilation/import.
    [InitializeOnLoadMethod]
    private static void RegisterRequestedRun()
    {
        EditorApplication.delayCall -= QueueRequestedRun;
        EditorApplication.delayCall += QueueRequestedRun;
    }

    private static void QueueRequestedRun()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string request = Path.Combine(root, RequestPath);
        if (!File.Exists(request))
            return;

        if (requestedRunQueued)
            return;
        requestedRunQueued = true;
        EditorApplication.update += RunRequestedWhenIdle;
    }

    private static void RunRequestedWhenIdle()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string request = Path.Combine(root, RequestPath);
        if (!File.Exists(request))
        {
            StopRequestedRun();
            return;
        }

        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            if (EditorApplication.isPlaying)
                EditorApplication.isPlaying = false;
            return;
        }

        StopRequestedRun();

        string result = Path.Combine(root, ResultPath);
        try
        {
            File.Delete(request);
            Run();
            File.WriteAllText(result, "PASS\nProfilePhotoAlbumCheck completed " + DateTime.UtcNow.ToString("O") + "\n");
        }
        catch (Exception exception)
        {
            File.WriteAllText(result, "FAIL\n" + DateTime.UtcNow.ToString("O") + "\n" + exception + "\n");
            Debug.LogException(exception);
        }
    }

    private static void StopRequestedRun()
    {
        if (!requestedRunQueued)
            return;
        requestedRunQueued = false;
        EditorApplication.update -= RunRequestedWhenIdle;
    }

    private static void AddTabletBackdrop(RectTransform parent)
    {
        RawImage backdrop = new GameObject("TabletBackdrop", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        backdrop.transform.SetParent(parent, false);
        Stretch(backdrop.rectTransform);
        backdrop.texture = Resources.Load<Texture2D>("DynastyLegacy/dlw_main_menu_tablet_v1");
        Assert(backdrop.texture != null, "Missing tablet backdrop resource DynastyLegacy/dlw_main_menu_tablet_v1.");
        backdrop.color = Color.white;
        backdrop.raycastTarget = false;
    }

    private static void SetFakeState(ProfilePhotoAlbumRuntime album)
    {
        Type type = typeof(ProfilePhotoAlbumRuntime);
        Type stateType = type.GetNestedType("AlbumState", BindingFlags.NonPublic);
        object state = Activator.CreateInstance(stateType, true);
        SetNested(stateType, state, "success", true);
        SetNested(stateType, state, "capacity", 3);
        SetNested(stateType, state, "canBuySlot", true);
        SetNested(stateType, state, "additionalSlotPrice", 10);
        SetNested(stateType, state, "photos", Array.CreateInstance(type.GetNestedType("PhotoRecord", BindingFlags.NonPublic), 0));
        SetField(album, "state", state);
    }

    private static void AssertSquareSlots(IList slots)
    {
        Assert(slots != null && slots.Count == 4, "Album must create exactly four photo slots.");
        for (int i = 0; i < slots.Count; i++)
        {
            Button button = (Button)slots[i];
            Rect rect = button.GetComponent<RectTransform>().rect;
            Assert(Mathf.Abs(rect.width - rect.height) < 1.5f,
                "Photo slot " + (i + 1) + " is not square: " + rect.width + " x " + rect.height);
        }
    }

    private static Texture2D ReadPixels(RenderTexture source)
    {
        RenderTexture previous = RenderTexture.active;
        try
        {
            RenderTexture.active = source;
            Texture2D result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            result.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            result.Apply(false, false);
            return result;
        }
        finally { RenderTexture.active = previous; }
    }

    private static RectTransform CreateRect(Transform parent, string name)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static object GetField(object target, string name)
    {
        FieldInfo field = target.GetType().GetField(name, PrivateInstance);
        if (field == null) throw new MissingFieldException(target.GetType().Name, name);
        return field.GetValue(target);
    }

    private static void SetField(object target, string name, object value)
    {
        FieldInfo field = target.GetType().GetField(name, PrivateInstance);
        if (field == null) throw new MissingFieldException(target.GetType().Name, name);
        field.SetValue(target, value);
    }

    private static void SetNested(Type type, object target, string name, object value)
    {
        FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (field == null) throw new MissingFieldException(type.Name, name);
        field.SetValue(target, value);
    }

    private static void Invoke(object target, string name, params object[] args)
    {
        MethodInfo method = target.GetType().GetMethod(name, PrivateInstance);
        if (method == null) throw new MissingMethodException(target.GetType().Name, name);
        try { method.Invoke(target, args); }
        catch (TargetInvocationException exception) { throw exception.InnerException ?? exception; }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
#endif
