# Change log

## [8.1.0] - 2026-12-31

- Show dashboard code fields only while their event is enabled for that service; offer project-wide SPM enablement from settings and CLI.
- Add optional per-service, per-platform dashboard event codes to custom events and standard purchases without changing logical event names or existing routing.
- Show code fields only for installed services that declare them; show blank codes as skipped and report malformed or duplicate codes as issues.
- Add the typed `analytics.event-code.set` action, reusable provider settings creation and the Adjust install row.
- Add shared iOS Swift Package Manager validation for providers that require it.

## [8.0.2] - 2026-12-25

- A checkout that changes line endings, which Git does on Windows, no longer makes the generated events look edited or out of date.

## [8.0.1] - 2026-12-25

- The popup for a failed start, when chosen in the step's settings, has its own words instead of a general message.

## [8.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 9. What happens when the step fails is now chosen in the step's own settings on the Bootstrap page. The default is to continue, as before.

## [7.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 7, whose boot steps return `UniTask`.
- **Breaking:** `Log`, `LogAdRevenue`, `LogPurchase`, `SetUserId` and `SetUserProperty` return `void`. Calls made before a service started are kept and sent when it does (256 per service; revenue and purchases are never dropped), and errors are logged instead of thrown.
- **Breaking:** `WaitUntilStartedAsync` is removed; `IsReady` says whether Boot succeeded. `Register` and `StartAsync` are for adapters and hidden from completion.
- **Breaking:** needs the RiseOn.Consent with `ConsentSdk`.
- An event with a NaN or infinite parameter is not sent, and one error names it.
- The link to Bootstrap is the shared one, in the same place on every settings page.

## [6.0.2] - 2026-12-20

- Add typed headless Analytics settings creation, event catalog preview/Apply, and local setup validation actions through the Core AI CLI.
- Bind previews to unsaved authoring, generated files, metadata and the local checkpoint; refuse member renames/removals before interactive analysis.
- Preserve empty unknown output hashes across JsonUtility plans and read actual production output hashes after writing.

## [6.0.1] - 2026-12-19

- Publish the Odin Inspector 4.1 gate with the Unity 6000.7 dependency closure.

