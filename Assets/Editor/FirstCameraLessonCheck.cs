#if UNITY_EDITOR
using System;
using System.Reflection;
using MahjongGame;
using UnityEditor;
using UnityEngine;

public static class FirstCameraLessonCheck
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    [MenuItem("Tools/Dynasty Legacy/Tutorial/Validate camera input")]
    public static void Validate()
    {
        const string preference = "DynastyLegacy.OrbitalZoomLevel.V2";
        bool hadPreference = PlayerPrefs.HasKey(preference);
        int preferenceValue = PlayerPrefs.GetInt(preference);
        var assembly = typeof(GameLocalization).Assembly;
        Type type = assembly.GetType("MahjongGame.Cosmic.DLWOrbitalZoomController", true);
        var root = new GameObject("CameraInputCheck", typeof(RectTransform));
        var camera = root.AddComponent(type);
        try
        {
            type.GetField("worldRoot", Hidden).SetValue(camera, root.GetComponent<RectTransform>());
            type.GetField("level", Hidden).SetValue(camera, 3);
            int events = 0;
            Action<int, int> observed = (before, after) => { if (before != after) events++; };
            type.GetEvent("UserZoomChanged", Hidden).GetAddMethod(true).Invoke(camera, new object[] { observed });
            void Press(bool plus, bool minus, bool typing = false)
            {
                type.GetMethod("ApplyKeyboardZoom", Hidden).Invoke(camera, new object[] { plus, minus, typing });
            }
            int Level() => (int)type.GetField("level", Hidden).GetValue(camera);
            Press(true, false); Require(Level() == 4, "+ did not zoom in one step.");
            Press(false, true); Require(Level() == 3 && events == 2, "- or input event count failed.");
            Press(true, false, true); Require(Level() == 3 && events == 2, "Typing changed camera zoom.");
            Press(true, true); Require(Level() == 3 && events == 2, "Opposite simultaneous keys changed zoom.");
            type.GetMethod("PrepareFirstCameraLesson", Hidden).Invoke(camera, new object[] { true });
            Require(Level() == 0 && events == 2, "Programmatic overview counted as user input.");
            Press(false, true); Require(Level() == 0 && events == 2, "Minimum level produced a false action.");
            Require(DownloadedResources.Load<Sprite>("DynastyLegacy/UI/FirstCameraLesson/fingerprint") != null,
                "Authored fingerprint sprite is missing.");
            Debug.Log("[FirstCameraLessonCheck] PASS: zoom input handler +/-, typing/opposed-key guards, step events, bounds, programmatic isolation and fingerprint import. Physical keyboard/pinch require Play Mode QA.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            if (hadPreference) PlayerPrefs.SetInt(preference, preferenceValue); else PlayerPrefs.DeleteKey(preference);
            PlayerPrefs.Save();
        }
    }
    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }
}
#endif
