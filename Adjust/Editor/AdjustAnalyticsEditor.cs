using System.Collections.Generic;
using RiseOn.Analytics.Editor;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Analytics.Adjust.Editor {
    internal static class AdjustAnalyticsEditor {
        private static readonly SettingsTree tree = new();
        private static bool? expanded;
        [InitializeOnLoadMethod]
        private static void Register() {
            AssemblyReloadEvents.beforeAssemblyReload += tree.Dispose;
            ProviderRegistry.Register<EmptyActionInput>(new AnalyticsServiceSettingsAction<AdjustSettings>("analytics.adjust.settings.create", "Analytics.Adjust", AdjustSettings.ResourceName));
            ProviderRegistry.Register<EmptyActionInput>(new AnalyticsServiceSettingsAction<AdjustSettings>("analytics.adjust.settings.move", "Analytics.Adjust", AdjustSettings.ResourceName, move: true));
            ProviderRegistry.Register<AdjustSettingsInput>(new AdjustSettingsAction());
            AnalyticsEditor.RegisterService(AdjustSink.SinkId, "Adjust", draw: Draw, issues: Issues,
                icon: () => EditorGUIUtility.IconContent("Profiler.NetworkMessages").image, expand: open => expanded = open);
            AnalyticsEditor.ConfigureService(AdjustSink.SinkId, eventCodes: new AnalyticsEventCodeRule(AdjustSettings.EventCodeProblem, AnalyticsStandardEvent.Purchase), enabled: target => {
                var settings = SettingsAssetUtility.Find<AdjustSettings>(AdjustSettings.ResourceName);
                return settings && settings.AppToken(target is BuildTarget.iOS).Length > 0;
            });
        }

        private static void Draw() {
            var settings = SettingsAssetUtility.Find<AdjustSettings>(AdjustSettings.ResourceName);
            if (!settings) {
                if (HelpBoxUtility.Draw("Create Adjust settings to enter the app tokens. Blank tokens disable the service.", MessageType.Info, new GUIContent("Create Adjust settings"))) AnalyticsSettingsAssets.Create<AdjustSettings>("Analytics.Adjust", AdjustSettings.ResourceName);
                return;
            }
            var root = tree.Begin(settings);
            if (expanded is { } open) { Section.SetExpandedRecursively(root, open); expanded = null; }
            foreach (var property in root.Children) property.Draw();
            tree.End();
        }

        internal static IEnumerable<SettingsIssue> Issues() {
            var settings = SettingsAssetUtility.Find<AdjustSettings>(AdjustSettings.ResourceName);
            if (settings && (settings.AppToken(false).Length > 0 || settings.AppToken(true).Length > 0)) yield return SettingsIssue.Info("Consent currently supplies storage consent, not separate DMA advertising choices. In GDPR regions Adjust keeps third-party sharing, ad_user_data and ad_personalization denied.")
                .WithIdentity("adjust.consent.dma", "adjust", "Granular DMA advertising choices are unavailable from Consent; Adjust keeps advertising sharing denied in GDPR regions.");
            foreach (var ios in new[] { false, true }) {
                var target = ios ? BuildTarget.iOS : BuildTarget.Android;
                var token = settings ? settings.AppToken(ios) : "";
                if (token.Length == 0) {
                    yield return SettingsIssue.Info($"Adjust is disabled on {target} because App Token is empty.").WithIdentity("adjust.disabled", "adjust", "Adjust is disabled on this platform because its app token is empty.", target);
                    continue;
                }
                if (AdjustSettings.AppTokenProblem(token) is { } problem) yield return new SettingsIssue(target, true, problem, fieldAsset: settings, fieldPath: ios ? nameof(AdjustSettings.iosAppToken) : nameof(AdjustSettings.androidAppToken))
                    .WithIdentity("adjust.app-token", "adjust", "Adjust app token must contain twelve letters or digits.");
                if (SettingsAssetUtility.OutsideResources<AdjustSettings>(AdjustSettings.ResourceName) is { } path) yield return new SettingsIssue(target, true, path + " is outside Resources.", "Move it", () => AnalyticsSettingsAssets.Move<AdjustSettings>("Analytics.Adjust", AdjustSettings.ResourceName))
                    .WithIdentity("adjust.settings.resources", "adjust", "Adjust settings must be in a Resources folder.");
                if (ios) foreach (var issue in AnalyticsIosDependencies.RequireSwiftPackages("adjust", "Adjust 5.9")) yield return issue;
                var other = AnalyticsEditor.services.Find(service => service.Id == "appsflyer");
                if (other != null) {
                    if (other.Enabled?.Invoke(target) == true) yield return new SettingsIssue(target, false, "Adjust and AppsFlyer are both enabled. Ad networks may count installs twice.")
                        .WithIdentity("attribution.multiple", "analytics", "Adjust and AppsFlyer are both enabled; ad networks may count installs twice.");
                }
            }
        }
    }

    [CustomEditor(typeof(AdjustSettings))]
    internal sealed class AdjustSettingsInspector : SettingsAssetInspector {
        protected override string PagePath => "Project/RiseOn/Analytics";
    }
}