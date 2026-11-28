using System;
using System.Collections;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    // Server-authoritative client for station storage and caravan freight.  This class deliberately
    // has no scene or UI dependencies: callers supply the provider and optimistic revisions shown
    // by their own view, while the backend remains the source of truth for capacity, price and cargo.
    internal static class DLWFreeMeridianLogisticsService
    {
        internal const string StorageStatePath = "/dynasty/world/free-meridian/storage/state";
        internal const string StorageRentPath = "/dynasty/world/free-meridian/storage/rent";
        internal const string StorageTransferPath = "/dynasty/world/free-meridian/storage/transfer";
        internal const string ShipmentsStatePath = "/dynasty/world/free-meridian/shipments/state";
        internal const string ShipmentsCreatePath = "/dynasty/world/free-meridian/shipments/create";
        internal const string ShipmentsPickupPath = "/dynasty/world/free-meridian/shipments/pickup";

        [Serializable] internal sealed class Tier
        {
            public string id, title;
            public int ticketDiscountPercent;
        }

        [Serializable] internal sealed class Reputation
        {
            public bool hasDynasty;
            public int points;
            public Tier tier;
        }

        [Serializable] internal sealed class Wallet
        {
            public long solars, revision;
        }

        [Serializable] internal sealed class StoragePlan
        {
            public string id, reputationTierId;
            public int capacity, slots, priceSol, discountedPriceSol, discountPercent, termDays;
            public bool recurring;
        }

        [Serializable] internal sealed class StorageLease
        {
            public string stationId, planId, expiresAt;
            public int capacity, slots, usedCapacity, usedSlots, revision;
            public bool active;
            public Inventory inventory;
        }

        // Storage has a closed, server-validated resource set. Keeping it typed gives the UI a
        // predictable presentation while all mutations still go through the server revision.
        [Serializable] internal sealed class Inventory
        {
            public int food, water_ice, metal_ore, mineral_regolith, tungsten_ore, neodymium_concentrate;
        }

        [Serializable] internal sealed class StorageContract
        {
            public int termDays, basePriceSol, priceSol, discountPercent;
            public string reputationTierId;
            public bool recurring, autoRenew;
        }

        [Serializable] internal sealed class StorageResponse
        {
            public bool success, authoritative, replayed;
            public string error, serverTime, lineId, factionId, operation, resourceId;
            public int amount, playerHangarRevision;
            public Reputation reputation;
            public StoragePlan[] plans;
            public StorageLease[] leases;
            public StorageLease lease;
            public StorageContract contract;
            public Wallet wallet;
        }

        [Serializable] internal sealed class Shipment
        {
            public string shipmentId, status, caravanId, routeDirection, originLocationId, originProviderId;
            public string targetLocationId, targetProviderId, resourceId, insuranceId;
            public int caravanJourneySequence, amount, legCount, priceSol, baseFreightSol;
            public int insurancePremiumSol, coveragePercent, declaredValueSol, maximumCompensationSol;
            public float targetX, targetY;
            public string queuedAt, departedAt, arrivedAt, pickedUpAt;
        }

        [Serializable] internal sealed class ShipmentPricing
        {
            public int baseFreightSol, freightSol, premiumSol, totalPriceSol;
            public string insuranceId;
            public int insurancePremiumPercent, coveragePercent, declaredValueSol, maximumCompensationSol;
        }

        [Serializable] internal sealed class ShipmentHold
        {
            public int capacity, reserved;
        }

        [Serializable] internal sealed class ShipmentResponse
        {
            public bool success, authoritative, replayed;
            public string error, serverTime, lineId, factionId;
            public int shipmentHoldCapacity, playerHangarRevision;
            public Shipment[] shipments;
            public Shipment shipment;
            public ShipmentPricing pricing;
            public ShipmentHold hold;
            public Wallet wallet;
            public Reputation reputation;
        }

        [Serializable] internal sealed class ShipmentCreateRequest
        {
            public string caravanId, providerId, providerObjectId, locationId, targetLocationId;
            public string resourceId, sourceType, sourceStationId, insuranceId;
            public int amount, expectedStorageRevision, expectedPriceSol;
        }

        [Serializable] private sealed class StorageRentPayload
        {
            public string transactionId, stationId, stationObjectId, locationId, planId;
            public int expectedPriceSol;
        }

        [Serializable] private sealed class StorageTransferPayload
        {
            public string transactionId, stationId, stationObjectId, locationId, operation, resourceId;
            public int amount, expectedRevision;
        }

        [Serializable] private sealed class ShipmentCreatePayload
        {
            public string transactionId, caravanId, providerId, providerObjectId, locationId, targetLocationId;
            public string resourceId, sourceType, sourceStationId, insuranceId;
            public int amount, expectedStorageRevision, expectedPriceSol;
        }

        [Serializable] private sealed class ShipmentPickupPayload
        {
            public string transactionId, shipmentId, providerId, providerObjectId, locationId;
        }

        internal static IEnumerator LoadStorage(Action<StorageResponse> completed) =>
            Get(StorageStatePath, completed);

        internal static IEnumerator Rent(string stationId, string stationObjectId, string locationId,
            string planId, int expectedPriceSol, Action<StorageResponse> completed)
        {
            var payload = new StorageRentPayload
            {
                transactionId = Transaction("fmsr"), stationId = stationId, stationObjectId = stationObjectId,
                locationId = locationId, planId = planId, expectedPriceSol = Mathf.Max(0, expectedPriceSol)
            };
            yield return Post(StorageRentPath, payload, completed);
        }

        internal static IEnumerator Transfer(string stationId, string stationObjectId, string locationId,
            string operation, string resourceId, int amount, int expectedRevision, Action<StorageResponse> completed)
        {
            var payload = new StorageTransferPayload
            {
                transactionId = Transaction("fmst"), stationId = stationId, stationObjectId = stationObjectId,
                locationId = locationId, operation = operation, resourceId = resourceId,
                amount = Mathf.Max(1, amount), expectedRevision = Mathf.Max(0, expectedRevision)
            };
            yield return Post(StorageTransferPath, payload, completed);
        }

        internal static IEnumerator LoadShipments(Action<ShipmentResponse> completed) =>
            Get(ShipmentsStatePath, completed);

        internal static IEnumerator CreateShipment(ShipmentCreateRequest request, Action<ShipmentResponse> completed)
        {
            var payload = new ShipmentCreatePayload
            {
                transactionId = Transaction("fmsh"), caravanId = request?.caravanId, providerId = request?.providerId,
                providerObjectId = request?.providerObjectId, locationId = request?.locationId,
                targetLocationId = request?.targetLocationId, resourceId = request?.resourceId,
                amount = Mathf.Max(1, request?.amount ?? 0), sourceType = request?.sourceType,
                sourceStationId = request?.sourceStationId, insuranceId = request?.insuranceId,
                expectedStorageRevision = Mathf.Max(0, request?.expectedStorageRevision ?? 0),
                expectedPriceSol = Mathf.Max(0, request?.expectedPriceSol ?? 0)
            };
            yield return Post(ShipmentsCreatePath, payload, completed);
        }

        internal static IEnumerator Pickup(Shipment shipment, string providerId, string providerObjectId,
            string locationId, Action<ShipmentResponse> completed)
        {
            var payload = new ShipmentPickupPayload
            {
                transactionId = Transaction("fmsp"), shipmentId = shipment?.shipmentId, providerId = providerId,
                providerObjectId = providerObjectId, locationId = locationId
            };
            yield return Post(ShipmentsPickupPath, payload, completed);
        }

        // Mirrors the public freight formula so the UI can send expectedPriceSol. The server
        // recalculates and rejects stale values; this helper is only an optimistic quote.
        internal static int EstimateShipmentPrice(int amount, int legCount, int ticketDiscountPercent,
            string insuranceId)
        {
            int units = Mathf.Clamp(amount, 1, 120);
            int legs = Mathf.Clamp(legCount, 1, 27);
            int baseFreight = 5 + legs * 2 + Mathf.CeilToInt(units / 20f);
            int discount = Mathf.Clamp(ticketDiscountPercent, 0, 100);
            int freight = Mathf.Max(1, Mathf.CeilToInt(baseFreight * (100 - discount) / 100f));
            int premiumPercent = insuranceId == "full" ? 20 : insuranceId == "extended" ? 10 : 5;
            int premium = Mathf.Max(1, Mathf.CeilToInt(baseFreight * premiumPercent / 100f));
            return freight + premium;
        }

        private static IEnumerator Get<T>(string path, Action<T> completed) where T : class
        {
            using var request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path));
            Prepare(request);
            yield return request.SendWebRequest();
            completed?.Invoke(Parse<T>(request, "free-meridian-logistics-request-failed"));
        }

        private static IEnumerator Post<T>(string path, object payload, Action<T> completed) where T : class
        {
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), "POST")
            {
                uploadHandler = new UploadHandlerRaw(bytes),
                downloadHandler = new DownloadHandlerBuffer()
            };
            request.SetRequestHeader("Content-Type", "application/json");
            Prepare(request);
            yield return request.SendWebRequest();
            completed?.Invoke(Parse<T>(request, "free-meridian-logistics-request-failed"));
        }

        private static void Prepare(UnityWebRequest request)
        {
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            request.timeout = 10;
        }

        private static T Parse<T>(UnityWebRequest request, string fallback) where T : class
        {
            try
            {
                if (request.downloadHandler != null && !string.IsNullOrWhiteSpace(request.downloadHandler.text))
                    return JsonUtility.FromJson<T>(request.downloadHandler.text);
            }
            catch { }
            return null;
        }

        private static string Transaction(string prefix) => prefix + "-unity-" + Guid.NewGuid().ToString("N");
    }
}
