# Change log

## [8.0.2] - 2026-12-31

- Remove the outdated SPM build blocker: the pinned SDK already embeds its dynamic frameworks during iOS export.
- Expose platform enablement to Analytics so Adjust can warn when both attribution services are enabled.

## [8.0.1] - 2026-12-25

- The popup for a failed start, when chosen in the step's settings, has its own words instead of a general message.

## [8.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 9. What happens when the step fails is now chosen in the step's own settings on the Bootstrap page. The default is to continue, as before.

## [7.0.1] - 2026-12-23

- **Fixed:** no session reached AppsFlyer, so installs and launches were missing. The SDK 7 session-ready listener is now registered and every foreground starts its session.

## [7.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 7, RiseOn.Consent 8 and RiseOn.Analytics 7; its boot step returns `UniTask`.

## [6.0.3] - 2026-12-19

- Publish AppsFlyer after the Analytics Core 6.0.1 registry index is live.

## [6.0.2] - 2026-12-19

- Publish AppsFlyer after the Analytics Core 6.0.1 registry release.

## [6.0.1] - 2026-12-19

- Publish the Odin Inspector 4.1 gate with the Unity 6000.7 dependency closure.

Significant changes to com.riseon.analytics.appsflyer follow [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and [Semantic Versioning](https://semver.org/).
## [6.0.0] - 2026-12-18

- **Breaking:** Unity 6000.7.0f1 is now the minimum supported Editor version.

### Changed

- Migration for `com.riseon.analytics.appsflyer@6.0.0`: the package ID remains `com.riseon.analytics.appsflyer`. Use namespace `RiseOn.Analytics.AppsFlyer` and `AnalyticsAppsFlyerSdk`. Update assembly references and singular RiseOn settings/resource paths together. No compatibility aliases are provided.


## [4.0.0] - 2026-12-08

### Changed

- Configure Boot through Bootstrapper 4.0.0 profiles; declare CreateDefaults() and keep business settings separate.
- Waiting before activation or on disabled steps fails explicitly; dependencies match the verified local sandbox.

## [3.0.1] - 2026-12-07

### Changed

- Install Bootstrapper 3.0.1 as listed in README.

## [3.0.0] - 2026-12-06

- AppsFlyerAnalyticsSdk.Boot is Background and Requires Core/Consent; await outcome before dispatch. Empty keys yield Disabled; technical failures retain Failed details.
- Desktop/WebGL build without mobile configuration; each pack logs one startup error, without prebuild blocking or native calls.
- Explicit settings creation under Assets/RiseOn/Analytics.AppsFlyer/Resources/. Move older assets from Assets/RiseOn/Resources/ through Project, retaining .meta. Opening the page creates/moves nothing.
- Minimum Analytics 4.0.0, Consent 5.0.0, Bootstrapper 3.0.0.

## [2.0.2] - 2026-12-03

### Fixed

- AppsFlyer/root README dependency tables use minimum Analytics Core 3.0.1, matching package.json and migration guidance.

## [2.0.1] - 2026-12-03

### Changed

- Minimum Analytics 3.0.1 makes Edit expand Services; API/settings data are unchanged.

### Fixed

- Missing Dev Key/App Store ID errors offer Create and Edit to create settings, expand Services > AppsFlyer, and focus the field. Existing assets use Edit; collecting errors never creates assets.

## [2.0.0] - 2026-12-03

### Shared alignment

- Sibling documentation uses full GitHub URLs in independently installed tarballs.
- Launcher, checklist, and lint/release workflows share a SHA/digest-checked UPM revision. Run python tools/riseon.py check through CONTRIBUTING; tooling remains outside archives.
- Package metadata identifies source and self-install examples match the manifest. Check C# worktree/blob/archive bytes; retain versions until release.

- Use adapter-specific ANALYTICS_APPSFLYER_SUPPORT_EDM_SPM for SPM validation instead of a cross-package define.

### Changed

- Minimum Analytics 3.0.0. Await APIs for startup/native failures; new sink contract separates ChildDirected policy from faulting technical errors.
- Android/iOS Players only; Editor retains validation/preview.

### Fixed

- Single-use helpers become static locals; shared helpers remain at class scope.
- Check rejects null/default/duplicate parameters before dictionary creation; never silently choose a duplicate value.
- Bootstrap uses AlwaysLinkAssembly. Alt+click Services expands nested adapter settings. Editor nameof keeps serialized keys.

## [1.0.3] - 2026-11-26

### Added

- Block custom af_purchase events when AppsFlyer receives both that event and the Standard Events Purchase row.
- Block iOS SPM resolution, which causes launch crashes; Use CocoaPods disables it.

### Changed

- AppsFlyer logo labels its Events/Standard Events columns.
- Release-wave Analytics dependency 2.0.0.

## [1.0.2] - 2026-11-20

### Changed

- Tested Unity minimum 6000.3 replaces untested 6000.0; Package Manager rejects older projects.
- Release-wave Analytics dependency 1.0.2.

## [1.0.1] - 2026-11-20

### Fixed

- Without Odin, exclude Odin-dependent assemblies and report one Requirements error instead of compiler cascades.

## [1.0.0] - 2026-11-20

Initial release.
