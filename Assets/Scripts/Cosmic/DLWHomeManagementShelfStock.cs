using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    // Original box artwork is revealed bottom-to-top over empty shelf bays.
    internal sealed class DLWHomeManagementShelfStock : MonoBehaviour
    {
        private readonly RawImage[] boxes=new RawImage[6];private readonly RawImage[] boxSides=new RawImage[3];
        internal void Configure(Sprite original)
        {
            var empty = DLWHomeContentSprites.Load("DynastyLegacy/UI/dlw_home_management_empty_shelf_v1");
            if(empty==null || original==null)return;
            // The upper box also protrudes behind the left front upright.
            // Clear that visible side separately without painting over the upright.
            Patch("EmptyUpperBaySide",empty,1239,333,24,67);
            Patch("EmptyMiddleBaySide",empty,1239,435,24,40);
            Patch("EmptyLowerBaySide",empty,1239,535,24,85);
            Patch("EmptyUpperBay",empty,1284,333,166,87);
            Patch("EmptyMiddleBay",empty,1284,435,166,84);
            Patch("EmptyLowerBay",empty,1284,535,166,85);
            boxes[0]=Patch("StoredScrapBox1",original,1284,535,63,85);
            boxes[1]=Patch("StoredScrapBox2",original,1347,535,103,85);
            boxes[2]=Patch("StoredScrapBox3",original,1284,435,63,84);
            boxes[3]=Patch("StoredScrapBox4",original,1347,435,103,84);
            boxes[4]=Patch("StoredScrapBox5",original,1284,333,63,87);
            boxes[5]=Patch("StoredScrapBox6",original,1347,333,103,87);
            boxSides[0]=Patch("StoredScrapBox1Side",original,1239,535,24,85);
            boxSides[1]=Patch("StoredScrapBox3Side",original,1239,435,24,40);
            boxSides[2]=Patch("StoredScrapBox5Side",original,1239,333,24,67);
            Refresh();
        }
        private RawImage Patch(string name,Sprite sprite,float x,float y,float width,float height)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(transform,false);image.texture=sprite.texture;image.raycastTarget=false;
            DLWMarketUi.SetAnchors(image.rectTransform,new Vector2(x/1600f,1f-(y+height)/900f),new Vector2((x+width)/1600f,1f-y/900f));
            // Sprite rect keeps this valid for both imported full images and packed sprites.
            Rect r=sprite.textureRect;
            image.uvRect=new Rect((r.x+x/1600f*r.width)/sprite.texture.width,
                (r.y+(1f-(y+height)/900f)*r.height)/sprite.texture.height,
                width/1600f*r.width/sprite.texture.width,height/900f*r.height/sprite.texture.height);
            return image;
        }
        private void Update()=>Refresh();
        private void Refresh()
        {
            int stock=DLWMissingChildQuest.HomeShelfVisualStock;
            int count=Mathf.Clamp((stock+99)/100,0,boxes.Length);
            for(int i=0;i<boxes.Length;i++)if(boxes[i]!=null)boxes[i].gameObject.SetActive(i<count);
            for(int i=0;i<boxSides.Length;i++)if(boxSides[i]!=null)boxSides[i].gameObject.SetActive(count>=i*2+1);
        }
    }
}
