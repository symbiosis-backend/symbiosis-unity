using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;

namespace MahjongGame.Monetization
{
    public sealed class UnityIapPurchaseProvider : IPurchaseProvider
    {
        private StoreController storeController;
        private readonly Dictionary<string, MonetizationProduct> catalog = new Dictionary<string, MonetizationProduct>();
        private readonly Dictionary<string, Action<PurchaseResult>> pendingPurchases = new Dictionary<string, Action<PurchaseResult>>();
        private readonly HashSet<string> validatingPurchaseTokens = new HashSet<string>();
        private readonly Dictionary<string, PendingOrder> retryOrders = new Dictionary<string, PendingOrder>();
        private bool connectStarted;
        private bool productsFetched;
        private bool purchasesFetchInFlight;
        private float nextRecoveryAt;

        public bool IsInitialized => storeController != null && productsFetched;

        public void Initialize(IReadOnlyList<MonetizationProduct> products)
        {
            catalog.Clear();
            if (products != null)
            {
                foreach (MonetizationProduct product in products)
                {
                    if (product == null || string.IsNullOrWhiteSpace(product.ProductId))
                        continue;

                    catalog[product.ProductId] = product;
                }
            }

            if (storeController == null)
                ConfigureStoreController();

            if (!connectStarted)
                Connect();
            else
                FetchProducts();
        }

        public bool CanPurchase(string productId)
        {
            Product product = GetStoreProduct(productId);
            return product != null && product.availableToPurchase;
        }

        public void Purchase(string productId, Action<PurchaseResult> onComplete)
        {
            if (pendingPurchases.ContainsKey(productId))
            {
                onComplete?.Invoke(new PurchaseResult(PurchaseState.NotReady, productId, "shop.purchase_in_progress"));
                return;
            }

            Product product = GetStoreProduct(productId);
            if (product == null || !product.availableToPurchase)
            {
                onComplete?.Invoke(new PurchaseResult(PurchaseState.NotReady, productId, "shop.purchase_not_ready"));
                return;
            }

            pendingPurchases[product.definition.id] = onComplete;
#if UNITY_IOS && !UNITY_EDITOR
            MonetizationService.Ensure().StartCoroutine(ApplePurchaseValidationService.GetContext(
                context =>
                {
                    if (!ApplePurchaseValidationService.IsCurrentSession(context.SessionToken) ||
                        storeController?.AppleStoreExtendedService == null)
                    {
                        CompletePurchase(productId, new PurchaseResult(PurchaseState.NotReady, productId, "shop.purchase_auth_required"));
                        return;
                    }
                    try
                    {
                        storeController.AppleStoreExtendedService.SetAppAccountToken(new Guid(context.appAccountToken));
                        storeController.PurchaseProduct(product);
                    }
                    catch (Exception)
                    {
                        CompletePurchase(productId, new PurchaseResult(PurchaseState.NotReady, productId, "shop.purchase_not_ready"));
                    }
                },
                error => CompletePurchase(productId, new PurchaseResult(PurchaseState.NotReady, productId, error))));
#else
            storeController.PurchaseProduct(product);
#endif
        }

        private void ConfigureStoreController()
        {
            storeController = UnityIAPServices.StoreController();
            storeController.OnProductsFetched += OnProductsFetched;
            storeController.OnProductsFetchFailed += OnProductsFetchFailed;
            storeController.ProcessPendingOrdersOnPurchasesFetched(true);
            storeController.OnPurchasesFetched += orders => purchasesFetchInFlight = false;
            storeController.OnPurchasesFetchFailed += failure =>
            {
                purchasesFetchInFlight = false;
                Debug.LogWarning("Unity IAP could not restore pending purchases; retry on next shop open or resume.");
            };
            storeController.OnPurchasePending += OnPurchasePending;
            storeController.OnPurchaseConfirmed += OnPurchaseConfirmed;
            storeController.OnPurchaseFailed += OnPurchaseFailed;
            storeController.OnStoreDisconnected += failure =>
            {
                productsFetched = false;
                purchasesFetchInFlight = false;
                connectStarted = false;
                Debug.LogWarning($"Unity IAP disconnected: {(failure != null ? failure.message : "Unknown store disconnect")}");
            };
        }

        private async void Connect()
        {
            connectStarted = true;
            try
            {
                await storeController.Connect();
                FetchProducts();
            }
            catch (Exception exception)
            {
                productsFetched = false;
                connectStarted = false;
                Debug.LogWarning($"Unity IAP connect failed: {exception.Message}");
            }
        }

