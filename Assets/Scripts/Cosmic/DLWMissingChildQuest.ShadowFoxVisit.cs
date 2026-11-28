using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        // Scoped to sector 34: guild/tavern NPC visits are initialized beside
        // the existing Slums conversation setup, never from local preferences.
        private static bool FoxConversationEnabled => false;
        private void InstallShadowFoxVisitClient()
        {
            DLWShadowFoxVisitRuntime.Create(world);
        }

        // Uses the existing station dialogue panel, so the Fox never gets a second
        // detached UI or a local copy of the visit schedule.
        private void ShowShadowFoxGuildConversation(string stationId, System.Action finished)
        {
            if (!DLWShadowFoxVisitRuntime.IsAtStation(stationId))
            {
                finished?.Invoke();
                return;
            }
            if(!FoxConversationEnabled){ShowLockedGuildSpeaker(slumsStationWindow,false,fox:true);return;}
            if (slumsContactWindow != null) slumsContactWindow.gameObject.SetActive(true);
            portrait.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_npc_fox_of_shadows_v4");
            portrait.preserveAspect = true;
            speakerName.text = GameLocalization.Text("dlw.lastlight.fox.name");
            speakerRole.text = GameLocalization.Text("dlw.lastlight.fox.role");
            dialogue.text = GameLocalization.Text("dlw.lastlight.fox.greeting");
            LayoutSlumsAnswers();
            NoraOption(truth, GameLocalization.Text("dlw.lastlight.fox.ask_route"), () =>
            {
                dialogue.text = GameLocalization.Text("dlw.lastlight.fox.route");
                truth.gameObject.SetActive(false);
                lie.gameObject.SetActive(false);
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), () =>
                {
                    finished?.Invoke();
                    });
                FitSlumsConversationButtons();
            });
            NoraOption(lie, GameLocalization.Text("dlw.lastlight.fox.ask_trust"), () =>
            {
                dialogue.text = GameLocalization.Text("dlw.lastlight.fox.trust");
                truth.gameObject.SetActive(false);
                lie.gameObject.SetActive(false);
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), () =>
                {
                    finished?.Invoke();
                    });
                FitSlumsConversationButtons();
            });
            NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), () =>
            {
                finished?.Invoke();
            });
            FitSlumsConversationButtons();
        }
    }

    internal sealed class DLWShadowFoxGuildContactCard : MonoBehaviour
    {
        private string stationId;
        private Button card;
        private System.Action open;
        private System.Action departed;
        private bool dialogueOpen;

        internal void Configure(string station, Button source, System.Action openDialogue, System.Action departedDialogue)
        {
            stationId = station;
            card = source;
            open = openDialogue;
            departed = departedDialogue;
            card.onClick.RemoveAllListeners();
            card.onClick.AddListener(Open);
            DLWStationClickSound.Bind(card);
            Refresh();
        }

        internal void Open()
        {
            if (!DLWShadowFoxVisitRuntime.IsAtStation(stationId)) return;
            dialogueOpen = true;
            open?.Invoke();
        }

        internal void DialogueClosed() => dialogueOpen = false;

        private void Update() => Refresh();

        private void Refresh()
        {
            bool present = DLWShadowFoxVisitRuntime.IsAtStation(stationId);
            if (card != null && card.gameObject.activeSelf != present) card.gameObject.SetActive(present);
            if (!present && dialogueOpen)
            {
                dialogueOpen = false;
                departed?.Invoke();
            }
        }
    }
}
