# RiseOn.Analytics

Use static AnalyticsSdk to send events, revenue, and player properties to installed services. Bootstrap starts Core/adapters through explicit BootStep prerequisites. Package com.riseon.analytics; namespace RiseOn.Analytics.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Project settings](#project-settings)
- [Standard events](#standard-events)
- [Events](#events)
- [Failures](#failures)
- [Writing a service](#writing-a-service)
- [Components](#components)
- [Change log](#change-log)
- [License](#license)

## Requirements

| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 minimum | Unity Hub | Current compiler/API baseline; earlier Editors are unsupported; native acceptance remains a release gate |
| Odin Inspector | Asset Store | Settings controls |
| com.riseon.bootstrap 6.0.2 | package.json/RiseOn | Boot configuration/monitoring |
| com.riseon.consent 7.0.2 | package.json/RiseOn | Services such as AppsFlyer wait for consent/ATT and receive later choice changes |
| com.riseon.core 8.0.0 | package.json/RiseOn | Editor controls |
| com.cysharp.unitask 2.5.11 | package.json/OpenUPM | Async APIs |
| At least one service | [Firebase](https://github.com/riseongamestudio/Analytics/blob/main/Firebase/README.md) or [AppsFlyer](https://github.com/riseongamestudio/Analytics/blob/main/AppsFlyer/README.md), via Install or manifest | Event destination |

Package Manager resolves versions from Unity/configured registries even with Git installs. Install Odin first; it is not on UPM. Without it, RiseOn.Analytics.Requirements reports one error. Android/iOS dispatch analytics. Desktop/WebGL build without mobile settings; Core and each adapter log one startup error and do not send, Boot returns NotApplicable and sinks Unsupported, including Firebase WebGL. Editor validates and logs Console previews without native calls.

Optional integrations:

- With com.riseon.ads, every impression's revenue is bridged automatically. For manual LogAdRevenue, clear Link RiseOn Ads.
- With com.riseon.iap, confirmed store purchases are bridged automatically. For manual LogPurchase, clear Link RiseOn Iap and log once after store confirmation.

## Installation

Configure RiseOn scope com.riseon and OpenUPM scopes com.cysharp/com.google for UniTask and Consent's External Dependency Manager.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    {
      "name": "RiseOn",
      "url": "https://upm.riseongamestudio.com",
      "scopes": ["com.riseon"]
    },
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": ["com.cysharp", "com.google"]
    }
  ],
  "dependencies": {
    "com.riseon.analytics": "6.0.2"
  }
}
```
<!-- /riseon:self-install -->

Git dependencies still use registry versions: retain OpenUPM, and resolve Core/Consent through RiseOn or install their Git URLs first in that order. Add `https://github.com/riseongamestudio/Analytics.git?path=/Core` in Package Manager. Local: `"com.riseon.analytics":"file:D:/path/to/Analytics/Core"`.

## Overview

AnalyticsSdk.Boot runs after ConsentSdk.Boot. Adapter namespaces expose AnalyticsFirebaseSdk.Boot and AnalyticsAppsFlyerSdk.Boot; Firebase also Requires FirebaseSdk.Boot. Analytics steps default to Background. Await allowing outcomes before dispatch; calls before readiness fail instead of queuing. Configure stage/progress/recovery in Bootstrap and events at Project Settings > RiseOn > Analytics.

## Quick start

```csharp
await AnalyticsSdk.Log(AnalyticsEvent.level_complete);
await AnalyticsSdk.Log(AnalyticsEvent.level_fail, "level_id", "w1_l3");
await AnalyticsSdk.Log(AnalyticsEvent.level_start, new AnalyticsParameter("level_id", "w1_l3"), new AnalyticsParameter("retry", 2));
await AnalyticsSdk.SetUserProperty("cohort", "b");
```

- Define Events and Apply event names to create AnalyticsEvent members.
- Parameters are string/integer/floating point; numeric formatting uses InvariantCulture.
- A single parameter accepts name/value directly. Exactly two parameters need explicit new AnalyticsParameter(...); target-typed new(...) is ambiguous (CS0121). Three or more permit shorthand.
- Call on the Unity thread, inside async UniTask; await and handle failures. Log snapshots parameters before validation/dispatch so arrays may be reused.
- Await Core/adapters' allowing outcomes. Failed uses Bootstrap Retry. Vendor startup cannot be canceled, so wait for SDK completion instead of starting parallel attempts.
- WaitUntilStartedAsync("appsflyer") or another service ID returns Started, ChildDirected, Disabled for missing AppsFlyer keys, Unsupported outside mobile, or EditorPreview. Technical failures fault.
- Configure automatic impression and purchase bridging as described under [Requirements](#requirements).
- Revenue/purchases use each checked service's native standard-event API.

## Project settings

Open RiseOn > Analytics or Edit > Project Settings > RiseOn > Analytics. Settings save to Assets/RiseOn/Analytics/Resources/RiseOnAnalyticsSettings.asset; the Inspector only opens that page.

Services lists installed and known uninstalled packages alphabetically. Package rows show installed version; Install selects a registry version when Core is registry-based, or the sibling AppsFlyer/Firebase directory when Core is local. Update appears for newer versions; Uninstall appears for manifest entries. The toolbar offers Update All and version refresh. Uninstalled rows show only names; installed settings fold beneath service names. Standard Events and Events configure standard/game routing.

## Standard events

Ad Revenue and Purchase rows map to vendor standard APIs/reports. Columns represent installed services and Editor, with service logos/tooltips. All cells default enabled, including future rows. Editor only logs to Console; uncheck a cell to suppress it.

Link RiseOn Ads and Link RiseOn Iap default enabled after their respective rows, and are disabled when the package is absent. Clear them for manual logging. The bridge retains session revenue until Core/Consent and each adapter finish startup; IAP granting/confirmation never waits for Analytics. Delivery goes once to each Started adapter, failed/canceled calls preserve cause/content, and nothing retries automatically or persists across sessions.

To send a standard event as a custom event, uncheck that vendor's standard row before calling Log; otherwise duplicate-name validation turns red and blocks builds.

## Events

Each row has Name (the sent name and AnalyticsEvent member, escaped with @ for C# keywords), per-service checkboxes, and Description (generated XML documentation). Add defaults all services enabled; newly installed services receive events until unchecked. SetUserId/SetUserProperty always target all services. Stable random IDs preserve serialized AnalyticsEvent fields across other renames/removals.

Edits save directly with Ctrl+Z support. When the list differs from generated output, the page warns:

- Preview event usages locates exact AnalyticsEvent symbols. Refactor event usages writes previewed Assets/embedded-package sources, rejecting changed previews. Refactor before applying the new enum.
- Apply event names writes the event file only and never rewrites callers.
- Revert event edits restores the last matching snapshot, including IDs/descriptions/routing; later edits are lost but Undo can restore. The local Library snapshot is unavailable before first match or after externally changed output.

Leaving a dirty page offers Apply event names / Discard event edits; without a revert baseline it offers Apply / Keep. Builds wait for applied output. Errors appear at page top with Edit targeting the row and block output/build:

| Problem | Repair |
|---|---|
| Not a C# identifier (letter/_ then letters/digits/_) or reserved value__ | Rename |
| Receiving service's name rules fail, such as Firebase's 40-character/start-letter/reserved-name/prefix rules | Rename |
| Duplicate names | Remove a row |
| Conflict with a checked vendor standard event that also receives this event | Clear standard routing or rename |
| Duplicate random IDs after merge | Remove/re-add the event not referenced by stored enum fields |
| Asset/output mismatch | Apply event names or Revert event edits |

The generator reads Assets/RiseOn/Analytics/Generated/Events.RiseOnAnalyticsGenerator.additionalfile and generates AnalyticsEvent during compilation without a .cs file. Pull/merge imports preserve file and IDs; explicitly Apply or Preview/Refactor. Malformed lines, often merge conflicts, report RISEONAN001; open the page and Apply.

Removal searches source, open/unsaved scenes, prefabs, and ScriptableObjects under Assets. If used, confirmation lists usages; Cancel preserves the list, Remove uses table Undo. Developers update usages themselves.

## Failures

| Case | Result |
|---|---|
| Receiving-service validation failure | Log faults with all problems before any service dispatch, in every build |
| Service startup failure | Boot Failed retains original exception and Retry; never becomes Disabled |
| AppsFlyer child-directed policy | ChildDirected; calls finish without native dispatch |
| SDK call throws | Task faults; other already-started service calls may finish, so avoid blind global retries |
| Log receives a non-enum number | ArgumentException |
| Before Boot/adapter readiness | InvalidOperationException; await step outcome |
| Missing required mobile settings | Build stops until enabled-service configuration is repaired |
| Desktop/WebGL | Build passes; Core/adapters log one startup error, registered services return Unsupported, no dispatch |
| Empty AppsFlyer Dev Key / iOS App Store ID | Disabled after Consent, no dispatch; other services continue |

Ads/IAP bridges and consent updates use Forget(); errors reach UniTaskScheduler.UnobservedTaskException. Monitor it in game error handling, or disable the bridge and await manually. Read original Boot exceptions; technical failures never become child policy. Firebase requires Core, Consent, and real Firebase; configure Consent after Firebase if UMP needs Firebase first.

## Writing a service

Implement IAnalyticsSink, register before the first scene, and define an adapter BootStep requiring AnalyticsSdk.Boot plus the real SDK. It calls AnalyticsSdk.StartAsync(id); registration does not start the SDK.

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
private static void Register() => AnalyticsSdk.Register(new MySink());
```

StartAsync returns UniTask<AnalyticsStartResult>: throw technical errors, reserve ChildDirected for policy, and Disabled for explicit configuration. Core returns Unsupported before sink startup outside mobile. Dispatch returns UniTask when the bridge accepts the call, without server-receipt guarantees. Revenue/purchase structs are passed by value.

Editor adapters call AnalyticsEditor.RegisterService in InitializeOnLoadMethod to appear in Services and validate builds. eventProblems validates per-service event names; standardEvents declares named vendor standard events to prevent custom duplicates. icon labels Events/Standard Events columns, otherwise service names appear. An expand callback synchronizes all nested settings, including collapsed trees, on Alt+click of Services/service rows.

Create Analytics settings is explicit and opening the page does not write. Events catalogs live in Assets/RiseOn/Analytics/Generated/; Apply generates current configuration.

## Components

| Component | Purpose |
|---|---|
| [AnalyticsSdk](Runtime/AnalyticsSdk.cs) | Events and service monitoring |
| [IAnalyticsSink](Runtime/IAnalyticsSink.cs) | Custom service implementation |
| [Analytics settings](Editor/AnalyticsSettingsProvider.cs) | Configuration/event enum generation |

Tests use RiseOn.Core.TestSupport to guard file/meta state and clean owned folders. Current release dependencies are declared in package.json.

## Boot profiles

Configure enabled state, blocking/background execution, predecessors, weight, text, failure actions, and slow thresholds per profile at Project Settings > RiseOn > Bootstrap. The pack declares CreateDefaults() and required dependencies; its business settings remain separate.

Auto starts once from the first scene; unassigned scenes use Default. For explicit startup, disable Auto and call BootstrapSdk.Start(BootProfiles.Gameplay) after Apply profile keys. It returns immediately and returns the same BootRun for the same profile. Await BootstrapSdk.WhenReady() for blocking steps or the pack BootStep.WhenReady() for its outcome. Waiting before activation or on disabled steps fails explicitly; changing profile after activation is rejected. Snapshot/Report includes background steps.

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## License

MIT; see [LICENSE.md](LICENSE.md).

## Headless Core AI CLI

The `analytics` provider registers typed actions taking only `{}`. Discover them through Core's action API, preview the selected action and execute the unchanged plan with its reviewed revision. Mutations also require a request ID.

| Action | Result |
| --- | --- |
| `analytics.settings.create` | Calls the production settings creator; existing settings return `noOp`, occupied paths are refused. |
| `analytics.catalog.preview` | Lists event catalog Apply output paths without writing, assigning IDs or requesting compilation. |
| `analytics.catalog.apply` | Calls `AnalyticsEventsFile.Sync`, saves authored IDs/unsaved settings when necessary and reads actual output hashes. |
| `analytics.validation.check` | Returns safe local settings/service/catalog diagnostics in `issuesAfter`; `validated`, `needsInput` or `validationUnavailable`, with no writes. |

No action starts Analytics, boots native services, emits test/live events, contacts a dashboard or opens a modal. Validation invokes only the same local registered-service validators as Project Settings. A missing settings asset is reported as information because runtime defaults are supported. An installed third-party service with unprojected blocking issues is represented by a generic safe blocker, never mistaken for a successful validation.

Plans guard the project revision, unsaved settings, service declarations, local validation state, current catalog/checkpoint bytes and metadata. Changed or forged inputs require a new preview. Stop Play for mutations; reads remain available. Creation, unchanged valid catalogs and checkpoint-only changes do not request compilation. Unknown serialized asset hashes are `""`, never `null`, so JsonUtility CLI round trips retain plan identity; execution supplies hashes read from disk and fails if an advertised output is missing.

The output allowlist contains only the authored Resources settings when saved, `Assets/RiseOn/Analytics/Generated/Events.RiseOnAnalyticsGenerator.additionalfile`, `Library/RiseOn/AnalyticsEventsApplied.json` and Unity metadata for written Assets paths. Generated input is written only through the official catalog writer. Existing event IDs/names are preserved. Rename/removal or malformed existing catalog input is refused before caller scanning; complete the production refactor workflow in Project Settings first. The headless CLI does not edit caller scripts or discard authoring.

EditMode filters: `RiseOn.Analytics.Tests.AnalyticsSetupActionTests;RiseOn.Analytics.Tests.AnalyticsSetupBackendTests;RiseOn.Analytics.Tests.AiProviderTests;RiseOn.Analytics.Tests.CatalogEditsTests`. Backend/readback and JsonUtility tests need actual Unity; offline lint/generator checks do not establish their execution.
