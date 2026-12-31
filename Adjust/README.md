# RiseOn Analytics Adjust

Adjust attribution, events, ad revenue and purchases through [Analytics Core](https://github.com/riseongamestudio/Analytics/blob/main/Core/README.md). Package `com.riseon.analytics.adjust`; namespace `RiseOn.Analytics.Adjust`.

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

Unity 6000.7.0f1 and Odin Inspector 4.1 are required. Install Odin first. Dependencies include Analytics Core, Consent, Bootstrap, UniTask and Adjust Unity SDK 5.9.0. The SDK itself requires Unity 2022.3 or later.

iOS uses Swift Package Manager with External Dependency Manager 1.2.187 or later. If the Analytics page reports SPM disabled, click **Enable Swift Package Manager**. This changes iOS dependency resolution for the whole project. Android dependencies are resolved by EDM4U.

## Installation

Keep existing registries and dependencies; include `com.adjust` in the OpenUPM scopes. OpenUPM builds that package from the release tags of Adjust's own repository; the package of the same name on npmjs.org is the Cordova plugin:

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.adjust", "com.google", "com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": {
    "com.riseon.analytics.adjust": "1.0.0"
  }
}
```
<!-- /riseon:self-install -->

Git installation: `https://github.com/riseongamestudio/Analytics.git?path=/Adjust`; keep the registries for dependencies. Local installation: use `"com.riseon.analytics.adjust": "file:../Analytics/Adjust"` for a checkout.

## Overview

Use the shared Analytics calls; this provider maps the catalog's events to each Adjust app's tokens.

## Quick start

1. In Adjust, open each Android/iOS app in **AppView > All apps > App information** and copy its [app token](https://help.adjust.com/en/article/app-token-and-reporting-currency).
2. Open **Project Settings > RiseOn > Analytics > Services > Adjust**, click **Create Adjust settings**, and paste the app token for each platform. Blank disables that platform. App tokens contain twelve letters or digits.
3. In each Adjust app's **Events** page, create the events to measure, including a purchase event. Copy their six-character [event tokens](https://help.adjust.com/en/article/add-events).
4. Paste the Android/iOS tokens under each event with its Adjust tick on, and under **Purchase** in **Standard Events**. Keep the game's C# event names. A blank code shows **Not sent** and skips Adjust for that platform; other services still receive the event. Malformed or duplicate codes appear as issues and block enabled platforms.
5. Include `AnalyticsAdjustSdk.Boot` in Bootstrap alongside Core and Consent. The step waits for both prerequisites. No scene component is needed.

Settings are saved in `Assets/RiseOn/Analytics.Adjust/Resources/RiseOnAdjustSettings.asset`; event tokens are saved with the Core event catalog.

**Automatic** environment/log settings use Sandbox/Verbose in Development builds and Production/Suppress in release builds; each has an override. Editor play previews calls through Core without starting the native SDK. With a real device, use Sandbox and [Adjust's testing guide](https://dev.adjust.com/en/sdk/testing/) to verify dashboard delivery.

## Data and privacy

| Analytics call | Adjust behavior |
|---|---|
| `Log` | Platform event token and callback parameters |
| `LogAdRevenue` | AdMob, MAX or LevelPlay source, or `publisher_sdk` for other mediations; network, unit, placement, currency and value |
| `LogPurchase` | Purchase event token, currency and paid amount; store order/transaction ID for deduplication; product and quantity |
| `SetUserId` | External user ID; null/empty removes it |
| `SetUserProperty` | No operation; Adjust has no equivalent property table |

Purchases report revenue without verifying receipts. Use one ad-revenue reporting path; Core already links RiseOn Ads and Iap when enabled.

Consent owns all prompts, including ATT; Adjust reads and reports the existing ATT status. Child-directed games skip attribution. Before startup and whenever choices change, Adjust receives Consent's DMA user-data/personalization values and measurement consent. Sharing requires an advertising user-data grant and no sale/sharing opt-out. ATT refusal does not override that grant. Measurement requires storage consent where GDPR applies; withdrawal suppresses subsequent event/revenue/user-ID reporting. No deep-link or uninstall API is added, matching the AppsFlyer adapter.

Enabling Adjust and AppsFlyer together warns that ad networks may count installs twice; it does not stop a build.

## CLI and AI actions

Use `unity command riseon actions --pack analytics` and `unity command riseon issues --pack analytics --include-info`. Preview an action, then apply the returned plan with its revision and a stable request ID.

- `analytics.adjust.settings.create` / `analytics.adjust.settings.move`: `{}` creates settings or moves them into Resources.
- `analytics.adjust.settings.set`: accepts `androidAppToken`, `iosAppToken`, `environment` and `logLevel`. Omit values to keep them; empty tokens disable platforms. Preview masks tokens; after an Editor reload, preview again. Example: `{"environment":"Sandbox","logLevel":"Verbose"}`.
- `analytics.event-code.set`: `{"service":"adjust","eventId":123,"platform":"Android","code":"abc123"}`; use the catalog's stable ID. Purchase: `{"service":"adjust","standard":true,"standardEvent":"Purchase","platform":"IOS","code":"def456"}`. Empty code clears it.
- `analytics.ios.spm.enable`: `{}` enables SPM for the whole project; also offered as the disabled-SPM issue's fix.
- `analytics.validation.check` reports setup issues; `analytics.catalog.preview` / `analytics.catalog.apply` update logical event declarations.

## Components

`AnalyticsAdjustSdk.Boot` starts the provider. Blank app tokens skip it; missing prerequisites or initialization errors fail its boot step. Core reports delivery errors independently for each service. A purchase without its store order/transaction ID fails Adjust delivery rather than fabricating deduplication.

## Sources

[SDK 5.9](https://github.com/adjust/unity_sdk/tree/v5.9.0), [events](https://dev.adjust.com/en/sdk/unity/features/events/), [ad revenue](https://dev.adjust.com/en/sdk/unity/features/ad-revenue/), [privacy](https://dev.adjust.com/en/sdk/unity/features/privacy/), [ATT](https://dev.adjust.com/en/sdk/unity/features/att/), [SPM release notes](https://github.com/adjust/unity_sdk/releases/tag/v5.9.0).

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## License

MIT; see [LICENSE.md](LICENSE.md). Adjust's SDK retains its own MIT licence. The settings icon is Adjust's mark from its [developer site](https://dev.adjust.com/favicon.ico).
