using System.Collections.Generic;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Analytics.Editor {
    internal static class AnalyticsIosDependencies {
        internal const string EnableAction = "analytics.ios.spm.enable";
        internal static bool SwiftPackagesEnabled {
            get {
#if ANALYTICS_SUPPORT_EDM_SPM
                return global::Google.IOSResolver.SwiftPackageManagerEnabled;
#endif
#pragma warning disable CS0162
                return false;
#pragma warning restore CS0162
            }
        }
        internal static void EnableSwiftPackages() {
#if ANALYTICS_SUPPORT_EDM_SPM
            if (!global::Google.IOSResolver.UseProjectSettings) throw new System.InvalidOperationException("Select project settings in iOS Resolver before enabling project-wide Swift Package Manager.");
            var settings = new global::Google.ProjectSettings("Google.IOSResolver.");
            settings.SetBool("Google.IOSResolver.SwiftPackageManagerEnabled", true, global::Google.SettingsLocation.Project);
            return;
#endif
#pragma warning disable CS0162
            throw new System.InvalidOperationException("Install External Dependency Manager 1.2.187 or later.");
#pragma warning restore CS0162
        }
        internal static IEnumerable<SettingsIssue> RequireSwiftPackages(string id, string title) {
#if ANALYTICS_SUPPORT_EDM_SPM
            if (!global::Google.IOSResolver.SwiftPackageManagerEnabled) yield return new SettingsIssue(BuildTarget.iOS, true,
                title + " requires Swift Package Manager. Enabling it changes dependency resolution for the whole project.", "Enable Swift Package Manager", EnableSwiftPackages)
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