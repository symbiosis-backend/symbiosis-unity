using System;
using System.Collections.Generic;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal enum DLWMarketOperation
    {
        Buy,
        Sell,
        ImperialOrder
    }

    internal enum DLWMarketResultCode
    {
        Success,
        InvalidRequest,
        OfferUnavailable,
        ProfileUnavailable,
        InsufficientCurrency,
        InsufficientCargo,
        CargoCapacityExceeded,
        OperationFailed
    }

    internal readonly struct DLWMarketOffer
    {
        internal readonly string ResourceId;
        internal readonly int BuyPrice;
        internal readonly int SellPrice;

        internal DLWMarketOffer(string resourceId, int buyPrice, int sellPrice)
        {
            ResourceId = resourceId;
            BuyPrice = Mathf.Max(1, buyPrice);
            SellPrice = Mathf.Clamp(sellPrice, 1, BuyPrice);
        }
    }

    internal readonly struct DLWMarketQuote
    {
        internal readonly DLWMarketOperation Operation;
        internal readonly string ResourceId;
        internal readonly int Quantity;
        internal readonly int UnitPrice;
        internal readonly long TotalPrice;
        internal readonly int TotalWeight;

        internal DLWMarketQuote(DLWMarketOperation operation, string resourceId, int quantity, int unitPrice)
        {
            Operation = operation;
            ResourceId = resourceId;
            Quantity = Mathf.Max(0, quantity);
            UnitPrice = Mathf.Max(0, unitPrice);
            TotalPrice = (long)Quantity * UnitPrice;
            TotalWeight = Quantity * DLWSalvageInventoryState.GetUnitWeight(resourceId);
        }
    }

    internal readonly struct DLWMarketTransactionRequest
    {
        internal readonly string TransactionId;
        internal readonly string ResourceId;
        internal readonly DLWMarketOperation Operation;
        internal readonly int Quantity;
        internal readonly int QuoteVersion;

        internal DLWMarketTransactionRequest(string transactionId, string resourceId, DLWMarketOperation operation,
            int quantity, int quoteVersion)
        {
            TransactionId = transactionId;
            ResourceId = resourceId;
            Operation = operation;
            Quantity = quantity;
            QuoteVersion = quoteVersion;
        }
    }

    internal readonly struct DLWMarketTransactionResult
    {
        internal readonly DLWMarketResultCode Code;
        internal readonly DLWMarketQuote Quote;
        internal readonly string Message;
        internal bool Success => Code == DLWMarketResultCode.Success;

        internal DLWMarketTransactionResult(DLWMarketResultCode code, DLWMarketQuote quote, string message)
        {
            Code = code;
            Quote = quote;
            Message = message ?? string.Empty;
        }
    }

    internal interface IDLWMarketTransactionExecutor
    {
        DLWMarketTransactionResult Execute(in DLWMarketTransactionRequest request);
    }

    [Serializable]
    internal sealed class DLWMarketPendingTransaction
    {
        public string transactionId;
        public int operation;
        public int currencyBefore;
        public string[] cargoResourceIds;
        public int[] cargoAmounts;
        public int gloryBefore;
        public int reputationBefore;
        public int chronicleCountBefore;
        public List<DynastyChronicleRecord> chroniclesBefore;
        public bool stoneOrderWasCompleted;
    }

    internal sealed class DLWMarketTransactionJournal
    {
        private const string PendingKeyPrefix = "DynastyLegacy.Market.PendingTransaction.v1.";
        private readonly string storageKey;
        private DLWMarketPendingTransaction pending;

        internal DLWMarketTransactionJournal()
        {
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
            string profileId = profile != null && !string.IsNullOrWhiteSpace(profile.Id) ? profile.Id.Trim() : "device";
            storageKey = ClientProfileScope.AppendToKey(PendingKeyPrefix + profileId);
        }

        internal void RecoverIfNeeded(DLWSalvageInventoryState inventory, DynastyLegacySession session)
        {
            string json = PlayerPrefs.GetString(storageKey, string.Empty);
            if (string.IsNullOrWhiteSpace(json))
                return;
            pending = JsonUtility.FromJson<DLWMarketPendingTransaction>(json);
            Rollback(inventory, session);
        }

        internal bool HasPending => PlayerPrefs.HasKey(storageKey) &&
            !string.IsNullOrWhiteSpace(PlayerPrefs.GetString(storageKey, string.Empty));

        internal void Begin(string transactionId, DLWMarketOperation operation, DLWSalvageInventoryState inventory,
            DynastyLegacySession session)
        {
            pending = new DLWMarketPendingTransaction
            {
                transactionId = transactionId,
                operation = (int)operation,
                currencyBefore = CurrencyService.I != null ? CurrencyService.I.GetOzAltin() : 0,
                cargoResourceIds = new string[DLWSalvageInventoryState.SlotCount],
                cargoAmounts = new int[DLWSalvageInventoryState.SlotCount],
                gloryBefore = session.State.glory,
                reputationBefore = session.State.reputation,
                chronicleCountBefore = session.State.chronicles.Count,
                chroniclesBefore = CloneChronicles(session.State.chronicles),
                stoneOrderWasCompleted = session.HasCompletedImperialOrder(DLWMarketTradeService.StoneOrderId)
            };
            for (int i = 0; i < DLWSalvageInventoryState.SlotCount; i++)
            {
                pending.cargoResourceIds[i] = inventory.GetSlotResourceId(i);
                pending.cargoAmounts[i] = inventory.GetSlotAmount(i);
            }
            PlayerPrefs.SetString(storageKey, JsonUtility.ToJson(pending));
            PlayerPrefs.Save();
        }

        internal void Rollback(DLWSalvageInventoryState inventory, DynastyLegacySession session)
        {
            if (pending == null)
                return;
            if (CurrencyService.I != null)
                CurrencyService.I.SetOzAltin(pending.currencyBefore);
            inventory.RestoreCargoSnapshot(pending.cargoResourceIds, pending.cargoAmounts);
            session.RestoreMarketTransactionSnapshot(pending.gloryBefore, pending.reputationBefore,
                pending.chroniclesBefore, pending.chronicleCountBefore,
                DLWMarketTradeService.StoneOrderId, pending.stoneOrderWasCompleted);
            Clear();
        }

        internal void Commit()
        {
            Clear();
        }

        private void Clear()
        {
            pending = null;
            PlayerPrefs.DeleteKey(storageKey);
            PlayerPrefs.Save();
        }

        private static List<DynastyChronicleRecord> CloneChronicles(IReadOnlyList<DynastyChronicleRecord> source)
        {
            List<DynastyChronicleRecord> clone = new List<DynastyChronicleRecord>(source != null ? source.Count : 0);
            if (source == null)
                return clone;
            for (int i = 0; i < source.Count; i++)
            {
                DynastyChronicleRecord record = source[i];
                if (record == null)
                    continue;
                clone.Add(new DynastyChronicleRecord
                {
                    eventKey = record.eventKey,
                    title = record.title,
                    body = record.body,
                    occurredAt = record.occurredAt
                });
            }
            return clone;
        }
    }

    internal static class DLWMarketRecoveryBootstrap
    {
        private static bool recovering;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Subscribe()
        {
            ProfileService.ProfileChanged -= TryRecover;
            ProfileService.ProfileChanged += TryRecover;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RecoverAfterSceneLoad()
        {
            TryRecover();
        }

        private static void TryRecover()
        {
            if (recovering)
                return;
            recovering = true;
            try
            {
                PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
                if (profile == null || CurrencyService.I == null)
                    return;
                DLWMarketTransactionJournal journal = new DLWMarketTransactionJournal();
                if (!journal.HasPending)
                    return;
                journal.RecoverIfNeeded(DLWSalvageInventoryState.Load(), DynastyLegacySession.Load());
            }
            finally
            {
                recovering = false;
            }
        }
    }

    internal sealed class DLWLocalMarketTransactionExecutor : IDLWMarketTransactionExecutor
    {
        private readonly DLWSalvageInventoryState inventory;
        private readonly IReadOnlyList<DLWMarketOffer> offers;
        private readonly DynastyLegacySession dynastySession;
        private readonly DLWMarketTransactionJournal journal;

        internal DLWLocalMarketTransactionExecutor(DLWSalvageInventoryState cargo,
            IReadOnlyList<DLWMarketOffer> marketOffers, DynastyLegacySession session,
            DLWMarketTransactionJournal transactionJournal)
        {
            inventory = cargo;
            offers = marketOffers;
            dynastySession = session;
            journal = transactionJournal;
        }

        public DLWMarketTransactionResult Execute(in DLWMarketTransactionRequest request)
        {
            if (request.QuoteVersion != DLWMarketTradeService.LocalQuoteVersion ||
                request.Operation != DLWMarketOperation.Buy && request.Operation != DLWMarketOperation.Sell ||
                !TryResolveOffer(request.ResourceId, out DLWMarketOffer offer))
                return Fail(DLWMarketResultCode.OfferUnavailable,
                    new DLWMarketQuote(request.Operation, request.ResourceId, 0, 0), "Торговое предложение устарело.");

            int unitPrice = request.Operation == DLWMarketOperation.Buy ? offer.BuyPrice : offer.SellPrice;
            DLWMarketQuote quote = new DLWMarketQuote(request.Operation, offer.ResourceId, request.Quantity, unitPrice);
            if (inventory == null || request.Quantity <= 0 || request.Quantity > 100 ||
                quote.TotalPrice <= 0 || quote.TotalPrice > int.MaxValue)
                return Fail(DLWMarketResultCode.InvalidRequest, quote, "Укажите допустимое количество груза.");
            if (ProfileRuntimeBootstrap.TryGetProfile() == null || CurrencyService.I == null)
                return Fail(DLWMarketResultCode.ProfileUnavailable, quote, "Профиль и валюта ещё не готовы.");

            return request.Operation == DLWMarketOperation.Buy
                ? ExecuteBuy(request.TransactionId, quote)
                : ExecuteSell(request.TransactionId, quote);
        }

        private DLWMarketTransactionResult ExecuteBuy(string transactionId, DLWMarketQuote quote)
        {
            int totalPrice = (int)quote.TotalPrice;
            if (inventory.GetAcceptableAmount(quote.ResourceId, quote.Quantity) != quote.Quantity)
                return Fail(DLWMarketResultCode.CargoCapacityExceeded, quote, "Не хватает свободного слота или доступного веса.");
            if (!CurrencyService.I.CanSpendOzAltin(totalPrice))
                return Fail(DLWMarketResultCode.InsufficientCurrency, quote, "Недостаточно Öz Altın.");
            journal.Begin(transactionId, DLWMarketOperation.Buy, inventory, dynastySession);
            if (!CurrencyService.I.SpendOzAltin(totalPrice))
            {
                journal.Rollback(inventory, dynastySession);
                return Fail(DLWMarketResultCode.OperationFailed, quote, "Покупка не подтверждена профилем.");
            }

            int added = inventory.AddResource(quote.ResourceId, quote.Quantity);
            if (added != quote.Quantity)
            {
                journal.Rollback(inventory, dynastySession);
                return Fail(DLWMarketResultCode.OperationFailed, quote, "Груз не принят. Средства возвращены.");
            }

            dynastySession.RecordMarketTrade(transactionId, true, CargoName(quote.ResourceId), quote.Quantity, totalPrice);
            journal.Commit();
            return Success(quote, "Покупка завершена и записана в хронику.");
        }

        private DLWMarketTransactionResult ExecuteSell(string transactionId, DLWMarketQuote quote)
        {
            int totalPrice = (int)quote.TotalPrice;
            if (inventory.GetResourceTotal(quote.ResourceId) < quote.Quantity)
                return Fail(DLWMarketResultCode.InsufficientCargo, quote, "В грузе капсулы недостаточно ресурса.");
            journal.Begin(transactionId, DLWMarketOperation.Sell, inventory, dynastySession);
            if (!inventory.TryConsumeResource(quote.ResourceId, quote.Quantity))
            {
                journal.Rollback(inventory, dynastySession);
                return Fail(DLWMarketResultCode.OperationFailed, quote, "Продажа не подтверждена грузовой системой.");
            }

            if (!CurrencyService.I.TryAddOzAltin(totalPrice))
            {
                journal.Rollback(inventory, dynastySession);
                return Fail(DLWMarketResultCode.OperationFailed, quote, "Баланс не принял выплату. Груз возвращён.");
            }

            dynastySession.RecordMarketTrade(transactionId, false, CargoName(quote.ResourceId), quote.Quantity, totalPrice);
            journal.Commit();
            return Success(quote, "Продажа завершена и записана в хронику.");
        }

        private bool TryResolveOffer(string resourceId, out DLWMarketOffer offer)
        {
            for (int i = 0; i < offers.Count; i++)
            {
                if (!string.Equals(offers[i].ResourceId, resourceId, StringComparison.Ordinal))
                    continue;
                offer = offers[i];
                return true;
            }
            offer = default;
            return false;
        }

        private static string CargoName(string resourceId) =>
            DLWSalvageInventoryState.GetResourceDisplayName(resourceId).ToLowerInvariant();

        private static DLWMarketTransactionResult Success(DLWMarketQuote quote, string message) =>
            new DLWMarketTransactionResult(DLWMarketResultCode.Success, quote, message);

        private static DLWMarketTransactionResult Fail(DLWMarketResultCode code, DLWMarketQuote quote, string message) =>
            new DLWMarketTransactionResult(code, quote, message);
    }

    internal sealed class DLWMarketTradeService
    {
        internal const int LocalQuoteVersion = 1;
        internal const string StoneOrderId = "market.stone_fortifications.v1";
        internal const int StoneOrderAmount = 10;
        internal const int StoneOrderGloryReward = 2;
        internal const int StoneOrderReputationReward = 1;

        private static readonly DLWMarketOffer[] LocalOffers =
        {
            new DLWMarketOffer(DLWSalvageInventoryState.StoneResourceId, 8, 5),
            new DLWMarketOffer(DLWSalvageInventoryState.MetalScrapResourceId, 11, 7),
            new DLWMarketOffer(DLWSalvageInventoryState.WaterIceResourceId, 9, 6),
            new DLWMarketOffer(DLWSalvageInventoryState.FoodResourceId, 7, 4)
        };

        private readonly IDLWMarketTransactionExecutor executor;
        private readonly DLWSalvageInventoryState inventory;
        private readonly DynastyLegacySession dynastySession;
        private readonly DLWMarketTransactionJournal journal;

        internal IReadOnlyList<DLWMarketOffer> Offers => LocalOffers;
        internal DLWSalvageInventoryState Inventory => inventory;
        internal DynastyLegacyState DynastyState => dynastySession.State;
        internal bool IsStoneOrderCompleted => dynastySession.HasCompletedImperialOrder(StoneOrderId);

        internal DLWMarketTradeService(DLWSalvageInventoryState cargo)
        {
            inventory = cargo;
            dynastySession = DynastyLegacySession.Load();
            journal = new DLWMarketTransactionJournal();
            journal.RecoverIfNeeded(inventory, dynastySession);
            executor = new DLWLocalMarketTransactionExecutor(cargo, LocalOffers, dynastySession, journal);
        }

        internal DLWMarketQuote GetQuote(int offerIndex, DLWMarketOperation operation, int quantity)
        {
            if (offerIndex < 0 || offerIndex >= LocalOffers.Length)
                return new DLWMarketQuote(operation, string.Empty, 0, 0);
            DLWMarketOffer offer = LocalOffers[offerIndex];
            int price = operation == DLWMarketOperation.Buy ? offer.BuyPrice : offer.SellPrice;
            return new DLWMarketQuote(operation, offer.ResourceId, quantity, price);
        }

        internal DLWMarketTransactionResult Execute(int offerIndex, DLWMarketOperation operation, int quantity)
        {
            if (offerIndex < 0 || offerIndex >= LocalOffers.Length || operation == DLWMarketOperation.ImperialOrder)
                return new DLWMarketTransactionResult(DLWMarketResultCode.OfferUnavailable,
                    new DLWMarketQuote(operation, string.Empty, 0, 0), "Торговое предложение недоступно.");
            DLWMarketOffer offer = LocalOffers[offerIndex];
            DLWMarketTransactionRequest request = new DLWMarketTransactionRequest(
                Guid.NewGuid().ToString("N"), offer.ResourceId, operation, quantity, LocalQuoteVersion);
            return executor.Execute(request);
        }

        internal DLWMarketTransactionResult CompleteStoneOrder()
        {
            DLWMarketQuote quote = new DLWMarketQuote(DLWMarketOperation.ImperialOrder,
                DLWSalvageInventoryState.StoneResourceId, StoneOrderAmount, 0);
            if (IsStoneOrderCompleted)
                return new DLWMarketTransactionResult(DLWMarketResultCode.OfferUnavailable, quote,
                    "Этот имперский заказ уже выполнен вашей династией.");
            if (inventory.GetResourceTotal(DLWSalvageInventoryState.StoneResourceId) < StoneOrderAmount)
                return new DLWMarketTransactionResult(DLWMarketResultCode.InsufficientCargo, quote,
                    "Для заказа требуется 10 камня в грузе капсулы.");
            string transactionId = Guid.NewGuid().ToString("N");
            journal.Begin(transactionId, DLWMarketOperation.ImperialOrder, inventory, dynastySession);
            if (!inventory.TryConsumeResource(DLWSalvageInventoryState.StoneResourceId, StoneOrderAmount))
            {
                journal.Rollback(inventory, dynastySession);
                return new DLWMarketTransactionResult(DLWMarketResultCode.OperationFailed, quote,
                    "Грузовая система не подтвердила передачу камня.");
            }
            if (!dynastySession.CompleteImperialStoneOrder(StoneOrderAmount, StoneOrderGloryReward,
                    StoneOrderReputationReward, out DynastyChronicleRecord record))
            {
                journal.Rollback(inventory, dynastySession);
                return new DLWMarketTransactionResult(DLWMarketResultCode.OperationFailed, quote,
                    "Заказ не подтверждён. Камень возвращён в капсулу.");
            }

            journal.Commit();
            return new DLWMarketTransactionResult(DLWMarketResultCode.Success, quote,
                "Заказ выполнен: +2 славы, +1 репутации.");
        }
    }
}
