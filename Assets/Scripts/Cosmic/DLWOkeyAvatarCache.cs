using System;
using System.Collections;
using System.Collections.Generic;
using MahjongGame;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    /// <summary>Small, context-pinned cache for server-authorized selected Okey profile thumbnails.</summary>
    internal sealed class DLWOkeyAvatarCache : MonoBehaviour
    {
        private const string Path = "/dynasty/world/oz-okey/tables/avatar";
        private const int MaxEntries = 16, MaxBytes = 128 * 1024, MaxSide = 256;
        private const float PositiveSeconds = 60f, NegativeSeconds = 30f;
        [Serializable] private sealed class Body { public string token, connectionId, tableId; public int seatIndex; }
        private sealed class Entry
        {
            internal Sprite sprite,fallback;
            internal Texture2D texture;
            internal RectTransform zone;
            internal string token,connection,character;
            internal float expires;
            internal bool pending,active;
        }
        private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();

        internal static DLWOkeyAvatarCache Attach(GameObject owner)
        {
            if (owner == null) return null;
            DLWOkeyAvatarCache cache = owner.GetComponent<DLWOkeyAvatarCache>();
            return cache != null ? cache : owner.AddComponent<DLWOkeyAvatarCache>();
        }

        internal Sprite Get(string tableId, int seat, string identityKey, Sprite fallback, RectTransform zone, bool active)
        {
            if (string.IsNullOrWhiteSpace(tableId) || seat < 0 || seat > 3 || string.IsNullOrWhiteSpace(identityKey)) return fallback;
            string key = tableId + ":" + seat + ":" + identityKey;
            string token=ProfileService.GetCurrentSessionToken();
            string connection=DLWOnlineWorldRuntime.CurrentConnectionId;
            string character=DLWOnlineCharacterRosterService.ActiveCharacterId;
            entries.TryGetValue(key,out Entry entry);
            if(entry!=null && (entry.token!=token || entry.connection!=connection || entry.character!=character))
            {
                Dispose(entry);entries.Remove(key);entry=null;
            }
            if(string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(connection) || string.IsNullOrWhiteSpace(character))return fallback;
            if (entry!=null)
            {
                entry.zone=zone;entry.active=active;entry.fallback=fallback;
                if (entry.pending || entry.expires > Time.unscaledTime) return entry.sprite!=null?entry.sprite:fallback;
            }
            else
            {
                if (entries.Count >= MaxEntries) EvictOldest();
                if (entries.Count >= MaxEntries) return fallback;
                entry=new Entry{token=token,connection=connection,character=character};entries[key]=entry;
            }
            entry.zone=zone;entry.active=active;entry.fallback=fallback;
            entry.pending=true;entry.expires=Time.unscaledTime+NegativeSeconds;
            StartCoroutine(Load(key, entry, new Body { token=token, connectionId=connection, tableId=tableId, seatIndex=seat }, token, connection, character));
            return entry.sprite!=null?entry.sprite:fallback;
        }

        private IEnumerator Load(string key, Entry entry, Body body, string token, string connection, string character)
        {
            byte[] json = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(body));
            using (var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, Path), "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(json); request.downloadHandler = new DownloadHandlerTexture(true);
                request.timeout=8;BackendEndpoints.ApplyClientVersionHeaders(request);
                request.SetRequestHeader("Content-Type", "application/json"); request.SetRequestHeader("Authorization", "Bearer " + token);
                yield return request.SendWebRequest();
                bool sameContext = entries.TryGetValue(key,out var current) && ReferenceEquals(current,entry) &&
                    token == ProfileService.GetCurrentSessionToken() && connection == DLWOnlineWorldRuntime.CurrentConnectionId && character == DLWOnlineCharacterRosterService.ActiveCharacterId;
                bool valid=sameContext && request.result==UnityWebRequest.Result.Success && request.responseCode==200 && request.downloadedBytes>0 && request.downloadedBytes<=MaxBytes;
                Texture2D texture=null;
                if(valid){try{texture=DownloadHandlerTexture.GetContent(request);}catch(UnityException){}}
                if (texture != null && (texture.width > MaxSide || texture.height > MaxSide || texture.width != texture.height)) { Destroy(texture); texture = null; }
                entry.pending = false;
                if(!sameContext){Dispose(entry);entry.expires=Time.unscaledTime+NegativeSeconds;yield break;}
                if (texture == null)
                {
                    bool temporary=request.result==UnityWebRequest.Result.ConnectionError || request.responseCode>=500;
                    if(!temporary)
                    {
                        Dispose(entry);
                        if(entry.zone!=null)DLWOkeyProfileAvatar.Draw(entry.zone,entry.fallback,entry.active);
                    }
                    entry.expires=Time.unscaledTime+NegativeSeconds;yield break;
                }
                // Swap only after decoding a valid replacement; keep the previous
                // portrait during a same-context refresh or temporary network error.
                Dispose(entry);
                entry.texture=texture; entry.sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100f); entry.expires=Time.unscaledTime+PositiveSeconds;
                if (entry.zone != null) DLWOkeyProfileAvatar.Draw(entry.zone, entry.sprite, entry.active);
            }
        }

        private void EvictOldest()
        {
            string chosen=null; float oldest=float.MaxValue;
            foreach (var pair in entries) if (!pair.Value.pending && pair.Value.expires < oldest) { chosen=pair.Key; oldest=pair.Value.expires; }
            if (chosen == null) return; Dispose(entries[chosen]); entries.Remove(chosen);
        }
        private static void Dispose(Entry entry)
        {
            if(entry==null)return;
            if(entry.sprite!=null)Destroy(entry.sprite);if(entry.texture!=null)Destroy(entry.texture);
            entry.sprite=null;entry.texture=null;
        }
        private void OnDestroy() { foreach(var entry in entries.Values) Dispose(entry); entries.Clear(); }
    }
}
