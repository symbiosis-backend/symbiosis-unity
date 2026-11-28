#if UNITY_EDITOR
using System;
using System.Reflection;
using MahjongGame;
using UnityEditor;
using UnityEngine;

public static class StationMapQuestLessonCheck
{
    private const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static;
    [MenuItem("Tools/Dynasty Legacy/Tutorial/Validate map-first station quest")]
    public static void ValidateAll()
    {
        ValidateOverview();
        ValidateCancellation();
        StationSelectionFlowCheck.ValidateAll();
    }
    private static void ValidateCancellation()
    {
        var assembly=typeof(GameLocalization).Assembly;
        foreach(var name in new[]{"DLWQuestNavigationLesson","DLWFirstCameraLesson"})
        {
            var type=assembly.GetType("MahjongGame.Cosmic."+name,true);
            var field=type.GetField(name=="DLWQuestNavigationLesson"?"activeLesson":"active",Flags);
            Require(field.GetValue(null)==null,"An actual lesson is active; cancellation fixture must run in an isolated Editor.");
            var go=new GameObject("CancelLessonFixture");
            try
            {
                field.SetValue(null,go.AddComponent(type));
                type.GetMethod("CancelActive",Flags).Invoke(null,null);
                Require(field.GetValue(null)==null,"Cancellation retained the active lesson.");
                Require(go==null,"Cancelled overlay was not destroyed.");
                type.GetMethod("CancelActive",Flags).Invoke(null,null);
            }
            finally{if(go!=null)UnityEngine.Object.DestroyImmediate(go);}
        }
        Debug.Log("[StationMapQuestLessonCheck] PASS: synchronous OnDisable cancellation and repeated cancellation for both lessons.");
    }
    private static void ValidateOverview()
    {
        const string preference="DynastyLegacy.OrbitalZoomLevel.V2";
        bool hadPreference=PlayerPrefs.HasKey(preference);int priorPreference=PlayerPrefs.GetInt(preference);
        string key="DynastyLegacy.Check.Overview."+Guid.NewGuid().ToString("N");
        var assembly=typeof(GameLocalization).Assembly;
        Type zoomType=assembly.GetType("MahjongGame.Cosmic.DLWOrbitalZoomController",true);
        Type lessonType=assembly.GetType("MahjongGame.Cosmic.DLWFirstCameraLesson",true);
        var world=new GameObject("WorldObjects",typeof(RectTransform));
        world.GetComponent<RectTransform>().sizeDelta=new Vector2(1600,900);
        var zoom=world.AddComponent(zoomType);
        zoomType.GetField("worldRoot",Flags).SetValue(zoom,world.GetComponent<RectTransform>());
        zoomType.GetField("level",Flags).SetValue(zoom,3);
        zoomType.GetField("currentScale",Flags).SetValue(zoom,1f);
        var fixture=new GameObject("OverviewLessonFixture");fixture.SetActive(false);
        var lesson=fixture.AddComponent(lessonType);
        lessonType.GetField("zoom",Flags).SetValue(lesson,zoom);
        lessonType.GetField("key",Flags).SetValue(lesson,key);
        Action<int,int> input=(before,after)=>lessonType.GetMethod("OnUserZoom",Flags).Invoke(lesson,new object[]{before,after});
        var changed=zoomType.GetEvent("UserZoomChanged",Flags);
        changed.GetAddMethod(true).Invoke(zoom,new object[]{input});
        try
        {
            void Step(int level)=>zoomType.GetMethod("SetLevel",Flags).Invoke(zoom,new object[]{level});
            bool Finish()=> (bool)lessonType.GetMethod("CompleteOverviewIfReady",Flags).Invoke(lesson,null);
            Step(2);Require(!Finish()&&!PlayerPrefs.HasKey(key),"Partial zoom-out completed the overview lesson.");
            Step(1);Step(0);
            Require(!Finish()&&!PlayerPrefs.HasKey(key),"Unsettled camera completed the overview lesson.");
            Step(1);zoomType.GetField("currentScale",Flags).SetValue(zoom,.42f);
            Require(!Finish(),"Zooming back in prematurely was accepted as a full overview.");
            Step(0);
            zoomType.GetField("currentScale",Flags).SetValue(zoom,zoomType.GetMethod("GetTargetScale",Flags).Invoke(zoom,null));
            Require(Finish()&&PlayerPrefs.GetInt(key)==2,"Settled full-sector overview did not finish immediately.");
            Require((int)zoomType.GetProperty("CurrentLevel",Flags).GetValue(zoom)==0,
                "Overview completion forced a redundant zoom-in before station selection.");
            Debug.Log("[StationMapQuestLessonCheck] PASS: real zoom events, settled full-sector completion, no premature proof and no mandatory zoom-in. Quest reward/server state untouched.");
        }
        finally
        {
            changed.GetRemoveMethod(true).Invoke(zoom,new object[]{input});
            if(fixture!=null)UnityEngine.Object.DestroyImmediate(fixture);
            UnityEngine.Object.DestroyImmediate(world);
            PlayerPrefs.DeleteKey(key);
            if(hadPreference)PlayerPrefs.SetInt(preference,priorPreference);else PlayerPrefs.DeleteKey(preference);
            PlayerPrefs.Save();
        }
    }
    private static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
#endif
