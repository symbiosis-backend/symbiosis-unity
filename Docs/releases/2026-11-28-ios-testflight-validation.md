# iPhone / TestFlight validation protocol — 1.0.30

Date: 2026-11-28  
Status: **NOT_RUN** — this is a device-test record template, not evidence of a
successful archive, TestFlight installation, Apple review, or live-service test.

## Test identity — fill on the device

| Field | Value |
| --- | --- |
| TestFlight build/version | `NOT_RUN` |
| iPhone model | `NOT_RUN` |
| iOS version | `NOT_RUN` |
| App build number | `NOT_RUN` |
| Install type (first install/update/reinstall) | `NOT_RUN` |
| Network/carrier or Wi-Fi | `NOT_RUN` |
| Network state changes used | `NOT_RUN` |
| Free device storage before/after | `NOT_RUN` |
| Test account identifier | `NOT_RUN` — record a non-secret label only |
| Date, tester, UTC offset | `NOT_RUN` |

Attach only non-secret evidence: TestFlight build details, screen recordings or
screenshots with account data redacted, device console timestamps, and the final
iOS pack manifest/hash inventory. Never put credentials, tokens, private keys or
reviewer credentials in this file.

## Exit rule

Each row begins as `NOT_RUN`. Mark `PASS` only with the stated observable result
and an attached artifact; mark `FAIL` with the step, build, network state, visible
error and reproducibility. A blocked prerequisite remains `NOT_RUN`, not PASS.

## Candidate preflight

| Check | Procedure and PASS criterion | Evidence | Status |
| --- | --- | --- | --- |
| Identity / installability | Install the intended TestFlight candidate; open it once. Bundle/version/build shown by TestFlight matches the candidate record. | TestFlight build screen + launch capture | NOT_RUN |
| Thin package contract | Before device testing, preserve the candidate IPA and the iOS manifest/pack hash inventory. Confirm the player is bootstrap-only through the release artifact audit; do not infer it from a loading screen. | `inspect-ios-ipa.py` JSON + manifest/hash record | NOT_RUN |
| Platform route | On first launch, verify the downloader identifies iOS content, not Android content. | First-launch recording/log | NOT_RUN |
| Network baseline | Test once on stable Wi-Fi; record connection and available storage. | Test header + capture | NOT_RUN |

## Bootstrap, downloadable content and cache

| Check | Procedure and PASS criterion | Evidence | Status |
| --- | --- | --- | --- |
| First download totals | Start from a clean install/cache. Observe byte total, completed bytes/percent and package count throughout. PASS only if progress is monotonic except documented retry/reset behavior, reaches 100%, and the displayed totals agree with the served iOS manifest. | Continuous capture + manifest comparison | NOT_RUN |
| ETA | Observe ETA while bytes transfer, then throttle/interrupt the network briefly. PASS if it is intelligible or safely reports unavailable/stalled; no negative, frozen-as-current, or misleading completion ETA. | Timed capture with network notes | NOT_RUN |
| Retry / network loss | Disable network during a pack transfer, restore it, and use the visible retry route if offered. PASS if no corruption/crash occurs and completion validates content before entering gameplay. | Video + final manifest/hash result | NOT_RUN |
| Foreground/background | While a foreground download is active, background and resume the app, then repeat with a long enough suspension to exercise iOS lifecycle behavior. PASS if state is accurately resumed/recovered or clearly requires user retry. **Do not claim unsupported background downloading or completion while suspended.** | Timestamped capture; device console if available | NOT_RUN |
| Termination / cache reuse | After a completed download, force-close and relaunch. PASS if valid cached content is reused without a full redownload. Repeat after an interrupted download and confirm invalid/partial content is not treated as valid. | Before/after network-byte capture | NOT_RUN |
| Storage failure | With safely constrained test storage, start a download. PASS if a clear failure/retry path is shown and existing valid cache remains usable. Restore storage afterwards. | Capture and storage readings | NOT_RUN |
| First-install remount | Complete the first download and continue through the one-time content reinitialization/remount. PASS if it occurs once, returns to usable gameplay, and a normal subsequent launch does not loop. | Full transition capture + second-launch capture | NOT_RUN |
| Update behavior | If a newer iOS manifest is available, update it over an existing cache. PASS if only required content changes and remount/restart behavior is not repeated without a genuine content update. | Old/new manifest IDs and capture | NOT_RUN |

## Session, login and account safety

| Check | Procedure and PASS criterion | Evidence | Status |
| --- | --- | --- | --- |
| Own-account login | Create or use a permitted non-secret test account; sign in, force-close, relaunch. PASS if the intended own-account route is available and restored session behavior matches the displayed state. | Redacted capture | NOT_RUN |
| Login availability/failure | Test invalid credentials and an unavailable network/service case. PASS if errors are understandable, no credential is exposed, and retry works after recovery. | Redacted capture + time/network notes | NOT_RUN |
| iOS secure session / logout | After successful login, relaunch and confirm expected persistence. Then log out and relaunch. PASS if logged-out state is retained and the old session cannot silently return. | Redacted before/after capture | NOT_RUN |
| Google / Apple sign-in claims | Inspect the iOS login UI. PASS only for routes actually available and completed on device. Do not claim Android Google sign-in, Apple sign-in, or a third-party login path from source review. | Login screen/flow capture | NOT_RUN |
| Account deletion | Settings → deletion flow: follow password/literal confirmation/final confirmation as presented, using a disposable account. PASS only if server-confirmed deletion completes and later login/session restoration is rejected as designed. | Redacted capture + server response text | NOT_RUN |

