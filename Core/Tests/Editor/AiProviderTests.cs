using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using NUnit.Framework;
using RiseOn.Analytics.Editor;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Analytics.Tests {
    public sealed class AiProviderTests {
        [TestCase("level_complete\n")]
        [TestCase("level_complete\r\n")]
        [TestCase("level_complete\r")]
        public void EventNameMustMatchTheEntireInput(string name) {
            var settings = (AnalyticsSettings)FormatterServices.GetUninitializedObject(typeof(AnalyticsSettings));
            settings.events = new List<AnalyticsEventEntry> { new() { name = name } };
            var held = AnalyticsEditor.services.ToArray();
            try {
                AnalyticsEditor.services.Clear();
                Assert.That(AnalyticsEventRules.Issues(settings).Any(), Is.True);
            } finally { AnalyticsEditor.services.Clear(); AnalyticsEditor.services.AddRange(held); }
        }

        [Test] public void DisabledSwiftPackagesOfferTheHeadlessProjectFix() {
            var source = new SettingsIssue(BuildTarget.iOS, true, "SPM disabled")
                .WithIdentity("ios.spm.disabled", "adjust", "Enable Swift Package Manager.");
            var issue = AnalyticsIssueProvider.CollectFrom(() => new[] { source }, new IssueCollectContext(BuildTarget.iOS)).Single();
            Assert.That(issue.fixes.Single().actionId, Is.EqualTo(AnalyticsIosDependencies.EnableAction));
            Assert.That(issue.fixes.Single().kind, Is.EqualTo(IssueFixKind.Mutation));
            Assert.That(issue.fixes.Single().inputJson, Is.EqualTo("{}"));
        }

        [Test] public void OneOwnerHasStableIdentity() {
            IIssueProvider provider = new AnalyticsIssueProvider();
            Assert.AreEqual("analytics", provider.Id);
        }

        [Test] public void ProjectionNeverInvokesOrExportsUiCallbacksAndPrivateText() {
            var calls = 0;
            Action fix = () => { calls++; throw new Exception("private-key-canary"); };
            var source = new SettingsIssue(BuildTarget.iOS, true, "private-id-and-profile-canary", "private-label", fix, fieldPath: "private-field")
                .WithIdentity("appsflyer.ios.app-id", "appsflyer", "Review the iOS App Store ID.");
            var issue = AnalyticsIssueProvider.CollectFrom(() => new[] { source }, new IssueCollectContext(BuildTarget.NoTarget)).Single();
            Assert.AreEqual(0, calls); Assert.AreSame(fix, source.Fix); Assert.AreEqual("private-label", source.FixLabel);
            Assert.AreEqual("private-id-and-profile-canary", source.Message); Assert.AreEqual("private-field", source.FieldPath);
            Assert.AreEqual("Review the iOS App Store ID.", issue.message);
            Assert.IsNull(issue.edit); Assert.IsEmpty(issue.fixes);
            Assert.IsFalse((issue.id + issue.ruleId + issue.subject + issue.message).Contains("private"));
        }

        [TestCase(BuildTarget.NoTarget, 4)]
        [TestCase(BuildTarget.Android, 2)]
        [TestCase(BuildTarget.iOS, 3)]
        public void SinglePassHasNoTargetBleedOrDuplicateIssues(BuildTarget target, int count) {
            var calls = 0;
            var common = new SettingsIssue(BuildTarget.NoTarget, true, "private").WithIdentity("settings.resources", "analytics", "Move settings.");
            var android = new SettingsIssue(BuildTarget.Android, true, "private").WithIdentity("appsflyer.settings.resources", "appsflyer", "Move settings.");
            var ios = new SettingsIssue(BuildTarget.iOS, true, "private").WithIdentity("appsflyer.settings.resources", "appsflyer", "Move settings.");
            var info = SettingsIssue.Info("private").WithIdentity("appsflyer.ios.disabled", "appsflyer", "iOS is disabled.", BuildTarget.iOS);
            var result = AnalyticsIssueProvider.CollectFrom(() => { calls++; return new[] { common, android, ios, info, common }; }, new IssueCollectContext(target));
            Assert.AreEqual(1, calls); Assert.AreEqual(count, result.Length);
            Assert.AreEqual(count, result.Select(i => i.id).Distinct().Count());
            Assert.IsTrue(result.All(i => target == BuildTarget.NoTarget || i.Concerns(target)));
            if (target != BuildTarget.Android) Assert.AreEqual("settings", result.Single(i => i.severity == IssueSeverity.Info).scope);
        }

        [Test] public void ServicesWithoutOptInDoNotExportTheirMessages() {
            Assert.IsEmpty(AnalyticsIssueProvider.CollectFrom(() => new[] { new SettingsIssue(BuildTarget.NoTarget, true, "private") }, new IssueCollectContext(BuildTarget.NoTarget)));
            Assert.IsEmpty(AnalyticsIssueProvider.CollectFrom(() => Array.Empty<SettingsIssue>(), new IssueCollectContext(BuildTarget.NoTarget)));
        }

        [Test] public void EnumerationFailureCannotLeakExceptionOrProfileData() {
            var error = Assert.Throws<InvalidOperationException>(() => AnalyticsIssueProvider.CollectFrom(Failing, new IssueCollectContext(BuildTarget.NoTarget)));
            Assert.IsFalse(error.ToString().Contains("private-key-canary")); Assert.IsNull(error.InnerException);
        }
        private static IEnumerable<SettingsIssue> Failing() {
            yield return new SettingsIssue(BuildTarget.NoTarget, true, "private").WithIdentity("settings.resources", "analytics", "Move settings.");
            throw new Exception("private-key-canary");
        }

        [Test] public void ActualEventValidatorProducesSafeDistinctIssuesWithoutChangingInput() {
            // Pure managed validator input: no native ScriptableObject allocation or Unity process.
            var settings = (AnalyticsSettings)FormatterServices.GetUninitializedObject(typeof(AnalyticsSettings));
            settings.events = new List<AnalyticsEventEntry> {
                new() { id = 13579, name = "private bad name!", description = "private-profile" },
                new() { id = 13579, name = "private bad name!", description = "private-profile" },
                new() { id = 24680, name = "value__" }
            };
            var held = AnalyticsEditor.services.ToArray();
            try {
                AnalyticsEditor.services.Clear();
                var source = AnalyticsEventRules.Issues(settings).ToArray();
                var result = AnalyticsIssueProvider.CollectFrom(() => source, new IssueCollectContext(BuildTarget.NoTarget));
                Assert.AreEqual(5, result.Length); Assert.AreEqual(5, result.Select(i => i.id).Distinct().Count());
                Assert.IsTrue(source.All(i => i.Blocking && i.FieldAsset == (object)settings && i.FieldPath != null));
                Assert.IsTrue(result.All(i => i.blocking && i.edit == null && i.fixes.Count == 0));
                var exported = string.Join(";", result.Select(i => i.id + i.message + i.subject));
                foreach (var canary in new[] { "private", "13579", "24680" }) Assert.IsFalse(exported.Contains(canary));
                Assert.AreEqual(3, settings.events.Count); Assert.AreEqual(13579, settings.events[0].Id);
                Assert.AreEqual("private bad name!", settings.events[0].Name); Assert.AreEqual("private-profile", settings.events[0].Description);
            } finally { AnalyticsEditor.services.Clear(); AnalyticsEditor.services.AddRange(held); }
        }

        [Test] public void ServiceSubjectsCannotIdentifyKnownPrivateValuesOrTheirHashes() {
            var held = AnalyticsEditor.services.ToArray();
            try {
                string[] Collect(string name, string problem) {
                    var settings = (AnalyticsSettings)FormatterServices.GetUninitializedObject(typeof(AnalyticsSettings));
                    settings.events = new List<AnalyticsEventEntry> { new() { name = name } };
                    AnalyticsEditor.services.Clear();
                    AnalyticsEditor.services.Add(new AnalyticsEditor.Service("firebase", "Firebase", null, null, null, null,
                        _ => new[] { problem }, null, null, null));
                    var source = AnalyticsEventRules.Issues(settings).ToArray();
                    Assert.IsTrue(source.Single().Message.Contains(problem)); // Local authoring feedback is retained.
                    return AnalyticsIssueProvider.CollectFrom(() => source, new IssueCollectContext(BuildTarget.NoTarget))
                        .Select(i => i.id + "|" + i.subject + "|" + i.message).ToArray();
                }
                var baseline = Collect("_PrivateLaunchA", "Event _PrivateLaunchA is reserved");
                foreach (var name in new[] { "_PrivateLaunchA", "_PrivateLaunchB" })
                foreach (var problem in new[] { "Event " + name + " is reserved", "Private arbitrary profile text" }) {
                    CollectionAssert.AreEqual(baseline, Collect(name, problem), "Export must be independent of private input values.");
                    foreach (var candidate in new[] { name, problem, "firebase\nevents.Array.data[0].name\n" + problem }) {
                        Assert.IsFalse(baseline.Single().Contains(candidate));
                        Assert.IsFalse(baseline.Single().Contains(SettingsIssueIdentity.HashSubject(candidate)), "Known-value digest comparison must not recover a candidate.");
                    }
                }
            } finally { AnalyticsEditor.services.Clear(); AnalyticsEditor.services.AddRange(held); }
        }

        [Test] public void StructuralServiceSlotsSurviveReorderedAndDuplicateProblemText() {
            var settings = (AnalyticsSettings)FormatterServices.GetUninitializedObject(typeof(AnalyticsSettings));
            settings.events = new List<AnalyticsEventEntry> { new() { name = "private_event" }, new() { name = "other_private_event" } };
            var held = AnalyticsEditor.services.ToArray();
            var problems = new[] { "private first", "private second", "private second" };
            try {
                AnalyticsEditor.services.Clear();
                for (var n = 0; n < 2; n++) AnalyticsEditor.services.Add(new AnalyticsEditor.Service("service" + n, "Title", null, null, null, null,
                    _ => problems, null, null, null));
                IssueDescriptor[] Collect() => AnalyticsIssueProvider.CollectFrom(() => AnalyticsEventRules.Issues(settings), new IssueCollectContext(BuildTarget.NoTarget));
                var before = Collect();
                Assert.AreEqual(12, before.Length);
                Assert.AreEqual(12, before.Select(i => i.subject).Distinct().Count());
                problems = problems.Reverse().ToArray();
                CollectionAssert.AreEquivalent(before.Select(i => i.id), Collect().Select(i => i.id));
                var source = AnalyticsEventRules.Issues(settings).ToArray();
                var repeated = AnalyticsIssueProvider.CollectFrom(() => source.Reverse().Concat(source), new IssueCollectContext(BuildTarget.Android));
                CollectionAssert.AreEquivalent(before.Select(i => i.id), repeated.Select(i => i.id));
                settings.events[0].SetSends("service0", false);
                var disabled = Collect();
                Assert.AreEqual(9, disabled.Length);
                CollectionAssert.IsSubsetOf(disabled.Select(i => i.id).ToArray(), before.Select(i => i.id).ToArray());
            } finally { AnalyticsEditor.services.Clear(); AnalyticsEditor.services.AddRange(held); }
        }

        private sealed class FilterProbe : IIssueProvider {
            public string Id { get; }
            public string DisplayName => Id;
            readonly Func<IEnumerable<IssueDescriptor>> collect;
            public FilterProbe(string id, Func<IEnumerable<IssueDescriptor>> collect) { Id = id; this.collect = collect; }
            public IEnumerable<IssueDescriptor> Collect(IssueCollectContext context) => collect();
        }

        [Test] public void ProviderFilterKeepsSafeAnalyticsSubjectsAndNeverCallsExcludedProvider() {
            // Preserve the complete registry, including actions and lazy built-in state.
            var field = typeof(ProviderRegistry).GetField("providers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var registry = (IDictionary<string, IIssueProvider>)field.GetValue(null);
            var held = registry.ToArray();
            var builtIns = typeof(ProviderRegistry).GetField("builtIns", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var previousBuiltIns = builtIns.GetValue(null);
            var services = AnalyticsEditor.services.ToArray();
            try {
                registry.Clear(); builtIns.SetValue(null, true);
                var settings = (AnalyticsSettings)FormatterServices.GetUninitializedObject(typeof(AnalyticsSettings));
                settings.events = new List<AnalyticsEventEntry> { new() { name = "private_event" } };
                AnalyticsEditor.services.Clear();
                AnalyticsEditor.services.Add(new AnalyticsEditor.Service("private-service", "Private", null, null, null, null,
                    _ => new[] { "private reason", "private reason" }, null, null, null));
                var calls = 0;
                ProviderRegistry.Register(new FilterProbe("analytics", () => { calls++; return AnalyticsIssueProvider.CollectFrom(() => AnalyticsEventRules.Issues(settings), new IssueCollectContext(BuildTarget.NoTarget)); }));
                ProviderRegistry.Register(new FilterProbe("excluded", () => throw new Exception("private-excluded")));
                var filtered = IssueService.Collect(pack: "ANALYTICS");
                Assert.IsTrue(filtered.complete); Assert.AreEqual(1, calls);
                Assert.AreEqual(1, filtered.providers.Count); Assert.AreEqual(2, filtered.issues.Count);
                Assert.AreEqual(2, filtered.issues.Select(i => i.subject).Distinct().Count());
                Assert.IsTrue(filtered.issues.All(i => !(i.id + i.subject + i.message).Contains("private")));
                var other = IssueService.Collect(pack: "absent");
                Assert.IsEmpty(other.issues); Assert.IsEmpty(other.providers); Assert.AreEqual(1, calls);
            } finally {
                registry.Clear(); foreach (var pair in held) registry.Add(pair.Key, pair.Value);
                builtIns.SetValue(null, previousBuiltIns);
                AnalyticsEditor.services.Clear(); AnalyticsEditor.services.AddRange(services);
            }
        }

        [Test] public void ActualServiceEventValidatorKeepsMultipleProblemsDistinctAndSafe() {
            var settings = (AnalyticsSettings)FormatterServices.GetUninitializedObject(typeof(AnalyticsSettings));
            settings.events = new List<AnalyticsEventEntry> { new() { name = "private_event" } };
            var held = AnalyticsEditor.services.ToArray();
            try {
                AnalyticsEditor.services.Clear();
                AnalyticsEditor.services.Add(new AnalyticsEditor.Service("private-service", "private-title", null, null, null, null,
                    _ => new[] { "private-reason-one", "private-reason-two" }, null, null, null));
                var result = AnalyticsIssueProvider.CollectFrom(() => AnalyticsEventRules.Issues(settings), new IssueCollectContext(BuildTarget.NoTarget));
                Assert.AreEqual(2, result.Length); Assert.AreNotEqual(result[0].id, result[1].id);
                Assert.IsTrue(result.All(i => !(i.id + i.message + i.subject).Contains("private")));
                settings.events[0].SetSends("private-service", false);
                Assert.IsEmpty(AnalyticsEventRules.Issues(settings));
            } finally { AnalyticsEditor.services.Clear(); AnalyticsEditor.services.AddRange(held); }
        }
    }
}