Significant changes to com.riseon.analytics follow [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and [Semantic Versioning](https://semver.org/).
## [6.0.0] - 2026-12-18

- **Breaking:** Unity 6000.7.0f1 is now the minimum supported Editor version.

### Changed

- Migration for `com.riseon.analytics@6.0.0`: the package ID remains `com.riseon.analytics`. Use namespace `RiseOn.Analytics` and `AnalyticsSdk`. Update assembly references and singular RiseOn settings/resource paths together. No compatibility aliases are provided.


### Fixed

- Reject line breaks at the end of authored event names before generating C#; retain safe structural issue identities and distinct repeated service diagnostics.
- Restore the owner's label-width cleanup when a service settings drawer throws.
- Diagnose duplicate event names, duplicate IDs and enum-reserved names in merged generated catalogs before emitting invalid C#.
- Rebuild the source generator offline with Unity 6.7's compiler layout and isolated temporary .NET caches.

## [5.0.0] - 2026-12-08

### Changed

- Configure Boot through Bootstrapper 4.0.0 profiles; the pack declares CreateDefaults() and keeps business settings separate.
- Waiting before activation or on disabled steps fails explicitly; RiseOn dependencies match the local verified sandbox.

## [4.0.2] - 2026-12-08

### Fixed

- Utils 6.0.0 provides shared test helpers and rename orchestration, replacing copied FileGuard/compiler runners.

## [4.0.1] - 2026-12-07

### Changed

- Install Bootstrapper 3.0.1 and Utils 5.1.3 as listed in README. Utils 5.1.3 completes Apply event names CodeRename analysis within its budget.
- Core/adapter Boot failures with Retry log once; queued IAP/Ads revenue and Ready observers still receive exceptions.

## [4.0.0] - 2026-12-06

- Default IAP/Ads bridges retain revenue while Core/Consent/adapters start, deliver once to each Started adapter, and preserve error/cancellation causes and revenue content. Game APIs still fail early; bridges neither retry failed calls nor persist across sessions.
- Revert/Discard accepts duplicate/empty/invalid authoring names; validation independently blocks Apply/refactor. Leaving the page explains name errors and offers Discard/Keep. Discard changes neither scripts nor standard-event settings.
- Replace implicit startup/queuing with AnalyticsSdk.Boot after Consent and adapter-owned BootSteps. Before readiness, APIs fail explicitly; Bootstrapper owns recovery.
- Desktop/WebGL build without mobile configuration; each pack logs one startup error without prebuild blocking or native SDK calls.
- Asset import preserves additionalfile/IDs; choose Apply or Refactor on the page instead of automatic catalog writes.
- Explicit settings creation under Assets/RiseOn/Analytics/Resources/. Move older assets from Assets/RiseOn/Resources/ in Project, retaining .meta. Opening the page creates/moves nothing.
- Apply event names writes only names/catalog; Preview inspects usages and Refactor writes source separately. Revert restores unapplied authoring only; leave-page Apply/Discard describes that scope. Move older additionalfile to Assets/RiseOn/Analytics/Generated/ before Apply to avoid two catalogs; tools never move it automatically.
- Minimum Consent 5.0.0, Utils 5.1.1, Bootstrapper 3.0.0.

## [3.0.2] - 2026-12-04

### Maintenance

- LoadApplied is static local inside RevertProblem, preserving independent snapshots for each restore.
- Sends uses a block body and Message/Least constants use PascalCase; routing/layout remain unchanged.

## [3.0.1] - 2026-12-03

### Fixed

- Repeated Revert restores the same baseline IDs/descriptions/service routing; edits and Undo/Redo retain independent snapshots.
- Edit on service errors expands collapsed Services.

## [3.0.0] - 2026-12-03

### Shared alignment

- Sibling documentation uses full GitHub URLs in independently installed tarballs.
- Launcher, checklist, and lint/release workflows share a SHA/digest-checked UPM revision. Run python tools/riseon.py check through CONTRIBUTING; tooling remains outside archives.
- Package metadata identifies source and self-install examples match the manifest. Check C# worktree/blob/archive bytes; retain versions until release.

- Ads/IAP integration assemblies use matching root namespaces for new scripts; existing explicit API namespaces remain unchanged.

### Changed

- Await Log/LogAdRevenue/LogPurchase/SetUserId/SetUserProperty to receive failures in every build. Startup-waiting calls retain parameter snapshots; the 1000-pending-call limit rejects new calls rather than discarding old ones.
- Sink StartAsync returns UniTask<AnalyticsStartResult>; Started/ChildDirected represent success/policy and technical errors throw. Dispatch/ApplyConsent return UniTask; revenue structs pass by value without in.
- WaitUntilStartedAsync(id) observes startup, propagating failure to observers/pending calls. Ads/IAP/consent bridge failures reach UniTaskScheduler.UnobservedTaskException for game monitoring.
- Android/iOS Players only; other builds stop. Editor retains data checks and Console preview.
- Minimum Utils/Consent 3.0.0; read both migrations. Version/documentationUrl remain unchanged until release.
- Rename through Preview renames, Refactor AnalyticsEvent, then Apply. Apply/import writes only event output; no automatic caller edits. Symbol-based refactor checks preview freshness.

### Fixed

- AnalyticsSettingsProvider.Find uses a block body consistent with nearby methods.
- Single-use helpers become static locals; shared helpers stay at class scope.
- Validate only receiving services' naming rules; always validate C# identifiers.
- Alt+click Services/service rows expands all children; custom adapters supply expand to AnalyticsEditor.RegisterService.
- Removal previews source/asset/scene usages and requires confirmation before table Undo removes the row.
- Ads/IAP bridge assemblies use AlwaysLinkAssembly; Editor nameof references preserve serialized keys.

## [2.1.0] - 2026-11-28

### Added

- WebGL/desktop builds without removing the pack. Each nonmobile service logs one startup error and discards calls instead of starting.

### Changed

- Consent 2.1.0 supports WebGL. Consent 2.0.0 is major; 1.x users must read its migration.

## [2.0.1] - 2026-11-27

### Fixed

- Standard Events redraws immediately when column headings switch horizontal/vertical instead of waiting for pointer movement.
- Utils dependency 2.1.0.

## [2.0.0] - 2026-11-26

### Added

- Log(event, name, value) for one string/integer/floating-point parameter.
- Standard Events controls Ad Revenue/Purchase per service and Editor Console; previously all services received them. AnalyticsStandardEvent enumerates rows.
- Block custom events colliding with a standard name when the same receiving service has that standard row enabled, avoiding duplicates.
- AnalyticsEditor.RegisterService accepts standardEvents and column icon; Firebase/AppsFlyer logos are supplied.
- Ads bridge forwards AdImpression.Placement to receiving services such as AppsFlyer. It requires com.riseon.ads 3.0.0+; Ads 2.0.0 has no automatic revenue forwarding until upgraded.

### Changed

- Exactly two target-typed new parameters in Log now produce CS0121; use explicit new AnalyticsParameter. One or three-plus remain valid shorthand.
- Events becomes a per-event/per-service table. Remove Events: All/Selected and separate service lists; older sinkEvents selections are lost, so all services receive all events until reconfigured.
- Remove the Editor Services row and logInEditor. Console output now follows Editor table cells; previously disabled logs resume until those cells are unchecked.
- Remove Integrations; move Ad Revenue from Ads/Purchases from IAP to Standard Events as Link RiseOn Ads/Link RiseOn Iap, retaining saved values.
- Release-wave Utils dependency 2.0.0.

## [1.0.2] - 2026-11-20

### Changed

- Tested Unity 6000.3 replaces untested 6000.0 minimum; Package Manager rejects older projects.
- Release-wave Consent 1.0.2 and Utils 1.0.18.

## [1.0.1] - 2026-11-20

### Fixed

- Without Odin, exclude Odin-dependent assemblies and report one Requirements error instead of compiler cascades.

## [1.0.0] - 2026-11-20

Initial release.
