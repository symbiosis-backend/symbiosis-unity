using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Server-authoritative shop and consumption presentation for Orhan's signature meal.</summary>
    [DisallowMultipleComponent]
    internal sealed class DLWOrhanMealRuntime : MonoBehaviour
    {
        private const string ShopPath = "/dynasty/world/crew-tavern/orhan-meals";
        private const string ConsumePath = "/dynasty/world/characters/orhan-meal";
        private const string MealArtPath = "DynastyLegacy/dlw_orhan_signature_meal_container_v1";
        private const string SimpleMealArtPath = "DynastyLegacy/dlw_orhan_simple_meal_container_v1";
        private const string MealAudioPath = "DynastyLegacy/tavern-eat-then-drink-10s";
        private const string SimpleCookingAudioPath = "DynastyLegacy/Audio/OrhanCooking5s";
        private const string SignatureCookingAudioPath = "DynastyLegacy/Audio/OrhanCooking15s";
        private const string Key = "dlw.lastlight.orhan_meal.";
        private const float RetryDelay = 2f;
        private static string pendingSession, pendingCharacter, pendingTransaction, pendingAction, pendingKind;
        private static string pendingBuySession, pendingBuyCharacter, pendingBuyTransaction;
        private static string pendingSellSession, pendingSellCharacter, pendingSellTransaction;
        private static string pendingBiomassSession, pendingBiomassCharacter, pendingBiomassTransaction;

        [Serializable] private sealed class ShopItemDto
        {
            public string itemId;
            public int packQuantity, maxStack, priceSolars, nutritionGain, consumeDurationSeconds;
        }

        [Serializable] private sealed class KitchenDto
        {
            public int pantryPortions, pantryCapacity, rawWarehouseAmount, batchInput, batchOutput, batchCookSeconds,
                remainingSeconds;
            public string phase;
        }

        [Serializable] private sealed class BiomassOfferDto
        {
            public string resourceId;
            public int packQuantity, reserveFloor, availableAmount, availablePacks, priceSolars,
                minPriceSolars, maxPriceSolars;
            public bool buyAvailable;
        }

        [Serializable] private sealed class ShopResponse
        {
            public bool success, duplicate;
            public string error;
            public double serverTimeUnix;
            public ShopItemDto item;
            public KitchenDto kitchen;
            public BiomassOfferDto biomassOffer;
            public DLWOnlineCapsuleCargoSnapshot cargo;
            public string resourceId;
            public int pantryPortions, inventoryPortions, sellPriceSolars, sellPackQuantity, pantryReservedOutput;
            public int quantity, priceSolars, rawWarehouseAmount;
            public bool sellAvailable;
            public long walletSolars, inventoryRevision;
        }

        [Serializable] private sealed class PurchaseRequest
        {
            public string connectionId, characterId, transactionId;
            public int expectedPriceSolars;
        }

        [Serializable] private sealed class ConsumeRequest
        {
            public string action, connectionId, characterId, transactionId;
        }

        [Serializable] private sealed class ActivityDto
        {
            public string transactionId, activityType, itemId, phase, animationCue, soundCue;
            public double phaseStartedAtUnix, phaseEndsAtUnix;
            public int remainingSeconds, cookingSeconds, consumeSeconds, totalDurationSeconds, nutritionGain,
                priceSolars, rawCost;
        }

        [Serializable] private sealed class ScrapBonusDto { public long expiresAtUnix; public int chancePercent,bonusAmount; }
        [Serializable] private sealed class ConsumeResponse
        {
            public bool success, duplicate;
            public string error, lastCompletedTransactionId, lastFailedTransactionId;
            public ActivityDto currentActivity;
            public ScrapBonusDto scrapBonus;
            public int food;
            public long inventoryRevision;
        }

        [Serializable] private sealed class WalletDto { public long solars, revision; }
        [Serializable] private sealed class WalletResponse { public bool success; public WalletDto wallet; }

        private enum Mode { Shop, Dining, Consume, Restaurant }
        private Mode mode;
        private RectTransform uiRoot;
        private string session, character, transactionId, buyTransactionId, sellTransactionId, biomassTransactionId;
        private bool requestInFlight, finishing;
        private string operationAction = "consume";
        private string mealKind = "signature";
        private float nextShopRefresh, unknownSince;

        // Shop presentation.
        private TMP_Text shopQuantity, shopPrice, shopStatus;
        private Button buyTab, sellTab, tradeButton;
        private RectTransform mealShopCard;
        private GameObject biomassShopCard;
        private TMP_Text biomassQuantity, biomassPrice;
        private Button biomassBuyButton;
        private ShopItemDto shopItem;
        private KitchenDto kitchen;
        private BiomassOfferDto biomassOffer;
        private int inventoryPortions, sellPriceSolars = 120, sellPackQuantity = 5;
        private bool sellAvailable, shopSelling;
        private bool shopSectionOpen;

        // Consume presentation.
        private RectTransform consumeFrame;
        private TMP_Text consumeStatus, countdown;
        private Image progress;
        private Button retryButton;
        private Button closeButton;
        private ActivityDto activity;
        private float activityDeadline;
        private DLWControlSuspension movementHold;
        private DLWPlayerCapsuleController player;
        private AudioSource audioSource;
        private Image consumeArt;
        private readonly Image[] steam = new Image[3];
        private string playingPhase;

        internal static void BuildShop(RectTransform body)
        {
            if (body == null || body.Find("OrhanMealShop") != null) return;
            RectTransform host = CreateRect(body, "OrhanMealShop");
            Stretch(host);
            DLWOrhanMealRuntime runtime = host.gameObject.AddComponent<DLWOrhanMealRuntime>();
            runtime.mode = Mode.Shop;
            runtime.uiRoot = body;
            runtime.BuildShopUi(host);
        }

        internal static bool TryBackFromShop(RectTransform body)
        {
            if (body == null) return false;
            DLWOrhanMealRuntime runtime = body.GetComponentInChildren<DLWOrhanMealRuntime>(true);
            if (runtime == null || runtime.mode != Mode.Shop) return false;
            if (runtime.requestInFlight) return true;
            if (!runtime.shopSectionOpen) return false;
            runtime.shopSectionOpen = false;
            runtime.RenderShop();
            return true;
        }

        internal static void BuildDining(RectTransform body)
        {
            if (body == null || body.Find("OrhanMealDining") != null) return;
            RectTransform host = CreateRect(body, "OrhanMealDining");
            Stretch(host);
            DLWOrhanMealRuntime runtime = host.gameObject.AddComponent<DLWOrhanMealRuntime>();
            runtime.mode = Mode.Dining;
            runtime.uiRoot = body;
            runtime.BuildDiningUi(host);
        }

        internal static void Consume(RectTransform uiRoot)
        {
            if (uiRoot == null) return;
            DLWOrhanMealRuntime existing = uiRoot.GetComponentInChildren<DLWOrhanMealRuntime>(true);
            if (existing != null && existing.mode == Mode.Consume)
            {
                if (existing.consumeFrame != null) existing.consumeFrame.SetAsLastSibling();
                return;
            }

            RectTransform host = CreateRect(uiRoot, "OrhanMealConsumption");
            Stretch(host);
            DLWOrhanMealRuntime runtime = host.gameObject.AddComponent<DLWOrhanMealRuntime>();
            runtime.mode = Mode.Consume;
            runtime.uiRoot = uiRoot;
            runtime.operationAction = "consume";
            runtime.mealKind = "signature";
            runtime.BeginConsumption();
        }

        private static void OrderRestaurant(RectTransform source, string action, string kind)
        {
            if (source == null) return;
            RectTransform root = source.GetComponentInParent<Canvas>()?.rootCanvas.transform as RectTransform ?? source;
            foreach (DLWOrhanMealRuntime existing in root.GetComponentsInChildren<DLWOrhanMealRuntime>(true))
            {
                if (existing.mode != Mode.Consume && existing.mode != Mode.Restaurant) continue;
                if (existing.consumeFrame != null) existing.consumeFrame.SetAsLastSibling();
                return;
            }
            RectTransform host = CreateRect(root, "OrhanRestaurantMeal");
            Stretch(host);
            DLWOrhanMealRuntime runtime = host.gameObject.AddComponent<DLWOrhanMealRuntime>();
            runtime.mode = Mode.Restaurant;
            runtime.uiRoot = root;
            runtime.operationAction = action;
            runtime.mealKind = kind;
            runtime.BeginConsumption();
        }

        private void BuildDiningUi(RectTransform body)
        {
            AddDiningCard("Simple", "simple", SimpleMealArtPath, .025f, .49f, "order_simple");
            AddDiningCard("Signature", "signature", MealArtPath, .51f, .975f, "order_signature");

            void AddDiningCard(string name, string kind, string artPath, float left, float right, string action)
            {
                Image card = CreateImage(body, name + "Card", null, new Color(.06f, .035f, .025f, .74f));
                card.raycastTarget = true;
                DLWPhoneHudStyle.GlassPanel(card, 24f);
                SetAnchors(card.rectTransform, new Vector2(left, .05f), new Vector2(right, .96f));
                bool signature = kind == "signature";
                TMP_Text heading = Label(card.transform, "Title", T(kind + ".name"), 42f,
                    new Vector2(.06f,.82f), new Vector2(.94f,.96f));
                heading.fontStyle=FontStyles.Bold;
                heading.alignment=TextAlignmentOptions.Center;
                heading.color=new Color(1f,.76f,.42f);
                Image art=CreateImage(card.rectTransform,"MealArt",global::DownloadedResources.Load<Sprite>(artPath));
                SetAnchors(art.rectTransform,new Vector2(.025f,.27f),new Vector2(.54f,.83f));
                Image benefit=CreateImage(card.rectTransform,"NutritionBadge",null,new Color(.025f,.095f,.065f,.70f));
                SetAnchors(benefit.rectTransform,new Vector2(.55f,.48f),new Vector2(.94f,.81f));
                DLWPhoneHudStyle.Round(benefit,16f,new Color(.24f,.50f,.36f,.45f));
                benefit.raycastTarget=false;
                var nutrition=Label(card.transform,"Nutrition","+"+(signature ? 40 : 20),56f,
                    new Vector2(.55f,.61f),new Vector2(.94f,.81f));
                nutrition.fontStyle=FontStyles.Bold;
                nutrition.alignment=TextAlignmentOptions.Center;
                nutrition.color=new Color(.44f,.90f,.55f);
                var foodLabel=Label(card.transform,"NutritionLabel",T("nutrition_label"),27f,
                    new Vector2(.55f,.50f),new Vector2(.94f,.62f));
                foodLabel.alignment=TextAlignmentOptions.Center;
                var times=Label(card.transform,"Times",GameLocalization.Format(Key+"dining_times",signature ? 15 : 5,10),29f,
                    new Vector2(.55f,.28f),new Vector2(.94f,.47f));
                times.alignment=TextAlignmentOptions.Center;
                times.color=new Color(.87f,.82f,.72f);
                if(signature)
                {
                    SetAnchors(art.rectTransform,new Vector2(.025f,.34f),new Vector2(.54f,.83f));
                    SetAnchors(times.rectTransform,new Vector2(.55f,.34f),new Vector2(.94f,.49f));
                    var effect=Label(card.transform,"ScrapBonus",T("scrap_bonus_short"),23f,
                        new Vector2(.04f,.23f),new Vector2(.96f,.33f));
                    effect.alignment=TextAlignmentOptions.Center;
                    effect.color=new Color(1f,.79f,.36f);
                }
                Button order=DLWObjectWindowUi.Button(card.rectTransform,"Order",T("order_action"),
                    ()=>OrderRestaurant(body,action,kind),new Vector2(.07f,.055f),new Vector2(.93f,.22f));
                DLWPhoneHudStyle.StationButton(order);
                TMP_Text orderText=order.GetComponentInChildren<TMP_Text>();
                SetAnchors(orderText.rectTransform,new Vector2(.06f,.08f),new Vector2(.60f,.92f));
                orderText.enableAutoSizing=true;
                orderText.fontSizeMin=28f; orderText.fontSizeMax=40f;
                orderText.fontStyle=FontStyles.Bold;
                orderText.color=new Color(.94f,.94f,.89f);
                var priceGroup=CreateRect(order.transform,"PriceGroup");
                SetAnchors(priceGroup,new Vector2(.61f,.15f),new Vector2(.94f,.85f));
                var layout=priceGroup.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.childAlignment=TextAnchor.MiddleCenter;
                layout.spacing=8f;
                layout.childControlWidth=layout.childControlHeight=true;
                layout.childForceExpandWidth=layout.childForceExpandHeight=false;
                Image coin=CreateImage(priceGroup,"CurrencyIcon",global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath));
                coin.raycastTarget=false;
                var coinSize=coin.gameObject.AddComponent<LayoutElement>();
                coinSize.preferredWidth=coinSize.preferredHeight=42f;
                coinSize.minWidth=coinSize.minHeight=32f;
                var price=Label(priceGroup,"Price",signature ? "20" : "10",36f,Vector2.zero,Vector2.one);
                price.fontStyle=FontStyles.Bold;
                price.alignment=TextAlignmentOptions.MidlineLeft;
                price.color=new Color(1f,.79f,.36f);
                price.raycastTarget=false;
                var amountSize=price.gameObject.AddComponent<LayoutElement>();
                amountSize.preferredWidth=62f; amountSize.preferredHeight=46f;

            }
        }

        private void BuildShopUi(RectTransform body)
        {
            buyTab = DLWObjectWindowUi.StationMenuCard(body, "BuySection", GameLocalization.Text("dlw.lastlight.shop.buy_tab"),
                string.Empty, "shop-buy", () => SetShopTab(false), .57f, .80f);
            sellTab = DLWObjectWindowUi.StationMenuCard(body, "SellSection", GameLocalization.Text("dlw.lastlight.shop.sell_tab"),
                string.Empty, "shop-sell", () => SetShopTab(true), .27f, .50f);

            Image card = CreateImage(body, "MealListing", null, new Color(.055f, .034f, .025f, .82f));
            card.raycastTarget = true;
            DLWPhoneHudStyle.GlassPanel(card, 24f);
            mealShopCard = card.rectTransform;
            SetAnchors(card.rectTransform, new Vector2(.04f, .50f), new Vector2(.80f, .82f));

            Image art = CreateImage(card.rectTransform, "MealArt", global::DownloadedResources.Load<Sprite>(MealArtPath));
            SetAnchors(art.rectTransform, new Vector2(.035f, .21f), new Vector2(.28f, .90f));
            TMP_Text title = Label(card.transform, "MealName", T("title"), 42f,
                new Vector2(.31f, .68f), new Vector2(.96f, .92f));
            title.fontStyle = FontStyles.Bold;
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.color = new Color(1f, .76f, .42f);
            TMP_Text pack = Label(card.transform, "Pack", string.Empty, 30f,
                new Vector2(.31f, .48f), new Vector2(.96f, .68f));
            pack.alignment = TextAlignmentOptions.MidlineLeft;
            pack.color = new Color(.88f, .84f, .76f);
            shopQuantity = Label(card.transform, "Quantity", string.Empty, 27f,
                new Vector2(.31f, .29f), new Vector2(.96f, .49f));
            shopQuantity.alignment = TextAlignmentOptions.MidlineLeft;
            shopQuantity.color = new Color(.51f, .91f, .66f);

            RectTransform priceGroup = CreateRect(card.rectTransform, "PriceGroup");
            SetAnchors(priceGroup, new Vector2(.31f, .06f), new Vector2(.54f, .27f));
            Image coin = CreateImage(priceGroup, "CurrencyIcon", global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath));
            SetAnchors(coin.rectTransform, new Vector2(.02f, .14f), new Vector2(.34f, .86f));
            shopPrice = Label(priceGroup, "Price", "—", 38f, new Vector2(.38f, 0f), Vector2.one);
            shopPrice.fontStyle = FontStyles.Bold;
            shopPrice.alignment = TextAlignmentOptions.MidlineLeft;
            shopPrice.color = new Color(1f, .79f, .36f);

            tradeButton = DLWObjectWindowUi.Button(card.rectTransform, "TradeMealPack", string.Empty, Buy,
                new Vector2(.57f, .055f), new Vector2(.95f, .27f));
            DLWPhoneHudStyle.StationButton(tradeButton);
            TMP_Text tradeLabel = tradeButton.GetComponentInChildren<TMP_Text>();
            tradeLabel.fontSizeMin = 25f;
            tradeLabel.fontSizeMax = 38f;
            tradeButton.interactable = false;

            Image biomassCard = CreateImage(body, "BiomassListing", null, new Color(.035f, .065f, .035f, .82f));
            biomassCard.raycastTarget = true;
            DLWPhoneHudStyle.GlassPanel(biomassCard, 24f);
            SetAnchors(biomassCard.rectTransform, new Vector2(.04f, .18f), new Vector2(.80f, .48f));
            biomassShopCard = biomassCard.gameObject;
            Image biomassArt = CreateImage(biomassCard.rectTransform, "BiomassArt",
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_crop_biomass_v1"));
            SetAnchors(biomassArt.rectTransform, new Vector2(.04f, .12f), new Vector2(.28f, .88f));
            TMP_Text biomassTitle = Label(biomassCard.transform, "Title",
                GameLocalization.Text("dlw.lastlight.shop.biomass_name"), 40f,
                new Vector2(.31f, .62f), new Vector2(.96f, .91f));
            biomassTitle.fontStyle = FontStyles.Bold;
            biomassTitle.alignment = TextAlignmentOptions.MidlineLeft;
            biomassTitle.color = new Color(.64f, .91f, .55f);
            TMP_Text biomassPack = Label(biomassCard.transform, "Pack",
                GameLocalization.Text("dlw.lastlight.shop.biomass_loading"), 28f,
                new Vector2(.31f, .42f), new Vector2(.96f, .64f));
            biomassPack.alignment = TextAlignmentOptions.MidlineLeft;
            biomassPack.color = new Color(.87f, .84f, .74f);
            biomassQuantity = Label(biomassCard.transform, "Quantity", string.Empty, 26f,
                new Vector2(.31f, .22f), new Vector2(.96f, .44f));
            biomassQuantity.alignment = TextAlignmentOptions.MidlineLeft;
            biomassQuantity.color = new Color(.64f, .91f, .55f);
            RectTransform biomassPriceGroup = CreateRect(biomassCard.rectTransform, "PriceGroup");
            SetAnchors(biomassPriceGroup, new Vector2(.31f, .04f), new Vector2(.54f, .25f));
            Image biomassCoin = CreateImage(biomassPriceGroup, "CurrencyIcon",
                global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath));
            SetAnchors(biomassCoin.rectTransform, new Vector2(.02f, .14f), new Vector2(.34f, .86f));
            biomassPrice = Label(biomassPriceGroup, "Price", "—", 38f,
                new Vector2(.38f, 0f), Vector2.one);
            biomassPrice.fontStyle = FontStyles.Bold;
            biomassPrice.alignment = TextAlignmentOptions.MidlineLeft;
            biomassPrice.color = new Color(1f, .79f, .36f);
            biomassBuyButton = DLWObjectWindowUi.Button(biomassCard.rectTransform, "BuyBiomass", 
                GameLocalization.Text("dlw.lastlight.shop.buy_action"), BeginBiomassBuy,
                new Vector2(.57f, .04f), new Vector2(.95f, .25f));
            DLWPhoneHudStyle.StationButton(biomassBuyButton);
            biomassBuyButton.interactable = false;

            shopStatus = Label(body, "Status", string.Empty, 24f,
                new Vector2(.04f, .035f), new Vector2(.80f, .15f));
            shopStatus.alignment = TextAlignmentOptions.Center;
            session = ProfileService.GetCurrentSessionToken();
            character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (session == pendingBuySession && character == pendingBuyCharacter && !string.IsNullOrEmpty(pendingBuyTransaction))
            {
                buyTransactionId = pendingBuyTransaction;
                StartCoroutine(TradeUntilKnown(false));
            }
            else if (session == pendingSellSession && character == pendingSellCharacter &&
                !string.IsNullOrEmpty(pendingSellTransaction))
            {
                shopSelling = true;
                sellTransactionId = pendingSellTransaction;
                StartCoroutine(TradeUntilKnown(true));
            }
            else if (session == pendingBiomassSession && character == pendingBiomassCharacter &&
                !string.IsNullOrEmpty(pendingBiomassTransaction))
            {
                biomassTransactionId = pendingBiomassTransaction;
                StartCoroutine(BiomassBuyUntilKnown());
            }
            else StartCoroutine(LoadShop());
            // Background stock loading must not select a shop section.
            RenderShop();
        }

        private IEnumerator LoadShop()
        {
            if (requestInFlight) yield break;
            requestInFlight = true;
            if (shopItem == null) shopStatus.text = GameLocalization.Text("dlw.lastlight.shop.loading");
            string capturedSession = ProfileService.GetCurrentSessionToken();
            string activeCharacter = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string path = ShopPath + (string.IsNullOrEmpty(activeCharacter) ? string.Empty :
                "?characterId=" + UnityWebRequest.EscapeURL(activeCharacter));
            using UnityWebRequest request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path));
            Prepare(request, capturedSession);
            yield return request.SendWebRequest();
            requestInFlight = false;
            nextShopRefresh = Time.unscaledTime + 5f;
            if (!SameSession(capturedSession)) yield break;
            ShopResponse response = Parse<ShopResponse>(request);
            if (BackendEndpoints.RequestFailed(request) || response == null || !response.success || response.item == null)
            {
                shopStatus.text = ShopErrorText(response?.error);
                shopStatus.color = new Color(1f, .4f, .32f);
                yield break;
            }
            ApplyShopResponse(response);
            shopStatus.text = string.Empty;
            shopStatus.color = Color.white;
            RenderShop();
        }

        private void RenderShop()
        {
            int stock = kitchen != null ? kitchen.pantryPortions : 0;
            int buyPack = shopItem != null && shopItem.packQuantity > 0 ? shopItem.packQuantity : 5;
            int activePack = shopSelling ? Mathf.Max(1, sellPackQuantity) : buyPack;
            int activePrice = shopSelling ? Mathf.Max(0, sellPriceSolars) : (shopItem?.priceSolars ?? 100);
            Transform card = transform.Find("MealListing");
            TMP_Text pack = card?.Find("Pack")?.GetComponent<TMP_Text>();
            if (pack != null) pack.text = GameLocalization.Format("dlw.lastlight.shop.pack", activePack);
            if (shopQuantity != null) shopQuantity.text = GameLocalization.Format(shopSelling
                ? "dlw.lastlight.shop.inventory_quantity" : "dlw.lastlight.shop.stock_quantity",
                shopSelling ? inventoryPortions : stock);
            if (shopPrice != null) shopPrice.text = activePrice.ToString();
            SetButtonText(tradeButton, GameLocalization.Text(shopSelling
                ? "dlw.lastlight.shop.sell_action" : "dlw.lastlight.shop.buy_action"));
            if (tradeButton != null) tradeButton.interactable = !requestInFlight && shopItem != null &&
                (shopSelling ? sellAvailable && inventoryPortions >= activePack : stock >= activePack);
            if (buyTab != null) { buyTab.gameObject.SetActive(!shopSectionOpen); buyTab.interactable = !requestInFlight; }
            if (sellTab != null) { sellTab.gameObject.SetActive(!shopSectionOpen); sellTab.interactable = !requestInFlight; }
            if (mealShopCard != null) mealShopCard.gameObject.SetActive(shopSectionOpen);
            if (biomassShopCard != null) biomassShopCard.SetActive(shopSectionOpen && !shopSelling);
            if (biomassOffer != null)
            {
                TMP_Text biomassPack = biomassShopCard?.transform.Find("Pack")?.GetComponent<TMP_Text>();
                if (biomassPack != null) biomassPack.text = GameLocalization.Format(
                    "dlw.lastlight.shop.biomass_pack", biomassOffer.packQuantity);
                if (biomassQuantity != null) biomassQuantity.text = GameLocalization.Format(
                    "dlw.lastlight.shop.biomass_stock", biomassOffer.availableAmount);
                if (biomassPrice != null) biomassPrice.text = biomassOffer.priceSolars > 0
                    ? biomassOffer.priceSolars.ToString() : "—";
            }
            if (biomassBuyButton != null) biomassBuyButton.interactable = !requestInFlight && !shopSelling &&
                biomassOffer != null && biomassOffer.buyAvailable && biomassOffer.priceSolars > 0 &&
                biomassOffer.availableAmount >= biomassOffer.packQuantity;
        }

        private void SetShopTab(bool selling)
        {
            if (requestInFlight) return;
            shopSectionOpen = true;
            shopSelling = selling;
            shopStatus.text = string.Empty;
            RenderShop();
        }

        private void Buy()
        {
            if (requestInFlight || shopItem == null) return;
            BeginTrade(shopSelling);
        }

        private void BeginTrade(bool selling)
        {
            session = ProfileService.GetCurrentSessionToken();
            character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (string.IsNullOrWhiteSpace(session) || string.IsNullOrWhiteSpace(character))
            {
                shopStatus.text = ShopErrorText("invalid-session");
                return;
            }
            string value = Guid.NewGuid().ToString("N");
            if (selling)
            {
                sellTransactionId = value;
                pendingSellSession = session;
                pendingSellCharacter = character;
                pendingSellTransaction = value;
            }
            else
            {
                buyTransactionId = value;
                pendingBuySession = session;
                pendingBuyCharacter = character;
                pendingBuyTransaction = value;
            }
            StartCoroutine(TradeUntilKnown(selling));
        }

        private IEnumerator TradeUntilKnown(bool selling)
        {
            requestInFlight = true;
            shopSelling = selling;
            RenderShop();
            do
            {
                shopStatus.color = new Color(1f, .76f, .42f);
                shopStatus.text = GameLocalization.Text(selling
                    ? "dlw.lastlight.shop.selling" : "dlw.lastlight.shop.buying");
                string activeTransaction = selling ? sellTransactionId : buyTransactionId;
                PurchaseRequest payload = new PurchaseRequest
                {
                    connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                    characterId = character,
                    transactionId = activeTransaction
                };
                ShopResponse response = null;
                bool unknown = false;
                yield return Post<PurchaseRequest, ShopResponse>(ShopPath + (selling ? "/sell" : "/buy"), payload,
                    session, (request, value) =>
                {
                    response = value;
                    unknown = IsUnknown(request, value?.error);
                });
                if (!SameScope()) yield break;
                if (unknown)
                {
                    shopStatus.text = GameLocalization.Text("dlw.lastlight.shop.network_retry");
                    yield return new WaitForSecondsRealtime(RetryDelay);
                    continue;
                }
                if (response?.success == true)
                {
                    if (selling) { ClearPendingSell(); sellTransactionId = null; }
                    else { ClearPendingBuy(); buyTransactionId = null; }
                    if (kitchen != null) kitchen.pantryPortions = response.pantryPortions;
                    shopStatus.color = new Color(.48f, .91f, .62f);
                    shopStatus.text = GameLocalization.Text(selling
                        ? "dlw.lastlight.shop.sold" : "dlw.lastlight.shop.bought");
                    RefreshPlayerState();
                    yield return RefreshWallet();
                    yield return LoadShopAfterMutation();
                }
                else
                {
                    if (selling) { ClearPendingSell(); sellTransactionId = null; }
                    else { ClearPendingBuy(); buyTransactionId = null; }
                    shopStatus.color = new Color(1f, .4f, .32f);
                    shopStatus.text = ShopErrorText(response?.error);
                }
                break;
            } while (true);
            requestInFlight = false;
            RenderShop();
        }

        private void BeginBiomassBuy()
        {
            if (requestInFlight || biomassOffer == null || biomassOffer.priceSolars <= 0) return;
            session = ProfileService.GetCurrentSessionToken();
            character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (string.IsNullOrWhiteSpace(session) || string.IsNullOrWhiteSpace(character))
            {
                shopStatus.text = ShopErrorText("invalid-session");
                return;
            }
            biomassTransactionId = Guid.NewGuid().ToString("N");
            pendingBiomassSession = session;
            pendingBiomassCharacter = character;
            pendingBiomassTransaction = biomassTransactionId;
            StartCoroutine(BiomassBuyUntilKnown());
        }

        private IEnumerator BiomassBuyUntilKnown()
        {
            requestInFlight = true;
            shopSelling = false;
            RenderShop();
            do
            {
                shopStatus.color = new Color(1f, .76f, .42f);
                shopStatus.text = GameLocalization.Text("dlw.lastlight.shop.biomass_buying");
                PurchaseRequest payload = new PurchaseRequest
                {
                    connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                    characterId = character,
                    transactionId = biomassTransactionId,
                    expectedPriceSolars = biomassOffer.priceSolars
                };
                ShopResponse response = null;
                bool unknown = false;
                yield return Post<PurchaseRequest, ShopResponse>(ShopPath + "/biomass/buy", payload, session,
                    (request, value) =>
                    {
                        response = value;
                        unknown = IsUnknown(request, value?.error);
                    });
                if (!SameScope()) yield break;
                if (unknown)
                {
                    shopStatus.text = GameLocalization.Text("dlw.lastlight.shop.network_retry");
                    yield return new WaitForSecondsRealtime(RetryDelay);
                    continue;
                }
                if (response?.success == true)
                {
                    ClearPendingBiomass();
                    biomassTransactionId = null;
                    if (response.cargo != null) DLWOnlineCapsuleCargoRuntime.Apply(response.cargo);
                    shopStatus.color = new Color(.48f, .91f, .62f);
                    shopStatus.text = GameLocalization.Format("dlw.lastlight.shop.biomass_bought",
                        response.quantity > 0 ? response.quantity : biomassOffer.packQuantity);
                    yield return RefreshWallet();
                    yield return LoadShopAfterMutation();
                }
                else
                {
                    ClearPendingBiomass();
                    biomassTransactionId = null;
                    shopStatus.color = new Color(1f, .4f, .32f);
                    if (response?.biomassOffer != null) biomassOffer = response.biomassOffer;
                    shopStatus.text = ShopErrorText(response?.error);
                }
                break;
            } while (true);
            requestInFlight = false;
            RenderShop();
        }

        private IEnumerator LoadShopAfterMutation()
        {
            using UnityWebRequest request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, ShopPath));
            Prepare(request, session);
            yield return request.SendWebRequest();
            ShopResponse response = Parse<ShopResponse>(request);
            if (SameScope() && !BackendEndpoints.RequestFailed(request) && response?.success == true)
                ApplyShopResponse(response);
        }

        private void ApplyShopResponse(ShopResponse response)
        {
            if (response == null) return;
            shopItem = response.item ?? shopItem;
            kitchen = response.kitchen ?? kitchen;
            biomassOffer = response.biomassOffer ?? biomassOffer;
            inventoryPortions = Mathf.Max(0, response.inventoryPortions);
            if (response.sellPriceSolars > 0) sellPriceSolars = response.sellPriceSolars;
            if (response.sellPackQuantity > 0) sellPackQuantity = response.sellPackQuantity;
            sellAvailable = response.sellAvailable;
        }

        private void BeginConsumption()
        {
            session = ProfileService.GetCurrentSessionToken();
            character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (session == pendingSession && character == pendingCharacter && operationAction == pendingAction)
            {
                transactionId = pendingTransaction;
                mealKind = pendingKind ?? mealKind;
            }
            BuildConsumeUi();
            if (string.IsNullOrWhiteSpace(session) || string.IsNullOrWhiteSpace(character))
            {
                Fail("invalid-session", false);
                return;
            }
            StartCoroutine(ConsumeFlow());
        }

        private void BuildConsumeUi()
        {
            string titleKey = mode == Mode.Restaurant ? mealKind + ".progress_title" : "eating_title";
            consumeFrame = DLWObjectWindowUi.Frame(uiRoot, "OrhanMealProgress", T(titleKey), CloseConsumption,
                copper: true);
            consumeFrame.anchorMin = new Vector2(.18f, .16f);
            consumeFrame.anchorMax = new Vector2(.82f, .84f);
            consumeFrame.offsetMin = consumeFrame.offsetMax = Vector2.zero;
            DLWObjectWindowUi.CenterStationTitle(consumeFrame);
            closeButton = consumeFrame.Find("CloseBounds/Close")?.GetComponent<Button>();
            if (closeButton != null) closeButton.gameObject.SetActive(false);

            consumeArt = CreateImage(consumeFrame, "MealPlate", global::DownloadedResources.Load<Sprite>(
                mealKind == "simple" ? SimpleMealArtPath : MealArtPath));
            SetAnchors(consumeArt.rectTransform, new Vector2(.24f, .34f), new Vector2(.76f, .77f));
            RectTransform steamRoot = CreateRect(consumeFrame, "WarmSteam");
            SetAnchors(steamRoot, new Vector2(.30f, .57f), new Vector2(.70f, .80f));
            for (int i = 0; i < steam.Length; i++)
            {
                steam[i] = CreateImage(steamRoot, "Steam" + (i + 1), null,
                    new Color(1f, .76f, .48f, 0f));
                RectTransform puff = steam[i].rectTransform;
                puff.anchorMin = puff.anchorMax = new Vector2(.5f, 0f);
                puff.pivot = new Vector2(.5f, 0f);
                puff.sizeDelta = new Vector2(7f + i * 2f, 28f + i * 5f);
                DLWPhoneHudStyle.Round(steam[i], 8f, steam[i].color);
                steam[i].raycastTarget = false;
            }
            consumeStatus = Label(consumeFrame, "Status", T("checking"), 29f,
                new Vector2(.08f, .22f), new Vector2(.92f, .35f));
            consumeStatus.alignment = TextAlignmentOptions.Center;

            Image track = CreateImage(consumeFrame, "ProgressTrack", null, new Color(.035f, .10f, .14f));
            SetAnchors(track.rectTransform, new Vector2(.12f, .145f), new Vector2(.88f, .195f));
            progress = CreateImage(track.rectTransform, "Fill", null, new Color(.48f, .91f, .62f));
            SetAnchors(progress.rectTransform, Vector2.zero, new Vector2(0f, 1f));
            countdown = Label(consumeFrame, "Countdown", string.Empty, 28f,
                new Vector2(.10f, .055f), new Vector2(.90f, .14f));
            countdown.alignment = TextAlignmentOptions.Center;

            retryButton = DLWObjectWindowUi.Button(consumeFrame, "Retry", T("retry"), RetryConsumption,
                new Vector2(.32f, .045f), new Vector2(.68f, .17f));
            DLWPhoneHudStyle.StationButton(retryButton);
            retryButton.gameObject.SetActive(false);

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.volume = .65f;
            audioSource.clip = global::DownloadedResources.Load<AudioClip>(MealAudioPath);
            AppSettings.OnSoundChanged += OnSoundChanged;
        }

        private IEnumerator ConsumeFlow()
        {
            requestInFlight = true;
            ConsumeResponse state = null;
            bool stateUnknown = false;
            yield return SendConsume("state", null, (request, response) =>
            {
                state = response;
                stateUnknown = IsUnknown(request, response?.error);
            });
            if (!SameScope()) yield break;
            if (stateUnknown || state == null || !state.success)
            {
                requestInFlight = false;
                Fail(state?.error ?? "network-error", true);
                yield break;
            }

            if (state.currentActivity != null &&
                (state.currentActivity.phase == "cooking" || state.currentActivity.phase == "consuming"))
            {
                transactionId = state.currentActivity.transactionId;
                ApplyActivity(state.currentActivity);
            }
            else
            {
                if (string.IsNullOrEmpty(transactionId)) transactionId = Guid.NewGuid().ToString("N");
                RememberPending();
                AcquireMovement();
            }

            while (SameScope() && !finishing)
            {
                if (activity == null)
                {
                    ConsumeResponse response = null;
                    bool unknown = false;
                    yield return SendConsume(operationAction, transactionId, (request, value) =>
                    {
                        response = value;
                        unknown = IsUnknown(request, value?.error);
                    });
                    if (!SameScope()) yield break;
                    if (unknown)
                    {
                        if (unknownSince <= 0f) unknownSince = Time.unscaledTime;
                        consumeStatus.text = T("network_retry");
                        if (Time.unscaledTime - unknownSince >= 30f)
                        {
                            PauseUnknown();
                            yield break;
                        }
                        yield return new WaitForSecondsRealtime(RetryDelay);
                        continue; // Retry the same transaction id until its outcome is known.
                    }
                    unknownSince = 0f;
                    if (IsCompleted(response)) { yield return CompleteConsumption(response); yield break; }
                    if (response?.success != true || IsFailed(response))
                    {
                        requestInFlight = false;
                        Fail(response?.error, true);
                        yield break;
                    }
                    if (response.currentActivity != null) ApplyActivity(response.currentActivity);
                    else
                    {
                        consumeStatus.text = T("network_retry");
                        yield return new WaitForSecondsRealtime(RetryDelay);
                        continue;
                    }
                }

                yield return new WaitForSecondsRealtime(.75f);
                ConsumeResponse poll = null;
                bool pollUnknown = false;
                yield return SendConsume("state", null, (request, value) =>
                {
                    poll = value;
                    pollUnknown = IsUnknown(request, value?.error);
                });
                if (!SameScope()) yield break;
                if (pollUnknown)
                {
                    if (unknownSince <= 0f) unknownSince = Time.unscaledTime;
                    consumeStatus.text = T("network_retry");
                    if (Time.unscaledTime - unknownSince >= 30f)
                    {
                        PauseUnknown();
                        yield break;
                    }
                    continue;
                }
                unknownSince = 0f;
                if (IsCompleted(poll)) { yield return CompleteConsumption(poll); yield break; }
                if (IsFailed(poll))
                {
                    requestInFlight = false;
                    Fail(poll.error, true);
                    yield break;
                }
                if (poll?.success == true && poll.currentActivity != null) ApplyActivity(poll.currentActivity);
                else if (poll?.success == true) activity = null; // Re-submit the same id to resolve a known gap.
            }
        }

        private void ApplyActivity(ActivityDto value)
        {
            if (value == null) return;
            string previousPhase = activity?.phase;
            activity = value;
            if (!string.IsNullOrEmpty(value.transactionId)) transactionId = value.transactionId;
            if (value.activityType == "restaurant_simple") mealKind = "simple";
            else if (value.activityType == "restaurant_signature" || value.activityType == "bag_signature")
                mealKind = "signature";
            operationAction = value.activityType == "restaurant_simple" ? "order_simple" :
                value.activityType == "restaurant_signature" ? "order_signature" : "consume";
            RememberPending();
            int duration = PhaseDuration(value);
            activityDeadline = Time.unscaledTime + Mathf.Clamp(value.remainingSeconds, 0, duration);
            AcquireMovement();
            retryButton.gameObject.SetActive(false);
            consumeStatus.color = new Color(.95f, .95f, .91f);
            consumeStatus.text = T(value.phase == "cooking" ? "cooking" : "eating");
            TMP_Text frameTitle = consumeFrame != null ? consumeFrame.Find("Title")?.GetComponent<TMP_Text>() : null;
            if (frameTitle != null) frameTitle.text = T(value.phase == "cooking"
                ? mealKind + ".progress_title" : "eating_title");
            if (consumeArt != null)
                consumeArt.sprite = global::DownloadedResources.Load<Sprite>(mealKind == "simple" ? SimpleMealArtPath : MealArtPath);
            if (!string.Equals(previousPhase, value.phase, StringComparison.Ordinal) || playingPhase != value.phase)
                StartPhaseAudio(value.phase, duration, value.remainingSeconds);
        }

        private void AcquireMovement()
        {
            if (movementHold != null) return;
            player = UnityEngine.Object.FindAnyObjectByType<DLWPlayerCapsuleController>();
            player?.HoldPosition();
            movementHold = DLWControlSuspension.Acquire(player);
        }

        private void StartPhaseAudio(string phase, int duration, int remaining)
        {
            if (audioSource == null) return;
            AudioClip clip = global::DownloadedResources.Load<AudioClip>(phase == "cooking"
                ? (mealKind == "simple" ? SimpleCookingAudioPath : SignatureCookingAudioPath)
                : MealAudioPath);
            if (clip == null) return;
            audioSource.Stop();
            audioSource.clip = clip;
            playingPhase = phase;
            if (AppSettings.I != null && !AppSettings.I.SoundEnabled) return;
            float elapsed = Mathf.Clamp(duration - remaining, 0f, duration);
            audioSource.time = Mathf.Min(Mathf.Max(0f, audioSource.clip.length - .05f), elapsed % audioSource.clip.length);
            audioSource.Play();
        }

        private void Update()
        {
            if (mode == Mode.Shop)
            {
                if (!requestInFlight && Time.unscaledTime >= nextShopRefresh) StartCoroutine(LoadShop());
                return;
            }
            if ((mode == Mode.Consume || mode == Mode.Restaurant) && !finishing && !SameScope())
            {
                Destroy(gameObject);
                return;
            }
            if ((mode != Mode.Consume && mode != Mode.Restaurant) || activity == null || consumeFrame == null) return;
            int duration = PhaseDuration(activity);
            float remaining = Mathf.Max(0f, activityDeadline - Time.unscaledTime);
            float done = 1f - Mathf.Clamp01(remaining / duration);
            SetAnchors(progress.rectTransform, Vector2.zero, new Vector2(Mathf.Min(.995f, done), 1f));
            AnimateMealPresentation(activity.phase);
            countdown.text = GameLocalization.Format(Key + "countdown", Mathf.CeilToInt(remaining));
            if (audioSource != null && AppSettings.I != null && !AppSettings.I.SoundEnabled) audioSource.Stop();
        }

        private IEnumerator CompleteConsumption(ConsumeResponse response)
        {
            finishing = true;
            requestInFlight = false;
            ClearPending();
            ReleasePresentation();
            if(response?.scrapBonus != null && response.scrapBonus.expiresAtUnix > DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                UnityEngine.Object.FindAnyObjectByType<DLWSalvageInventoryHud>()?.ShowNotice(
                    T("scrap_bonus"),new Color(1f,.78f,.43f));
            RefreshPlayerState();
            yield return DLWCharacterNeedsService.Fetch(character, _ => { });
            yield return RefreshWallet();
            Destroy(gameObject);
        }

        private void AnimateMealPresentation(string phase)
        {
            if (consumeArt == null) return;
            float time = Time.unscaledTime;
            bool cooking = phase == "cooking";
            if (cooking)
            {
                consumeArt.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(time * 2.2f) * .018f);
                consumeArt.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.45f) * 1.25f);
                for (int i = 0; i < steam.Length; i++)
                {
                    if (steam[i] == null) continue;
                    steam[i].gameObject.SetActive(true);
                    float rise = Mathf.Repeat(time * .31f + i * .34f, 1f);
                    steam[i].rectTransform.anchoredPosition = new Vector2(
                        (i - 1) * 34f + Mathf.Sin(time * 1.8f + i * 2.1f) * 11f, rise * 82f);
                    steam[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f,
                        Mathf.Sin(time * 1.25f + i) * 7f);
                    Color warm = new Color(1f, .76f, .48f, Mathf.Sin(rise * Mathf.PI) * .48f);
                    steam[i].color = warm;
                }
            }
            else
            {
                float bite = Mathf.Sin(Mathf.PI * Mathf.Clamp01(Mathf.Repeat(time, 1.55f) / .38f));
                consumeArt.rectTransform.localScale = Vector3.one * (1f - bite * .035f + Mathf.Sin(time * 2f) * .008f);
                consumeArt.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 3.2f) * bite * 1.8f);
                foreach (Image puff in steam) if (puff != null) puff.gameObject.SetActive(false);
            }
            if (progress != null)
            {
                Color color = new Color(.48f, .91f, .62f, .88f + Mathf.Sin(time * 2.4f) * .10f);
                progress.color = color;
            }
        }

        private void RetryConsumption()
        {
            if (requestInFlight || finishing || !SameScope()) return;
            retryButton.gameObject.SetActive(false);
            if (closeButton != null) closeButton.gameObject.SetActive(false);
            consumeStatus.color = Color.white;
            consumeStatus.text = T("checking");
            activity = null;
            unknownSince = 0f;
            StartCoroutine(ConsumeFlow());
        }

        private void Fail(string error, bool canRetry)
        {
            activity = null;
            transactionId = null;
            ClearPending();
            ReleaseMovementAndAudio();
            consumeStatus.color = new Color(1f, .4f, .32f);
            consumeStatus.text = ErrorText(error);
            countdown.text = string.Empty;
            SetAnchors(progress.rectTransform, Vector2.zero, new Vector2(0f, 1f));
            retryButton.gameObject.SetActive(canRetry && SameScope());
            if (closeButton != null) closeButton.gameObject.SetActive(true);
        }

        private void PauseUnknown()
        {
            requestInFlight = false;
            activity = null;
            ReleaseMovementAndAudio();
            consumeStatus.color = new Color(1f, .76f, .42f);
            consumeStatus.text = T("network_retry");
            countdown.text = string.Empty;
            retryButton.gameObject.SetActive(SameScope());
            if (closeButton != null) closeButton.gameObject.SetActive(true);
        }

        private void CloseConsumption()
        {
            if (closeButton == null || !closeButton.gameObject.activeSelf) return;
            Destroy(gameObject);
        }

        private IEnumerator SendConsume(string action, string transaction,
            Action<UnityWebRequest, ConsumeResponse> completed)
        {
            ConsumeRequest payload = new ConsumeRequest
            {
                action = action,
                connectionId = action == "state" ? null : DLWOnlineWorldRuntime.CurrentConnectionId,
                characterId = character,
                transactionId = transaction
            };
            yield return Post<ConsumeRequest, ConsumeResponse>(ConsumePath, payload, session, completed);
        }

        private static IEnumerator Post<TRequest, TResponse>(string path, TRequest payload, string token,
            Action<UnityWebRequest, TResponse> completed) where TResponse : class
        {
            using UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            Prepare(request, token);
            yield return request.SendWebRequest();
            completed?.Invoke(request, Parse<TResponse>(request));
        }

        private IEnumerator RefreshWallet()
        {
            string capturedSession = session ?? ProfileService.GetCurrentSessionToken();
            using UnityWebRequest request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(
                BackendEndpoints.PrimaryBaseUrl, "/dynasty/world/economy/summary"));
            Prepare(request, capturedSession);
            yield return request.SendWebRequest();
            WalletResponse response = Parse<WalletResponse>(request);
            if (SameSession(capturedSession) && !BackendEndpoints.RequestFailed(request) && response?.success == true &&
                response.wallet != null)
                DLWImperialCurrencyService.ApplyServer(new DLWOnlineImperialWalletSnapshot
                    { solars = response.wallet.solars, revision = response.wallet.revision }, false);
        }

        private void RefreshPlayerState()
        {
            DLWCharacterCharacteristicsRuntime.RefreshInventoryIfOpen();
        }

        private bool IsCompleted(ConsumeResponse response) => response != null &&
            !string.IsNullOrEmpty(transactionId) && response.lastCompletedTransactionId == transactionId;

        private bool IsFailed(ConsumeResponse response) => response != null &&
            !string.IsNullOrEmpty(transactionId) && response.lastFailedTransactionId == transactionId;

        private static bool IsUnknown(UnityWebRequest request, string error)
        {
            if (request == null) return true;
            if (request.result == UnityWebRequest.Result.ConnectionError ||
                request.result == UnityWebRequest.Result.DataProcessingError || request.responseCode >= 500) return true;
            return string.IsNullOrEmpty(error) && BackendEndpoints.RequestFailed(request);
        }

        private bool SameScope() => SameSession(session) &&
            string.Equals(character, DLWOnlineCharacterRosterService.ActiveCharacterId, StringComparison.Ordinal);

        private static bool SameSession(string value) => !string.IsNullOrWhiteSpace(value) &&
            string.Equals(value, ProfileService.GetCurrentSessionToken(), StringComparison.Ordinal);

        private static void Prepare(UnityWebRequest request, string token)
        {
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 8;
        }

        private static T Parse<T>(UnityWebRequest request) where T : class
        {
            try
            {
                string json = request?.downloadHandler?.text;
                return string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<T>(json);
            }
            catch (ArgumentException) { return null; }
        }

        private static string ErrorText(string error)
        {
            string suffix = error switch
            {
                "not-enough-sol" => "not_enough_sol",
                "inventory-full" => "inventory_full",
                "pantry-empty" => "pantry_empty",
                "station-required" => "station_required",
                "already-full" => "already_full",
                "no-food" => "no_food",
                "no-portion" => "no_portion",
                "character-moving" => "stationary_required",
                "character-moved" => "stationary_required",
                "moving" => "stationary_required",
                "character-busy" => "busy",
                "active-character-required" => "character",
                "child-activity-restricted" => "adult_required",
                "fresh-character-presence-required" => "presence_required",
                "last-light-tavern-presence-required" => "station_required",
                "orhan-restaurant-raw-insufficient" => "raw_insufficient",
                "orhan-meal-required" => "no_food",
                "transaction-identity-conflict" => "generic",
                "invalid-session" => "session",
                "character-not-found" => "character",
                _ => "generic"
            };
            return GameLocalization.Text(Key + "error." + suffix);
        }

        private static string ShopErrorText(string error)
        {
            string suffix = error switch
            {
                "not-enough-sol" => "not_enough_sol",
                "inventory-full" => "inventory_full",
                "pantry-empty" => "stock_empty",
                "orhan-meal-pack-required" => "meal_pack_required",
                "orhan-pantry-full" => "pantry_full",
                "orhan-biomass-reserve" => "biomass_reserve",
                "cargo-full" => "cargo_full",
                "invalid-orhan-biomass-purchase" => "biomass_invalid",
                "price-changed" => "price_changed",
                "invalid-orhan-meal-sale" => "sale_invalid",
                "active-character-required" => "character_required",
                "child-activity-restricted" => "adult_required",
                "fresh-character-presence-required" => "presence_required",
                "last-light-tavern-presence-required" => "station_required",
                "invalid-session" => "session",
                _ => "generic"
            };
            return GameLocalization.Text("dlw.lastlight.shop.error." + suffix);
        }

        private void OnSoundChanged(bool enabled)
        {
            if (audioSource == null) return;
            if (!enabled) audioSource.Stop();
            else if (activity != null)
            {
                int duration = PhaseDuration(activity);
                StartPhaseAudio(activity.phase, duration,
                    Mathf.CeilToInt(Mathf.Max(0f, activityDeadline - Time.unscaledTime)));
            }
        }

        private void ReleasePresentation()
        {
            ReleaseMovementAndAudio();
            if (consumeFrame != null) Destroy(consumeFrame.gameObject);
            consumeFrame = null;
        }

        private void ReleaseMovementAndAudio()
        {
            movementHold?.Dispose();
            movementHold = null;
            if (audioSource != null) audioSource.Stop();
        }

        private void OnDestroy()
        {
            if (mode == Mode.Consume || mode == Mode.Restaurant) AppSettings.OnSoundChanged -= OnSoundChanged;
            ReleaseMovementAndAudio();
            if (consumeFrame != null) Destroy(consumeFrame.gameObject);
            consumeFrame = null;
        }

        private void OnEnable()
        {
            if (mode == Mode.Shop && tradeButton != null && !requestInFlight)
            {
                nextShopRefresh = 0f;
                session = ProfileService.GetCurrentSessionToken();
                character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                if (!string.IsNullOrEmpty(buyTransactionId) && SameScope()) StartCoroutine(TradeUntilKnown(false));
                else if (!string.IsNullOrEmpty(sellTransactionId) && SameScope()) StartCoroutine(TradeUntilKnown(true));
                else if (!string.IsNullOrEmpty(biomassTransactionId) && SameScope())
                    StartCoroutine(BiomassBuyUntilKnown());
                else
                {
                    buyTransactionId = sellTransactionId = biomassTransactionId = null;
                    StartCoroutine(LoadShop());
                }
            }
        }

        private void OnDisable()
        {
            if (mode != Mode.Shop) return;
            StopAllCoroutines();
            requestInFlight = false;
            nextShopRefresh = 0f;
        }

        private static int PhaseDuration(ActivityDto value)
        {
            if (value == null) return 10;
            return Mathf.Max(1, value.phase == "cooking"
                ? (value.cookingSeconds > 0 ? value.cookingSeconds : 5)
                : (value.consumeSeconds > 0 ? value.consumeSeconds : 10));
        }

        private void RememberPending()
        {
            if (string.IsNullOrEmpty(transactionId)) return;
            pendingSession = session;
            pendingCharacter = character;
            pendingTransaction = transactionId;
            pendingAction = operationAction;
            pendingKind = mealKind;
        }

        private void ClearPending()
        {
            if (!string.IsNullOrEmpty(transactionId) && pendingTransaction != transactionId) return;
            pendingSession = pendingCharacter = pendingTransaction = pendingAction = pendingKind = null;
        }

        private static void ClearPendingBuy()
        {
            pendingBuySession = pendingBuyCharacter = pendingBuyTransaction = null;
        }

        private static void ClearPendingSell()
        {
            pendingSellSession = pendingSellCharacter = pendingSellTransaction = null;
        }

        private static void ClearPendingBiomass()
        {
            pendingBiomassSession = pendingBiomassCharacter = pendingBiomassTransaction = null;
        }

        private static string T(string suffix) => GameLocalization.Text(Key + suffix);

        private static RectTransform CreateRect(Transform parent, string name)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite, Color? color = null)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.color = color ?? Color.white;
            image.preserveAspect = sprite != null;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(Transform parent, string name, string text, float size, Vector2 min, Vector2 max)
        {
            TMP_Text label = DLWObjectWindowUi.Label(parent, name, text, size, min, max);
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            return label;
        }

        private static void SetButtonText(Button button, string text)
        {
            TMP_Text label = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
            if (label != null) label.text = text;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect) => SetAnchors(rect, Vector2.zero, Vector2.one);
    }
}
