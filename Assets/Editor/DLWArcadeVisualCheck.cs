#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Batch-safe reflection and render check. It never enters Play Mode or calls Update().
public static class DLWArcadeVisualCheck
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Output = "Temp/LastLightArcadeUnityCheck";
    private const float Spacing = .026f;
    private static Type gameType;

    private static object Field(object target, string name) => target.GetType().GetField(name, Instance).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Instance).SetValue(target, value);
    private static object Call(object target, string name, params object[] values) => target.GetType().GetMethod(name, Instance).Invoke(target, values);
    private static object Property(object target, string name) => target.GetType().GetProperty(name, Instance).GetValue(target);
    private static float PackHealth(object game, int pack) => Convert.ToSingle(Call(Field(game, "packState"), "Health", pack));
    private static int RemainingPacks(object game) => Convert.ToInt32(Property(Field(game, "packState"), "RemainingCount"));
    private static void Check(bool value, string reason) { if (!value) throw new InvalidOperationException(reason); }
    private static Vector2 Segment(object game, int index) => (Vector2)gameType.GetMethod("SegmentPosition", Instance, null, new[] { typeof(int) }, null).Invoke(game, new object[] { index });
    private static bool NoActiveBullets(bool[] bullets)
    {
        for (int i = 0; i < bullets.Length; i++) if (bullets[i]) return false;
        return true;
    }
    private static void ChooseFirstAvailable(object game)
    {
        Button[] cards = (Button[])Field(game, "upgradeButtons");
        for (int i = 0; i < cards.Length; i++) if (cards[i].interactable) { Call(game, "ChooseUpgrade", i); return; }
        throw new InvalidOperationException("No upgrade card was available");
    }

    [MenuItem("Tools/Dynasty Legacy/Check Corrosion Arcade")]
    public static void Run()
    {
        Check(!EditorApplication.isPlaying, "Run outside Play Mode");
        Directory.CreateDirectory(Output);
        var report = new StringBuilder("Unity Editor render/reflection check; no Play Mode or input.\n");
        GameObject host = null, cameraObject = null, settingsHost = null, gameRoot = null;
        FieldInfo settingsInstance = null;
        object previousSettings = null;
        UnityEngine.Random.State previousRandomState = UnityEngine.Random.state;
        try
        {
            Type settingsType = Type.GetType("MahjongGame.AppSettings, Assembly-CSharp", true);
            settingsInstance = settingsType.GetField("<I>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            previousSettings = settingsInstance.GetValue(null);
            settingsHost = new GameObject("ArcadeCheckSettings");
            object settings = settingsHost.AddComponent(settingsType);
            settingsInstance.SetValue(null, settings);
            settingsType.GetField("<Language>k__BackingField", Instance).SetValue(settings, Enum.Parse(settingsType.GetProperty("Language").PropertyType, "Russian"));

            gameType = Type.GetType("MahjongGame.Cosmic.DLWWormArcadeGame, Assembly-CSharp", true);
            foreach (string name in new[] { "head", "segment_a", "segment_b", "segment_c", "tail", "player", "projectile", "hud_panel", "result_panel", "button_normal", "button_pressed", "button_disabled", "life", "emblem", "hit_spark", "victory", "defeat" })
                Check(Resources.Load<Sprite>("DynastyLegacy/Arcade/CorrosionV1/" + name) != null, "Sprite import/load failed: " + name);

            host = new GameObject("ArcadeUiCheck", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            cameraObject = new GameObject("ArcadeUiCamera", typeof(Camera));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black; camera.orthographic = true;
            camera.nearClipPlane = .1f; camera.farClipPlane = 1000f; camera.transform.position = new Vector3(0, 0, -100);
            Canvas canvas = host.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
            CanvasScaler scaler = host.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f;

            gameRoot = (GameObject)gameType.GetMethod("Open", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { host.transform, (Action)(() => { }) });
            object game = gameRoot.GetComponent(gameType);
            GameObject menu = (GameObject)Field(game, "menu");
            Check(!(bool)Field(game, "playing") && menu.activeSelf && (int)Field(game, "segmentCount") == 0, "Start menu state missing");
            Check(gameType.GetField("lives", Instance) == null && gameType.GetField("remainingLabel", Instance) != null, "Arcade must use remaining segments, not player lives");
            Capture(camera, host, 1600, 900, "start-menu", report);

            menu.transform.Find("Start").GetComponent<Button>().onClick.Invoke();
            Check((bool)Field(game, "playing") && !menu.activeSelf, "Start button did not begin campaign");
            Check((int)Field(game, "segmentCount") == 201 && RemainingPacks(game) == 40, "Single 201-segment/40-pack encounter did not start");
            int[] segmentIds = (int[])Field(game, "segmentIds");
            Check(segmentIds[0] == -1 && segmentIds[1] == 0 && segmentIds[200] == 199, "Head/body stable ID mapping failed");
            Set(game, "wormTravel", 1.8f); Call(game, "LayoutWorm");
            Capture(camera, host, 1600, 900, "game-1600x900", report);
            Capture(camera, host, 1600, 720, "game-1600x720", report);

            // Protected head: direct damage must not touch pack health, segment count or play state.
            float headGuardHealth = PackHealth(game, 0);
            int headGuardCount = (int)Field(game, "segmentCount");
            Call(game, "DamageSegment", 0, float.MaxValue, true, 0);
            Check(PackHealth(game, 0) == headGuardHealth && (int)Field(game, "segmentCount") == headGuardCount &&
                (bool)Field(game, "playing") && ((int[])Field(game, "segmentIds"))[0] == -1,
                "Protected head accepted damage or mutated encounter state");

            // Two different shells from pack zero must reduce the same shared health pool.
            Call(game, "DamageSegment", 1, 10f, false, 0);
            float sharedAfterFirst = PackHealth(game, 0);
            Call(game, "DamageSegment", 2, 10f, false, 0);
            Check(sharedAfterFirst < headGuardHealth && PackHealth(game, 0) < sharedAfterFirst,
                "Two body indices did not share pack health");

            Call(game, "BeginLevel");
            Set(game, "wormTravel", 1.8f); Call(game, "LayoutWorm");
            int countBefore = (int)Field(game, "segmentCount");
            const int upgradePackMember = 11; // body ID 10 => pack 2, the first upgrade reward.
            Vector2 frontBefore = Segment(game, 0), tailBefore = Segment(game, countBefore - 1);
            float[] recoil = (float[])Field(game, "recoilOffset");
            Call(game, "DamageSegment", upgradePackMember, float.MaxValue, true, 0);
            Check((int)Field(game, "segmentCount") == countBefore - 5 && PackHealth(game, 2) == 0f && RemainingPacks(game) == 39,
                "Pack destruction did not remove exactly five shared shells");
            segmentIds = (int[])Field(game, "segmentIds");
            Check(segmentIds[0] == -1 && Array.IndexOf(segmentIds, 10, 0, countBefore - 5) < 0 &&
                Array.IndexOf(segmentIds, 14, 0, countBefore - 5) < 0, "Destroyed pack IDs survived or head was shifted");
            Check(Mathf.Abs(recoil[0] - Spacing * 5f) < .0001f,
                "Five-shell destruction recoil was not applied to the front");
            Check((Segment(game, 0) - frontBefore).sqrMagnitude < .00001f &&
                (Segment(game, countBefore - 6) - tailBefore).sqrMagnitude < .00001f,
                "Pack destruction must initially hold head and tail positions");
            float travelBefore = (float)Field(game, "wormTravel"), recoilBefore = recoil[0];
            Call(game, "UpdateWorm", .05f);
            Check((float)Field(game, "wormTravel") > travelBefore && recoil[0] < recoilBefore,
                "Front recoil recovery/continuous advance failed");

            // Pack ordinal 3 offers an equipped-weapon upgrade and resumes the same encounter.
            Check(!(bool)Field(game, "playing") && ((GameObject)Field(game, "upgrades")).activeSelf &&
                (bool)Field(game, "resumeWaveAfterUpgrade") && !(bool)Field(game, "weaponOffer"),
                "Third pack must pause for an equipped-weapon upgrade");
            int[] offered=(int[])Field(game,"offeredWeapon"),loadout=(int[])Field(game,"weaponLevel");
            foreach(int weapon in offered)Check(loadout[weapon]>0,"Pack-3 upgrade offered an absent weapon");
            Capture(camera,host,1600,900,"upgrade-cards",report);
            ChooseFirstAvailable(game);
            Check((bool)Field(game,"playing") && RemainingPacks(game)==39 && NoActiveBullets((bool[])Field(game,"bulletActive")),
                "Pack-3 card did not resume the continuous encounter");

            // Pack ordinal 4 offers a new weapon while a slot is free.
            int weaponPackMember=(int)Call(game,"FirstMember",3);
            Call(game,"DamageSegment",weaponPackMember,float.MaxValue,true,0);
            Check((bool)Field(game,"weaponOffer") && ((GameObject)Field(game,"upgrades")).activeSelf,
                "Fourth pack must offer a new weapon");
            Capture(camera,host,1600,900,"weapon-cards",report);
            offered=(int[])Field(game,"offeredWeapon");int installed=offered[0];
            ChooseFirstAvailable(game);
            loadout=(int[])Field(game,"weaponLevel");
            Check(loadout[installed]==1 && (bool)Field(game,"playing") && RemainingPacks(game)==38,
                "New weapon did not install and resume the encounter");

            // Four additional types cap future weapon rewards and force equipped-only upgrades.
            Array.Clear(loadout,0,loadout.Length);for(int weapon=0;weapon<5;weapon++)loadout[weapon]=1;
            Set(game,"pendingWeaponOffer",true);Set(game,"resumeWaveAfterUpgrade",true);Call(game,"ShowUpgrades");
            Check(!(bool)Field(game,"weaponOffer"),"Four additional slots must prevent a sixth type");
            offered=(int[])Field(game,"offeredWeapon");
            foreach(int weapon in offered)Check(loadout[weapon]>0,"Upgrade offered for an absent weapon");
            ChooseFirstAvailable(game);

            // Reset once, then destroy all forty packs in the same encounter.
            Call(game,"BeginLevel");Set(game,"wormTravel",1.8f);Call(game,"LayoutWorm");
            for(int pack=0;pack<40;pack++)
            {
                int member=(int)Call(game,"FirstMember",pack);
                Check(member>0,"Alive pack member missing: "+pack);
                Call(game,"DamageSegment",member,float.MaxValue,false,0);
                if(((GameObject)Field(game,"upgrades")).activeSelf)ChooseFirstAvailable(game);
            }
            Check(RemainingPacks(game)==0 && (int)Field(game,"segmentCount")==0 &&
                (bool)Field(game,"campaignComplete") && ((GameObject)Field(game,"result")).activeSelf,
                "Destroying all forty packs did not complete the encounter immediately");
            Capture(camera,host,1600,900,"campaign-complete",report);
            Call(game,"LoseLevel");Call(game,"ResultAction");
            loadout=(int[])Field(game,"weaponLevel");int equipped=0;foreach(int rank in loadout)if(rank>0)equipped++;
            Check(equipped==1 && loadout[0]==1 && (int)Field(game,"level")==1 && (bool)Field(game,"playing") && RemainingPacks(game)==40,
                "Defeat retry must reset loadout and all packs");

            Set(game, "wormTravel", 100f); Call(game, "UpdateWorm", 0f);
            Check(!(bool)Field(game, "playing") && ((GameObject)Field(game, "result")).activeSelf, "A single breach must end the run");
            Capture(camera, host, 1600, 900, "defeat", report);
            report.AppendLine("PASS: start menu, two landscape renders, one 201-segment encounter, immune head, shared pack health, five-shell removal/recoil, pack-3/4 cards, equipped-only four-slot cap, all-40 completion/reset, single breach. Not gameplay balance, animation or physical input proof.");
            File.WriteAllText(Output + "/report.txt", report.ToString());
            Debug.Log("[DLWArcadeVisualCheck] PASS");
        }
        catch (Exception error) { File.WriteAllText(Output + "/report.txt", report + "\nFAIL\n" + error); throw; }
        finally
        {
            UnityEngine.Random.state = previousRandomState;
            if (settingsInstance != null) settingsInstance.SetValue(null, previousSettings);
            if (gameRoot != null) UnityEngine.Object.DestroyImmediate(gameRoot);
            if (host != null) UnityEngine.Object.DestroyImmediate(host);
            if (cameraObject != null) UnityEngine.Object.DestroyImmediate(cameraObject);
            if (settingsHost != null) UnityEngine.Object.DestroyImmediate(settingsHost);
        }
    }

    private static void Capture(Camera camera, GameObject host, int width, int height, string name, StringBuilder report)
    {
        RenderTexture rt = new RenderTexture(width, height, 24); camera.targetTexture = rt; camera.aspect = (float)width / height;
        Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)host.transform);
        foreach (TMP_Text text in host.GetComponentsInChildren<TMP_Text>()) { text.ForceMeshUpdate(); if (text.transform.parent.name == "Header") Check(!text.isTextOverflowing, "Header overflow: " + text.name); }
        camera.Render(); RenderTexture previous = RenderTexture.active; RenderTexture.active = rt;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false); texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply();
        File.WriteAllBytes(Output + "/" + name + ".png", texture.EncodeToPNG()); RenderTexture.active = previous; camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(texture); UnityEngine.Object.DestroyImmediate(rt); report.AppendLine("Rendered " + name);
    }
}
#endif
