using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Consent;
using UnityEditor.Compilation;
using UnityEngine;

namespace RiseOn.Analytics.Tests {
    internal sealed class LifecycleStartupTests {
        private ConsentState? previous;
        private static readonly PropertyInfo consent = typeof(ConsentSdk).GetProperty(nameof(ConsentSdk.State));
        private static readonly FieldInfo entries = typeof(AnalyticsSdk).GetField("sinks", BindingFlags.Static | BindingFlags.NonPublic);

        [OneTimeSetUp] public void BindProductionAssemblies() {
            foreach (var type in new[] { typeof(AnalyticsSdk), typeof(UniTask), typeof(LifecycleStartupTests) })
                TestContext.Out.WriteLine($"BINDING {type.FullName}: {type.Assembly.FullName} | {type.Assembly.Location} | {type.Assembly.ManifestModule.ModuleVersionId}");
            TestContext.Out.WriteLine($"UNITY {Application.unityVersion} | {Application.platform} | {SystemInfo.graphicsDeviceType}");
            foreach (var assembly in CompilationPipeline.GetAssemblies().Where(value => value.name == "RiseOn.Analytics" || value.name == "RiseOn.Analytics.Tests")) {
                TestContext.Out.WriteLine($"ASSEMBLY {assembly.name} | {assembly.outputPath}");
                foreach (var source in assembly.sourceFiles) TestContext.Out.WriteLine($"SOURCE {assembly.name} | {source}");
            }
        }

        [SetUp] public void SetUp() {
            previous = ConsentSdk.State;
            AnalyticsSdk.ResetStatics();
            consent.SetValue(null, new ConsentState());
            AnalyticsSdk.Initialize();
        }

        [TearDown] public void TearDown() {
            AnalyticsSdk.ResetStatics();
            consent.SetValue(null, previous);
        }

        [TestCase(false, AnalyticsStartResult.Started)]
        [TestCase(true, AnalyticsStartResult.Started)]
        [TestCase(false, AnalyticsStartResult.Disabled)]
        [TestCase(true, AnalyticsStartResult.ChildDirected)]
        public void RetiredStartupCannotReturnItsNativeOutcome(bool replace, AnalyticsStartResult outcome) {
            var old = new Probe();
            AnalyticsSdk.Register(old);
            var oldStart = StartNative(old.Id);
            var oldReady = Readiness(old.Id);
            Assert.That(oldStart.IsCompleted, Is.False);
            Assert.That(old.calls, Is.EqualTo(1));
            AnalyticsSdk.ResetStatics();

            Probe replacement = null;
            Task<AnalyticsStartResult> replacementStart = null;
            if (replace) {
                AnalyticsSdk.Initialize();
                replacement = new Probe();
                AnalyticsSdk.Register(replacement);
                replacementStart = StartNative(replacement.Id);
            }

            old.pending.TrySetResult(outcome);
            var staleError = ReadError(oldStart);
            Assert.That(ReadError(oldReady), Is.InstanceOf<OperationCanceledException>(), "Reset must cancel previously captured readiness.");
            if (replace) {
                Assert.That(replacementStart.IsCompleted, Is.False, "Old completion must not publish replacement readiness.");
                replacement.pending.TrySetResult(AnalyticsStartResult.Started);
                Assert.That(replacementStart.GetAwaiter().GetResult(), Is.EqualTo(AnalyticsStartResult.Started));
                Assert.That(Readiness(replacement.Id).GetAwaiter().GetResult(), Is.EqualTo(AnalyticsStartResult.Started));
                Assert.That(replacement.calls, Is.EqualTo(1));
            }
            Assert.That(staleError, Is.InstanceOf<OperationCanceledException>(), "A retired startup caller must not receive a successful result from its old session.");
        }

        [Test] public void ResetInsideNativeStartAlsoRetiresTheCaller() {
            var sink = new Probe { onStart = AnalyticsSdk.ResetStatics };
            AnalyticsSdk.Register(sink);
            var startup = StartNative(sink.Id);
            sink.pending.TrySetResult(AnalyticsStartResult.Started);
            Assert.That(ReadError(startup), Is.InstanceOf<OperationCanceledException>());
        }

