# RiseOn.Analytics.AppsFlyer

AppsFlyer is a service for [Analytics Core](https://github.com/riseongamestudio/Analytics/blob/main/Core/README.md). Package com.riseon.analytics.appsflyer; namespace RiseOn.Analytics.AppsFlyer.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Project settings](#project-settings)
- [Startup](#startup)
- [Sent data](#sent-data)
- [Components](#components)
- [Change log](#change-log)
- [License](#license)

## Requirements

| Dependency | Version / installation | Purpose |
|---|---|---|
| Unity | 6000.7.0f1 minimum, Unity Hub | Current compiler/API baseline; earlier Editors are unsupported |
| Odin Inspector | Asset Store | AppsFlyer settings controls |
| com.riseon.consent | 7.0.0, package.json/RiseOn | Consent before startup |
| com.riseon.bootstrap | 6.0.0, package.json/RiseOn | Boot/recovery |
| com.riseon.analytics | 6.0.0, package.json/RiseOn | Game API |
| appsflyer-unity-plugin | 7.0.2, package.json/RiseOn | Vendor SDK |
| com.cysharp.unitask | 2.5.11, package.json/OpenUPM | Async |

Package Manager resolves dependencies through configured registries even with Git installs. Install Odin first; otherwise RiseOn.Analytics.AppsFlyer.Requirements reports its absence. Android/iOS use the SDK; Editor validates/previews. Desktop/WebGL build without mobile keys, log one startup error, return Unsupported, and never call the SDK.

## Installation

Use RiseOn scopes com.riseon/appsflyer-unity-plugin and OpenUPM scopes com.cysharp/com.google. The Analytics page also offers Install.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    {
      "name": "RiseOn",
      "url": "https://upm.riseongamestudio.com",
      "scopes": ["com.riseon", "appsflyer-unity-plugin"]
    },
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": ["com.cysharp", "com.google"]
    }
  ],
  "dependencies": {
    "com.riseon.analytics.appsflyer": "6.0.4"
  }
}
```
<!-- /riseon:self-install -->

Git: `https://github.com/riseongamestudio/Analytics.git?path=/AppsFlyer`; keep registries because the vendor SDK is served by RiseOn. Local: `"com.riseon.analytics.appsflyer":"file:D:/path/to/Analytics/AppsFlyer"`.

## Overview

AnalyticsSdk sends events/revenue to AppsFlyer. AnalyticsAppsFlyerSdk.Boot in RiseOn.Analytics.AppsFlyer is Background and Requires Core and Consent. Configure Dev Key and App Store ID on the Analytics page.

## Quick start

1. Install Core and this adapter, then open Project Settings > RiseOn > Analytics.
2. Set Services > AppsFlyer > Dev Key for Android; also provide App Store ID for iOS. Leave the corresponding key empty when unused on that target.
3. Declare events, Apply event names, and await AnalyticsSdk.Log(...) following [Core](https://github.com/riseongamestudio/Analytics/blob/main/Core/README.md#quick-start).
4. Await AnalyticsSdk.WaitUntilStartedAsync("appsflyer") and handle task failures. Disabled means empty keys; ChildDirected means the service deliberately does not start for children.

## Project settings

Services > AppsFlyer saves Assets/RiseOn/Analytics.AppsFlyer/Resources/RiseOnAppsFlyerSettings.asset; its Inspector only opens the settings page.

| Setting | Meaning |
|---|---|
| Dev Key | AppsFlyer > App settings > Dev key, shared by both platforms; empty/whitespace disables both |
| App Store ID | Numeric App Store link component without id; empty/whitespace disables iOS. With a Dev Key, non-digits block iOS build |
| SDK Log | Vendor logs in Development Builds only |

Enabled iOS builds reject External Dependency Manager 1.2.187+ Swift Package Manager integration: AppsFlyer 7 frameworks link dynamically without embedding, causing launch crashes. Use CocoaPods disables SPM and saves ProjectSettings/GvhProjectSettings.xml. Dev keys are included in all AppsFlyer apps and are not secrets.

## Startup

Missing settings/Dev Key yields Disabled on both targets; missing App Store ID disables only iOS. Whitespace is normalized. The step after Consent logs an informational reason without calling SDK; other services continue. Editor still previews names/routing.

With valid keys, await AnalyticsAppsFlyerSdk.Boot.WhenReady(). After Core and Consent, the adapter calls init, enableTCFDataCollection(true), then registerSessionReadyListener. The SDK reports each foreground as ready and the adapter answers with start, so the cold start and every return to the app send a session. In EU regions the SDK reads form-written TCF data; iOS ATT has already been answered, so the first session has both. Child Directed prevents startup and WaitUntilStartedAsync returns ChildDirected.

Await Analytics APIs for native bridge/dispatch failures. Bridge completion does not prove server receipt. Core Check rejects null/default/duplicate parameters before dictionary creation.

## Sent data

| Call | AppsFlyer receives |
|---|---|
| AnalyticsSdk.Log | logEvent with string parameter values |
| AnalyticsSdk.LogAdRevenue | logAdRevenue with winning network, mediation (admob to GoogleAdMob, max to ApplovinMax, levelplay to IronSource, otherwise Custom), currency/revenue; optional ad_unit, ad_type, placement |
| AnalyticsSdk.LogPurchase | af_purchase with af_revenue, af_currency, af_quantity, af_content_id, af_order_id |
| AnalyticsSdk.SetUserId | setCustomerUserId |
| AnalyticsSdk.SetUserProperty | No call; AppsFlyer has no player properties |

Standard revenue/purchase events require AppsFlyer checked in Standard Events. Game events require its Events column checked (default enabled); clear unnecessary campaign events. Create AppsFlyer settings explicitly saves keys; opening the page creates no asset. Business settings reside in Assets/RiseOn/Analytics.AppsFlyer/Resources/.

## Components

| Component | Purpose |
|---|---|
| [AppsFlyerSink](Runtime/AppsFlyerSink.cs) | Translate Analytics calls to vendor SDK |
| [AppsFlyer settings](Editor/AppsFlyerAnalyticsEditor.cs) | Keys and iOS build setup |

## Boot profiles

Configure enabled state, blocking/background execution, predecessors, weight, text, failure actions, and slow thresholds per profile at Project Settings > RiseOn > Bootstrap. The pack declares CreateDefaults() and required dependencies; its business settings remain separate.

Auto starts once from the first scene; unassigned scenes use Default. For explicit startup, disable Auto and call BootstrapSdk.Start(BootProfiles.Gameplay) after Apply profile keys. It returns immediately and returns the same BootRun for the same profile. Await BootstrapSdk.Completed for blocking steps or the pack BootStep.WhenReady() for its outcome. Waiting before activation or on disabled steps fails explicitly; changing profile after activation is rejected. Snapshot/Report includes background steps.

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## License

MIT; see [LICENSE.md](LICENSE.md).
