# RiseOn Analytics Adjust

Adjust attribution, dashboard events, ad revenue and purchases through [Analytics Core](https://github.com/riseongamestudio/Analytics/blob/main/Core/README.md). Package `com.riseon.analytics.adjust`; namespace `RiseOn.Analytics.Adjust`.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Data and privacy](#data-and-privacy)
- [CLI and AI actions](#cli-and-ai-actions)
- [Components](#components)
- [Change log](#change-log)
- [License](#license)

## Requirements

Unity 6000.7.0f1 and Odin Inspector 4.1 are required. Install Odin before this package. The package installs Analytics Core, Consent, Bootstrap and UniTask, plus the official Adjust Unity SDK through the RiseOn mirror. The exact SDK version is pinned in package.json. The SDK itself declares Unity 2022.3 as its minimum.

Adjust 5.9's iOS native SDK requires Swift Package Manager. Install External Dependency Manager 1.2.187 or later, and enable **Assets > External Dependency Manager > iOS Resolver > Settings > Swift Package Manager** before exporting iOS. Missing SPM support blocks enabled iOS builds. Android uses the SDK's pinned Maven dependencies, including Play Install Referrer 2.2.

## Installation

Install Odin Inspector first. Keep the project's existing registries and dependencies, and add the `com.adjust` scope to the RiseOn registry:

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon", "com.adjust"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": {
    "com.riseon.analytics.adjust": "1.0.0"
  }
}
```
<!-- /riseon:self-install -->

Git: use `https://github.com/riseongamestudio/Analytics.git?path=/Adjust` in Package Manager; keep the registries for dependencies. Local: use `"com.riseon.analytics.adjust": "file:D:/path/to/Analytics/Adjust"`. The Analytics page also lists Adjust among the providers available to install.

The mirror must be published and allowed by the registry owner before registry installation works. During local integration use the prepared `com.adjust.sdk` snapshot as a `file:` dependency. No package declares a Git dependency.

## Overview

The service registers before the first scene and starts only through its Bootstrap step after Core and Consent. Calls use the existing Analytics API and queue. Event codes are part of the shared catalog; no game-side Adjust event calls are required.

## Quick start

1. An Adjust account owner creates an Android app and an iOS app in [AppView > All apps](https://suite.adjust.com/apps). Open the app's **App information** to copy its app token. These are separate apps even when both belong to the same game. See [app tokens](https://help.adjust.com/en/article/app-token-and-reporting-currency).
2. Open **Project Settings > RiseOn > Analytics**, expand **Services > Adjust**, and click **Create Adjust settings**. Paste each platform's app token. A blank token intentionally disables that platform. A nonblank app token must contain twelve letters or digits.
3. In each Adjust app, open **Events** and create each event you want to measure, including a purchase event. Copy the six-character event token from that event's row. See [event setup](https://help.adjust.com/en/article/add-events).
4. Paste those tokens into the Android and iOS fields under the event in the Analytics event list. Set the **Purchase** token in **Standard Events** as well. Keep the logical C# event names; a token can start with a digit and does not become an enum name. A blank platform code displays **Not sent** and skips Adjust for that event. Firebase Analytics and AppsFlyer continue receiving it. Malformed and duplicate tokens are issues, including a duplicate between a custom event and the standard purchase. They block an enabled platform; on a platform whose app token is blank, they remain warnings.
5. Add `AnalyticsAdjustSdk.Boot` to the Bootstrap profile alongside `AnalyticsSdk.Boot` and Consent. The step declares Core and Consent prerequisites. Registration never starts the SDK. Editor play previews through Core and never initializes the native SDK.

App tokens are included in the installed app. Settings are stored at `Assets/RiseOn/Analytics.Adjust/Resources/RiseOnAdjustSettings.asset`; event tokens belong to the Core Analytics settings asset.

## Environment and logs

**Automatic** uses Sandbox and Verbose SDK logs in the Editor and Development builds, Production and Suppress in release builds. Environment and log level each have an explicit override. Core's Editor service prints the game's calls; Editor preview makes no native or dashboard request.

## Data and privacy

| Core call | Adjust behavior |
|---|---|
| `Log` | Maps the logical event name to the current platform token and sends callback parameters |
| `LogAdRevenue` | AdMob uses `admob_sdk`; MAX uses `applovin_max_sdk`; network, unit, placement, currency and major-unit value are retained |
| `LogPurchase` | Uses the standard Purchase token, currency and total paid amount; the store order/transaction ID becomes `DeduplicationId`; product and quantity are retained |
| `SetUserId` | `SetExternalUserId`; null or empty removes it |
| `SetUserProperty` | No operation: Adjust has no equivalent user-property table |

Purchases are revenue reporting, not receipt verification. A Play order ID is never substituted for a purchase token. Use only one ad-revenue reporting path; Core already bridges RiseOn Ads and Iap when their links are enabled.

Adjust starts after the same Consent prerequisite as AppsFlyer, and also skips startup for child-directed games. COPPA and Play Kids config values derive from Consent's child-directed state; the child gate takes precedence and no SDK is initialized for children. No SDK-owned ATT prompt is enabled: Consent owns ATT. Deferred link auto-opening is disabled. This adapter adds no deep-link or uninstall API, matching the current AppsFlyer adapter's scope.

Before initialization and on every consent change, the adapter sends third-party sharing, Google DMA `eea`, `ad_user_data`, `ad_personalization`, and measurement consent. Consent currently exposes TCF Purpose 1 (storage access), not separate DMA advertising grants. Purpose 1 is not treated as permission for advertising data or personalization: in GDPR regions third-party sharing, `ad_user_data` and `ad_personalization` remain denied. Outside those regions, sharing also excludes sale/sharing opt-out and unauthorized tracking. The `eea` flag conservatively uses Consent's GDPR-region signal. Forwarding affirmative, granular DMA grants requires a corresponding Consent contract; the settings page and CLI report this limitation. Measurement requires a CMP grant where GDPR applies and is off for children. Withdrawal sends false values and suppresses later events, revenue and user-ID calls. Withdrawal is not a data-erasure request.

When both Adjust and AppsFlyer have nonblank credentials for a platform, settings and CLI issues warn that ad networks may count installs twice. The warning does not block a build.

## CLI and AI actions

Discover `unity command riseon actions --pack analytics` and `unity command riseon issues --pack analytics --include-info`. Actions use the Core preview/apply protocol: preview with input, retain the complete returned plan, then apply that plan with its revision and a stable request ID. No authoring action starts an SDK.

- `analytics.adjust.settings.create` with `{}` creates the Resources asset without replacing existing settings. `analytics.adjust.settings.move` with `{}` moves a project-owned settings asset into its Resources location while preserving its GUID, matching **Move it** on the page.
- `analytics.adjust.settings.set` edits `androidAppToken`, `iosAppToken`, `environment` and `logLevel`. Omit a value to keep it; an empty token disables that platform. Token inputs use Core's secret lease: preview masks them, apply consumes the in-memory value, and an Editor reload requires a new preview. For example use `{"environment":"Sandbox","logLevel":"Verbose"}`. `core.settings.set` can also edit the non-token overrides using discovered property paths.
- `analytics.event-code.set` sets or clears one code, for example `{"service":"adjust","eventId":123,"platform":"Android","code":"abc123"}`. Use the catalog's stable integer ID, not its enum position. For purchase use `{"service":"adjust","standard":true,"standardEvent":"Purchase","platform":"IOS","code":"def456"}`. Empty `code` skips that platform. The action writes only settings and reports resulting validation issues.
- `analytics.validation.check` collects the same setup, code and multiple-attribution issues as the page. Existing `analytics.catalog.preview` / `analytics.catalog.apply` author logical enum declarations.

## Components

No scene component is required. `AnalyticsAdjustSdk.Boot` starts the service; the settings asset holds app tokens, environment and log overrides. Core owns event codes and routing.

## Verification

With a real account, use Sandbox, log a mapped event on a device, and follow [Adjust's testing guide](https://dev.adjust.com/en/sdk/testing/). Valid local tokens and a successful build do not prove dashboard delivery or partner configuration. No account registration is performed by this package.

## Failures and disabled states

| Condition | Result |
|---|---|
| Blank app token | That platform is disabled; no SDK call |
| Child-directed game | Attribution is skipped, as with AppsFlyer |
| Missing Core or Consent prerequisite, or a native initialization exception | Boot reports failure; a retry uses Core's startup state machine |
| Blank event token | Only that service and platform skip the event |
| Malformed or duplicate token | An issue for that platform; blocking only while the service is enabled |
| Purchase missing its store order/transaction ID | Core reports this provider's delivery error; it does not fabricate deduplication |
| Native delivery exception | Core reports the failed delivery; other services continue |
| Editor or unsupported player | Core preview or unsupported result; no mobile SDK call |

## Sources

[SDK 5.9 source](https://github.com/adjust/unity_sdk/tree/v5.9.0), [events](https://dev.adjust.com/en/sdk/unity/features/events/), [ad revenue](https://dev.adjust.com/en/sdk/unity/features/ad-revenue/), [privacy and DMA](https://dev.adjust.com/en/sdk/unity/features/privacy/), [configuration](https://dev.adjust.com/en/sdk/unity/configuration/), [5.9 SPM release notes](https://github.com/adjust/unity_sdk/releases/tag/v5.9.0).

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## License

MIT; see [LICENSE.md](LICENSE.md). The separate Adjust SDK retains Adjust GmbH's MIT licence.
