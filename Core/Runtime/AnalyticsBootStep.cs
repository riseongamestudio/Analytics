using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Bootstrap;
using RiseOn.Consent;
using UnityEngine;

namespace RiseOn.Analytics {
    internal sealed class AnalyticsBootStep : BootStep {
        internal enum Stage { Initialize }
        public override BootStepSettings CreateDefaults() {
            var result = new BootStepSettings { Background = true };
            result.Stages.Add(new("Initialize", "Preparing analytics"));
            return result;
        }
        public override string Name => "Analytics";
        public override bool CanRetry => true;
        public override void Declare(BootDeclaration declaration) {
            declaration.Requires(ConsentSdk.Boot);
            declaration.Stages<Stage>();
        }
        public override UniTask<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            try {
                AnalyticsSdk.BeginBoot();
                token.ThrowIfCancellationRequested();
                context?.Begin(Stage.Initialize);
                AnalyticsSdk.Initialize();
                return UniTask.FromResult(Application.isEditor || Application.platform is RuntimePlatform.Android or RuntimePlatform.IPhonePlayer
                    ? BootResult.Succeeded(Application.isEditor ? "Editor preview" : "Consent decision")
                    : BootResult.NotApplicable("Analytics supports Android and iOS only.", true));
            } catch (OperationCanceledException error) {
                AnalyticsSdk.FailBridges(error);
                return UniTask.FromResult(BootResult.Canceled("Analytics startup canceled."));
            }
            catch (Exception error) {
                AnalyticsSdk.FailBridges(error);
                return UniTask.FromResult(BootResult.Failed(new BootFailure("RiseOn.Analytics", error.GetType().Name, "Initialize", "Analytics startup failed", string.IsNullOrWhiteSpace(error.Message) ? "The SDK did not finish startup (" + error.GetType().Name + ")." : error.Message, new[] { BootAction.Retry }, exception: error)));
            }
        }
        public override UniTask<BootResult> RecoverAsync(BootAction action, BootContext context, CancellationToken token) {
            if (action is not BootAction.Retry) throw new InvalidOperationException("Analytics supports Retry only.");
            return ExecuteAsync(context, token);
        }
    }
}