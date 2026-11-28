using System;
using System.Collections.Generic;
using UnityEngine;
using MahjongGame.Monetization;

namespace MahjongGame
{
    public static class OzAmetistShopService
    {
        public const string ProductSmall = "oz_ametist_small";
        public const string ProductMedium = "oz_ametist_medium";
        public const string ProductBig = "oz_ametist_big";
        public const string ProductLegend = "oz_ametist_legend";
        public const string ProductWeeklyNoAds = "weekly_no_ads";

        public const int FreeAmetistAmount = 1;
        public const int RewardedAdAmetistAmount = 3;
        public const int DailyRewardedAdLimit = 3;

        private const string FreeClaimPrefix = "shop_ozametist_free_claimed_";
        private const string AdDatePrefix = "shop_ozametist_ad_date_";
        private const string AdCountPrefix = "shop_ozametist_ad_count_";
        private static readonly MonetizationProduct[] AmetistProducts =
        {
            new MonetizationProduct(ProductSmall, ProductSmall, 50, "$0.99"),
            new MonetizationProduct(ProductMedium, ProductMedium, 120, "$1.99"),
            new MonetizationProduct(ProductBig, ProductBig, 300, "$4.99"),
            new MonetizationProduct(ProductLegend, ProductLegend, 700, "$9.99"),
            new MonetizationProduct(ProductWeeklyNoAds, ProductWeeklyNoAds, 0, "$2.29")
        };
        private static MonetizationService catalogRegisteredForService;

        public static IReadOnlyList<MonetizationProduct> Products => AmetistProducts;

        public static void EnsureCatalogRegistered()
        {
            MonetizationService service = MonetizationService.Ensure();
            if (catalogRegisteredForService == service)
                return;

            service.RegisterProducts(AmetistProducts);
            catalogRegisteredForService = service;
        }

        public static bool HasClaimedFree() => ViolitShopBonusService.Current?.freeAvailable == false;
        public static bool CanClaimFree() => ViolitShopBonusService.Current?.freeAvailable == true && !ViolitShopBonusService.Busy;
        // Compatibility: returns whether the asynchronous server claim was started.
        public static bool TryClaimFree()
        {
            if (!CanClaimFree()) return false;
            ViolitShopBonusService.ClaimFree(null);
            return true;
        }
        public static int GetDailyAdClaims() => DailyRewardedAdLimit - GetRemainingDailyAdClaims();
        public static int GetRemainingDailyAdClaims() => ViolitShopBonusService.Current?.adRemaining ?? 0;
        public static bool CanClaimRewardedAd() => !ViolitShopBonusService.Busy && GetRemainingDailyAdClaims() > 0;
        public static bool CanStartRewardedAd() => CanClaimRewardedAd() && MonetizationService.Ensure().CanShowViolitRewardedAd();
        public static void TryClaimRewardedAd(Action<bool, string> onComplete) => ViolitShopBonusService.ClaimAd(onComplete);

        public static bool CanPurchase(string productId)
        {
            if (!MonetizationService.ArePurchasesSupported)
                return false;

            EnsureCatalogRegistered();
            return HasCurrencyProfile() && MonetizationService.Ensure().CanPurchase(productId);
        }

        public static void TryPurchaseAmetistPackage(string productId, Action<bool, int, string> onComplete)
        {
            if (!MonetizationService.ArePurchasesSupported)
            {
                onComplete?.Invoke(false, 0, "shop.purchase_not_ready");
                return;
            }

            EnsureCatalogRegistered();

            MonetizationProduct product = MonetizationService.Ensure().GetProduct(productId);
            if (product == null)
            {
                onComplete?.Invoke(false, 0, "shop.purchase_unknown");
                return;
            }

            if (!HasCurrencyProfile())
            {
                onComplete?.Invoke(false, 0, "profile.error.setup_failed");
                return;
            }

            MonetizationService.Ensure().Purchase(productId, result =>
            {
                if (!result.IsPurchased)
                {
                    onComplete?.Invoke(false, 0, string.IsNullOrWhiteSpace(result.Message) ? "shop.purchase_not_ready" : result.Message);
                    return;
                }

                onComplete?.Invoke(true, product.OzAmetistAmount, string.Empty);
            });
        }

        public static void TryPurchaseWeeklyNoAds(Action<bool, int, string> onComplete)
        {
            if (!MonetizationService.ArePurchasesSupported)
            {
                onComplete?.Invoke(false, 0, "shop.purchase_not_ready");
                return;
            }

            EnsureCatalogRegistered();

            MonetizationProduct product = MonetizationService.Ensure().GetProduct(ProductWeeklyNoAds);
            if (product == null)
            {
                onComplete?.Invoke(false, 0, "shop.purchase_unknown");
                return;
            }

            if (!HasCurrencyProfile())
            {
                onComplete?.Invoke(false, 0, "profile.error.setup_failed");
                return;
            }

            MonetizationService.Ensure().Purchase(ProductWeeklyNoAds, result =>
            {
                if (!result.IsPurchased)
                {
                    onComplete?.Invoke(false, 0, string.IsNullOrWhiteSpace(result.Message) ? "shop.purchase_not_ready" : result.Message);
                    return;
                }

                onComplete?.Invoke(true, NoAdsService.WeeklyNoAdsDays, string.Empty);
            });
        }

        public static MonetizationProduct GetProduct(string productId)
        {
            EnsureCatalogRegistered();
            return MonetizationService.Ensure().GetProduct(productId);
        }

        private static string GetProfileKey()
        {
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            if (profile == null)
                return "default";

            profile.EnsureData();
            return string.IsNullOrWhiteSpace(profile.LocalProfileId) ? "default" : profile.LocalProfileId;
        }

