using System;
using System.Collections;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOnlineWorldRuntime
    {
        private bool developerTeleportInFlight;
        internal static bool DeveloperTeleportPending => I != null && I.developerTeleportInFlight;
        [Serializable] private sealed class DeveloperTeleportPayload
        { public string token, characterId, locationId; public float x,y,facing; }
        [Serializable] private sealed class DeveloperTeleportResponse
        { public bool success; public string characterId,locationId,sceneName; public float x,y,facing; public long clientSequence; }

        internal static bool TryDeveloperTeleport(Vector2 destination)
        {
            var world=I;
            if(!CanUseServerWorld || world.developerTeleportInFlight || world.contractObserverMode ||
                world.contractReentryRestoreInFlight || world.localCapsule==null ||
                ProfileService.I==null || !ProfileService.I.HasVerifiedOzkullarDeveloperSession)return false;
            world.developerTeleportInFlight=true;
            DLWGlobalNavigationService.Cancel("Телепортация разработчика…");
            world.localCapsule.HoldPosition();
            world.StartCoroutine(world.SendDeveloperTeleport(destination));
            return true;
        }

        private IEnumerator SendDeveloperTeleport(Vector2 destination)
        {
            string session=ProfileService.GetCurrentSessionToken(), character=DLWOnlineCharacterRosterService.ActiveCharacterId;
            string location=locationId;
            try
            {
                // Finish the old heartbeat before changing authoritative position.
                while(requestInFlight) yield return null;
                if(session!=ProfileService.GetCurrentSessionToken() || character!=DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    location!=locationId || contractObserverMode || localCapsule==null || localCapsule.IsMovementLocked ||
                    localCapsule.StationEntryTraversal!=null)yield break;
                var payload=new DeveloperTeleportPayload {token=session,characterId=character,locationId=location,
                    x=destination.x,y=destination.y,facing=localCapsule.CurrentFacing};
                using UnityWebRequest request=CreateJsonRequest("/dynasty/world/developer/teleport",JsonUtility.ToJson(payload));
                yield return request.SendWebRequest();
                if(session!=ProfileService.GetCurrentSessionToken() || character!=DLWOnlineCharacterRosterService.ActiveCharacterId || location!=locationId)yield break;
                DeveloperTeleportResponse response=null;
                try {response=JsonUtility.FromJson<DeveloperTeleportResponse>(request.downloadHandler.text);} catch(ArgumentException) { }
                if(!BackendEndpoints.RequestFailed(request) && response!=null && response.success &&
                    response.characterId==character && response.locationId==location &&
                    !float.IsNaN(response.x) && !float.IsInfinity(response.x) && !float.IsNaN(response.y) && !float.IsInfinity(response.y))
                {
                    sequence=Math.Max(sequence,response.clientSequence);
                    localCapsule.ApplyServerPositionCorrection(new Vector2(response.x,response.y),true);
                    localCapsule.HoldPosition();
                    DLWGlobalNavigationService.Cancel("Телепортация выполнена.");
                }
                else DLWGlobalNavigationService.Cancel("Телепортация недоступна. Проверьте связь и состояние персонажа.");
            }
            finally {developerTeleportInFlight=false; nextHeartbeatAt=0f;}
        }
    }
}
