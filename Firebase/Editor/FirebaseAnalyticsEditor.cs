using System.Collections.Generic;
using RiseOn.Analytics.Editor;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Analytics.Firebase.Editor {
    /// <summary>Firebase Analytics' section of Project Settings > RiseOn > Analytics: whether Google Play purchases reach it on their own, and the names its rules refuse.</summary>
    internal static class FirebaseAnalyticsEditor {
        private static readonly SettingsTree tree = new();
        private static bool? expanded;

        [InitializeOnLoadMethod]
        private static void Register() {
            AssemblyReloadEvents.beforeAssemblyReload += tree.Dispose;
            AnalyticsEditor.RegisterService(FirebaseAnalyticsSink.SinkId, "Firebase Analytics",
                "Where EU rules apply, the consent form sets Analytics' consent mode once consent mode is on in AdMob > Privacy & messaging.",
                DrawSettings, Issues, FirebaseAnalyticsSink.EventNameProblems,
                new Dictionary<AnalyticsStandardEvent, string> { { AnalyticsStandardEvent.AdRevenue, "ad_impression" }, { AnalyticsStandardEvent.Purchase, "in_app_purchase" } },
                // Firebase's logo, from its site.
                () => AssetDatabase.LoadAssetAtPath<UnityEngine.Texture>("Packages/com.riseon.analytics.firebase/Editor/Firebase.png"), expand: open => expanded = open);

            static void DrawSettings() {
                var settings = SettingsAssetUtility.Find<FirebaseAnalyticsSettings>(FirebaseAnalyticsSettings.ResourceName);
                if (!settings) {
                    if (HelpBoxUtility.Draw("Create Firebase settings to configure this adapter.", MessageType.Info, new GUIContent("Create Firebase settings"))) AnalyticsSettingsAssets.Create<FirebaseAnalyticsSettings>("Analytics.Firebase", FirebaseAnalyticsSettings.ResourceName);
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
                if (FirebaseAnalyticsBuild.ManagesCollection) {
                    yield return SettingsIssue.Info(FirebaseAnalyticsBuild.CollectionStatus)
                        .WithIdentity("firebase.collection.consent", "firebase", FirebaseAnalyticsBuild.CollectionStatus);
                } else {
                    yield return new SettingsIssue(BuildTarget.NoTarget, false, FirebaseAnalyticsBuild.UnmanagedStatus)
                        .WithIdentity("firebase.collection.unmanaged", "firebase", FirebaseAnalyticsBuild.UnmanagedStatus);
                }
                if (SettingsAssetUtility.OutsideResources<FirebaseAnalyticsSettings>(FirebaseAnalyticsSettings.ResourceName) is { } path) {
                    yield return new SettingsIssue(BuildTarget.NoTarget, true, $"{path} is outside a Resources folder, so the game cannot load Firebase Analytics' settings.", "Move it",
                                                    () => AnalyticsSettingsAssets.Move<FirebaseAnalyticsSettings>("Analytics.Firebase", FirebaseAnalyticsSettings.ResourceName))
                        .WithIdentity("firebase.settings.resources", "firebase", "Firebase Analytics settings are outside Resources; move them using the Analytics settings page.");
                }
            }
        }
    }

    [CustomEditor(typeof(FirebaseAnalyticsSettings))]
    internal sealed class FirebaseAnalyticsSettingsInspector : SettingsAssetInspector {
        protected override string PagePath => "Project/RiseOn/Analytics";
    }
}