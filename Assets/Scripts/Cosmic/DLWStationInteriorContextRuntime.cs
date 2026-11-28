using System;
using System.Collections;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;
namespace MahjongGame.Cosmic
{
    // Acknowledged station entry lease. A window being visible never creates this context.
    internal sealed class DLWStationInteriorContextRuntime : MonoBehaviour
    {
        [Serializable] private sealed class Request { public string action,characterId,connectionId,stationId,locationId="34",entryId; }
        [Serializable] private sealed class Response { public bool success;public string entryId; }
        private sealed class Lease { internal Request request;internal string token;internal Func<bool> docked;internal bool acknowledged; }
        private static DLWStationInteriorContextRuntime instance;
        private Lease active;
        internal static void Enter(string stationId,Func<bool> stillDocked)
        {
            string location=DLWOnlineWorldRuntime.CurrentLocationId;
            if(!(location=="34" && (stationId=="SlumsHive01" || stationId=="SlumsHive02" || stationId=="SlumsHive03")) && !(location=="12" && stationId=="ResidentialHiveDormitory"))return;
            if(instance==null){var host=new GameObject("StationInteriorContext");DontDestroyOnLoad(host);instance=host.AddComponent<DLWStationInteriorContextRuntime>();}
            instance.StopLease();
            var lease=new Lease{token=ProfileService.GetCurrentSessionToken(),docked=stillDocked,request=new Request{action="enter",characterId=DLWOnlineCharacterRosterService.ActiveCharacterId,connectionId=DLWOnlineWorldRuntime.CurrentConnectionId,stationId=stationId,locationId=location,entryId=Guid.NewGuid().ToString("N")}};
            instance.active=lease;instance.StartCoroutine(instance.Maintain(lease));
        }
        internal static void Leave(string stationId)
        {
            if(instance!=null && instance.active?.request.stationId==stationId)instance.StopLease();
        }
        private bool Valid(Lease lease)=>active==lease && lease.docked!=null && lease.docked() && lease.request.characterId==DLWOnlineCharacterRosterService.ActiveCharacterId && lease.token==ProfileService.GetCurrentSessionToken() && lease.request.connectionId==DLWOnlineWorldRuntime.CurrentConnectionId && DLWOnlineWorldRuntime.CurrentLocationId==lease.request.locationId;
        private void StopLease()
        {
            var previous=active;active=null;if(previous==null)return;
            var request=Copy(previous.request,"leave");StartCoroutine(Send(request,previous.token,null));
        }
        private IEnumerator Maintain(Lease lease)
        {
            while(Valid(lease))
            {
                bool success=false;var request=Copy(lease.request,lease.acknowledged?"renew":"enter");
                yield return Send(request,lease.token,result=>success=result?.success==true && result.entryId==lease.request.entryId);
                if(!Valid(lease))break;lease.acknowledged=success;
                float end=Time.unscaledTime+(success?10f:3f);
                while(Valid(lease) && Time.unscaledTime<end)yield return null;
            }
            if(active==lease)
            {
                bool reconnect=lease.docked!=null && lease.docked() && lease.request.characterId==DLWOnlineCharacterRosterService.ActiveCharacterId && lease.token==ProfileService.GetCurrentSessionToken() && DLWOnlineWorldRuntime.CurrentLocationId==lease.request.locationId && !string.IsNullOrEmpty(DLWOnlineWorldRuntime.CurrentConnectionId) && lease.request.connectionId!=DLWOnlineWorldRuntime.CurrentConnectionId;
                StopLease();if(reconnect)Enter(lease.request.stationId,lease.docked);
            }
        }
        private static Request Copy(Request source,string action)=>new Request{action=action,characterId=source.characterId,connectionId=source.connectionId,stationId=source.stationId,locationId=source.locationId,entryId=source.entryId};
        private static IEnumerator Send(Request payload,string token,Action<Response> completed)
        {
            if(string.IsNullOrEmpty(token) || string.IsNullOrEmpty(payload.connectionId))yield break;
            using var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/characters/interior-context"),"POST");
            request.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));request.downloadHandler=new DownloadHandlerBuffer();request.SetRequestHeader("Content-Type","application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);ProfileService.ApplySessionAuthorization(request,token);request.timeout=8;
            yield return request.SendWebRequest();Response response=null;
            if(!BackendEndpoints.RequestFailed(request))try{response=JsonUtility.FromJson<Response>(request.downloadHandler.text);}catch(ArgumentException){}
            completed?.Invoke(response);
        }
        private void OnDestroy(){if(instance==this)instance=null;active=null;}
    }
}