        private void FetchProducts()
        {
            if (storeController == null || catalog.Count == 0)
                return;

            List<ProductDefinition> definitions = new List<ProductDefinition>();
            foreach (MonetizationProduct product in catalog.Values)
            {
                string storeProductId = string.IsNullOrWhiteSpace(product.StoreProductId) ? product.ProductId : product.StoreProductId;
                ProductType type = ProductType.Consumable;
#if UNITY_IOS && !UNITY_EDITOR
                // Apple config is a non-renewing 7-day pass, never an auto-renewing subscription.
                if (product.ProductId == OzAmetistShopService.ProductWeeklyNoAds) type = ProductType.Subscription;
#endif
                definitions.Add(new ProductDefinition(product.ProductId, storeProductId, type));
            }

            storeController.FetchProducts(definitions);
        }

        private void OnProductsFetched(List<Product> products)
        {
            productsFetched = products != null && products.Count > 0;
            if (products == null)
                return;

            foreach (Product product in products)
            {
                if (product == null || product.definition == null)
                    continue;

                if (catalog.TryGetValue(product.definition.id, out MonetizationProduct monetizationProduct) &&
                    product.metadata != null &&
                    !string.IsNullOrWhiteSpace(product.metadata.localizedPriceString))
                {
                    monetizationProduct.LocalPrice = product.metadata.localizedPriceString;
                }
            }
            nextRecoveryAt = 0f;
            RecoverPendingPurchases();
        }

        internal void RecoverPendingPurchases()
        {
            if (catalog.Count == 0 || purchasesFetchInFlight ||
                validatingPurchaseTokens.Count > 0 || Time.realtimeSinceStartup < nextRecoveryAt)
                return;
            nextRecoveryAt = Time.realtimeSinceStartup + 15f;
            // Unity suppresses repeated pending callbacks in the same session, so retry
            // retained unverified orders directly instead of relying on another fetch.
            if (retryOrders.Count > 0)
            {
                foreach (PendingOrder order in retryOrders.Values.ToArray()) OnPurchasePending(order);
                return;
            }
            if (!connectStarted) { Connect(); return; }
            if (!productsFetched) { FetchProducts(); return; }
            purchasesFetchInFlight = true;
            try { storeController.FetchPurchases(); }
            catch (Exception)
            {
                purchasesFetchInFlight = false;
                Debug.LogWarning("Unity IAP pending purchase recovery is temporarily unavailable.");
            }
        }

        private void OnProductsFetchFailed(ProductFetchFailed failure)
        {
            productsFetched = false;
            Debug.LogWarning($"Unity IAP products fetch failed: {(failure != null ? failure.FailureReason : "Unknown error")}");
        }

        internal void RestorePurchases(Action<bool, string> completed)
        {
#if UNITY_IOS && !UNITY_EDITOR
            string session = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrWhiteSpace(session))
            {
                completed?.Invoke(false, "shop.purchase_auth_required");
                return;
            }
            if (storeController == null || !IsInitialized || validatingPurchaseTokens.Count > 0 || pendingPurchases.Count > 0)
            {
                completed?.Invoke(false, "shop.purchase_not_ready");
                return;
            }
            try
            {
                storeController.RestoreTransactions((success, _) =>
                {
                    if (!success) { completed?.Invoke(false, "shop.purchase_restore_failed"); return; }
                    MonetizationService.Ensure().StartCoroutine(RefreshRestoredAccount(session, completed));
                });
            }
            catch (Exception) { completed?.Invoke(false, "shop.purchase_restore_failed"); }
#else
            completed?.Invoke(false, "shop.purchase_not_ready");
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        private static IEnumerator RefreshRestoredAccount(string session, Action<bool, string> completed)
        {
            ProfileService profile = ProfileService.I;
            if (!ApplePurchaseValidationService.IsCurrentSession(session) || profile == null)
            {
                completed?.Invoke(false, "shop.purchase_auth_required");
                yield break;
            }
            // Restoring never locally replays a grant or starts a new purchase.
            yield return profile.LoadOrCreateServerProfile(AppSettings.I != null ? AppSettings.I.Language : GameLanguage.English);
            bool sameSession = ApplePurchaseValidationService.IsCurrentSession(session) && ProfileService.I == profile;
            bool success = sameSession && profile.LastServerProfileLoadSucceeded;
            completed?.Invoke(success, success ? "shop.purchase_restore_complete" :
                sameSession ? "shop.purchase_restore_failed" : "shop.purchase_auth_required");
        }
#endif

