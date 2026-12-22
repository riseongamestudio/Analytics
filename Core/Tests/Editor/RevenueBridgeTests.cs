using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Consent;
using UnityEngine;
using UnityEngine.TestTools;

namespace RiseOn.Analytics.Tests {
    internal sealed class RevenueBridgeTests {
        private const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        private ConsentState? previous;
        [SetUp] public void SetUp() {
            previous = ConsentSdk.State;
            typeof(ConsentSdk).GetProperty(nameof(ConsentSdk.State)).SetValue(null, null);
            AnalyticsSdk.ResetStatics();
        }
        [TearDown] public void TearDown() {
            AnalyticsSdk.ResetStatics();
            typeof(ConsentSdk).GetProperty(nameof(ConsentSdk.State)).SetValue(null, previous);
        }

        [TestCase(false)] [TestCase(true)]
        public async Task RevenueBeforeConsentAndAdapterDeliversOnce(bool ad) {
            var sink = new Probe(); AnalyticsSdk.Register(sink);
            Revenue(ad);
            await Boot();
            Assert.That(sink.log, Is.Empty, "Core readiness does not imply adapter readiness.");
            Complete(sink, AnalyticsStartResult.Started);
            Assert.That(sink.log.Count, Is.EqualTo(1));
            Revenue(ad);
            Assert.That(sink.log.Count, Is.EqualTo(2));
        }