## Accessible MMORPG route and gameplay

Use a newly created or verified reviewer-style account. This validates the actual
candidate, not the source-only walkthrough.

| Check | Procedure and PASS criterion | Evidence | Status |
| --- | --- | --- | --- |
| New-player entry/tutorial | Login → Dynasty: Legacy → create/select character → enter world. Follow the tutorial to the intended sector/station. PASS if guidance, camera, controls and completion are usable in landscape. | Continuous capture | NOT_RUN |
| Needs/effects | Open the character needs/effects UI, perform an action that changes a need where the test route permits, and observe the resulting state/effect. PASS if UI and state agree after navigation/relaunch. | Before/after capture | NOT_RUN |
| Stations/docking | Approach and dock at the tutorial station; open its real interaction window and a profession path. PASS if docking and station navigation work without paid purchase. | Capture | NOT_RUN |
| Housing | Progress through the available starter route to the personal housing/hangar grant; open it and perform one permitted starter interaction. PASS if progression state survives relaunch. Do not mark later upgrades free if they are gated. | Quest/progression capture | NOT_RUN |
| Gameplay continuity | Travel/return from station or housing to the world and use normal menu/back controls. PASS if no soft lock, invisible blocking overlay or lost input appears. | Capture | NOT_RUN |

## Online chat, moderation and privacy-facing controls

| Check | Procedure and PASS criterion | Evidence | Status |
| --- | --- | --- | --- |
| Chat send/filter | In a safe test chat context, send ordinary text and a known disallowed-test phrase only where policy permits. PASS if the app applies its visible moderation behavior and does not crash or leak another account's data. | Redacted capture | NOT_RUN |
| Report | Tap a chat author and submit a report using test content. PASS if the in-app acknowledgement/error is clear and request is not silently treated as success on failure. | Redacted capture | NOT_RUN |
| Block | Block a test author, leave/re-enter chat, and observe messages. PASS if blocked-author messages are hidden as designed and unblock/recovery behavior is clear. | Redacted capture | NOT_RUN |
| Privacy / consent | Fresh-install the candidate in a consent-relevant region if available. Record any UMP/ATT/privacy-options UI that actually appears; select allowed and denied paths in separate disposable runs. PASS only if the app remains usable and ad initialization behavior matches the chosen consent state. | Screen capture + consent result | NOT_RUN |

## Ads and purchases — keep the candidate safe

| Check | Procedure and PASS criterion | Evidence | Status |
| --- | --- | --- | --- |
| Ads blocked / suspended | The currently documented AdMob serving suspension is a release risk. Do **not** click live ads or manufacture traffic. PASS for this row means the candidate does not crash, loop, or falsely grant rewards when ads cannot initialize/load. | Redacted log/capture | NOT_RUN |
| Test ads | Use only a Google-configured test device/test unit or a separately approved test build. PASS only if the test designation is visible/verified and reward/no-reward handling is correct. Never treat a production ad impression/click as a test. | Test configuration proof + capture | NOT_RUN |
| Consent failure guard | With ads consent denied/unavailable, relaunch and navigate through the ad-capable UI. PASS if no unauthorized ad initialization is observed and ordinary gameplay remains available. | Consent capture + device log if available | NOT_RUN |
| iOS purchases | Current source route does not expose Android Google Play billing on native iOS. Do not test or advertise unavailable purchases. If StoreKit is later implemented, add a separate Sandbox/idempotency protocol before marking this row PASS. | UI capture / explicit absence | NOT_RUN |

## Known source anchors and limits

- Download progress and ETA: `Assets/Scripts/Content/RemoteContentDownloadProgress.cs`,
  `FullGameContentService.cs`, `RemoteContentProgressOverlay.cs`.
- One-time remount: `Assets/Scripts/Content/FullGameContentFirstInstallRestart.cs`.
- Own-account session/keychain and deletion: `Assets/Scripts/Profile/ProfileService.cs`,
  `Assets/Scripts/Profile/AccountDeletionUI.cs`.
- iOS ads consent guard: `Assets/Scripts/Monetization/GoogleMobileAdsProvider.cs`.
- Report/block: `Assets/Scripts/Chat/GlobalChatService.cs` (`/chat/report`, `/users/block`)
  and `ChatModerationFilter.cs`.
- World/station/tutorial/housing anchors: `DLWStationEntryRuntime.cs`,
  `DLWMissingChildQuest.Sector34Introduction.cs`,
  `DLWMissingChildQuest.NewHomeGift.cs`, `DLWNeedsHudPanel.cs`.

This protocol follows the current preparation report
`Docs/releases/2026-11-28-ios-app-store-preparation.md`. That report records
source/offline checks and UBA state, not a real iPhone result. Native archive,
TestFlight installation, public iOS content availability, background lifecycle,
consent UI, Keychain behavior, server compatibility and all rows above remain
`NOT_RUN` until their device artifacts are attached.
