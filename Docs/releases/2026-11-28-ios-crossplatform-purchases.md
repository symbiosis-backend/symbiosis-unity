# iOS cross-platform purchases — evidence (2026-11-28)

Status: `NOT_FINAL_NOT_SUBMITTED`. This is a source-and-policy evidence note, not a legal opinion or an App Review outcome.

## 2026-11-28 current decision and local preparation

User explicitly selected equivalent Apple IAP. The earlier disabled-iOS analysis below
describes the frozen candidate, not the latest local implementation. Local client now
prepares server account context before StoreKit, verifies Apple JWS through the backend
before confirming an order, applies authoritative balances only to the matching session,
and provides restore/profile refresh. Four consumables preserve 50/120/300/700 grants;
`weekly_no_ads` is a non-renewing seven-day pass, not auto-renewal. Backend routes and
idempotent ledger are LOCAL, not deployed. Sandbox verification deliberately grants
no production goods. Offline compile against Unity IAP 5.0.4 passed; source assertions
are not behavioral StoreKit tests. No real transaction, device restore, App Store product
configuration, contract, tax or bank completion is claimed. Source fallback prices are
not evidence of current Google Play prices or approved Apple price tiers.

## Scope and Apple rule

The current [App Review Guidelines, 3.1.3(b)](https://developer.apple.com/app-store/review/guidelines/) say that a multi-platform app may let a user access content, subscriptions, or features acquired in the app on another platform or on its web site — **including consumable items in multi-platform games** — provided that those items are also available as in-app purchases in the iOS app. Guideline [3.1.1](https://developer.apple.com/app-store/review/guidelines/) separately lists in-game currencies among feature/functionality that must use In-App Purchase to unlock.

This note evaluates the present candidate where native iOS purchase initiation is disabled. It does not recommend enabling a payment integration, opening Paid Apps/banking/tax forms, or changing server/client behavior.

## Confirmed current implementation

| Item acquired on Android | Server grant and account scope | What the iOS client receives/uses | Evidence |
| --- | --- | --- | --- |
| `oz_ametist_small`, `medium`, `big`, `legend` | Google validation catalog grants respectively 50, 120, 300, and 700 units to the single `accounts.amethyst_balance` value. The validator is account-bound and has no Apple-provider equivalent. | During authenticated profile application, the client assigns `user.amethystBalance` to the active profile. `CurrencyService` exposes one fungible `OzAmetist` balance, with no purchase-source/provenance field. | `symbiosis-backend/services/google-play-purchases.js:9-14, 299-305, 309-417`; `Assets/Scripts/Profile/ProfileService.cs:1507-1520`; `Assets/Scripts/Profile/CurrencyService.cs:41-51, 118-130, 169-202`. |
| Same four consumable packs | Paid grants and free/rewarded-ad grants both increment the same account balance. The free/reward path is therefore not a separate iOS-safe balance. | The iOS shop can still show the free/reward offers; hiding paid package cards does not segregate the accumulated balance. | `symbiosis-backend/services/violit-shop-bonuses.js:75-80, 119-126, 153-159`; `Assets/Scripts/Shop/MainShopUI.cs:406-442`. |
| `weekly_no_ads` | Google validation grants seven days by extending account-level `no_ads_until`. | Login applies that value to the profile; `NoAdsService.HasActiveNoAds()` prevents post-match interstitial display. This is access to the Android-acquired no-ads benefit on an iOS session if the shared account is used. | `symbiosis-backend/services/google-play-purchases.js:9-14, 378-417`; `Assets/Scripts/Profile/ProfileService.cs:1520`; `Assets/Scripts/Monetization/NoAdsService.cs:10-13, 36-61`; `Assets/Scripts/Monetization/MatchEndAdService.cs:12-18`. |

### Confirmed iOS consumption surface

`BattleCharacterSelectionService` treats donation/premium/dragon characters as `OzAmetist` unlocks, checks the shared balance, then calls `CurrencyService.SpendOzAmetist`. Because the account balance above is fungible, a user with an Android-paid balance can spend it in an iOS session on such a character unlock. The reviewed source contains no platform gate or paid-versus-earned ledger at this point.

- Pricing/currency selection: `Assets/Scripts/Mahjong/Core/Battle/Core/BattleCharacterSelectionService.cs:186-224, 813-829`.
- Actual debit on unlock: `Assets/Scripts/Mahjong/Core/Battle/Core/BattleCharacterSelectionService.cs:259-268, 852-870`.
- Debit implementation: `Assets/Scripts/Profile/CurrencyService.cs:169-189`.

This is the concrete 3.1.3(b) exposure: Android-acquired consumable currency is accessible and consumable in the iOS app, while the iOS app does not offer the same consumables through IAP.

## Confirmed absence of iOS purchase CTA is not the same as entitlement isolation

Native iOS explicitly returns `false` from `MonetizationService.ArePurchasesSupported`. `MainShopUI` consequently omits the four paid currency cards and the subscription tab, and `OzAmetistShopService` rejects native-iOS purchase attempts. The current iOS binary therefore has no configured Apple purchase path for these products.

- `Assets/Scripts/Monetization/MonetizationService.cs:47-57`.
- `Assets/Scripts/Shop/MainShopUI.cs:328-330, 366-424`.
- `Assets/Scripts/Shop/OzAmetistShopService.cs:60-101, 104-125`.

Those gates prevent a new purchase on iOS. They do **not** prevent profile hydration of the shared Android-paid currency or the shared no-ads benefit, and thus do not by themselves meet the quoted condition that the cross-platform consumable also be available as an iOS IAP.

## Earned currency: what is and is not established

- Confirmed: the daily free claim and verified rewarded-ad claim add to the same `accounts.amethyst_balance` as Google Play purchases. The source does not retain per-unit origin, so a balance cannot be classified at consumption time as earned or paid.
- Confirmed: `OzAltin` and `OzTile` are separately hydrated (`ProfileService.cs:1509-1517`) and `OzAmetist` is not tradable in the in-game exchange (`Assets/Scripts/Profile/ExchangeMarket.cs:486-487`). The inspected code does not show Android paid products granting either of those two currencies.
- Not established by this audit: every possible `OzAmetist` spend surface, live account balances, or whether all iOS gameplay routes reach the character-unlock UI. One confirmed spend surface is enough to make the shared-account risk concrete.

## Territorial point

The guideline text quoted above has no listed territory carve-out for consumable items acquired on Android. Apple does publish narrowly scoped external-purchase-link entitlements/regions, for example [StoreKit custom purchase-link allowed regions](https://developer.apple.com/documentation/bundleresources/entitlements/com.apple.developer.storekit.custom-purchase-link.allowed-regions), and the guideline has separate United States storefront/link provisions. Those concern external purchase links/entitlements; they do not state an exception to 3.1.3(b)'s requirement for a cross-platform consumable to also be available as IAP in the iOS app. No source was found here that supports treating EN/TR/DE storefront availability or excluding particular territories as a remedy for this entitlement flow.

## Release decision to resolve before submission

For a shared production account, current evidence supports treating the iOS candidate as a real review risk, not merely a missing button. A bounded decision is required before submission:

1. provide equivalent iOS IAP for the Android-acquired consumables and the no-ads benefit, with Apple-side verification and restoration behavior; or
2. ensure the iOS build/server never exposes, applies, or spends Android-acquired paid consumables or no-ads entitlement, while preserving legitimate earned balances only if their origin can be authoritatively separated; or
3. postpone the iOS release for shared production accounts.

Which option Apple will accept, product treatment of existing Android purchasers, StoreKit configuration, entitlement restoration, and reviewer outcome remain unverified. This note neither implements nor authorizes a paid integration.