        [TestCase(AnalyticsStartResult.Disabled)]
        [TestCase(AnalyticsStartResult.ChildDirected)]
        [TestCase(AnalyticsStartResult.Unsupported)]
        [TestCase(AnalyticsStartResult.EditorPreview)]
        public async Task ExplicitNonDeliveryOutcomeDropsSilently(AnalyticsStartResult outcome) {
            var sink = new Probe(); AnalyticsSdk.Register(sink);
            Revenue(false);
            await Boot();
            Complete(sink, outcome);
            Revenue(false);
            Assert.That(sink.log, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [Test] public void WaitingCallsKeepTheirOrder() {
            var sink = new Probe(); AnalyticsSdk.Register(sink);
            AnalyticsSdk.SetUserId("a");
            Revenue(false);
            AnalyticsSdk.SetUserProperty("cohort", "b");
            Revenue(true);
            Complete(sink, AnalyticsStartResult.Started);
            Assert.That(sink.log, Is.EqualTo(new[] { "id a", "purchase", "property cohort", "ad" }));
        }

        [Test] public void FullQueueDropsLaterCallsButNeverRevenue() {
            var sink = new Probe(); AnalyticsSdk.Register(sink);
            LogAssert.Expect(LogType.Warning, new Regex("256 calls are waiting"));
            for (var i = 0; i < 300; i++) AnalyticsSdk.SetUserId(i.ToString());
            Revenue(false);
            Revenue(true);
            Complete(sink, AnalyticsStartResult.Started);
            Assert.That(sink.log.Count, Is.EqualTo(AnalyticsSdk.WaitingLimit + 2));
            Assert.That(sink.log[AnalyticsSdk.WaitingLimit - 1], Is.EqualTo("id 255"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test] public async Task FailedStartLogsTheCountOnceAndARetrySends() {
            var failed = new Probe("failed"); var healthy = new Probe("healthy");
            AnalyticsSdk.Register(failed); AnalyticsSdk.Register(healthy);
            Revenue(false);
            AnalyticsSdk.SetUserId("a");
            await Boot();
            LogAssert.Expect(LogType.Error, new Regex("failed: the start failed with 2 calls waiting.*native startup failure"));
            Ready(failed).TrySetException(new InvalidOperationException("native startup failure"));
            Complete(healthy, AnalyticsStartResult.Started);
            Assert.That(failed.log, Is.Empty);
            Assert.That(healthy.log.Count, Is.EqualTo(2));
            StartNative(failed);
            Assert.That(failed.log, Is.EqualTo(new[] { "purchase", "id a" }));
            LogAssert.NoUnexpectedReceived();
        }

        [Test] public void ResetDropsWaitingCalls() {
            var sink = new Probe(); AnalyticsSdk.Register(sink);
            Revenue(false);
            var ready = Ready(sink);
            AnalyticsSdk.ResetStatics();
            ready.TrySetResult(AnalyticsStartResult.Started);
            Assert.That(sink.log, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [Test] public void WrongEventAndAThrowingServiceLogAnErrorWithoutThrowing() {
            var sink = new Probe { failUserId = true }; AnalyticsSdk.Register(sink);
            LogAssert.Expect(LogType.Error, new Regex("event 123456 is unknown"));
            AnalyticsSdk.Log((AnalyticsEvent)123456);
            Complete(sink, AnalyticsStartResult.Started);
            LogAssert.Expect(LogType.Error, new Regex("the user id was not delivered"));
            AnalyticsSdk.SetUserId("a");
        }

        private static void Revenue(bool ad) {
            // The Editor service prints every revenue call.
            LogAssert.Expect(LogType.Log, new Regex(ad ? "ad revenue" : "purchase p"));
            if (ad) AnalyticsSdk.LogAdRevenue(new AdRevenue("m", "n", "f", "u", 1, "USD", "p"));
            else AnalyticsSdk.LogPurchase(new PurchaseRevenue("p", 1, "USD", "confirmed"));
        }
        private static async Task Boot() {
            typeof(ConsentSdk).GetProperty(nameof(ConsentSdk.State)).SetValue(null, new ConsentState());
            await AnalyticsSdk.Boot.ExecuteAsync(null, default);
        }
        // The Editor's public route only previews; this is the same attempt with a device's platform.
        private static void StartNative(Probe target) {
            var entry = Entry(target);
            var start = entry.GetType().GetMethod("StartAsync", BindingFlags.Instance | BindingFlags.NonPublic, null,
                new[] { typeof(CancellationToken), typeof(bool), typeof(RuntimePlatform) }, null);
            ((UniTask<AnalyticsStartResult>)start.Invoke(entry, new object[] { CancellationToken.None, false, RuntimePlatform.Android })).GetAwaiter().GetResult();
        }
        // EditorPreview deliberately bypasses native startup. Resolve the real readiness source,
        // so these tests exercise retained continuations without calling a vendor service.
        private static void Complete(Probe sink, AnalyticsStartResult result) { Ready(sink).TrySetResult(result); }
        private static UniTaskCompletionSource<AnalyticsStartResult> Ready(Probe target) {
            var entry = Entry(target);
            return (UniTaskCompletionSource<AnalyticsStartResult>)entry.GetType().GetField("ready", Flags).GetValue(entry);
        }
        private static object Entry(Probe target) {
            var entries = (System.Collections.IEnumerable)typeof(AnalyticsSdk).GetField("sinks", Flags).GetValue(null);
            foreach (var entry in entries) {
                if (ReferenceEquals(entry.GetType().GetField("Target").GetValue(entry), target)) return entry;
            }
            throw new InvalidOperationException("Missing test sink.");
        }
        private sealed class Probe : IAnalyticsSink {
            public readonly List<string> log = new();
            public bool failUserId;
            public string Id { get; }
            public Probe(string id = "bridge") { Id = id; }
            public IEnumerable<string> Check(string name, IReadOnlyList<AnalyticsParameter> parameters) { yield break; }
            public UniTask<AnalyticsStartResult> StartAsync() => UniTask.FromResult(AnalyticsStartResult.Started);
            public UniTask ApplyConsent(ConsentState state) => UniTask.CompletedTask;
            public UniTask Log(string name, IReadOnlyList<AnalyticsParameter> parameters) { log.Add(name); return UniTask.CompletedTask; }
            public UniTask LogAdRevenue(AdRevenue revenue) { log.Add("ad"); return UniTask.CompletedTask; }
            public UniTask LogPurchase(PurchaseRevenue purchase) { log.Add("purchase"); return UniTask.CompletedTask; }
            public UniTask SetUserId(string id) {
                if (failUserId) throw new InvalidOperationException("native call failed");
                log.Add("id " + id);
                return UniTask.CompletedTask;
            }
            public UniTask SetUserProperty(string name, string value) { log.Add("property " + name); return UniTask.CompletedTask; }
        }
    }
}