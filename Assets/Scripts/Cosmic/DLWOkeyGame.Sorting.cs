using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOkeyGame
    {
        private GameObject sortChoices;
        private DLWOkeyRackSortMode? rackSortMode;
        private bool SortChoicesOpen=>sortChoices!=null;
        private void ShowSortChoices()
        {
            if(GestureLocked)return;
            CancelInteractions();
            var shade=Panel(safe,"SortChoices",new Color(0,0,0,.55f),Vector2.zero,Vector2.one);sortChoices=shade.gameObject;
            var dismiss=shade.gameObject.AddComponent<Button>();dismiss.targetGraphic=shade;dismiss.onClick.AddListener(CloseSortChoices);
            var card=Panel(shade.transform,"Choices",Color.white,new Vector2(.15f,.14f),new Vector2(.85f,.40f));MenuArt(card,"card");
            var consume=card.gameObject.AddComponent<Button>();consume.targetGraphic=card;consume.transition=UnityEngine.UI.Selectable.Transition.None;
            Label(card.transform,"Title",T("sort_choose"),28,new Vector2(.04f,.78f),new Vector2(.84f,.97f)).color=Gold;
            Button(card.transform,"Close","×",CloseSortChoices,new Vector2(.90f,.71f),new Vector2(.98f,.99f));
            SortChoice(card.transform,DLWOkeyRackSortMode.Colors,T("sort"),.03f,.32f,new[]{0,1,13});
            SortChoice(card.transform,DLWOkeyRackSortMode.Melds,T("sort_melds"),.355f,.645f,new[]{4,5,6});
            SortChoice(card.transform,DLWOkeyRackSortMode.Pairs,T("sort_pairs"),.68f,.97f,new[]{20,20});
        }
        private void SortChoice(Transform parent,DLWOkeyRackSortMode mode,string caption,float left,float right,int[] samples)
        {
            var button=Button(parent,mode.ToString(),caption,()=>ApplyRackSort(mode),new Vector2(left,.08f),new Vector2(right,.70f),rackSortMode==mode);
            var label=button.GetComponentInChildren<TMP_Text>();Place(label.rectTransform,new Vector2(.04f,.035f),new Vector2(.96f,.28f));label.fontSizeMax=24;
            for(int i=0;i<samples.Length;i++)
            {
                float x=samples.Length==2 ? .26f+i*.26f : .15f+i*.245f;
                Face(button.transform,samples[i],new Vector2(x,.34f),new Vector2(x+.21f,.92f)).raycastTarget=false;
            }
        }
        private void CloseSortChoices()
        {
            if(sortChoices==null)return;
            sortChoices.SetActive(false);Destroy(sortChoices);sortChoices=null;botAt=Time.unscaledTime+.85f;
        }
        private void ApplyRackSort(DLWOkeyRackSortMode mode)
        {
            CloseSortChoices();if(GestureLocked)return;
            SyncRack();
            int[] plan=DLWOkeyRackSorter.Arrange(MyHand,WildColor,WildNumber,mode);
            if(!rackLayout.ApplyLayout(plan)){DLWOkeyAudio.Play(gameObject,"error",.25f);return;}
            rackSortMode=mode;layoutReady=true;selected=-1;selectedTiles.Clear();interactionMessage=null;
            DLWOkeyAudio.Play(gameObject,"tile_place",.35f);RenderRound();
        }
    }
}
