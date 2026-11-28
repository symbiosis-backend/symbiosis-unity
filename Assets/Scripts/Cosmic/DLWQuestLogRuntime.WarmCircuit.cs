using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWQuestLogRuntime
    {
        private Button warmCircuitElectronicsCard, warmCircuitDiagnosticsCard, warmCircuitMaterialsCard;
        private bool warmCircuitReading;
        private static bool IsWarmCircuitPage(QuestPage page) => page is QuestPage.WarmCircuitElectronics or QuestPage.WarmCircuitDiagnostics or QuestPage.WarmCircuitMaterials;
        private static string WarmCircuitSkill(QuestPage page) => page == QuestPage.WarmCircuitElectronics ? "electronics" :
            page == QuestPage.WarmCircuitMaterials ? "materials" : "diagnostics";
        private static int WarmCircuitStage(QuestPage page) => DLWWarmCircuitMentorService.Stage(WarmCircuitSkill(page));
        private static string WarmText(string key) => DLWEnergyStationStaffLocalization.Text(key);

        private void CreateWarmCircuitQuestCards(RectTransform list)
        {
            warmCircuitElectronicsCard = QuestCard(list,"WarmCircuitElectronicsQuest",QuestPage.WarmCircuitElectronics,out _);
            warmCircuitDiagnosticsCard = QuestCard(list,"WarmCircuitDiagnosticsQuest",QuestPage.WarmCircuitDiagnostics,out _);
            warmCircuitMaterialsCard = QuestCard(list,"WarmCircuitMaterialsQuest",QuestPage.WarmCircuitMaterials,out _);
        }

        internal void OpenWarmCircuitQuest(string skill)
        {
            var page = skill == "electronics" ? QuestPage.WarmCircuitElectronics :
                skill == "materials" ? QuestPage.WarmCircuitMaterials : QuestPage.WarmCircuitDiagnostics;
            OpenWindow();SelectTab(WarmCircuitStage(page)==4);SelectQuest(page);
        }

        private void RefreshWarmCircuitJournal()
        {
            if(warmCircuitReading||cancellationInFlight)return;
            warmCircuitReading=true;
            StartCoroutine(DLWWarmCircuitMentorService.Status("electronics",response=>
            {
                if(this==null)return;
                warmCircuitReading=false;
                UpdateQuestCards();
                if(IsWarmCircuitPage(selectedPage))RenderSelectedQuest();
            }));
        }

        private void UpdateWarmCircuitQuestCards()
        {
            Set(warmCircuitElectronicsCard,QuestPage.WarmCircuitElectronics);
            Set(warmCircuitDiagnosticsCard,QuestPage.WarmCircuitDiagnostics);
            Set(warmCircuitMaterialsCard,QuestPage.WarmCircuitMaterials);
            void Set(Button card,QuestPage page)
            {
                if(card==null)return;
                card.GetComponentInChildren<TMP_Text>(true).text=WarmText(WarmCircuitSkill(page)+".quest_title")+"\n"+
                    WarmText(WarmCircuitStage(page)==4?"unlocked":WarmCircuitStage(page)==3?"reward_ready":"quest_accepted");
            }
        }

        private void RenderWarmCircuitQuest(QuestPage page)
        {
            string skill=WarmCircuitSkill(page);int stage=WarmCircuitStage(page);
            questTitle.text=WarmText(skill+".quest_title");
            questState.text=WarmText(stage==4?"unlocked":stage==3?"reward_ready":"quest_accepted");
            questState.color=stage==4?Green:stage==3?Gold:Cyan;
            description.text=WarmText(skill+".quest_description");
            checklist.text=WarmText(stage==4?"unlocked":stage==3?"reward_ready":"quest_accepted");
            objectiveTitle.text=GameLocalization.Text(stage==4?"dlw.journal.citizen.result":"dlw.journal.citizen.objective");
            objective.text=WarmText(stage==4?"reward":skill+".objective");
            notice.text="";
        }
    }
}
