# iOS ATS export policy — 2026-11-28

Status: prepared and locally tested; not present in uploaded build 100047.

The actual UBA12 IPA has `NSAllowsArbitraryLoads=true`. Its gameplay/backend and
content endpoints use HTTPS. The shared project HTTP setting must not determine
the security policy of the published iOS export.

`IosAppTransportSecurityPostprocessor` runs only for iOS at post-build order 1100.
It sets the general ATS exception to false and enables the media/web-content
exceptions recommended by Google Mobile Ads. It preserves existing per-domain
policies for separate review and rejects a malformed ATS dictionary.

`Tools/iOS/Test-IosAppTransportSecurity.ps1` passed using the actual Unity
6000.5.1f1 Xcode plist assembly. It verifies XML roundtrip, existing/missing
dictionary handling, unrelated fields/domain preservation, idempotency,
malformed-policy rejection and an Android no-op. Callback/enum types are stubbed;
this is not a full Unity export or device test.

Before submission, build and sign a new player, inspect its actual Info.plist,
and test HTTPS login, iOS content delivery and advertising behavior on iPhone.
Scoped media/web exceptions still require accurate App Review justification.
Do not patch/re-sign the existing IPA on Windows or claim this change shipped.
No paid build or automatic cloud run is authorized by this source change.

Sources:

- https://developers.google.com/admob/ios/privacy/app-transport-security
- https://developer.apple.com/documentation/BundleResources/Information-Property-List/NSAppTransportSecurity/NSAllowsArbitraryLoads
