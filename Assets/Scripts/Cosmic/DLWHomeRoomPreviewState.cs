using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    // Grayscale belongs only to the room art. Titles, buttons and caution tape keep their colors.
    internal sealed class DLWHomeRoomPreviewState : MonoBehaviour
    {
        private string room;
        private Image picture;
        private Material original,grayscale;
        private bool initialized,wasLocked;
        internal void Configure(Image image,string roomId)
        {
            room=roomId;picture=image;original=image.material;
            var shader=global::DownloadedResources.Load<Shader>("DynastyLegacy/UI/RoomPreviewGrayscale");
            if(shader!=null)grayscale=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            Update();
        }
        private void Update()
        {
            if(picture==null)return;
            bool locked=DLWMissingChildQuest.NewHomeGiftActive && !DLWMissingChildQuest.HomeRoomRestored(room);
            if(initialized && wasLocked==locked)return;
            initialized=true;wasLocked=locked;
            picture.material=locked && grayscale!=null?grayscale:original;
        }
        private void OnDestroy(){if(grayscale!=null)Destroy(grayscale);}
    }
}