        [Test] public void OrdinaryNativeStartupSharesItsSingleAttemptAndReadiness() {
            var sink = new Probe();
            AnalyticsSdk.Register(sink);
            var first = StartNative(sink.Id);
            var second = StartNative(sink.Id);
            var ready = Readiness(sink.Id);
            Assert.That(sink.calls, Is.EqualTo(1));
            sink.pending.TrySetResult(AnalyticsStartResult.Started);
            Assert.That(first.GetAwaiter().GetResult(), Is.EqualTo(AnalyticsStartResult.Started));
            Assert.That(second.GetAwaiter().GetResult(), Is.EqualTo(AnalyticsStartResult.Started));
            Assert.That(ready.GetAwaiter().GetResult(), Is.EqualTo(AnalyticsStartResult.Started));
        }

        [Test] public void LiveNativeFailureKeepsItsOriginalExceptionAndCanRetry() {
            var sink = new Probe();
            AnalyticsSdk.Register(sink);
            var startup = StartNative(sink.Id);
            var failure = new InvalidOperationException("controlled native failure");
            sink.pending.TrySetException(failure);
            Assert.That(ReadError(startup), Is.SameAs(failure));
            Assert.That(ReadError(Readiness(sink.Id)), Is.SameAs(failure));
            sink.pending = new UniTaskCompletionSource<AnalyticsStartResult>();
            startup = StartNative(sink.Id);
            sink.pending.TrySetResult(AnalyticsStartResult.Started);
            Assert.That(startup.GetAwaiter().GetResult(), Is.EqualTo(AnalyticsStartResult.Started));
            Assert.That(sink.calls, Is.EqualTo(2));
        }

        [Test] public void PublicEditorStartupStillUsesPreviewWithoutCallingNativeSink() {
            var sink = new Probe();
            AnalyticsSdk.Register(sink);
            Assert.That(AnalyticsSdk.StartAsync(sink.Id).GetAwaiter().GetResult(), Is.EqualTo(AnalyticsStartResult.EditorPreview));
            Assert.That(sink.calls, Is.Zero);
        }

        private static object Entry(string id) => ((IEnumerable)entries.GetValue(null)).Cast<object>().Single(value => ((IAnalyticsSink)value.GetType().GetField("Target").GetValue(value)).Id == id);

        // What every caller of the running attempt waits on.
        private static Task<AnalyticsStartResult> Readiness(string id) {
            var sink = Entry(id);
            return ((UniTaskCompletionSource<AnalyticsStartResult>)sink.GetType().GetField("ready", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(sink)).Task.AsTask();
        }

        private static Task<AnalyticsStartResult> StartNative(string id) {
            var sink = Entry(id);
            // The Editor's public route intentionally previews. Exercise the same production
            // state machine with captured Android policy, never a native SDK implementation.
            var start = sink.GetType().GetMethod("StartAsync", BindingFlags.Instance | BindingFlags.NonPublic, null,
                new[] { typeof(CancellationToken), typeof(bool), typeof(RuntimePlatform) }, null);
            Assert.That(start, Is.Not.Null);
            return ((UniTask<AnalyticsStartResult>)start.Invoke(sink, new object[] { CancellationToken.None, false, RuntimePlatform.Android })).AsTask();
        }

        private static Exception ReadError(Task<AnalyticsStartResult> task) {
            Assert.That(task.IsCompleted, Is.True, "The controlled completion must not leave the caller pending.");
            try { task.GetAwaiter().GetResult(); return null; }
            catch (Exception error) { return error; }
        }

        private sealed class Probe : IAnalyticsSink {
            public string Id => "lifecycle-probe";
            public int calls;
            public Action onStart;
            public UniTaskCompletionSource<AnalyticsStartResult> pending = new();
            public UniTask<AnalyticsStartResult> StartAsync() { calls++; onStart?.Invoke(); return pending.Task; }
            public IEnumerable<string> Check(string name, IReadOnlyList<AnalyticsParameter> parameters) => Array.Empty<string>();
            public UniTask ApplyConsent(ConsentState state) => UniTask.CompletedTask;
            public UniTask Log(string name, IReadOnlyList<AnalyticsParameter> parameters) => UniTask.CompletedTask;
            public UniTask LogAdRevenue(AdRevenue value) => UniTask.CompletedTask;
            public UniTask LogPurchase(PurchaseRevenue value) => UniTask.CompletedTask;
            public UniTask SetUserId(string value) => UniTask.CompletedTask;
            public UniTask SetUserProperty(string name, string value) => UniTask.CompletedTask;
        }
    }
}