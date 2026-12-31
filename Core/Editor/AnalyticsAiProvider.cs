using System;
using System.Collections.Generic;
using System.Linq;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Analytics.Editor {
    [InitializeOnLoad]
    internal static class AnalyticsIssueProviderRegistration {
        static AnalyticsIssueProviderRegistration() {
            var actions = new List<ICoreAction>();
            ProviderRegistry.Register<EmptyActionInput>(new AnalyticsSetupAction(AnalyticsSetupAction.Create), actions);
            ProviderRegistry.Register<EmptyActionInput>(new AnalyticsSetupAction(AnalyticsSetupAction.PreviewCatalog), actions);
            ProviderRegistry.Register<EmptyActionInput>(new AnalyticsSetupAction(AnalyticsSetupAction.ApplyCatalog), actions);
            ProviderRegistry.Register<EmptyActionInput>(new AnalyticsSetupAction(AnalyticsSetupAction.Validate), actions);
            ProviderRegistry.Register<AnalyticsEventCodeInput>(new AnalyticsEventCodeAction(), actions);
            ProviderRegistry.Register(new AnalyticsIssueProvider(), actions.ToArray());
        }
    }

    /// <summary>One read-only owner for Analytics and all registered services. The existing validator is the only policy.</summary>
    internal sealed class AnalyticsIssueProvider : IIssueProvider {
        public string Id => "analytics";
        public string DisplayName => "RiseOn Analytics";
        public IEnumerable<IssueDescriptor> Collect(IssueCollectContext context) => CollectFrom(AnalyticsSettingsProvider.Issues, context);

        internal static IssueDescriptor[] CollectFrom(Func<IEnumerable<SettingsIssue>> collect, IssueCollectContext context) {
            try {
                // Validate once per request, without target loops, UI, actions or a persistent asset cache.
                // Third-party service issues opt in explicitly; never export their authoring text by default.
                return SettingsIssueProjection.Merge(collect().Where(issue => issue.Identity != null)
                    .Select(issue => SettingsIssueProjection.Describe("analytics", issue))
                    .Where(issue => context.Target == BuildTarget.NoTarget || issue.Concerns(context.Target)));
            } catch (Exception) {
                // Core reports provider failures. Do not allow callback exception/profile data into that report.
                throw new InvalidOperationException("Analytics setup diagnostics could not be collected; inspect the local Analytics settings validator.");
            }
        }
    }
}