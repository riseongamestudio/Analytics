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

| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 or newer | Unity Hub | Editor and builds |
| [Odin Inspector](https://odininspector.com) 4.1 | By hand from the Asset Store, before this package | Editor controls; every RiseOn package requires it |
| `com.riseon.analytics` | Automatic, RiseOn registry | Game API |
| `com.riseon.firebase` | Automatic, RiseOn registry | Starts Firebase with the game's configuration files |
| `com.google.firebase.analytics` | Automatic, RiseOn registry | Firebase Analytics SDK |
| `com.cysharp.unitask` | Automatic, OpenUPM registry | Async API |
| `com.riseon.consent` | Automatic, RiseOn registry | Consent before the SDK starts |
| `com.riseon.bootstrap` | Automatic, RiseOn registry | Boot steps and startup order |

Android and iOS use the SDK. The Editor validates and previews. Desktop and WebGL builds log one error at startup and never call the SDK.

For UMP, enable consent mode in AdMob under **Privacy & messaging**.

## Installation

Install Odin Inspector first. Then add this to `Packages/manifest.json`. Keep the registries and packages the project already has.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon", "com.google.firebase"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": {
    "com.riseon.analytics.firebase": "8.0.2"
  }
}
```
<!-- /riseon:self-install -->

Git: in Package Manager, choose **Add package from git URL** and enter `https://github.com/riseongamestudio/Analytics.git?path=/Firebase`. Keep the registries above: the dependencies come from them.

Local: set the dependency to a `file:` path, `"com.riseon.analytics.firebase": "file:D:/path/to/Analytics/Firebase"`. Keep the registries above: the dependencies come from them.

The Analytics page can also install this adapter with its **Install** button.

## Overview

AnalyticsSdk dispatches to this adapter. AnalyticsFirebaseSdk.Boot in RiseOn.Analytics.Firebase is Background and Requires Analytics Core, Consent, and Firebase.

## Quick start

1. Provide Android/iOS configuration following [Firebase Core](https://github.com/riseongamestudio/Firebase/blob/main/Core/README.md).
2. Enable AdMob consent mode as described below.
3. Select Firebase for events under RiseOn > Analytics and call the [Core APIs](https://github.com/riseongamestudio/Analytics/blob/main/Core/README.md#quick-start).
4. Enable Google Play Linked only when Firebase is linked to Google Play. Handle startup through Firebase Core/Bootstrap and dispatch failures through Analytics tasks.

This adapter needs no code of its own. To check that it works, run on a device, log an event with `AnalyticsSdk.Log` and look for it in Firebase DebugView.

## Sent data

| Call | Firebase receives |
|---|---|
| AnalyticsSdk.Log | LogEvent with the exact name and parameters |
| AnalyticsSdk.LogAdRevenue | ad_impression: ad_platform (mediation), ad_source (winning network), ad_format, ad_unit_name, value, currency |
| AnalyticsSdk.LogPurchase | iOS: LogAppleTransactionAsync(transactionId), needed for Unity IAP 5/StoreKit 2. Android with Google Play Linked: no manual call, because linked Firebase records purchases and another call duplicates revenue. With it disabled (default): in_app_purchase with product_name, value, currency, quantity, following Firebase Unity guidance |
| AnalyticsSdk.SetUserId / SetUserProperty | Vendor SetUserId / SetUserProperty |

Ad/purchase standard events send only when Firebase is checked for that row in Standard Events. Google Play Linked is under Services > Firebase Analytics and saves to Assets/RiseOn/Analytics.Firebase/Resources/RiseOnFirebaseAnalyticsSettings.asset. Link the project under Firebase Console > Project settings > Integrations.

Await AnalyticsFirebaseSdk.Boot.WhenReady() before dispatch. Failed retains the original exception; Editor follows the same step without native calls. Pre-readiness calls fail immediately.

## Firebase naming rules

Invalid Events entries report errors immediately and block builds. Log faults in all builds for event/parameter names outside 1-40 letters/digits/underscores starting with a letter, reserved firebase_/google_/ga_ prefixes, reserved events such as first_open/session_start/error, more than 25 parameters, strings over 100 characters, or duplicate parameters.

User properties require 1-24 characters starting with a letter, avoiding those prefixes and first_open_time, first_visit_time, last_deep_link_referrer, user_id, first_open_after_install. Values allow at most 36 characters; null deletes. Invalid names/values fault before SDK dispatch. Check reports default/null/duplicate parameters as data errors.

## Consent

Enable consent mode in AdMob before running. If Firebase must be ready before the first UMP request, configure Consent after Firebase in Bootstrap. The adapter runs only after all three prerequisites; use Bootstrap recovery rather than PopResultAsync or runtime gates.

Builds set the native collection default off on Android and iOS when the Firebase Analytics boot step and its prerequisites are enabled. Collection follows Consent and is off until the player answers. The settings page and `analytics.validation.check` report this status. If the steps are disabled or missing, the adapter leaves collection defaults to the project and reports a warning. If another pack or the project sets collection off, it stays off until your code enables it. Turning off individual event ticks does not stop Firebase's automatic events.

Start Bootstrap with a profile that enables Analytics Firebase. Without that startup, a new install stays off. A later launch keeps Firebase's remembered runtime choice; startup never resets it to off. See [Google's collection controls](https://firebase.google.com/docs/analytics/configure-data-collection).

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
