# RiseOn.Analytics.Firebase

Firebase Analytics (Google calls it Google Analytics) is a service for [Analytics Core](https://github.com/riseongamestudio/Analytics/blob/main/Core/README.md). Package com.riseon.analytics.firebase; namespace RiseOn.Analytics.Firebase.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Sent data](#sent-data)
- [Firebase naming rules](#firebase-naming-rules)
- [Consent](#consent)
- [Components](#components)
- [Change log](#change-log)
- [License](#license)

## Requirements

| Dependency | Version / installation | Purpose |
|---|---|---|
| Unity | 6000.7.0f1 minimum, Unity Hub | Current compiler/API baseline; earlier Editors are unsupported |
| Odin Inspector | Asset Store | Required uniformly by RiseOn, though this adapter does not use Odin directly |
| com.riseon.consent | 7.0.0, package.json/RiseOn | Consent before startup |
| com.riseon.bootstrap | 6.0.0, package.json/RiseOn | Boot/recovery |
| com.riseon.analytics | 6.0.0, package.json/RiseOn | Game API |
| com.riseon.firebase | 8.0.0, package.json/RiseOn | Firebase startup; provide the game's Firebase configuration |
| com.google.firebase.analytics | 13.17.0, package.json/RiseOn | Vendor SDK |
| com.cysharp.unitask | 2.5.11, package.json/OpenUPM | Async |

Package Manager resolves versions from Unity and configured registries even for Git installation. Install Odin first; otherwise only RiseOn.Analytics.Firebase.Requirements reports its absence. Android/iOS use the SDK; Editor validates/previews. Desktop/WebGL build without mobile keys/configuration, log one startup error, return NotApplicable from Boot and Unsupported from the sink, and never reference/call the native SDK on those target branches. Enable consent mode under AdMob > Privacy & messaging for UMP.

## Installation

Use the RiseOn registry for com.riseon/com.google.firebase and OpenUPM for com.cysharp/com.google. The specific Firebase scope wins over com.google. The Analytics page also offers Install.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    {
      "name": "RiseOn",
      "url": "https://upm.riseongamestudio.com",
      "scopes": ["com.riseon", "com.google.firebase"]
    },
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": ["com.cysharp", "com.google"]
    }
  ],
  "dependencies": {
    "com.riseon.analytics.firebase": "6.0.1"
  }
}
```
<!-- /riseon:self-install -->

Git: `https://github.com/riseongamestudio/Analytics.git?path=/Firebase`; retain all registries because the Firebase SDK is served by RiseOn. Local: `"com.riseon.analytics.firebase":"file:D:/path/to/Analytics/Firebase"`.

## Overview

AnalyticsSdk dispatches to this adapter. AnalyticsFirebaseSdk.Boot in RiseOn.Analytics.Firebase is Background and Requires Analytics Core, Consent, and Firebase.

## Quick start

1. Provide Android/iOS configuration following [Firebase Core](https://github.com/riseongamestudio/Firebase/blob/main/Core/README.md).
2. Enable AdMob consent mode as described below.
3. Select Firebase for events under RiseOn > Analytics and call the [Core APIs](https://github.com/riseongamestudio/Analytics/blob/main/Core/README.md#quick-start).
4. Enable Google Play Linked only when Firebase is linked to Google Play. Handle startup through Firebase Core/Bootstrap and dispatch failures through Analytics tasks.

## Sent data

| Call | Firebase receives |
|---|---|
| AnalyticsSdk.Log | LogEvent with the exact name and parameters |
| AnalyticsSdk.LogAdRevenue | ad_impression: ad_platform (mediation), ad_source (winning network), ad_format, ad_unit_name, value, currency |
| AnalyticsSdk.LogPurchase | iOS: LogAppleTransactionAsync(transactionId), needed for Unity IAP 5/StoreKit 2. Android with Google Play Linked: no manual call, because linked Firebase records purchases and another call duplicates revenue. With it disabled (default): in_app_purchase with product_name, value, currency, quantity, following Firebase Unity guidance |
| AnalyticsSdk.SetUserId / SetUserProperty | Vendor SetUserId / SetUserProperty |

Ad/purchase standard events send only when Firebase is checked for that row in Standard Events. Google Play Linked is under Services > Firebase Analytics and saves to Assets/RiseOn/Analytics.Firebase/Resources/RiseOnFirebaseAnalyticsSettings.asset. Link the project under Firebase Console > Project settings > Integrations.

Await AnalyticsFirebaseSdk.Boot.WhenReady() before dispatch. Failed retains the original exception and offers Retry; Editor follows the same step without native calls. Pre-readiness calls fail immediately.

## Firebase naming rules

Invalid Events entries report errors immediately and block builds. Log faults in all builds for event/parameter names outside 1-40 letters/digits/underscores starting with a letter, reserved firebase_/google_/ga_ prefixes, reserved events such as first_open/session_start/error, more than 25 parameters, strings over 100 characters, or duplicate parameters.

User properties require 1-24 characters starting with a letter, avoiding those prefixes and first_open_time, first_visit_time, last_deep_link_referrer, user_id, first_open_after_install. Values allow at most 36 characters; null deletes. Invalid names/values fault before SDK dispatch. Check reports default/null/duplicate parameters as data errors.

## Consent

Enable consent mode in AdMob before running. If Firebase must be ready before the first UMP request, configure Consent after Firebase in Bootstrap. The adapter runs only after all three prerequisites; use Bootstrap recovery rather than PopResultAsync or runtime gates.

UMP owns consent mode when enabled in AdMob. After Consent, Android/iOS collection follows the data-collection choice. In GDPR regions enable only when storage/read consent is granted; other regions default to allowed. Child-directed games disable collection. Reapply policy when choices change. ATT controls tracking independently of policy-compliant Analytics collection.

Click Create Firebase settings to edit Google Play Linked; opening the page creates nothing. Business settings reside under Assets/RiseOn/Analytics.Firebase/Resources/.

## Components

| Component | Purpose |
|---|---|
| [FirebaseAnalyticsSink](Runtime/FirebaseAnalyticsSink.cs) | Adapter authors inspect post-Boot conversion |
| [Firebase Analytics settings](Editor/FirebaseAnalyticsEditor.cs) | Configure Google Play linkage |

## Boot profiles

Configure enabled state, blocking/background execution, predecessors, weight, text, failure actions, and slow thresholds per profile at Project Settings > RiseOn > Bootstrap. The pack declares CreateDefaults() and required dependencies; its business settings remain separate.

Auto starts once from the first scene; unassigned scenes use Default. For explicit startup, disable Auto and call BootstrapSdk.Start(BootProfiles.Gameplay) after Apply profile keys. It returns immediately and returns the same BootRun for the same profile. Await BootstrapSdk.WhenReady() for blocking steps or the pack BootStep.WhenReady() for its outcome. Waiting before activation or on disabled steps fails explicitly; changing profile after activation is rejected. Snapshot/Report includes background steps.

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## License

MIT; see [LICENSE.md](LICENSE.md).
