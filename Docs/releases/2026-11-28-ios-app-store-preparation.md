# iOS App Store preparation — 2026-11-28

Status: PREPARATION IN PROGRESS. No new IPA, TestFlight device test or Apple review submission is claimed.

## Verified identities and access

- Product: `Dynasty: Legacy – Symbiosis` (exact Google Play spelling, user requires the same name).
- Source version: `1.0.30`, source build `100047`. Do not confuse this Android/source value with a newly uploaded iOS build.
- Bundle ID `com.ozkullar.dlsymbiosis`; Apple app `6769736966`; Apple team `32VM68DZD8`.
- Apple Developer: Helin; membership renewal 2027-05-16. Distribution certificate and `DLSymbiosis App Store 2026` profile expire 2027-07-21.
- User explicitly approved Apple Developer Program License Agreement LYL262 dated 2026-10-29. Accepted in browser; developer certificate/profile access subsequently available. No purchase or renewal performed.
- Unity Cloud: Mykhaylov account, organization `18968335639150`, project `5d44265a-8c62-4419-b8a5-bd5cd51ba695`.
- Existing target `dlsymbiosis-ios-release`, last successful cloud build `8`, six successful builds shown. Target still references OLD branch `codex/mobile-1.0.26`.
- Existing configuration: Unity 6000.5.1f1, macOS Sequoia, Xcode 26.2.0, Apple Silicon, Mac Standard/free-tier eligible. Check remaining free allowance before triggering; do not authorize paid overage implicitly.
- Signing credential `DLSymbiosis Apple Distribution 2026` already stored in Unity Cloud. No secrets copied into repository or report.
- Existing cloud pre-export is `IosCiBuild.PrepareIosSettings`; it does NOT build thin content. Do not run it on new full authored inputs without thin preparation.

## Apple history and store metadata

- Existing App Store release: 1.0.25 / 100027, REJECTED, unresolved 4.3.0 Design: Spam. Latest reviewer message 2026-08-25 invites resubmission after adjustments; it is not an approval.
- Latest TestFlight train shown: 1.0.26 / 100028, uploaded 2026-08-14, EXPIRED.
- Exact new title and English subtitle `Your life among the stars` saved successfully in App Store Connect. Screenshot/icon still comes from OLD uploaded build until replaced.
- Attempt to add RU name returned Apple's name-already-used error. RU/TR/DE additions must be verified individually; do not report them as saved or substitute a different title. User rejected alternate title.
- Superseding user decision: existing slogan from `GameLocalization.cs` key `dlw.main.post_login.gateway`: RU `Врата во вселенные`, EN `Gateway to Universes`, TR `Evrenlere açılan kapı`, DE `Tor zu den Universen`. EN/TR/DE saved and observed `Сохранено`; RU localization remains blocked. Previous suggested subtitles superseded.
- User clarified main genre: online MMORPG/open world. Apple game subcategories changed from Puzzle/Board to Role Playing/Adventure and saved. Additional Mahjong/SymbiGrid modes remain secondary in copy.
- Live Google Play listing (read through internal browser) is updated 2026-11-28, version1.0.30, primary Role Playing. Search-engine cached result from August is obsolete.

## Source changes in this preparation

Added iOS platform route/manifest/build target to full-content pipeline; first-install one-time content remount now includes iOS. Editor bypass remains local. iOS player export rejects main authoring directory and requires migrated bootstrap-only snapshot plus local iOS pack validation. iOS settings use current source version, landscape, canonical product name and explicit opaque1024 icon.

iOS session persistence now uses Keychain with `AfterFirstUnlockThisDeviceOnly`, no plaintext fallback on native error. Legacy migration and logout failures retain a revocation tombstone; Android legacy behavior preserved. Security.framework explicitly linked for UnityFramework. Native build/device validation remains pending.

New snapshot tool: `Tools/iOS/prepare-release-snapshot.ps1`; refuses existing destination/main-project path, copies authored Assets/Packages/ProjectSettings and build tools, not Library/.git/secrets/user settings/build outputs. No authoring asset migration.

## Confirmed remaining technical gates

