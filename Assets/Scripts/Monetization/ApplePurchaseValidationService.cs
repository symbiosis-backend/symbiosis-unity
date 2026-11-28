using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Monetization
{
    // StoreKit orders stay pending until the authenticated backend verifies Apple's JWS.
    // Neither a StoreKit callback nor a locally decoded receipt grants an entitlement.
    internal static class ApplePurchaseValidationService
    {
        [Serializable]
        internal sealed class PurchaseContext
        {
            public bool success, productionReady, sandboxQaEnabled;
            public string appAccountToken, error;
            [NonSerialized] internal string SessionToken;
        }

        [Serializable]
        private sealed class VerifyRequest
        {
            public string token, productId, signedTransactionInfo, appAccountToken;
        }

        [Serializable]
        internal sealed class VerifyResponse
        {
            public bool success, duplicate, granted;
            public string status, productId, grantType, noAdsUntil, error;
            public int grantAmount, amethystBalance;
            [NonSerialized] internal bool AppliedToCurrentSession;
        }

        internal static IEnumerator GetContext(Action<PurchaseContext> onSuccess, Action<string> onFailure)
        {
#if UNITY_IOS && !UNITY_EDITOR
            string session = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrWhiteSpace(session))
            {
                onFailure?.Invoke("shop.purchase_auth_required");
                yield break;
            }
            using UnityWebRequest request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, "/iap/apple/context"));
            request.timeout = 30;
            ProfileService.ApplySessionAuthorization(request, session);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            yield return request.SendWebRequest();
            PurchaseContext context = Parse<PurchaseContext>(request.downloadHandler?.text);
            if (!IsCurrentSession(session))
            {
                onFailure?.Invoke("shop.purchase_auth_required");
                yield break;
            }
            if (request.result != UnityWebRequest.Result.Success || context == null || !context.success ||
                (!context.productionReady && !context.sandboxQaEnabled) ||
                !Guid.TryParse(context.appAccountToken, out Guid accountToken) || accountToken == Guid.Empty)
            {
                onFailure?.Invoke(Error(context?.error, "shop.purchase_not_ready"));
                yield break;
            }
            context.SessionToken = session;
            onSuccess?.Invoke(context);
#else
            onFailure?.Invoke("shop.purchase_not_ready");
            yield break;
#endif
        }

        internal static IEnumerator Verify(string productId, string signedTransactionInfo, string appAccountToken,
            Action<VerifyResponse> onSuccess, Action<string> onFailure)
        {
#if UNITY_IOS && !UNITY_EDITOR
            string session = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrWhiteSpace(session))
            {
                onFailure?.Invoke("shop.purchase_auth_required");
                yield break;
            }
            if (string.IsNullOrWhiteSpace(productId) || string.IsNullOrWhiteSpace(signedTransactionInfo) ||
                !Guid.TryParse(appAccountToken, out Guid accountToken) || accountToken == Guid.Empty)
            {
                onFailure?.Invoke("shop.purchase_verification_failed");
                yield break;
            }
            var payload = new VerifyRequest
            {
                token = session, productId = productId,
                signedTransactionInfo = signedTransactionInfo, appAccountToken = appAccountToken
            };
            using UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, "/iap/apple/verify"),
                UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload))),
                downloadHandler = new DownloadHandlerBuffer(), timeout = 30
            };
            request.SetRequestHeader("Content-Type", "application/json");
            ProfileService.ApplySessionAuthorization(request, session);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            yield return request.SendWebRequest();
            string json = request.downloadHandler?.text;
            VerifyResponse response = Parse<VerifyResponse>(json);
            if (request.result != UnityWebRequest.Result.Success || !IsVerifiedResponse(response, productId, json))
            {
                onFailure?.Invoke(Error(response?.error, "shop.purchase_verification_failed"));
                yield break;
            }
            // A successful response for an old session can finish that StoreKit order,
            // but must never hydrate the newly signed-in account or show it a reward.
            response.AppliedToCurrentSession = IsCurrentSession(session);
            if (response.granted && response.AppliedToCurrentSession)
            {
                if (CurrencyService.I != null)
                    CurrencyService.I.SetOzAmetist(response.amethystBalance);
                NoAdsService.ApplyServerNoAdsUntil(response.noAdsUntil);
            }
            onSuccess?.Invoke(response);
#else
            onFailure?.Invoke("shop.purchase_not_ready");
            yield break;
#endif
        }

        internal static bool IsVerifiedResponse(VerifyResponse response, string productId, string json)
        {
            if (response == null || !response.success ||
                !string.Equals(response.productId, productId, StringComparison.Ordinal)) return false;
            if (response.status == "verified_sandbox_no_grant") return !response.granted;
            return response.granted && (response.status == "granted" || response.status == "duplicate") &&
                response.amethystBalance >= 0 && !string.IsNullOrEmpty(json) &&
                json.Contains("\"amethystBalance\"");
        }

        internal static bool IsCurrentSession(string session) => !string.IsNullOrWhiteSpace(session) &&
            string.Equals(session, ProfileService.GetCurrentSessionToken(), StringComparison.Ordinal);

        private static T Parse<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonUtility.FromJson<T>(json); }
            catch (Exception) { return null; } // Never log JWS, session tokens or receipt bodies.
        }

        private static string Error(string error, string fallback)
        {
            switch (error)
            {
                case "AUTHENTICATION_REQUIRED":
                case "APPLE_ACCOUNT_REQUIRED": return "shop.purchase_auth_required";
                case "APPLE_IAP_NOT_CONFIGURED":
                case "APPLE_VERIFICATION_UNAVAILABLE":
                case "APPLE_CONTEXT_FAILED": return "shop.purchase_not_ready";
                case "APPLE_ACCOUNT_TOKEN_MISMATCH":
                case "APPLE_TRANSACTION_ALREADY_BOUND": return "shop.purchase_account_mismatch";
                case "APPLE_TRANSACTION_REVOKED": return "shop.purchase_revoked";
                case "APPLE_SANDBOX_FORBIDDEN": return "shop.purchase_sandbox_account_required";
            }
            return !string.IsNullOrWhiteSpace(error) && error.StartsWith("shop.", StringComparison.Ordinal) ? error : fallback;
        }
    }
}
