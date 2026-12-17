using System.Collections.Generic;
using System.Text.RegularExpressions;
using RiseOn.Analytics.Editor;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Analytics.AppsFlyer.Editor {
    /// <summary>AppsFlyer's section of Project Settings > RiseOn > Analytics: its keys, intentional opt-out and enabled iOS setup checks.</summary>
    internal static class AppsFlyerAnalyticsEditor {
        private static readonly Regex appleAppId = new(@"^\d+$");

        private static readonly SettingsTree tree = new();
        private static bool? expanded;

        [InitializeOnLoadMethod]
        private static void Register() {
            AssemblyReloadEvents.beforeAssemblyReload += tree.Dispose;
            AnalyticsEditor.RegisterService("appsflyer", "AppsFlyer", draw: DrawSettings, issues: Issues,
                                            standardEvents: new Dictionary<AnalyticsStandardEvent, string> { { AnalyticsStandardEvent.Purchase, "af_purchase" } },
                                            // AppsFlyer's logo, from its site.
                                            icon: () => AssetDatabase.LoadAssetAtPath<UnityEngine.Texture>("Packages/com.riseon.analytics.appsflyer/Editor/AppsFlyer.png"), expand: open => expanded = open);

            static void DrawSettings() {
                var settings = SettingsAssetUtility.Find<AppsFlyerSettings>(AppsFlyerSettings.ResourceName);
                if (!settings) {
                    if (HelpBoxUtility.Draw("Create AppsFlyer settings to configure this adapter.", MessageType.Info, new GUIContent("Create AppsFlyer settings"))) AnalyticsSettingsAssets.Create<AppsFlyerSettings>("Analytics.AppsFlyer", AppsFlyerSettings.ResourceName);
                    return;
                }
                var root = tree.Begin(settings);
                if (expanded is { } open) {
                    Section.SetExpandedRecursively(root, open);
                    expanded = null;
                }
                foreach (var property in root.Children) property.Draw();
                tree.End();
            }

            static IEnumerable<SettingsIssue> Issues() {
                var settings = SettingsAssetUtility.Find<AppsFlyerSettings>(AppsFlyerSettings.ResourceName);
                if (!settings || settings.DisabledReason(false) is { }) {
                    yield return SettingsIssue.Info("AppsFlyer is disabled because Dev Key is empty; enter a key to enable it.")
                        .WithIdentity("appsflyer.disabled", "appsflyer", "AppsFlyer is disabled because its Dev Key is empty.");
                    yield break;
                }

                if (SettingsAssetUtility.OutsideResources<AppsFlyerSettings>(AppsFlyerSettings.ResourceName) is { } path) {
                    yield return new SettingsIssue(BuildTarget.Android, true, $"{path} is outside a Resources folder, so the game cannot load AppsFlyer's keys.", "Move it", () => AnalyticsSettingsAssets.Move<AppsFlyerSettings>("Analytics.AppsFlyer", AppsFlyerSettings.ResourceName))
                        .WithIdentity("appsflyer.settings.resources", "appsflyer", "AppsFlyer settings are outside Resources; move them using the Analytics settings page.");
                }

                if (settings.DisabledReason(true) is { } reason) {
                    yield return SettingsIssue.Info($"AppsFlyer is disabled because {reason}; enter an App Store ID to enable it on iOS.")
                        .WithIdentity("appsflyer.ios.disabled", "appsflyer", "AppsFlyer is disabled on iOS because its App Store ID is empty.", BuildTarget.iOS);
                    yield break;
                }
                if (SettingsAssetUtility.OutsideResources<AppsFlyerSettings>(AppsFlyerSettings.ResourceName) is { } iosPath) {
                    yield return new SettingsIssue(BuildTarget.iOS, true, $"{iosPath} is outside a Resources folder, so the game cannot load AppsFlyer's keys.", "Move it", () => AnalyticsSettingsAssets.Move<AppsFlyerSettings>("Analytics.AppsFlyer", AppsFlyerSettings.ResourceName))
                        .WithIdentity("appsflyer.settings.resources", "appsflyer", "AppsFlyer settings are outside Resources; move them using the Analytics settings page.");
                }
                if (!appleAppId.IsMatch(settings.AppleAppId)) {
                    yield return new SettingsIssue(BuildTarget.iOS, true, $"AppsFlyer's App Store ID \"{settings.AppleAppId}\" is not one, which is only digits.",
                                                    fieldAsset: settings, fieldPath: nameof(AppsFlyerSettings.appleAppId))
                        .WithIdentity("appsflyer.ios.app-id", "appsflyer", "AppsFlyer App Store ID must contain only digits.");
                }

#if ANALYTICS_APPSFLYER_SUPPORT_EDM_SPM
                // Through Swift Package Manager, AppsFlyer 7's framework is linked dynamically but not embedded.
                if (Google.IOSResolver.SwiftPackageManagerEnabled) {
                    yield return new SettingsIssue(BuildTarget.iOS, true, "External Dependency Manager resolves the iOS libraries through Swift Package Manager, which links AppsFlyer's framework without embedding it, so the game crashes at launch; resolve them through CocoaPods.",
                                                    "Use CocoaPods", () => Google.IOSResolver.SwiftPackageManagerEnabled = false)
                        .WithIdentity("appsflyer.ios.embedding", "appsflyer", "AppsFlyer iOS framework is not embedded when resolved through Swift Package Manager; use CocoaPods.");
                }
#endif
            }
        }
    }

    [CustomEditor(typeof(AppsFlyerSettings))]
    internal sealed class AppsFlyerSettingsInspector : SettingsAssetInspector {
        protected override string PagePath => "Project/RiseOn/Analytics";
    }
}