        private static bool HasCurrencyProfile()
        {
            return CurrencyService.I != null && ProfileService.I != null && ProfileService.I.Current != null;
        }

        private static string GetTodayKey()
        {
            return DateTime.Now.ToString("yyyyMMdd");
        }
    }
}

namespace MahjongGame
{
    internal static class ViolitShopBonusService
    {
        [Serializable] internal sealed class Snapshot
        {
            public bool success, freeAvailable, adVerified;
            public int amethystBalance, adRemaining, grantAmount;
            public string error, adTicket, pendingAdTicket, utcDay;
        }
        [Serializable] private sealed class BonusRequest { public string action, adTicket, token; }
        private static Snapshot snapshot;
        private static string snapshotSession, completedTicket, completedSession, failureSession;
        internal static bool Unavailable => failureSession == ProfileService.GetCurrentSessionToken();
        public static bool Busy { get; private set; }
        internal static Snapshot Current => snapshotSession == ProfileService.GetCurrentSessionToken() &&
            snapshot?.utcDay == DateTime.UtcNow.ToString("yyyy-MM-dd") ? snapshot : null;

        internal static void Refresh(Action<bool, string> done = null) => Start("status", done);
        internal static void ClaimFree(Action<bool, string> done) => Start("free", done);
        internal static void ClaimAd(Action<bool, string> done) => Start("ad", done);
        private static void Start(string action, Action<bool, string> done)
        {
            if (Busy) { done?.Invoke(false, "dlw.tablet.shop.bonus_busy"); return; }
            Busy = true;
            MonetizationService.Ensure().StartCoroutine(Run(action, ProfileService.GetCurrentSessionToken(), done));
        }
        private static System.Collections.IEnumerator Run(string action, string session, Action<bool, string> done)
        {
            Snapshot result = null;
            string error = null;
            try
            {
                if (string.IsNullOrEmpty(session)) { error = "shop.purchase_auth_required"; yield break; }
                if (action != "ad")
                {
                    yield return Send(action, null, session, value => result = value);
                    if (result?.success != true) error = result?.error ?? "dlw.tablet.shop.bonus_unavailable";
                    yield break;
                }
                yield return Send("ad_start", null, session, value => result = value);
                if (result?.success != true) { error = result?.error ?? "dlw.tablet.shop.bonus_unavailable"; yield break; }
                string ticket = !string.IsNullOrEmpty(result.pendingAdTicket) ? result.pendingAdTicket : result.adTicket;
                if (string.IsNullOrEmpty(ticket)) { error = "dlw.tablet.shop.bonus_unavailable"; yield break; }
                bool earned = completedSession == session && completedTicket == ticket;
                if (!earned && !result.adVerified)
                {
                    if (!MonetizationService.Ensure().CanShowViolitRewardedAd()) { error = "shop.ad_not_ready"; yield break; }
                    MahjongGame.Monetization.RewardedAdResult? ad = null;
                    MonetizationService.Ensure().ShowViolitRewardedAd(ticket, value => ad = value);
                    yield return new UnityEngine.WaitUntil(() => ad.HasValue || session != ProfileService.GetCurrentSessionToken());
                    if (session != ProfileService.GetCurrentSessionToken() || ad?.IsCompleted != true)
                    { error = "shop.ad_not_ready"; yield break; }
                    completedSession = session; completedTicket = ticket;
                }
                for (int attempt = 0; attempt < 8; attempt++)
                {
                    yield return Send("ad_claim", ticket, session, value => result = value);
                    if (result?.success == true) { completedTicket = null; break; }
                    if (result?.error != "shop.violit.ad_not_verified" || attempt == 7) break;
                    yield return new UnityEngine.WaitForSecondsRealtime(2f);
                }
                if (result?.success != true) error = result?.error ?? "dlw.tablet.shop.bonus_unavailable";
            }
            finally
            {
                if (error != null) failureSession = session;
                Busy = false;
                done?.Invoke(error == null && result?.success == true && session == ProfileService.GetCurrentSessionToken(),
                    session != ProfileService.GetCurrentSessionToken() ? "shop.purchase_auth_required" : error);
            }
        }
        private static System.Collections.IEnumerator Send(string action, string ticket, string session, Action<Snapshot> done)
        {
            if (session != ProfileService.GetCurrentSessionToken()) { done(null); yield break; }
            string url = MahjongGame.Networking.BackendEndpoints.BuildUrl(MahjongGame.Networking.BackendEndpoints.PrimaryBaseUrl, "/shop/violit/bonus");
            using var request = new UnityEngine.Networking.UnityWebRequest(url, "POST");
            request.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(
                UnityEngine.JsonUtility.ToJson(new BonusRequest { action = action, adTicket = ticket, token = session })));
            request.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            request.timeout = 20;
            request.SetRequestHeader("Content-Type", "application/json");
            ProfileService.ApplySessionAuthorization(request, session);
            MahjongGame.Networking.BackendEndpoints.ApplyClientVersionHeaders(request);
            yield return request.SendWebRequest();
            Snapshot response = null;
            try { response = UnityEngine.JsonUtility.FromJson<Snapshot>(request.downloadHandler.text); } catch (Exception) { }
            if (request.result != UnityEngine.Networking.UnityWebRequest.Result.Success && response?.success == true) response = null;
            if (session != ProfileService.GetCurrentSessionToken()) { done(null); yield break; }
            if (response?.success == true)
            {
                snapshot = response; snapshotSession = session; failureSession = null;
                if (CurrencyService.I != null) CurrencyService.I.SetOzAmetist(Math.Max(0, response.amethystBalance));
            }
            done(response);
        }
    }
}
