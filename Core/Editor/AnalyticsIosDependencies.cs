using System.Collections.Generic;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Analytics.Editor {
    internal static class AnalyticsIosDependencies {
        internal static IEnumerable<SettingsIssue> RequireSwiftPackages(string id, string title) {
#if ANALYTICS_SUPPORT_EDM_SPM
            if (!global::Google.IOSResolver.SwiftPackageManagerEnabled) yield return new SettingsIssue(BuildTarget.iOS, true,
                title + " requires Swift Package Manager. Enable Swift Package Manager in Assets > External Dependency Manager > iOS Resolver > Settings.")
                .WithIdentity("ios.spm.disabled", id, "This analytics service requires Swift Package Manager; enable it in iOS Resolver settings.");
#endif
#if !ANALYTICS_SUPPORT_EDM_SPM
            yield return new SettingsIssue(BuildTarget.iOS, true, title + " requires External Dependency Manager 1.2.187 or later with Swift Package Manager enabled.")
                .WithIdentity("ios.spm.resolver", id, "Install a Swift Package Manager capable External Dependency Manager before exporting iOS.");
#endif
            yield break;
        }
    }
}