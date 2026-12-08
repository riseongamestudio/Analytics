using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Bootstrapper;
using RiseOn.Consent;
using UnityEngine.TestTools;

namespace RiseOn.Analytics.Tests {
    internal sealed class BootTests {
        [Test] public void GeneratedCatalogReturnsTheSdkStepInstance() {
            var catalog = typeof(BootCatalog).GetField("editor", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null) as System.Collections.IDictionary;
            var found = false;
            foreach (var entry in catalog.Values) {
                var factory = entry.GetType().GetField("factory", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(entry) as System.Func<BootStep>;
                var step = factory();
                if (step.GetType() != AnalyticsSdk.Boot.GetType()) continue;
                Assert.That(step, Is.SameAs(AnalyticsSdk.Boot), "Requires edges must reference the registered instance.");
                found = true;
            }
            Assert.That(found, Is.True, "The production catalog must include this pack step.");
        }

        private ConsentState? previous;
        private static readonly PropertyInfo consent = typeof(ConsentFlow).GetProperty(nameof(ConsentFlow.State));
        [SetUp] public void SetUp() {
            previous = ConsentFlow.State;
            consent.SetValue(null, null);
            AnalyticsSdk.ResetStatics();
        }
        [TearDown] public void TearDown() {
            AnalyticsSdk.ResetStatics();
            consent.SetValue(null, previous);
        }
        [Test] public void RegistrationDoesNotStartOrQueueCalls() {
            var sink = new Probe();
            AnalyticsSdk.Register(sink);
            Assert.That(sink.calls, Is.Zero);
            Assert.Throws<InvalidOperationException>(() => AnalyticsSdk.SetUserId("test"));
            Assert.Throws<InvalidOperationException>(() => AnalyticsSdk.WaitUntilStartedAsync(sink.Id));
        }
        [Test] public async Task MissingConsentIsARealFailureAndRetryPreservesReason() {
            var result = await AnalyticsSdk.Boot.ExecuteAsync(null, default);
            Assert.That(result.Outcome, Is.EqualTo(BootOutcome.Failed));
            Assert.That(result.Failure.Exception, Is.TypeOf<InvalidOperationException>());
            Assert.That(result.Failure.Message, Does.Contain("ConsentSdk.Boot"));
            consent.SetValue(null, new ConsentState());
            result = await AnalyticsSdk.Boot.RecoverAsync(BootAction.Retry, null, default);
            Assert.That(result.Outcome, Is.EqualTo(BootOutcome.Succeeded));
        }
        [Test] public async Task CanceledAttemptDoesNotMakeCoreReady() {
            var result = await AnalyticsSdk.Boot.ExecuteAsync(null, new CancellationToken(true));
            Assert.That(result.Outcome, Is.EqualTo(BootOutcome.Canceled));
            Assert.Throws<InvalidOperationException>(() => AnalyticsSdk.SetUserProperty("cohort", "a"));
        }
        [Test] public async Task EditorPreviewUsesStepWithoutNativeCallsAndAllowsMultipleObservers() {
            consent.SetValue(null, new ConsentState());
            await AnalyticsSdk.Boot.ExecuteAsync(null, default);
            var sink = new Probe();
            AnalyticsSdk.Register(sink);
            Assert.Throws<InvalidOperationException>(() => AnalyticsSdk.SetUserId("test"));
            await AssertFault(AnalyticsSdk.WaitUntilStartedAsync(sink.Id));
            Assert.That(await AnalyticsSdk.StartAsync(sink.Id), Is.EqualTo(AnalyticsStartResult.EditorPreview));
            Assert.That(await AnalyticsSdk.WaitUntilStartedAsync(sink.Id), Is.EqualTo(AnalyticsStartResult.EditorPreview));
            Assert.That(await AnalyticsSdk.WaitUntilStartedAsync(sink.Id), Is.EqualTo(AnalyticsStartResult.EditorPreview));
            await AnalyticsSdk.SetUserId("test");
            Assert.That(sink.calls, Is.Zero);
        }
        [Test] public void CoreDeclaresConsentAndDefaultsToBackground() {
            var declaration = new BootDeclaration();
            AnalyticsSdk.Boot.Declare(declaration);
            var required = (List<BootStep>)typeof(BootDeclaration).GetField("required", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(declaration);
            Assert.That(required, Does.Contain(ConsentSdk.Boot));
            Assert.That(AnalyticsSdk.Boot.CreateDefaults().Background, Is.True);
        }
        [UnityTest] public IEnumerator FailedBootThenRetryLeavesNoUnobservedException() {
            var run = FailThenRetry();
            while (!run.IsCompleted) yield return null;
            run.GetAwaiter().GetResult();
            yield return CollectGarbage();
            LogAssert.NoUnexpectedReceived();

            static async Task FailThenRetry() {
                var result = await AnalyticsSdk.Boot.ExecuteAsync(null, default);
                Assert.That(result.Outcome, Is.EqualTo(BootOutcome.Failed));
                consent.SetValue(null, new ConsentState());
                result = await AnalyticsSdk.Boot.RecoverAsync(BootAction.Retry, null, default);
                Assert.That(result.Outcome, Is.EqualTo(BootOutcome.Succeeded));
            }
        }
        [UnityTest] public IEnumerator FailedServiceStartThenRetryLeavesNoUnobservedException() {
            var run = FailThenRetry();
            while (!run.IsCompleted) yield return null;
            run.GetAwaiter().GetResult();
            yield return CollectGarbage();
            LogAssert.NoUnexpectedReceived();

            static async Task FailThenRetry() {
                consent.SetValue(null, new ConsentState());
                await AnalyticsSdk.Boot.ExecuteAsync(null, default);
                var sink = new Probe();
                AnalyticsSdk.Register(sink);
                var entry = ((IEnumerable)typeof(AnalyticsSdk).GetField("sinks", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).Cast<object>().Single();
                // The Editor never runs native startup, so fail the entry the way a native startup failure does.
                entry.GetType().GetMethod("Fail").Invoke(entry, new object[] { new InvalidOperationException("native startup failure") });
                Assert.That(await AnalyticsSdk.StartAsync(sink.Id), Is.EqualTo(AnalyticsStartResult.EditorPreview));
            }
        }
        private static IEnumerator CollectGarbage() {
            for (var i = 0; i < 2; i++) {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                yield return null;
            }
        }
        private static async Task AssertFault(UniTask<AnalyticsStartResult> task) {
            try { await task; Assert.Fail("An unstarted adapter must not wait indefinitely."); }
            catch (InvalidOperationException) { }
        }
        private sealed class Probe : IAnalyticsSink {
            public int calls;
            public string Id => "probe";
            public IEnumerable<string> Check(string name, IReadOnlyList<AnalyticsParameter> parameters) { yield break; }
            public UniTask<AnalyticsStartResult> StartAsync() { calls++; return UniTask.FromResult(AnalyticsStartResult.Started); }
            public UniTask ApplyConsent(ConsentState state) { calls++; return UniTask.CompletedTask; }
            public UniTask Log(string name, IReadOnlyList<AnalyticsParameter> parameters) { calls++; return UniTask.CompletedTask; }
            public UniTask LogAdRevenue(AdRevenue value) { calls++; return UniTask.CompletedTask; }
            public UniTask LogPurchase(PurchaseRevenue value) { calls++; return UniTask.CompletedTask; }
            public UniTask SetUserId(string value) { calls++; return UniTask.CompletedTask; }
            public UniTask SetUserProperty(string name, string value) { calls++; return UniTask.CompletedTask; }
        }
    }
}