using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdjustSdk;
using NUnit.Framework;
using RiseOn.Analytics.Adjust.Editor;
using RiseOn.Bootstrap;
using RiseOn.Consent;
using UnityEngine;

namespace RiseOn.Analytics.Adjust.Tests {
    internal sealed class AdjustTests {
        [Test] public void GeneratedCatalogReturnsTheSdkStepInstance() {
            var catalog = typeof(BootCatalog).GetField("editor", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null) as System.Collections.IDictionary;
            var found = false;
            foreach (var entry in catalog.Values) {
                var factory = entry.GetType().GetField("factory", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(entry) as Func<BootStep>;
                var step = factory();
                if (step.GetType() != AnalyticsAdjustSdk.Boot.GetType()) continue;
                Assert.That(step, Is.SameAs(AnalyticsAdjustSdk.Boot));
                found = true;
            }
            Assert.That(found, Is.True);
        }
        [Test] public async System.Threading.Tasks.Task MissingCoreCannotMasqueradeAsSuccess() {
            typeof(AnalyticsSdk).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            var result = await AnalyticsAdjustSdk.Boot.ExecuteAsync(null, default);
            Assert.That(result.Outcome, Is.EqualTo(BootOutcome.Failed));
            Assert.That(result.Failure.Exception, Is.Not.Null);
        }
        [Test] public void BootDeclaresTheSameConsentAndCorePrerequisitesAsAttribution() {
            var declaration = new BootDeclaration();
            AnalyticsAdjustSdk.Boot.Declare(declaration);
            var required = (List<BootStep>)typeof(BootDeclaration).GetField("required", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(declaration);
            Assert.That(required, Does.Contain(AnalyticsSdk.Boot));
            Assert.That(required, Does.Contain(ConsentSdk.Boot));
            Assert.That(AnalyticsAdjustSdk.Boot.CreateDefaults().Background, Is.True);
        }
        [Test] public void BlankPlatformTokenIsAnIndependentOptOut() {
            var settings = ScriptableObject.CreateInstance<AdjustSettings>();
            try {
                settings.iosAppToken = "abcdef123456";
                Assert.That(AdjustSink.StartPolicy(settings, false, null), Is.EqualTo(AnalyticsStartResult.Disabled));
                settings.androidAppToken = "bad";
                Assert.Throws<InvalidOperationException>(() => AdjustSink.StartPolicy(settings, false, new ConsentState()));
                Assert.Throws<InvalidOperationException>(() => AdjustSink.StartPolicy(settings, true, null));
                var child = (ConsentState)Activator.CreateInstance(typeof(ConsentState), BindingFlags.Instance | BindingFlags.NonPublic, null,
                    new object[] { false, true, true, TrackingStatus.Authorized, false, true, false }, null);
                Assert.That(AdjustSink.StartPolicy(settings, true, child), Is.EqualTo(AnalyticsStartResult.ChildDirected));
                Assert.That(AdjustSink.StartPolicy(settings, true, new ConsentState()), Is.Null);
            } finally { UnityEngine.Object.DestroyImmediate(settings); }
        }
        [TestCase(false, AdjustEnvironment.Production, AdjustLogLevel.Suppress)]
        [TestCase(true, AdjustEnvironment.Sandbox, AdjustLogLevel.Verbose)]
        public void AutomaticEnvironmentAndLogFollowBuildMode(bool debug, AdjustEnvironment environment, AdjustLogLevel log) {
            var settings = ScriptableObject.CreateInstance<AdjustSettings>();
            try {
                settings.androidAppToken = " abcdef123456 "; settings.iosAppToken = "654321fedcba";
                var config = AdjustSink.Configuration(settings, false, debug, false);
                Assert.That(config.AppToken, Is.EqualTo("abcdef123456"));
                Assert.That(config.Environment, Is.EqualTo(environment));
                Assert.That(config.LogLevel, Is.EqualTo(log));
                Assert.That(config.IsAppTrackingTransparencyUsageEnabled, Is.False);
                settings.environment = AdjustSettings.EnvironmentMode.Production;
                settings.logLevel = AdjustSettings.LogMode.Error;
                config = AdjustSink.Configuration(settings, true, true, true);
                Assert.That(config.AppToken, Is.EqualTo("654321fedcba"));
                Assert.That(config.Environment, Is.EqualTo(AdjustEnvironment.Production));
                Assert.That(config.LogLevel, Is.EqualTo(AdjustLogLevel.Error));
                Assert.That(config.IsCoppaComplianceEnabled, Is.True);
                Assert.That(config.IsPlayStoreKidsComplianceEnabled, Is.False);
                Assert.That(AdjustSink.Configuration(settings, false, true, true).IsPlayStoreKidsComplianceEnabled, Is.True);
            } finally { UnityEngine.Object.DestroyImmediate(settings); }
        }
        [TestCase("admob", "admob_sdk")]
        [TestCase("max", "applovin_max_sdk")]
        public void ImpressionRevenuePreservesSourceAndDimensions(string mediation, string source) {
            var data = AdjustSink.AdData(new AdRevenue(mediation, "network", "rewarded", "unit", 0.125, "EUR", "placement"));
            Assert.That(data.Source, Is.EqualTo(source)); Assert.That(data.Revenue, Is.EqualTo(0.125)); Assert.That(data.Currency, Is.EqualTo("EUR"));
            Assert.That(data.AdRevenueNetwork, Is.EqualTo("network")); Assert.That(data.AdRevenueUnit, Is.EqualTo("unit")); Assert.That(data.AdRevenuePlacement, Is.EqualTo("placement"));
        }
        [Test] public void PurchasePreservesCurrencyAmountAndOrderDeduplication() {
            var data = AdjustSink.PurchaseData("abc123", new PurchaseRevenue("product", 1.25m, "USD", "order", 2));
            Assert.That(data.EventToken, Is.EqualTo("abc123")); Assert.That(data.Revenue, Is.EqualTo(1.25)); Assert.That(data.Currency, Is.EqualTo("USD"));
            Assert.That(data.DeduplicationId, Is.EqualTo("order")); Assert.That(data.ProductId, Is.EqualTo("product"));
            Assert.That(data.CallbackParameters, Is.EqualTo(new[] { "quantity", "2" }));
            Assert.That(data.PurchaseToken, Is.Null, "An order ID is not a Play purchase token.");
        }
        [TestCase(null)] [TestCase("")] [TestCase(" ")]
        public void PurchaseWithoutOrderIdCannotPretendToBeDeduplicated(string order) {
            Assert.Throws<ArgumentException>(() => AdjustSink.PurchaseData("abc123", new PurchaseRevenue("product", 1m, "USD", order)));
        }
        [Test] public void TrackingDenialRevokesSharingWithoutInventingAMeasurementDenial() {
            var consent = (ConsentState)Activator.CreateInstance(typeof(ConsentState), BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { false, true, true, TrackingStatus.Denied, false, false, false }, null);
            Assert.That(AdjustSink.MeasurementAllowed(consent), Is.True);
            Assert.That(AdjustSink.Sharing(consent).IsEnabled, Is.False);
        }
        [Test] public void MissingDashboardCodeDoesNotRejectTheSharedEvent() {
            Assert.That(new AdjustSink().Check("unmapped_event", System.Array.Empty<AnalyticsParameter>()), Is.Empty);
        }
        [TestCase("abc123", true)] [TestCase("123abc", true)] [TestCase("ABC123", true)] [TestCase("abc12", false)] [TestCase("abc!23", false)] [TestCase("abc123\n", false)]
        public void CodesFollowTheVendorFormat(string code, bool valid) {
            Assert.That(AdjustSettings.EventCodeProblem(code) == null, Is.EqualTo(valid));
        }
        [TestCase(true, true, false, false, true, "0")]
        [TestCase(true, false, false, false, false, "0")]
        [TestCase(true, true, true, false, true, "0")]
        [TestCase(false, false, false, false, true, "1")]
        [TestCase(false, true, false, true, false, "0")]
        public void PrivacyMapsGrantWithdrawalSaleOptOutAndChildren(bool gdpr, bool consent, bool doNotSell, bool child, bool measurement, string sharingValue) {
            var state = (ConsentState)Activator.CreateInstance(typeof(ConsentState), BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { gdpr, true, consent, TrackingStatus.Authorized, doNotSell, child, false }, null);
            Assert.That(AdjustSink.MeasurementAllowed(state), Is.EqualTo(measurement));
            var data = AdjustSink.Sharing(state);
            Assert.That(data.IsEnabled, Is.EqualTo(sharingValue == "1"));
            Assert.That(data.GranularOptions, Is.EqualTo(new[] { "google_dma", "eea", gdpr ? "1" : "0", "google_dma", "ad_user_data", sharingValue, "google_dma", "ad_personalization", sharingValue }));
        }
    }
}