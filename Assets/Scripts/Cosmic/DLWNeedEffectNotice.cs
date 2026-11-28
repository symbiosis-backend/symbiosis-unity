using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    // Informational refusal affects only explicit optional-talk buttons, never quest/work callbacks.
    internal sealed class DLWNeedEffectNotice : MonoBehaviour
    {
        private string character,session;
        internal static bool TryRefuseOptionalTalk(Transform owner)
        {
            if(!DLWPlayerStatusService.IsCurrentContext || DLWPlayerStatusService.FindEffect("severe_odor")==null)return false;
            Show(owner,GameLocalization.Text("dlw.active_effects.conversation_refused"));return true;
        }
        internal static void Show(Transform owner,string message)
        {
            var canvas=owner==null?null:owner.GetComponentInParent<Canvas>();
            var root=canvas==null?null:canvas.rootCanvas.transform as RectTransform;if(root==null)return;
            var page=DLWObjectWindowUi.Frame(root,"NeedEffectNotice",GameLocalization.Text("dlw.roster.needs"),null,copper:owner.gameObject.scene.name=="DLW_ShadowsQuarter");
            DLWMarketUi.SetAnchors(page,Vector2.zero,Vector2.one);page.offsetMin=page.offsetMax=Vector2.zero;
            var layer=page.gameObject.AddComponent<Canvas>();layer.overrideSorting=true;layer.sortingOrder=32766;page.gameObject.AddComponent<GraphicRaycaster>();
            var text=DLWObjectWindowUi.Label(page,"Message",message,40,new Vector2(.12f,.30f),new Vector2(.88f,.76f));
            DLWCharacterSelectionMenuSkin.ApplyFont(text);text.enableAutoSizing=false;text.fontSize=40;text.alignment=TextAlignmentOptions.Center;text.textWrappingMode=TextWrappingModes.Normal;text.raycastTarget=false;
            var button=DLWObjectWindowUi.Button(page,"Understood",GameLocalization.Text("dlw.active_effects.understood"),()=>Destroy(page.gameObject),new Vector2(.34f,.12f),new Vector2(.66f,.24f));
            DLWStationClickSound.Bind(button);if(button.GetComponentInChildren<TMP_Text>() is TMP_Text caption){DLWCharacterSelectionMenuSkin.ApplyFont(caption);caption.alignment=TextAlignmentOptions.Center;caption.fontSize=36;caption.enableAutoSizing=false;}
            var state=page.gameObject.AddComponent<DLWNeedEffectNotice>();state.character=DLWOnlineCharacterRosterService.ActiveCharacterId;state.session=ProfileService.GetCurrentSessionToken();
        }
        private void Update(){if(character!=DLWOnlineCharacterRosterService.ActiveCharacterId || session!=ProfileService.GetCurrentSessionToken())Destroy(gameObject);}
    }
}
