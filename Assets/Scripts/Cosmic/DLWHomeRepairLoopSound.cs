using UnityEngine;
namespace MahjongGame.Cosmic
{
    internal sealed class DLWHomeRepairLoopSound : MonoBehaviour
    {
        private AudioSource source;private bool paused;
        private void Update()=>Refresh();
        private void Refresh()
        {
            bool running=DLWMissingChildQuest.HomeRoomRepairRemaining("bedroom")>0 ||
                DLWMissingChildQuest.HomeRoomRepairRemaining("hygiene_room")>0 ||
                DLWMissingChildQuest.HomeRoomRepairRemaining("personal_storage")>0;
            bool audible=running && !paused && isActiveAndEnabled && (AppSettings.I==null || AppSettings.I.SoundEnabled);
            if(!audible){if(source!=null && source.isPlaying)source.Stop();return;}
            if(source==null)
            {
                source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;
                source.spatialBlend=0f;source.volume=.45f;
                source.clip=global::DownloadedResources.Load<AudioClip>("DynastyLegacy/Audio/FieldRepairWork10s");
            }
            if(source.clip!=null && !source.isPlaying)source.Play();
        }
        private void OnDisable(){if(source!=null)source.Stop();}
        private void OnApplicationPause(bool value){paused=value;Refresh();}
    }
}
