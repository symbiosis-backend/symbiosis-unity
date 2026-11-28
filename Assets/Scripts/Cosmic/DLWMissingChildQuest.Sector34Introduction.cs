using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private RectTransform sector34IntroductionWindow;
        private bool sector34IntroductionSaving;
        internal static string Sector34Text(string key)
        {
            string playerId=ProfileService.I?.Current?.PublicPlayerId;
            bool maleGuide=PlayerPrefs.GetInt("DynastyLegacy.Guide."+playerId,1)!=2;
            return DLWSector34IntroLocalization.Text(key,maleGuide);
        }
        private static void EnsureSector34IntroVersion()
        {
            string key=SaveKey;if(key==null || PlayerPrefs.GetInt(key+".slums.introVersion",0)>=2)return;
            int old=PlayerPrefs.GetInt(key+".slums",0);
            if(old>=6)PlayerPrefs.SetInt(key+".slums",old+2);
            PlayerPrefs.SetInt(key+".slums.introVersion",2);PlayerPrefs.Save();
        }
        internal static bool Sector34IntroductionAt(string station,string npcId)
        {
            int progress=SlumsProgress;var steps=LoadSlumsStory()?.steps;
            return !FirstStepPending && steps!=null && progress>=0 && progress<FamilyStart &&
                steps[progress].station==station && steps[progress].npcId==npcId;
        }
        internal static void BindSector34IntroductionTab(DLWSlumsDialogueStandard standard, string station,
            string npcId, Func<bool> contactSelected = null)
        {
            if (standard == null || string.IsNullOrEmpty(npcId)) return;
            standard.SetIntroductionQuest(Sector34Text("title"),
                () => (contactSelected == null || contactSelected()) && Sector34IntroductionAt(station, npcId),
                () => { TryOpenSector34Introduction(station, npcId); });
        }
        internal static bool TryOpenSector34Introduction(string station,string npcId)
        {
            if(!Sector34IntroductionAt(station,npcId))return false;
            if(npcId=="lina-voss" && !QuietDrainTalkable("lina"))return false;
            foreach(var runtime in UnityEngine.Object.FindObjectsByType<DLWMissingChildQuest>(FindObjectsSortMode.None))
            {
                if(!runtime.slums || runtime.ui==null || runtime.gameObject.scene.name!="DLW_ShadowsQuarter")continue;
                if(!runtime.AtSector34IntroductionStation())continue;
                runtime.OpenSector34Introduction();return true;
            }
            return false;
        }
        private bool AtSector34IntroductionStation()
        {
            int stage=SlumsProgress;var steps=LoadSlumsStory()?.steps;
            if(steps==null || stage<0 || stage>=FamilyStart || capsule==null)return false;
            var target=FindStoryTarget(steps[stage].station);
            return target!=null && target.TryGetComponent<DLWStationEntryRuntime>(out var dock) && dock.IsDockedFor(capsule);
        }
        private static string Sector34NpcName(Step step)=>step.npcId switch
        {
            "rada-kel"=>GameLocalization.Text("dlw.slums.ui.rada"),
            "sem-kel"=>GameLocalization.Text("dlw.slums.ui.sem"),
            "asya-kel"=>GameLocalization.Text("dlw.slums.ui.asya"),
            "oren-valt"=>DLWEnergyStationStaffLocalization.Text("oren.name"),
            "lina-voss"=>QuietDrainName("lina"),
            "kerem-var"=>GameLocalization.Text("dlw.slums.beacon.trader"),
            "illar-vek"=>GameLocalization.Text("dlw.lastlight.name"),
            _=>step.name
        };
        private void CloseSector34Introduction()
        {
            if(sector34IntroductionSaving || sector34IntroductionWindow==null)return;
            sector34IntroductionWindow.gameObject.SetActive(false);Destroy(sector34IntroductionWindow.gameObject);sector34IntroductionWindow=null;
        }
        private IEnumerator CommitSector34Introduction(int stage,Button finish)
        {
            if(sector34IntroductionSaving || !AtSector34IntroductionStation())yield break;
            sector34IntroductionSaving=true;
            yield return SaveRadaStep(stage,()=>
            {
                sector34IntroductionSaving=false;
                if(SlumsProgress!=stage)return;
                if(stage==0)PlayerPrefs.DeleteKey(SaveKey+".slums.introAbandoned");
                PlayerPrefs.SetInt(SaveKey+".slums",stage+1);PlayerPrefs.Save();PlayQuestSound();
                CloseSector34Introduction();
                if(stage==7)ShowSlumsIntroCompleted();
                else if(slumsContactWindow!=null && slumsStationStep?.station=="SlumsHive01")ShowSlumsJobs();
            },finish);
            sector34IntroductionSaving=false;
        }
        private void OpenSector34Introduction(bool overview=false)
        {
            if(sector34IntroductionWindow!=null)
            {
                sector34IntroductionWindow.gameObject.SetActive(true);
                sector34IntroductionWindow.SetAsLastSibling();return;
            }
            int stage=SlumsProgress;var step=LoadSlumsStory().steps[stage];
            if(!overview && !AtSector34IntroductionStation())overview=true;
            var panel=DLWObjectWindowUi.Frame(ui,"Sector34Introduction",Sector34Text("title"),CloseSector34Introduction);
            sector34IntroductionWindow=panel;DLWMarketUi.SetAnchors(panel,Vector2.zero,Vector2.one);
            // Separate quest details must render and receive clicks above the station's canvases.
            var overlay=panel.gameObject.AddComponent<Canvas>();
            overlay.overrideSorting=true;overlay.sortingOrder=32760;
            panel.gameObject.AddComponent<GraphicRaycaster>();
            panel.SetAsLastSibling();
            DLWRadaMobileDialogue.StylePanel(panel.GetComponent<Image>());DLWGameplayModalGuard.HoldFlight(panel.gameObject);
            DLWStationNpcDialogueTemplate.ApplyHeader(panel);
            var title=panel.Find("Title")?.GetComponent<TMP_Text>();
            if(title!=null){title.fontSize=48;title.enableAutoSizing=false;}
            panel.Find("DialogueHeaderRail")?.gameObject.SetActive(false);
            if(panel.Find("CloseBounds") is RectTransform closeBounds)
            {
                DLWMarketUi.SetAnchors(closeBounds,new Vector2(.907f,.885f),new Vector2(.971f,.975f));
                var close=closeBounds.GetComponentInChildren<Button>(true);
                if(close!=null)
                {
                    if(close.TryGetComponent<AspectRatioFitter>(out var fit))fit.enabled=false;
                    DLWMarketUi.SetAnchors(close.image.rectTransform,Vector2.zero,Vector2.one);
                    DLWRadaMobileDialogue.StyleButton(close,true);
                }
            }
            var reading=new GameObject("ReadingArea",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            reading.transform.SetParent(panel,false);DLWRadaMobileDialogue.StylePanel(reading);
            DLWMarketUi.SetAnchors(reading.rectTransform,new Vector2(.035f,.28f),new Vector2(.965f,.85f));
            var body=DLWObjectWindowUi.Label(reading.rectTransform,"Dialogue","",58,new Vector2(.025f,.035f),new Vector2(.975f,.965f));
            body.alignment=TextAlignmentOptions.TopLeft;
            body.margin=new Vector4(12,8,12,8);
            body.enableAutoSizing=false;body.fontSize=58;body.richText=true;body.textWrappingMode=TextWrappingModes.Normal;
            body.text=overview?Sector34Text("in_progress")+"\n\n"+Sector34Text("offer")+"\n\n"+Sector34Text("objective."+stage):Sector34Text("dialogue."+stage);body.color=new Color(.94f,.90f,.81f);
            var objective=DLWObjectWindowUi.Label(panel,"NextObjective",Sector34Text("objective."+(overview?stage:Mathf.Min(stage+1,7))),42,new Vector2(.045f,.19f),new Vector2(.955f,.26f));
            objective.enableAutoSizing=false;objective.textWrappingMode=TextWrappingModes.Normal;objective.color=new Color(.94f,.90f,.81f);
            if(stage==7){objective.text=Sector34Text("reward");objective.color=new Color(1f,.78f,.43f);}
            var pageCounter=DLWObjectWindowUi.Label(panel,"PageCounter","",32,new Vector2(.04f,.855f),new Vector2(.25f,.89f));
            pageCounter.enableAutoSizing=false;pageCounter.color=new Color(.73f,.67f,.57f);
            var finish=DLWObjectWindowUi.Button(panel,"FinishIntroduction","",null,
                new Vector2(.39f,.045f),new Vector2(.955f,.165f));
            var back=DLWObjectWindowUi.Button(panel,"Back",GameLocalization.Text("dlw.slums.ui.back"),null,
                new Vector2(.045f,.045f),new Vector2(.36f,.165f));
            var paging=panel.gameObject.AddComponent<DLWSector34QuestPages>();
            paging.Configure(panel,body,finish,back,pageCounter,objective,
                GameLocalization.Text(overview?"dlw.slums.ui.back":stage==0?"dlw.slums.quest.accept":"dlw.slums.quest.finish"),()=>
                {
                    if(overview || SlumsProgress!=stage){CloseSector34Introduction();return;}
                    if(!AtSector34IntroductionStation()){CloseSector34Introduction();return;}
                    StartCoroutine(CommitSector34Introduction(stage,finish));
                },CloseSector34Introduction,overview);
            DLWRadaMobileDialogue.StyleButton(finish);DLWRadaMobileDialogue.StyleButton(back);
        }
    }
}
