using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Bootstrap;
using RiseOn.Consent;
using UnityEngine;
using RiseOn.Firebase;

namespace RiseOn.Analytics.Firebase {
    public static class AnalyticsFirebaseSdk {
        internal static readonly FirebaseAnalyticsBootStep boot = new();
        public static BootStep Boot => boot;
    }

    internal sealed class FirebaseAnalyticsBootStep : BootStep {
        internal enum Stage { Initialize }
        public override BootStepSettings CreateDefaults() {
            var result = new BootStepSettings { Background = true };
            result.Stages.Add(new("Initialize", "Preparing analytics"));
            return result;
        }
        public override string Name => "Analytics Firebase";
        public override bool CanRetry => true;
        public override void Declare(BootDeclaration declaration) {
            declaration.Requires(AnalyticsSdk.Boot);
            declaration.Requires(ConsentSdk.Boot);
            declaration.Requires(FirebaseSdk.Boot);
            declaration.Stages<Stage>();
        }
        public override async UniTask<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            try {
                context?.Begin(Stage.Initialize);
                context?.Indeterminate();
                if (Application.isEditor && !FirebaseSdk.IsReady) throw new InvalidOperationException("FirebaseSdk.Boot must succeed before Firebase Analytics.");
                var result = await AnalyticsSdk.StartAsync(FirebaseAnalyticsSink.SinkId, token);
                return result switch {
                    AnalyticsStartResult.Unsupported => BootResult.NotApplicable("Firebase Analytics supports Android and iOS only.", true),
                    AnalyticsStartResult.Disabled => BootResult.Skipped("Firebase Analytics is disabled in settings.", true),
                    AnalyticsStartResult.ChildDirected => BootResult.Skipped("Attribution is disabled for child-directed games.", true),
                    AnalyticsStartResult.EditorPreview => BootResult.Succeeded("Editor preview; no native analytics dispatched"),
                    AnalyticsStartResult.Started => BootResult.Succeeded("Firebase SDK"),
                    _ => throw new InvalidOperationException($"Invalid analytics result: {result}.")
                };
            } catch (OperationCanceledException) { return BootResult.Canceled("Firebase Analytics startup canceled."); }
            catch (Exception error) {
                return BootResult.Failed(new BootFailure("RiseOn.Analytics.Firebase", error.GetType().Name, "Initialize", "Firebase Analytics startup failed", string.IsNullOrWhiteSpace(error.Message) ? "The SDK did not finish startup (" + error.GetType().Name + ")." : error.Message, new[] { BootAction.Retry }, exception: error));
            }
        }
        public override UniTask<BootResult> RecoverAsync(BootAction action, BootContext context, CancellationToken token) {
            if (action is not BootAction.Retry) throw new InvalidOperationException("This analytics step supports Retry only.");
            return ExecuteAsync(context, token);
        }
    }
}