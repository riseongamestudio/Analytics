using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Bootstrap;
using RiseOn.Consent;
using RiseOn.Firebase;

namespace RiseOn.Analytics.Firebase.Tests {
    internal sealed class BootTests {
        [TestCase("level_complete\n")]
        [TestCase("level_complete\r\n")]
        [TestCase("level_complete\r")]
        public void EventAndParameterNamesMustMatchTheEntireInput(string name) {
            var sink = new FirebaseAnalyticsSink();
            Assert.That(System.Linq.Enumerable.Any(sink.Check(name, System.Array.Empty<AnalyticsParameter>())), Is.True);
            Assert.That(System.Linq.Enumerable.Any(sink.Check("level_complete", new[] { new AnalyticsParameter(name, "3") })), Is.True);
        }

        [TestCase("player_level\n")]
        [TestCase("player_level\r\n")]
        [TestCase("player_level\r")]
        public void UserPropertyNamesRejectTrailingLineBreakBeforeNativeCall(string name) {
            Assert.Throws<System.ArgumentException>(() => new FirebaseAnalyticsSink().SetUserProperty(name, "3"));
        }

        [TestCase(true, true, false, true)]
        [TestCase(true, false, false, false)]
        [TestCase(false, false, false, true)]
        [TestCase(false, true, true, false)]
        public void CollectionFollowsConsentAndChildPolicy(bool gdpr, bool accepted, bool child, bool expected) {
            var consent = (ConsentState)System.Activator.CreateInstance(typeof(ConsentState), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object[] { gdpr, true, accepted, TrackingStatus.Denied, false, child, false }, null);
            bool? enabled = null;
            FirebaseAnalyticsSink.ApplyCollection(consent, value => enabled = value);
            Assert.That(enabled, Is.EqualTo(expected));
        }

        [Test] public void GeneratedCatalogReturnsTheSdkStepInstance() {
            var catalog = typeof(BootCatalog).GetField("editor", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null) as System.Collections.IDictionary;
            var found = false;
            foreach (var entry in catalog.Values) {
                var factory = entry.GetType().GetField("factory", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(entry) as System.Func<BootStep>;
                var step = factory();
                if (step.GetType() != AnalyticsFirebaseSdk.Boot.GetType()) continue;
                Assert.That(step, Is.SameAs(AnalyticsFirebaseSdk.Boot), "Requires edges must reference the registered instance.");
                found = true;
            }
            Assert.That(found, Is.True, "The production catalog must include this pack step.");
        }

        [Test] public void DeclaresRealPrerequisitesAndBackground() {
            var step = AnalyticsFirebaseSdk.Boot;
            var declaration = new BootDeclaration();
            step.Declare(declaration);
            var required = (List<BootStep>)typeof(BootDeclaration).GetField("required", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(declaration);
            Assert.That(required, Does.Contain(AnalyticsSdk.Boot));
            Assert.That(required, Does.Contain(ConsentSdk.Boot));
            Assert.That(required, Does.Contain(FirebaseSdk.Boot));
            Assert.That(step.CreateDefaults().Background, Is.True);
        }
        [Test] public async Task MissingCoreCannotMasqueradeAsSuccess() {
            typeof(AnalyticsSdk).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            var result = await AnalyticsFirebaseSdk.Boot.ExecuteAsync(null, default);
            Assert.That(result.Outcome, Is.EqualTo(BootOutcome.Failed));
            Assert.That(result.Failure.Exception, Is.Not.Null);
        }
    }
}