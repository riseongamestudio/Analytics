using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Bootstrap;
using RiseOn.Consent;
using UnityEngine;

namespace RiseOn.Analytics.AppsFlyer {
    public static class AnalyticsAppsFlyerSdk {
        internal static readonly AppsFlyerAnalyticsBootStep boot = new();
        public static BootStep Boot => boot;
    }

    internal sealed class AppsFlyerAnalyticsBootStep : BootStep {
        internal enum Stage { Initialize }
        public override BootStepSettings CreateDefaults() {
            var result = new BootStepSettings { Background = true };
            result.Stages.Add(new("Initialize", "Preparing analytics"));
            return result;
        }
        public override string Name => "Analytics AppsFlyer";
        public override bool CanRetry => true;
        public override void Declare(BootDeclaration declaration) {
            declaration.Requires(AnalyticsSdk.Boot);
            declaration.Requires(ConsentSdk.Boot);
            declaration.Stages<Stage>();
        }
        public override async UniTask<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            try {
                context?.Begin(Stage.Initialize);
                context?.Indeterminate();
                var result = await AnalyticsSdk.StartAsync(AppsFlyerSink.SinkId, token);
                return result switch {
                    AnalyticsStartResult.Unsupported => BootResult.NotApplicable("AppsFlyer Analytics supports Android and iOS only.", true),
                    AnalyticsStartResult.Disabled => BootResult.Skipped("AppsFlyer Analytics is disabled in settings.", true),
                    AnalyticsStartResult.ChildDirected => BootResult.Skipped("Attribution is disabled for child-directed games.", true),
                    AnalyticsStartResult.EditorPreview => BootResult.Succeeded("Editor preview; no native analytics dispatched"),
                    AnalyticsStartResult.Started => BootResult.Succeeded("AppsFlyer SDK"),
                    _ => throw new InvalidOperationException($"Invalid analytics result: {result}.")
                };
            } catch (OperationCanceledException) { return BootResult.Canceled("AppsFlyer Analytics startup canceled."); }
            catch (Exception error) {
                return BootResult.Failed(new BootFailure("RiseOn.Analytics.AppsFlyer", error.GetType().Name, "Initialize", "AppsFlyer Analytics startup failed", string.IsNullOrWhiteSpace(error.Message) ? "The SDK did not finish startup (" + error.GetType().Name + ")." : error.Message, new[] { BootAction.Retry }, exception: error));
            }
        }
        public override UniTask<BootResult> RecoverAsync(BootAction action, BootContext context, CancellationToken token) {
            if (action is not BootAction.Retry) throw new InvalidOperationException("This analytics step supports Retry only.");
            return ExecuteAsync(context, token);
        }
    }
}