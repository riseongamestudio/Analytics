#pragma warning disable ROIAP001
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Consent;
using RiseOn.Iap;
using UnityEngine.Purchasing;

namespace RiseOn.Analytics.Iap.Tests {
    internal sealed class ConfirmedRevenueTests {
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public async Task ConfirmedPurchaseSurvivesEveryBackgroundStartupWindow(int window) {
            var consent = typeof(ConsentFlow).GetProperty(nameof(ConsentFlow.State));
            var previous = ConsentFlow.State;
            AnalyticsSdk.ResetStatics();
            typeof(IapSdk).GetMethod("ResetStatics", Flags).Invoke(null, null);
            try {
                consent.SetValue(null, null);
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
                    var type = assembly.GetType("RiseOn.Analytics.IapAnalytics");
                    if (type != null) type.GetMethod("Listen", Flags).Invoke(null, null);
                }
                var sink = new Probe(); AnalyticsSdk.Register(sink);
                if (window > 0) {
                    consent.SetValue(null, new ConsentState());
                    await AnalyticsSdk.Boot.ExecuteAsync(null, default);
                }
                var sources = (System.Collections.IList)typeof(AnalyticsSdk).GetField("sinks", Flags).GetValue(null);
                var ready = (UniTaskCompletionSource<AnalyticsStartResult>)sources[0].GetType().GetField("ready", Flags).GetValue(sources[0]);
                if (window > 1) ready.TrySetResult(AnalyticsStartResult.Started);
                var product = (Product)Activator.CreateInstance(typeof(Product), Flags, null, new object[] { new ProductDefinition("bridge_probe", ProductType.NonConsumable), new ProductMetadata("$1.99", "Probe", "", "USD", 1.99m), true }, null);
                var order = new ConfirmedOrder(new Cart(new CartItem(product)), new Info());
                var handling = (HashSet<string>)typeof(IapSdk).GetField("handling", Flags).GetValue(null);
                handling.Add(order.Info.TransactionID);
                var confirm = typeof(IapSdk).GetMethod("OnPurchaseConfirmed", Flags);
                confirm.Invoke(null, new object[] { order });
                Assert.That(handling, Is.Empty, "IAP confirmation completed before Analytics became ready.");
                if (window < 2) Assert.That(sink.calls, Is.Zero);
                if (window < 1) {
                    consent.SetValue(null, new ConsentState());
                    await AnalyticsSdk.Boot.ExecuteAsync(null, default);
                }
                if (window < 2) ready.TrySetResult(AnalyticsStartResult.Started);
                Assert.That(sink.calls, Is.EqualTo(1));
                Assert.That(sink.last.TransactionId, Is.EqualTo("confirmed-before-analytics"));
                Assert.That(sink.last.Value, Is.EqualTo(1.99m));
                // A repeated confirmation callback must not enqueue or send the same transaction again.
                confirm.Invoke(null, new object[] { order });
                Assert.That(sink.calls, Is.EqualTo(1));
            } finally {
                AnalyticsSdk.ResetStatics();
                typeof(IapSdk).GetMethod("ResetStatics", Flags).Invoke(null, null);
                consent.SetValue(null, previous);
            }
        }
        private sealed class Info : IOrderInfo {
            public IAppleOrderInfo Apple => null;
            public IGoogleOrderInfo Google => null;
            public IPaymentProvidersOrderInfo PaymentProviders => null;
            public List<IPurchasedProductInfo> PurchasedProductInfo { get; set; } = new();
            public string Receipt => "test-receipt";
            public string TransactionID => "confirmed-before-analytics";
        }
        private sealed class Probe : IAnalyticsSink {
            public int calls;
            public PurchaseRevenue last;
            public string Id => "confirmed";
            public IEnumerable<string> Check(string name, IReadOnlyList<AnalyticsParameter> parameters) { yield break; }
            public UniTask<AnalyticsStartResult> StartAsync() => UniTask.FromResult(AnalyticsStartResult.Started);
            public UniTask ApplyConsent(ConsentState state) => UniTask.CompletedTask;
            public UniTask Log(string name, IReadOnlyList<AnalyticsParameter> parameters) => UniTask.CompletedTask;
            public UniTask LogAdRevenue(AdRevenue revenue) => UniTask.CompletedTask;
            public UniTask LogPurchase(PurchaseRevenue purchase) { calls++; last = purchase; return UniTask.CompletedTask; }
            public UniTask SetUserId(string id) => UniTask.CompletedTask;
            public UniTask SetUserProperty(string name, string value) => UniTask.CompletedTask;
        }
    }
}