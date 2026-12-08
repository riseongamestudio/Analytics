using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Bootstrapper;
using RiseOn.Consent;

namespace RiseOn.Analytics.AppsFlyer.Tests {
    internal sealed class BootTests {
        [Test] public void GeneratedCatalogReturnsTheSdkStepInstance() {
            var catalog = typeof(BootCatalog).GetField("editor", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null) as System.Collections.IDictionary;
            var found = false;
            foreach (var entry in catalog.Values) {
                var factory = entry.GetType().GetField("factory", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(entry) as System.Func<BootStep>;
                var step = factory();
                if (step.GetType() != AppsFlyerAnalyticsSdk.Boot.GetType()) continue;
                Assert.That(step, Is.SameAs(AppsFlyerAnalyticsSdk.Boot), "Requires edges must reference the registered instance.");
                found = true;
            }
            Assert.That(found, Is.True, "The production catalog must include this pack step.");
        }

        [Test] public void DeclaresRealPrerequisitesAndBackground() {
            var step = AppsFlyerAnalyticsSdk.Boot;
            var declaration = new BootDeclaration();
            step.Declare(declaration);
            var required = (List<BootStep>)typeof(BootDeclaration).GetField("required", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(declaration);
            Assert.That(required, Does.Contain(AnalyticsSdk.Boot));
            Assert.That(required, Does.Contain(ConsentSdk.Boot));
            Assert.That(step.CreateDefaults().Background, Is.True);
        }
        [Test] public async Task MissingCoreCannotMasqueradeAsSuccess() {
            typeof(AnalyticsSdk).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            var result = await AppsFlyerAnalyticsSdk.Boot.ExecuteAsync(null, default);
            Assert.That(result.Outcome, Is.EqualTo(BootOutcome.Failed));
            Assert.That(result.Failure.Exception, Is.Not.Null);
        }
        [TestCase("", "", false, true)]
        [TestCase("  ", "123", false, true)]
        [TestCase("key", "", false, false)]
        [TestCase("key", "", true, true)]
        [TestCase(" key ", " 123 ", true, false)]
        public void BlankKeysDisableOnlyTheIntendedTarget(string key, string id, bool ios, bool disabled) {
            var settings = UnityEngine.ScriptableObject.CreateInstance<AppsFlyerSettings>();
            try {
                settings.devKey = key; settings.appleAppId = id;
                Assert.That(settings.DisabledReason(ios) != null, Is.EqualTo(disabled));
            } finally { UnityEngine.Object.DestroyImmediate(settings); }
        }
    }
}