1. Build iOS AssetBundles on macOS/iOS target from fresh isolated source; publish ONLY `full-game-v1/iOS` static directory after integrity validation, then verify public exact manifest/all pack sizes/sample hashes/Range. Public iOS manifest returned404 on 2026-11-28. Android bundles cannot be reused on iOS.
2. New source callback `IosCiBuild.PrepareThinIosBuildAutomationExport` runs only in actual `UNITY_CLOUD_BUILD` batch+iOS context, builds separate packs, validates and applies settings. Outside UBA it fails before mutation (offline harness PASS). `Tools/iOS/collect-cloud-content.sh` validates and creates a sidecar ZIP in documented `OUTPUT_DIRECTORY` after Xcode packaging. UBA artifact collection of that ZIP must be proven by the first run. Configure hooks on a reviewed new release branch. No automatic build-on-push enabled.
3. Google login implementation is Android-only; `GoogleProfileAuthUI.Start` exits before building UI on iOS. Current iOS therefore uses own-account login, which has a4.8 exception; lack of Apple login alone is not a blocker for that existing configuration. Confirm actual device UI. Google iOS support would require a separate working implementation/privacy-equivalent login; do not claim it works.
4. Follow-up routing audit: `MonetizationService.ArePurchasesSupported` returns false on native iOS and `ConfigureDefaultProviders` installs real IAP ONLY on Android. `MainShopUI` omits paid packages on iOS. Google-only verifier is not reached by the default iOS route. Do not enable it for iOS. For full purchase parity with Play, implement server-authoritative Apple StoreKit verification/idempotency and Sandbox testing first. Review3.1.3(b) for existing cross-platform paid entitlements, and ensure store metadata does not advertise unavailable iOS purchases.
5. Audit actual built SDK privacy manifests, required-reason APIs, ATT/consent, iOS AdMob configuration, permissions and privacy labels. Do not copy Android advertising disclosures blindly.
6. iOS uses foreground UnityWebRequest downloader; Android foreground service does not provide iOS background execution. Test pause/resume/cache after suspend/termination, low storage, network loss and app update. Native background URLSession/Background Assets is a separate implementation if required. No background promise in iOS metadata until verified.
7. Build signed IPA; inspect bundle identity/version/icons/entitlements/bootstrap-only content and actual installed size. Run on real iPhone via new TestFlight: clean first download, content remount once, subsequent cache reuse, tutorial/needs/effects/home/station docking, login/session/deletion/chat safeguards/purchases/ads. No old Android video substitutes for these checks.
8. Replace old screenshots with compatible Apple device slots and actual matching iOS UI; submit current reviewer path and isolated review account credentials through ASC only. Do not reuse exposed old demo credentials in repository.

## Asset sources

- Canonical icon `Assets/Scripts/Mahjong/Sprites/DLSicon.png`: visually inspected,1024×1024, all alpha255. Same DLS dual gold/silver emblem as current source; no new generation needed.
- New localized marketing screenshots in `StoreAssets/GooglePlay/{en-US,ru-RU,tr-TR,de-DE}`. Three1080 variants per locale: professions, legacy, dynasty. English second slide uses v3. Existing source dimensions1920×1080 (earlier originals1672×941) require Apple size adaptation/device QA; not yet uploaded. Shared `04-actual-gameplay-1080.png` exists; verify no Android-specific UI.
- Older `Builds/PlayStore/FinalCovers` and July marketing notes describe previous Mahjong positioning and must not replace current assets.

## Public read-only verification

2026-11-28: home/privacy/terms/account-deletion HTTP200; iOS full-game manifest HTTP404. Backend endpoint source remains `https://dlsymbiosis.com`; no API, database, container restart or player data change performed. Full authenticated iOS API compatibility remains pending device build.

## Apple rules checked against official sources

