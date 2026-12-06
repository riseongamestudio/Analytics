using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Consent;

namespace RiseOn.Analytics.Tests {
    internal sealed class RevenueBridgeTests {
        private const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        private ConsentState? previous;
        [SetUp] public void SetUp() {
            previous = ConsentFlow.State;
            typeof(ConsentFlow).GetProperty(nameof(ConsentFlow.State)).SetValue(null, null);
            AnalyticsSdk.ResetStatics();
        }
        [TearDown] public void TearDown() {
            AnalyticsSdk.ResetStatics();
            typeof(ConsentFlow).GetProperty(nameof(ConsentFlow.State)).SetValue(null, previous);
        }

        [TestCase(false)] [TestCase(true)]
        public async Task RevenueBeforeConsentAndAdapterDeliversOnce(bool ad) {
            var sink = new Probe(); AnalyticsSdk.Register(sink);
            var delivery = Revenue(ad).AsTask();
            Assert.That(delivery.IsCompleted, Is.False);
            Assert.Throws<InvalidOperationException>(() => AnalyticsSdk.LogPurchase(new PurchaseRevenue("p", 1, "USD", "game")));
            typeof(ConsentFlow).GetProperty(nameof(ConsentFlow.State)).SetValue(null, new ConsentState());
            await AnalyticsSdk.Boot.ExecuteAsync(null, default);
            Assert.That(delivery.IsCompleted, Is.False, "Core readiness does not imply adapter readiness.");
            Complete(sink, AnalyticsStartResult.Started);
            await delivery;
            Assert.That(sink.calls, Is.EqualTo(1));
            await Revenue(ad);
            Assert.That(sink.calls, Is.EqualTo(2));
        }

        [TestCase(AnalyticsStartResult.Disabled)]
        [TestCase(AnalyticsStartResult.ChildDirected)]
        [TestCase(AnalyticsStartResult.Unsupported)]
        [TestCase(AnalyticsStartResult.EditorPreview)]
        public async Task ExplicitNonDeliveryOutcomeCompletesWithoutSending(AnalyticsStartResult outcome) {
            var sink = new Probe(); AnalyticsSdk.Register(sink);
            var delivery = Revenue(false).AsTask();
            typeof(ConsentFlow).GetProperty(nameof(ConsentFlow.State)).SetValue(null, new ConsentState());
            await AnalyticsSdk.Boot.ExecuteAsync(null, default);
            Complete(sink, outcome);
            await delivery;
            Assert.That(sink.calls, Is.Zero);
        }

        [Test] public async Task FailedAdapterReportsReasonAndDoesNotBlockOtherAdapters() {
            var failed = new Probe("failed"); var healthy = new Probe("healthy");
            AnalyticsSdk.Register(failed); AnalyticsSdk.Register(healthy);
            var delivery = Revenue(false).AsTask();
            typeof(ConsentFlow).GetProperty(nameof(ConsentFlow.State)).SetValue(null, new ConsentState());
            await AnalyticsSdk.Boot.ExecuteAsync(null, default);
            Ready(failed).TrySetException(new InvalidOperationException("native startup failure"));
            Complete(healthy, AnalyticsStartResult.Started);
            try { await delivery; Assert.Fail("Failure must be observable."); }
            catch (InvalidOperationException error) { Assert.That(error.InnerException.Message, Does.Contain("native startup failure")); }
            Assert.That(failed.calls, Is.Zero); Assert.That(healthy.calls, Is.EqualTo(1));
        }

        [Test] public async Task ResetCancelsRetainedRevenueWithAnExplicitReason() {
            var delivery = Revenue(false).AsTask();
            AnalyticsSdk.ResetStatics();
            try { await delivery; Assert.Fail("Canceled bridge must terminate."); }
            catch (InvalidOperationException error) { Assert.That(error.InnerException, Is.InstanceOf<OperationCanceledException>()); }
        }

        private static UniTask Revenue(bool ad) {
            return ad ? AnalyticsSdk.BridgeAdRevenue(new AdRevenue("m", "n", "f", "u", 1, "USD", "p")) : AnalyticsSdk.BridgePurchase(new PurchaseRevenue("p", 1, "USD", "confirmed"));
        }
        // EditorPreview deliberately bypasses native startup. Resolve the real readiness source,
        // so these tests exercise retained continuations without calling a vendor service.
        private static void Complete(Probe sink, AnalyticsStartResult result) { Ready(sink).TrySetResult(result); }
        private static UniTaskCompletionSource<AnalyticsStartResult> Ready(Probe target) {
            var entries = (System.Collections.IEnumerable)typeof(AnalyticsSdk).GetField("sinks", Flags).GetValue(null);
            foreach (var entry in entries) {
                if (ReferenceEquals(entry.GetType().GetField("Target").GetValue(entry), target))
                    return (UniTaskCompletionSource<AnalyticsStartResult>)entry.GetType().GetField("ready", Flags).GetValue(entry);
            }
            throw new InvalidOperationException("Missing test sink.");
        }
        private sealed class Probe : IAnalyticsSink {
            public int calls;
            public string Id { get; }
            public Probe(string id = "bridge") { Id = id; }
            public IEnumerable<string> Check(string name, IReadOnlyList<AnalyticsParameter> parameters) { yield break; }
            public UniTask<AnalyticsStartResult> StartAsync() => UniTask.FromResult(AnalyticsStartResult.Started);
            public UniTask ApplyConsent(ConsentState state) => UniTask.CompletedTask;
            public UniTask Log(string name, IReadOnlyList<AnalyticsParameter> parameters) => UniTask.CompletedTask;
            public UniTask LogAdRevenue(AdRevenue revenue) { calls++; return UniTask.CompletedTask; }
            public UniTask LogPurchase(PurchaseRevenue purchase) { calls++; return UniTask.CompletedTask; }
            public UniTask SetUserId(string id) => UniTask.CompletedTask;
            public UniTask SetUserProperty(string name, string value) => UniTask.CompletedTask;
        }
    }
}