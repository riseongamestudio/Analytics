using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Bootstrap;
using RiseOn.Consent;
using UnityEngine;

namespace RiseOn.Analytics.Adjust {
    public static class AnalyticsAdjustSdk {
        internal static readonly AdjustAnalyticsBootStep boot = new();
        public static BootStep Boot => boot;
    }

    internal sealed class AdjustAnalyticsBootStep : BootStep {
        internal enum Stage { Initialize }
        public override BootStepSettings CreateDefaults() {
            var result = new BootStepSettings { Background = true, Options = new BootFailureOptions { Title = "Can't start a game service", Message = "Try again, or play without it.", ContinueFromAttempt = 1 } };
            result.Stages.Add(new("Initialize", "Preparing analytics"));
            return result;
        }
        public override string Name => "Analytics Adjust";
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
                var result = await AnalyticsSdk.StartAsync(AdjustSink.SinkId, token);
                return result switch {
                    AnalyticsStartResult.Unsupported => BootResult.NotApplicable("Adjust Analytics supports Android and iOS only.", true),
                    AnalyticsStartResult.Disabled => BootResult.Skipped("Adjust Analytics is disabled in settings.", true),
                    AnalyticsStartResult.ChildDirected => BootResult.Skipped("Attribution is disabled for child-directed games.", true),
                    AnalyticsStartResult.EditorPreview => BootResult.Succeeded("Editor preview; no native analytics dispatched"),
                    AnalyticsStartResult.Started => BootResult.Succeeded("Adjust SDK"),
                    _ => throw new InvalidOperationException($"Invalid analytics result: {result}.")
                };
            } catch (OperationCanceledException) { return BootResult.Canceled("Adjust Analytics startup canceled."); }
            catch (Exception error) {
                return BootResult.Failed(new BootFailure("RiseOn.Analytics.Adjust", error.GetType().Name, "Initialize", "Adjust Analytics startup failed", string.IsNullOrWhiteSpace(error.Message) ? "The SDK did not finish startup (" + error.GetType().Name + ")." : error.Message, exception: error));
            }
        }
    }
}