        private void OnPurchasePending(PendingOrder order)
        {
            string productId = GetProductId(order);
            string storeProductId = GetStoreProductId(order);
#if UNITY_IOS && !UNITY_EDITOR
            string transactionId = order?.Info?.TransactionID ?? string.Empty;
            string jws = order?.Info?.Apple?.jwsRepresentation;
            string accountToken = order?.Info?.Apple?.AppAccountToken?.ToString("D");
            if (string.IsNullOrWhiteSpace(productId) || string.IsNullOrWhiteSpace(storeProductId) ||
                string.IsNullOrWhiteSpace(transactionId) || string.IsNullOrWhiteSpace(jws) ||
                string.IsNullOrWhiteSpace(accountToken))
            {
                CompletePurchase(productId, new PurchaseResult(PurchaseState.Failed, productId, "shop.purchase_verification_failed"));
                return;
            }
            retryOrders[transactionId] = order;
            if (!validatingPurchaseTokens.Add(transactionId)) return;
            MonetizationService.Ensure().StartCoroutine(ApplePurchaseValidationService.Verify(
                storeProductId, jws, accountToken,
                response =>
                {
                    validatingPurchaseTokens.Remove(transactionId);
                    retryOrders.Remove(transactionId);
                    bool showGrant = response.granted && response.AppliedToCurrentSession;
                    string message = !response.granted ? "shop.purchase_sandbox_no_grant" :
                        response.AppliedToCurrentSession ? string.Empty : "shop.purchase_auth_required";
                    CompletePurchase(productId, new PurchaseResult(showGrant ? PurchaseState.Purchased : PurchaseState.NotReady, productId, message));
                    // Sandbox QA can finish a verified test order without granting production goods.
                    storeController.ConfirmPurchase(order);
                },
                error =>
                {
                    validatingPurchaseTokens.Remove(transactionId);
                    CompletePurchase(productId, new PurchaseResult(PurchaseState.Failed, productId, error));
                }));
#else
            // Unity IAP 5 GooglePurchaseConverter populates TransactionID with purchase.purchaseToken.
            string purchaseToken = order?.Info?.TransactionID ?? string.Empty;
            if (string.IsNullOrWhiteSpace(productId) ||
                string.IsNullOrWhiteSpace(storeProductId) ||
                string.IsNullOrWhiteSpace(purchaseToken))
            {
                CompletePurchase(productId, new PurchaseResult(PurchaseState.Failed, productId, "shop.purchase_verification_failed"));
                return;
            }

            retryOrders[purchaseToken] = order;
            if (!validatingPurchaseTokens.Add(purchaseToken))
                return;

            MonetizationService service = MonetizationService.Ensure();
            service.StartCoroutine(GooglePlayPurchaseValidationService.Verify(
                storeProductId,
                purchaseToken,
                response =>
                {
                    validatingPurchaseTokens.Remove(purchaseToken);
                    retryOrders.Remove(purchaseToken);
                    CompletePurchase(productId, new PurchaseResult(PurchaseState.Purchased, productId, string.Empty));
                    storeController.ConfirmPurchase(order);
                },
                error =>
                {
                    validatingPurchaseTokens.Remove(purchaseToken);
                    Debug.LogWarning($"Google Play purchase left pending for retry: {error}");
                    CompletePurchase(productId, new PurchaseResult(PurchaseState.Failed, productId, error));
                }));
#endif
        }

        private void OnPurchaseConfirmed(Order order)
        {
            if (order is FailedOrder failedOrder)
            {
                CompletePurchase(GetProductId(failedOrder), new PurchaseResult(PurchaseState.Failed, GetProductId(failedOrder), failedOrder.Details));
                return;
            }

            Debug.Log($"Unity IAP purchase confirmed: {GetProductId(order)}");
        }

        private void OnPurchaseFailed(FailedOrder failedOrder)
        {
            string productId = GetProductId(failedOrder);
            PurchaseState state = failedOrder != null && failedOrder.FailureReason == PurchaseFailureReason.UserCancelled
                ? PurchaseState.Cancelled
                : PurchaseState.Failed;

            string message = state == PurchaseState.Cancelled ? "shop.purchase_cancelled" :
                failedOrder != null && !string.IsNullOrWhiteSpace(failedOrder.Details)
                ? failedOrder.Details
                : "shop.purchase_not_ready";

            CompletePurchase(productId, new PurchaseResult(state, productId, message));
        }

        private Product GetStoreProduct(string productId)
        {
            if (storeController == null || string.IsNullOrWhiteSpace(productId))
                return null;

            return storeController.GetProductById(productId);
        }

        private void CompletePurchase(string productId, PurchaseResult result)
        {
            if (!string.IsNullOrWhiteSpace(productId) && pendingPurchases.TryGetValue(productId, out Action<PurchaseResult> callback))
            {
                pendingPurchases.Remove(productId);
                callback?.Invoke(result);
            }
        }

        private static string GetProductId(Order order)
        {
            Product product = order?.CartOrdered?.Items()?.FirstOrDefault()?.Product;
            return product?.definition?.id ?? string.Empty;
        }

        private static string GetStoreProductId(Order order)
        {
            Product product = order?.CartOrdered?.Items()?.FirstOrDefault()?.Product;
            return product?.definition?.storeSpecificId ?? string.Empty;
        }
    }
}
