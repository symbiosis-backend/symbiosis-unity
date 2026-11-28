using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    [Serializable] internal sealed class DLWArcadeUpgradeCostDto
    {
        public int copies;
        public long priceSolars;
    }

    [Serializable] internal sealed class DLWArcadeWeaponProgressDto
    {
        public string id, classId, rarity;
        public int index, level, copies, damageBonusPercent;
        public bool owned;
        public DLWArcadeUpgradeCostDto nextUpgrade;
    }

    [Serializable] internal sealed class DLWArcadeCrateOddsDto
    {
        public int commonPercent, rarePercent, epicPercent, legendaryPercent;
    }

    [Serializable] internal sealed class DLWArcadeCrateDto
    {
        public string id, guarantee;
        public long priceSolars;
        public int cards;
        public DLWArcadeCrateOddsDto odds;
    }

    [Serializable] internal sealed class DLWArcadeArmoryStateDto
    {
        public string arcadeId;
        public int catalogVersion, permanentDamagePercentPerLevel, victoryRewardSolars;
        public long revision;
        public DLWOnlineImperialWalletSnapshot wallet;
        public string[] loadout;
        public DLWArcadeWeaponProgressDto[] weapons;
        public DLWArcadeCrateDto[] crates;
    }

    [Serializable] internal sealed class DLWArcadeDropDto
    {
        public string weaponId, rarity;
        public int copies;
    }

    [Serializable] internal sealed class DLWArcadeMutationDetailsDto
    {
        public string crateId, weaponId;
        public string[] loadout;
        public int fromLevel, level, spentCopies;
        public long spentSolars;
        public DLWArcadeDropDto[] drops;
    }

    [Serializable] internal sealed class DLWArcadeArmoryResponse
    {
        public bool success, authoritative, replayed;
        public string error, operation, transactionId;
        public DLWArcadeMutationDetailsDto details;
        public DLWArcadeArmoryStateDto state;
    }

    [Serializable] internal sealed class DLWArcadeBattleProgressDto
    {
        public string weaponId;
        public int level, damageBonusPercent;
    }

    [Serializable] internal sealed class DLWArcadeBattleResponse
    {
        public bool success, authoritative, replayed, rewardGranted;
        public string error, arcadeId, sessionId, characterId, status, verificationStatus;
        public int rewardSolars, catalogVersion;
        public long armoryRevision;
        public string[] loadout;
        public DLWArcadeBattleProgressDto[] progression;
    }

    /// <summary>
    /// Thin transport for the server-authoritative Last Light armory. Callers own coroutine lifetime.
    /// A missing endpoint is remembered for the process lifetime so an old backend is silent and fail-closed.
    /// </summary>
    internal static class DLWLastLightArcadeArmoryService
    {
        private const string ArmoryRoot = "/dynasty/world/arcade/armory/";
        private const string BattleRoot = "/dynasty/world/arcade/battle/";
        internal static bool EndpointUnavailable { get; private set; }

        [Serializable] private class TokenRequest { public string token; }
        [Serializable] private sealed class LoadoutRequest : TokenRequest
        {
            public string transactionId;
            public long expectedRevision;
            public string[] loadout;
        }
        [Serializable] private sealed class CrateRequest : TokenRequest
        {
            public string transactionId, crateId;
        }
        [Serializable] private sealed class UpgradeRequest : TokenRequest
        {
            public string transactionId, weaponId;
            public long expectedRevision;
        }
        [Serializable] private sealed class BattleRequest : TokenRequest
        {
            public string sessionId, connectionId;
        }

        internal static IEnumerator Load(Action<long, DLWArcadeArmoryResponse> completed)
        {
            var body = new TokenRequest { token = ProfileService.GetCurrentSessionToken() };
            yield return Send(ArmoryRoot + "state", body, completed);
        }

        internal static IEnumerator SaveLoadout(long expectedRevision, string[] loadout, string transactionId,
            Action<long, DLWArcadeArmoryResponse> completed)
        {
            var body = new LoadoutRequest { token = ProfileService.GetCurrentSessionToken(),
                transactionId = transactionId, expectedRevision = expectedRevision, loadout = loadout };
            yield return Send(ArmoryRoot + "loadout/save", body, completed);
        }

        internal static IEnumerator OpenCrate(string crateId, string transactionId,
            Action<long, DLWArcadeArmoryResponse> completed)
        {
            var body = new CrateRequest { token = ProfileService.GetCurrentSessionToken(),
                transactionId = transactionId, crateId = crateId };
            yield return Send(ArmoryRoot + "crate/open", body, completed);
        }

        internal static IEnumerator UpgradeWeapon(string weaponId, long expectedRevision, string transactionId,
            Action<long, DLWArcadeArmoryResponse> completed)
        {
            var body = new UpgradeRequest { token = ProfileService.GetCurrentSessionToken(),
                transactionId = transactionId, weaponId = weaponId, expectedRevision = expectedRevision };
            yield return Send(ArmoryRoot + "weapon/upgrade", body, completed);
        }

        internal static IEnumerator BeginBattle(string sessionId, Action<long, DLWArcadeBattleResponse> completed)
        {
            yield return SendBattle("begin", sessionId, completed);
        }

        internal static IEnumerator EndBattle(string sessionId, Action<long, DLWArcadeBattleResponse> completed)
        {
            yield return SendBattle("end", sessionId, completed);
        }

        private static IEnumerator SendBattle(string operation, string sessionId,
            Action<long, DLWArcadeBattleResponse> completed)
        {
            if (EndpointUnavailable) { completed?.Invoke(404, null); yield break; }
            var body = new BattleRequest { token = ProfileService.GetCurrentSessionToken(), sessionId = sessionId,
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId };
            if (string.IsNullOrWhiteSpace(body.token) || string.IsNullOrWhiteSpace(body.connectionId) ||
                string.IsNullOrWhiteSpace(sessionId)) { completed?.Invoke(0, null); yield break; }
            using (var request = Build(BattleRoot + operation, body))
            {
                yield return request.SendWebRequest();
                DLWArcadeBattleResponse response = Parse<DLWArcadeBattleResponse>(request.downloadHandler.text);
                if (request.responseCode == 404) EndpointUnavailable = true;
                completed?.Invoke(request.responseCode, response);
            }
        }

        private static IEnumerator Send(string route, object body,
            Action<long, DLWArcadeArmoryResponse> completed)
        {
            if (EndpointUnavailable) { completed?.Invoke(404, null); yield break; }
            string token = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrWhiteSpace(token)) { completed?.Invoke(0, null); yield break; }
            using (var request = Build(route, body))
            {
                yield return request.SendWebRequest();
                DLWArcadeArmoryResponse response = Parse<DLWArcadeArmoryResponse>(request.downloadHandler.text);
                if (request.responseCode == 404) EndpointUnavailable = true;
                if (response != null && response.success && response.state != null)
                    DLWImperialCurrencyService.ApplyServer(response.state.wallet, false);
                completed?.Invoke(request.responseCode, response);
            }
        }

        private static UnityWebRequest Build(string route, object body)
        {
            var request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, route), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            BackendEndpoints.ApplyClientVersionHeaders(request);
            request.timeout = 10;
            return request;
        }

        private static T Parse<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonUtility.FromJson<T>(json); }
            catch (ArgumentException) { return null; }
        }
    }
}
