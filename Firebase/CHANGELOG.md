# Change log

## [8.0.2] - 2026-12-31

- Disable native collection by default until Consent on new installs when Firebase Analytics boot is enabled; preserve the SDK's remembered runtime choice on later launches.
- Show the collection status in settings and CLI, and warn when disabled or missing boot steps leave collection to the project.

## [8.0.1] - 2026-12-25

- The popup for a failed start, when chosen in the step's settings, has its own words instead of a general message.

## [8.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 9. What happens when the step fails is now chosen in the step's own settings on the Bootstrap page. The default is to continue, as before.

## [7.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 7, RiseOn.Consent 8 and RiseOn.Analytics 7; its boot step returns `UniTask`.

## [6.0.1] - 2026-12-19

- Publish the Odin Inspector 4.1 gate with the Unity 6000.7 dependency closure.

Significant changes to com.riseon.analytics.firebase follow [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and [Semantic Versioning](https://semver.org/).
## [6.0.0] - 2026-12-18

- **Breaking:** Unity 6000.7.0f1 is now the minimum supported Editor version.

### Changed

- Migration for `com.riseon.analytics.firebase@6.0.0`: the package ID remains `com.riseon.analytics.firebase`. Use namespace `RiseOn.Analytics.Firebase` and `AnalyticsFirebaseSdk`. Update assembly references and singular RiseOn settings/resource paths together. No compatibility aliases are provided.


### Fixed

- Reject trailing line breaks in event, parameter and user-property names before native dispatch.

## [5.0.1] - 2026-12-12

- Apply Consent's data-collection policy on Firebase Analytics startup and whenever player choices change (reviewed in the 10 December draft).
- Use served Firebase 6.1.0, Consent 6.0.1, and Bootstrapper 4.0.2.

## [5.0.0] - 2026-12-08

### Changed

- Configure Boot through Bootstrapper 4.0.0 profiles; the pack declares CreateDefaults() and keeps business settings separate.
- Waiting before activation or on disabled steps fails explicitly. RiseOn dependencies match the local verified sandbox.

## [4.0.1] - 2026-12-07

### Changed

- Install Bootstrapper 3.0.1 as listed in README.

## [4.0.0] - 2026-12-06

- FirebaseAnalyticsSdk.Boot is Background and Requires Core, Consent, and Firebase. Remove runtime gates/PopResultAsync; await allowing outcomes before dispatch.
- Desktop/WebGL build without mobile configuration; each pack logs one startup error without prebuild blocking or native SDK calls.
- Explicitly create settings under Assets/RiseOn/Analytics.Firebase/Resources/. Move older assets from Assets/RiseOn/Resources/ in Project, retaining .meta. Opening the page creates/moves nothing.
- Minimum Analytics 4.0.0, Firebase 5.0.0, Consent 5.0.0, Bootstrapper 3.0.0.

## [3.0.0] - 2026-12-03

### Shared alignment

- Sibling documentation uses full GitHub URLs in independently installed tarballs.
- Launcher, checklist, and lint/release workflows share a SHA/digest-checked UPM revision. Run python tools/riseon.py check through CONTRIBUTING; tooling remains outside archives.
- Package metadata identifies source and self-install examples match the manifest. Check C# worktree/blob/archive bytes; retain versions until release.

### Changed

- Minimum Analytics/Firebase 3.0.0. Await Analytics APIs for failures; use the new sink contract without shims.
- Android/iOS Players only. A Consent pre-request gate waits for successful Firebase startup before UMP without adding a reverse Consent dependency.

### Fixed

- Single-use helpers become static locals; shared helpers remain at class scope.
- Check reports default/null/duplicate parameters as data errors rather than null dereferences.
- User properties check five additional Firebase-reserved names; null still deletes. Validation/native failures propagate instead of only logging.
- Bootstrap uses AlwaysLinkAssembly; Alt+click Services expands the adapter settings tree.

## [2.1.0] - 2026-11-28

### Added

- WebGL builds without removing the pack; Firebase Analytics remains unavailable because the vendor Unity SDK has no WebGL version.

### Changed

- Firebase 2.0.0 is a major dependency; FirebaseInit callers must read its migration. Analytics dependency 2.1.0.

## [2.0.0] - 2026-11-26

### Changed

- Android logs in_app_purchase unless Google Play Linked is enabled under Services > Firebase Analytics (default off); 1.0.2 logged nothing on Android. Enable it for projects linked through Firebase Console > Project settings > Integrations to avoid duplicate revenue.
- Store the checkbox in Assets/RiseOn/Resources/RiseOnFirebaseAnalyticsSettings.asset. Assets outside Resources report settings errors and block builds.
- Rename service from Google Analytics to Firebase Analytics, matching package naming; Events/Standard Events columns display the Firebase logo.
- Release-wave dependencies Analytics 2.0.0 and Firebase 1.0.3.

## [1.0.2] - 2026-11-20

### Changed

- Unity minimum becomes tested 6000.3 instead of untested 6000.0; Package Manager rejects older projects through unity metadata.
- Release-wave Analytics 1.0.2 and Firebase 1.0.2.

## [1.0.1] - 2026-11-20

### Fixed

- Exclude Odin-dependent assemblies when missing; one Requirements error replaces cascading compiler errors.

## [1.0.0] - 2026-11-20

Initial release.