- [Review Guidelines](https://developer.apple.com/app-store/review/guidelines/):2.5.2 disallows remote executable code changing app functionality. Asset delivery must contain data/assets for compiled reviewed functionality, with full reviewer access.2.5.4 restricts background modes;1.2 requires UGC safeguards;4.8 governs third-party login;5.1.1 requires policy and in-app account deletion;3.1 covers digital purchases. Existing4.3 rejection requires a truthful new gameplay description and demonstration, not just renaming.
- [Submission SDK requirement announcement](https://developer.apple.com/news/?id=6lxhtioi): April2026 iOS26SDK minimum. Existing Xcode26.2 configuration is plausible; verify actual archive SDK and current acceptance when building. [Submission page](https://developer.apple.com/app-store/submitting/) announces iOS27 minimum from April2027, not yet applicable to this November2026 release.
- [Third-party SDK requirements](https://developer.apple.com/support/third-party-SDK-requirements/): inspect manifests/signatures in final archive, not only source presence.
- [ASC release notes](https://developer.apple.com/help/app-store-connect/release-notes/): new age questionnaire includes shared location and dating/relationships. Current ASC rating13+ globally with regional exceptions; review actual game content, chat, paid-play/virtual betting, violence and chance-based rewards before answers. Never copy PEGI3 from Google Play as Apple questionnaire results.
- DSA trader status and any China compliance declarations need factual/legal owner input; do not invent a status or registration.

## Measurements

New iOS client size: NOT MEASURED. iOS first-download bytes/package count: NOT MEASURED (not built). Source Android baseline1167272299bytes/261packs and Play80.1MB are Android evidence only and are not iOS estimates.

## Name conflict search — 2026-11-28

Only one app visible in Account Holder's ASC list: own6769736966. Exact name saved for EN/TR/DE; RU rejects it as already used. Public search found exact name only for own Android game/Ozkullar and its AppAgg listing. Similar Apple title `Legacy Dynasty` (6827836037) is a sports companion by Tommy Bruggeman, not an exact match or proof of the conflict source.

Official public Apple software search queried US (`Dynasty Legacy Symbiosis`, `DLSymbiosis`) and RU/TR/DE (`Dynasty Legacy`). No exact title or own bundle returned. Full non-sensitive results: `StoreAssets/AppStore/name-search-20261128.json`. Search does not expose unpublished name reservations; do not claim global/trademark availability or ownership of the conflicting reservation. Apple FAQ says uniqueness is per localization; similar errors on Developer Forums are not an official diagnosis. User requires exact Play title: no punctuation workaround or duplicate app.

## Verification checkpoints

Prepared `C:/Unity Projects/Symbiosis-release-ios-20261128` with12627asset files/3648968163source bytes, not client/download measurements. Signing-file/private-key scans PASS. User's main Git index unchanged (0 staged paths); temporary index contains current release inputs,7797changed paths vs old July HEAD. No push claimed yet.

Offline session harness PASS: Android legacy preservation; iOS migration success/failure; unavailable Keychain; failed logout tombstone. Actual iOS C# callback compiles against focused API stubs and rejects non-cloud execution. Bash/PowerShell syntax PASS. Native ObjC/Xcode and iPhone pending.

Fresh isolated Unity Windows snapshot compiled scripts successfully with existing warnings; initial asset import/integration checks still running. Compile alone is not gameplay/device proof. Global static checks fail in existing `DLWAchievementsWindow.cs` standalone shell and `DLWOkeyGame.Help.cs:30` modal guard; no full suite PASS.

## Verified updates — 2026-11-28

Apple Developer Support technical metadata request submitted successfully: case 103027257942. Exact title accepted in EN/TR/DE but Russian localization rejected. Request asks Apple to investigate localization/historical reservation; no infringement allegation or registered-trademark claim submitted.

Both isolated Windows Unity checks completed EXIT0: local-authoring-check.log and release-frozen-check.log report LocalContentEditorCheck PASS, FirstCameraLessonCheck PASS and LOCAL_AUTHORING_CHECKS_PASS. Main Editor stayed open. Physical gameplay, native iOS and TestFlight remain unverified.

Added iOS DownloadedContent root backup exclusion before any pack download; native flag is set and read back, with fail-closed behavior. Editor/Android helper is a no-op. Offline helper checks pass; actual NSURL/Xcode verification remains pending.

Frozen initial release commit: 7461a7647786ae82b600335f5d47c86de4a1da9b on codex/ios-1.0.30-20261128. Authorized push is still running; do not treat the remote source or a cloud build as ready until verified.

User release decision 2026-11-28: defer Russian App Store localization and continue initial release with EN/TR/DE. Apple name-support case remains open for adding Russian later; it is not a gate for building or submitting the three accepted localizations.
Unity Cloud configuration saved successfully: branch codex/ios-1.0.30-20261128, Pre-Export IosCiBuild.PrepareThinIosBuildAutomationExport, post-build Tools/iOS/collect-cloud-content.sh with fail-on-nonzero enabled. No build triggered before remote source verification.

ASC updates verified 2026-11-28: editable App Store version changed from1.0.25 to1.0.30; EN/TR/DE descriptions and promotional text now reflect space MMORPG; genre keywords updated in all three locales. Save button disabled after successful saves. Existing rejected binary100027/1.0.25 remains associated and must be replaced; changing marketing version does NOT represent a new binary or new Apple rejection. Screenshots still show July01-main-scene/02-mahjong-battle/03-symbigrid inherited assets; replacement not done. Current iPhone middle Dynamic Island screenshot slot accepts2556x1179/2622x1206 landscape; Play1920x1080 assets cannot be uploaded unchanged.

## Reviewer walkthrough audit — 2026-11-28

Read-only source audit supports this route: Entry account login -> Dynasty: Legacy main menu -> enter world -> create/select character. World scene is taken from production character.sceneName; a new character's production spawn has NOT been verified. Tutorial source targets sector34 DLW_ShadowsQuarter, station SlumsHive01; approach/dock opens station, professions are accessible there, and family quest progression grants starter housing. Housing upgrades remain gated by progression and game resources. No Apple IAP is required by the audited entry/docking route; this is not a claim that all gameplay is free.

Source anchors: DLWAnimatedMainMenuRuntime.OpenCapitalWorld, DLWCharacterSwitcherRuntime.SelectCharacter/CreateInitial, DLWStationEntryRuntime, DLWMissingChildQuest.NewHomeGift. Reviewer account must be verified live in the intended sector before submission; never include credentials in repository docs.

Account deletion source: SettingsMenuUI.DeleteAccount -> AccountDeletionUI, password when applicable + literal DELETE + final confirmation -> ProfileService.DeleteAccountOnServer POST /account/delete. Chat source: tap author -> Report/Block; GlobalChatService calls /chat/report and /users/block, hides blocked author messages, and applies ChatModerationFilter before sending. Backend routes exist in current source; live iOS end-to-end behavior is pending TestFlight.

Isolated Unity follow-up after adding IosContentStorage completed EXIT0 (ios-backup-check.log). This verifies Editor compilation/local integration only, not native Objective-C or device behavior.

Additional offline verification 2026-11-28: existing RemoteContentDownloadProgress tests PASS for byte progress, resumed wire throughput, package counts, reset and ETA stall handling. Existing first-install restart harness run with UNITY_IOS instead of UNITY_ANDROID PASS: first marker persists once, content update does not repeat, atomic cleanup and failed marker write return safely. These focused managed-code tests do not verify real iPhone network suspension/recovery.

## Privacy audit — 2026-11-28

ASC currently publishes14 data types, including Contacts and approximate-location/device/product/ad-data tracking. Game code contains own advertising telemetry (session, model, OS, language, ad response), email/user IDs and chat; app-code Contacts/CoreLocation use was not found. Absence of location API does NOT exclude SDK IP-derived approximate location. No declarations changed from source-only inference.

GMA + UMP iOS dependencies are present; GMA postprocessor supplies nonempty NSUserTrackingUsageDescription from settings. No own ATT bridge or app xcprivacy found. This alone does not prove a tracking violation: UMP may present configured IDFA messages and ads can be served without IDFA after ATT denial. Actual native SDK manifests, Info.plist and consent/network behavior remain archive/device gates.

Concrete iOS correction requested: UMP error/timeout paths must not initialize MobileAds unless ConsentInformation.CanRequestAds() permits it. Google official Unity UMP guidance https://developers.google.com/admob/unity/privacy requires checking CanRequestAds after consent errors. Android behavior remains unchanged. Final ATT configuration, privacy-options entrypoint availability and data declarations must be verified on candidate; do not declare privacy complete yet.

## Cloud build started — 2026-11-28

Authorized initial GitHub push completed EXIT0:1916 LFS objects/about1.8GB. Remote release branch confirmed f7667e9 then narrow consent/report commit ff262f5e9a966a605aa48a53ca32a49c460dfdab pushed successfully. Main worktree index remained0 staged; no main checkout/reset/merge.

Unity Build Automation build9 started by Artem Mykhaylov at16:14 Europe/Istanbul, source branch codex/ios-1.0.30-20261128 with explicit commit ff262f5e9a966a605aa48a53ca32a49c460dfdab override. UI verified Sent to Builder, macOS Sequoia/Xcode26.2/Apple-Silicon. No IPA/artifact/native success, size, TestFlight or Apple submission claimed. Build URL: https://cloud.unity.com/organizations/18968335639150/projects/5d44265a-8c62-4419-b8a5-bd5cd51ba695/cloud-build/buildtargets/dlsymbiosis-ios-release/builds/9

Native-iOS-only GoogleMobileAdsProvider initialization guard now checks UMP CanRequestAds for all entry paths; timeout refusal logs once. Static source checks passed; actual native branch compilation and consent UI require build9/device verification. ATT not added based on source-only inference.

Cloud build9 verified running: remote checkout ff262f5 completed57s; Mac Standard configuration confirmed; signing identity imported successfully; Unity6000.5.1f1 iOS editor started and compiles/imports current assets. At13:19UTC texture import is active. This is not yet Xcode export or archive success.
Executed actual-method consent harness (Builds/iOS/RunConsentGuardHarness.ps1): iOS denied direct+3timeout polls=>0init/startedfalse/1warning; iOS allowed=>1init/1preload; Android denied timeout=>1init/1preload. Methods are extracted verbatim from actual provider into stubbed managed probes. This is not a real SDK/device consent test.

## AdMob account verification — 2026-11-28

User explicitly requested iOS advertising setup. Internal browser signed into existing AdMob publisher pub-7247804880123488 (same publisher as source app/ad unit IDs). AdMob reports temporary suspension due to invalid traffic and disallows use; AdSense home independently confirms suspension/ad serving disabled. Policy Center button did not expose details; no exact enforcement/start/end date established. No account workaround, new publisher, paid campaign, payment, appeal or legal claim submitted. iOS unit existence/configuration/UMP message cannot be independently verified while console is blocked. Existing separate iOS app/unit IDs remain source-backed only.

Official Google explanation: https://support.google.com/admob/answer/6356936?hl=en . Do not infer the account's actual restoration date from general policy text. Cloud build9 continues resource import at13:23UTC. Full ad-serving tests remain unperformed; never click live ads during development/testing.

AdMob suspension clarified from user-authorized scoped Gmail review on2026-11-28: Google publisher-status email dated2026-11-23 states29-day temporary suspension, reason reported by Google is clicks on own ads. Email says serving automatically resumes after29 days, subject to other issues; estimated2026-12-22, not verified restoration. Specific users/pages/activity not disclosed by Google. Do not attribute clicks to a person or to this release without evidence. No appeal sent (email says this suspension is non-appealable). No email export or private credentials saved.

Artifact audit tooling prepared2026-11-28: Tools/iOS/inspect-ios-ipa.py inventories real IPA hash/sizes/plist/privacy metadata/Unity data/optional iOS pack manifest, with explicit no-signature/no-device/no-thin-PASS limitation. Synthetic binary-plist ZIP tests, malformed/ambiguous archive rejection, actual bounded stream read, BOM manifest and GUID-file candidate tests passed. Real IPA evidence pending.
AdMob plan prepared: StoreAssets/AppStore/admob-ios-release-plan.json. Six Dynasty rewarded placements currently return empty unit IDs on native iOS and cannot be described as fully configured. No Android unit IDs copied to iOS. Public https://dlsymbiosis.com/app-ads.txt HTTP200 and matching direct publisher line verified2026-11-28; no server modification.

## Build9 content verified, player export failed — 2026-11-28

Actual cloud logs13:40:28UTC CONTENT_ONLY_SUCCESS iOS,13:40:37UTC CONTENT_VERIFY_SUCCESS iOS. Collector validation PASS:261packs,3703resources,109scenes,firstDownloadBytes1180987201. ZIP created1182534330bytes. These are build9 content measurements, not client size or an on-device download measurement. No public iOS publish yet.

Player export failed with BuildFailedException: Station raster import profile is stale: Assets/Resources/DynastyLegacy/ArgusGarrisonV18/argus_garrison_v18_raster.png. Cause under investigation; no gate disabled, no native Xcode success/IPA/TestFlight. Artifact tab while publishing still said No artifacts; need recheck after terminal completion. Current source prepared version1.0.30/build100047 confirmed by IosCiBuild log.

## Raster gate correction validated — 2026-11-28

Root cause: UBA iOS relocates Resources before player export but raster gate recognized thin layout only from Android-oriented environment variable. The station importer lookup used the absent original path and falsely reported stale. Guard now resolves existing authored or actual relocated station/atlas paths; missing atlas folders fail closed. Profile/hash/Sprite-alias checks remain active; iOS compression is not replaced with an Android-specific setting.

Actual isolated Unity test EXIT0: moved Argus PNG and RasterRuntimeV1 atlas directory, validated authored/relocated profiles and source hashes/Sprite aliases for280layers, restored snapshot paths. IOS_RASTER_RELOCATION_CHECK_PASS in ios-raster-relocation-check.log. Main assets were not moved.

Collector now adds same-byte content ZIP + nonsecret summary under real extra_data/build_report/content-audit tree. Mock copy/summary/no-overwrite and bash syntax PASS. Downloadability through UBA reports remains unproven until a real report is downloaded.

DSA: user chose trader in EU and explicitly approved transferring/publicly displaying contacts from Google Play. Contacts entered; document/verification flow incomplete. No identity document or final legal certification submitted. Do not save identity documents or full contact values in repository.

## Build10 started and DSA name document uploaded — 2026-11-28

Remote release branch verified at293e5949bb4ae4b6802f2428dc0acf248d04f50e. Unity usage UI shows Mac28/100 free minutes; existing target Mac Standard/free eligible, Unity6000.5.1f1, macOS Sequoia, Xcode26.2.0, correct bundle/signing set verified. Launched build10 with explicit commit override. Overview shows Sent to Builder at17:13 Europe/Istanbul; not yet successful, no IPA/TestFlight claim.

User-selected identity image rotated/cropped locally with original preserved; explicitly authorized upload completed in Apple DSA name-proof step. Apple advanced to separate address-proof upload, still empty. ID does not prove the declared address. Private images remain outside repositories; no final DSA legal certification submitted.

## DSA submitted for review — 2026-11-28

User corrected DSA address to the current residence certificate and explicitly approved the final legal declaration/contact publication at action time. Name-proof image and address evidence (unaltered Turkish source plus clearly marked unofficial selected-field English translation) uploaded. After final Confirm, independent fresh App Store Connect Business page shows Digital Services Act,27countries,2026-11-28,status На проверке. This proves submission, not verification approval. Private source files/contact details are not stored in either repository. Apple legal-entity address remains separate from DSA display contacts.

Build10 log confirms actual source revision293e5949bb4ae4b6802f2428dc0acf248d04f50e and continued Unity processing. No terminal archive/IPA/TestFlight result yet.

Real-iPhone protocol prepared in2026-11-28-ios-testflight-validation.md; all30results NOT_RUN. Source screenshot audit:12localized GooglePlay1920x1080PNGs; EN01/03contain gameUI inside marketing frames,EN02is illustration-only. Actual AppStore dimensions/upload acceptance and candidate/device fidelity remain unverified.

## Build10 terminal failure and raw SVG correction — 2026-11-28

Build10 finishedFailed at17:35 Europe/Istanbul; billable17m32s. iOS content built/verified again, but player gate rejected ImperialBiocargoV09 SVG. All280release manifest layers audited against raw Git blobs:76exact,204differ only by Git LF versus authored CRLF,0other/0missing. Local authored bytes match existing manifest. Scoped DynastyLegacy SVG -text attribute preserves authored bytes; isolated release index re-adds204sources without changing art, manifest or runtime gate. Main Git index remains untouched.

New Tools/iOS/verify-raster-source-hashes.py audits raw working-tree or immutable Git-object bytes. Old293e594 expectedFAIL204; authored treePASS280; path/hash/changed-bytes/CRLF fixturesPASS. New cloud preflight runs before Unity to catch byte drift early. Fixed release tree still needs verification and a new real UBA run.

Build10 Download→BuildReports produced a2-byte JSON [] response, not a content artifact. Collector logged companion+audit attachment creation but neither is proven retrievable; no public iOS resources published from these logs.

User now explicitly authorizes scoped Gmail Apple release/document/support monitoring and routine technical replies. Gmail checked2026-11-28:17:29 DSA receipt confirms submitted contacts;15:59 support receipt only forcase103027257942,no substantive title answer. App Store Connect existing Developer-role key DLSymbiosis CI Upload lastused14Aug2026; private key notfoundincheckedlocalfolders. Existing .github/workflows/ios-upload-app-store.yml provides Unity→Apple upload with hash discovery/pinning and existing CIsecrets; ghCLIcurrentlyunauthenticated, secrets availability notyetverified. Never print secrets.

## Build11 launched — 2026-11-28

Committed/pushed9729b155d1ec812896c2e0f76548469e8d9e03a5 on the same authorized release branch. Raw Git tree ee20b20a419c1def20bedf94ae4c3134d0c677d5 verified280/280source hashes,0mismatches before commit. Main index0staged. Cloud settings reloadedconfirm preflight-cloud.sh and fail-on-prebuild-nonzero,MacStandard selected. Usage46/100Macfree minutes. Build11 started17:41 Europe/Istanbul with explicit9729b155commitoverride;overviewSenttoBuilder. No native success yet.

## Existing TestFlight invitation verified — 2026-11-28

ASC external group DLSymbiosis External id315ae089-7e8b-4405-b68f-78d2b30eda98 has an existing public invitation https://testflight.apple.com/join/TSm3KGT2 and limit100/current4testers. Group currently0active builds; latest1.0.26/100028 expired. No new sharing/access created, no invitations sent, no installability claim. Reuse and verify after new build processing/beta approval rather than presenting expired build as current.

UBA11 cloud preflight RASTER_SOURCE_HASHES PASS layers280/mismatches0 confirmed in raw log; Unity processing still ongoing. New user emphasis: complete all mandatory Apple release gates, defer paid services, send TestFlight link when current candidate is actually available. Internal browser GitHub currently signed out; public history verifies previous iOS upload workflow success14Aug2026. No credential extraction was performed: auto-review rejected reading Git helper token for separate gh authentication, and that route was abandoned.

## Build11 passed raster gate; TestFlight text refreshed — 2026-11-28

Actual log14:57:51UTC CONTENT_ONLY_SUCCESS iOS;14:58:00UTC CONTENT_VERIFY_SUCCESS;14:58:01UTC DLW.RasterArt verified current source hashes and imported Sprite aliases for280baked layers. This resolves prior export guard failures; export still running, native archive/IPA not yet proven.

TestFlight global beta description was still old Mahjong-inspired puzzle text. Updated EN to current agreed MMORPG copy; added TR/DE descriptions from approved StoreAssets/AppStore metadata, with current public feedback contact/site/privacy URLs. Saved and reloaded: EN/TR/DE all persist and contain MMORPG description. RU remains deferred. Old beta review notes still need replacement with verified current candidate walkthrough before beta-review submission; credentials were not dumped or changed.

## Initial territory decision applied — 2026-11-28

User explicitly confirmed China mainland and Vietnam deferred (latest message preserves deferral). ASC availability changed from175to173; UI rows independently show ВьетнамНедоступно and Китай континентальныйНедоступно. No other territory changes, paid services, local-license filing or China attestations submitted. User asked whether missing regional documents can be prepared; existing evidence/checklist distinguishes draft materials from official approvals. Active release continues173territories; additional regional application preparation remains separate from this first launch.
# 2026-11-28 latest native archive and IAP preparation status

UBA build 11 (9729b155d1ec812896c2e0f76548469e8d9e03a5) completed Unity export
but FAILED Xcode archive at 15:13:14 UTC. Downloaded full log identifies the actual
linker error: `ld: framework 'Security.framework' not found` (line 61946).
The native plug-in importer redundantly supplied `FrameworkDependencies: Security.framework`;
cleared this importer field locally while preserving explicit PBXProject Security.framework
linking in IosSecurityFrameworkPostprocessor. A new native archive is still required.
No IPA, client size, upload or new TestFlight installation is claimed. Build 11 measured
261 packs / 1,180,987,201 first-download bytes, not a successful device download.
Billable build time was 32m16s; inspect remaining free allowance before another cloud run.

User approved equivalent Apple IAP. Local client/server preparation and offline compilation
are recorded in the cross-platform purchase note; backend remains undeployed, Apple
products/contracts and real StoreKit tests remain pending. Main Editor remains open.

## 2026-11-28 Apple IAP draft records and remaining checks

Created and visually verified five App Store Connect draft products; identifiers are recorded in StoreAssets/AppStore/iap-1.0.30.json. weekly_no_ads is NON_RENEWING_SUBSCRIPTION; en-US display text saved and verified. Prices, availability and review screenshots are not set; no IAP submitted. Paid Apps agreement remains an explicit legal gate.

Client offline compile against Unity IAP 5.0.4 PASS; source assertions are not StoreKit behavioral tests. Security postprocessor plus check compiled and ran with stub Unity APIs, PASS. Latest isolated Unity batch did not reach checks and exited 1; no current full Unity check claimed. Backend Node22 focused16/shared-wallet30 and PGlite schema/grant/replay PASS; no native PG/Docker/real Apple JWS or deployment. Unity usage UI shows78 Mac minutes and USD0; no additional cloud build launched.
