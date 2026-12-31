using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RiseOn.Analytics.Editor;
using UnityEngine;

namespace RiseOn.Analytics.Tests {
    internal sealed class EventCodesTests {
        [Test] public void ExistingCatalogKeepsIdsAndDisabledServicesWithoutASettingsMigration() {
            var settings = ScriptableObject.CreateInstance<AnalyticsSettings>();
            try {
                JsonUtility.FromJsonOverwrite("{\"events\":[{\"id\":123,\"name\":\"old_event\",\"off\":[\"firebase\"]}],\"standardEventsOff\":[{\"standardEvent\":1,\"sink\":\"appsflyer\"}]}", settings);
                var entry = settings.Events.Single();
                Assert.That(entry.Id, Is.EqualTo(123));
                Assert.That(entry.Name, Is.EqualTo("old_event"));
                Assert.That(entry.Sends("firebase"), Is.False);
                Assert.That(entry.Sends("appsflyer"), Is.True);
                Assert.That(settings.Takes("appsflyer", AnalyticsStandardEvent.Purchase), Is.False);
                Assert.That(AnalyticsEventCodes.Get(entry.codes, "adjust", false), Is.Empty);
                Assert.That(AnalyticsEventCodes.Get(entry.codes, "adjust", true), Is.Empty);
            } finally { Object.DestroyImmediate(settings); }
        }
        [Test] public void CodesAreIsolatedByServiceAndPlatformAndBlankDoesNotChangeRouting() {
            var entry = new AnalyticsEventEntry { id = 123, name = "test_event" };
            AnalyticsEventCodes.Set(entry.codes, "coded", false, " abc123 ");
            AnalyticsEventCodes.Set(entry.codes, "coded", true, "def456");
            AnalyticsEventCodes.Set(entry.codes, "other", false, "other1");
            Assert.That(AnalyticsEventCodes.Get(entry.codes, "coded", false), Is.EqualTo("abc123"));
            Assert.That(AnalyticsEventCodes.Get(entry.codes, "coded", true), Is.EqualTo("def456"));
            Assert.That(AnalyticsEventCodes.Get(entry.codes, "other", true), Is.Empty);
            AnalyticsEventCodes.Set(entry.codes, "coded", false, "");
            Assert.That(entry.Sends("firebase"), Is.True);
            Assert.That(entry.Sends("appsflyer"), Is.True);
        }
        [Test] public void DisabledServiceCodesRemainIssuesWithoutBlockingThatPlatform() {
            var old = AnalyticsEditor.services.ToArray();
            var settings = ScriptableObject.CreateInstance<AnalyticsSettings>();
            try {
                AnalyticsEditor.services.Clear();
                AnalyticsEditor.RegisterService("coded", "Coded");
                AnalyticsEditor.ConfigureService("coded", eventCodes: new AnalyticsEventCodeRule(_ => "bad code"), enabled: target => target is UnityEditor.BuildTarget.iOS);
                var entry = new AnalyticsEventEntry { id = 123, name = "test_event" };
                settings.Events.Add(entry);
                AnalyticsEventCodes.Set(entry.codes, "coded", false, "bad");
                AnalyticsEventCodes.Set(entry.codes, "coded", true, "bad");
                var issues = AnalyticsEventCodeRule.Issues(settings).ToArray();
                Assert.That(issues.Single(issue => issue.Concerns(UnityEditor.BuildTarget.Android)).Blocking, Is.False);
                Assert.That(issues.Single(issue => issue.Concerns(UnityEditor.BuildTarget.iOS)).Blocking, Is.True);
            } finally {
                AnalyticsEditor.services.Clear(); AnalyticsEditor.services.AddRange(old);
                Object.DestroyImmediate(settings);
            }
        }
        [Test] public void StandardPurchaseParticipatesInPerPlatformDuplicateValidation() {
            var old = AnalyticsEditor.services.ToArray();
            var settings = ScriptableObject.CreateInstance<AnalyticsSettings>();
            try {
                AnalyticsEditor.services.Clear();
                AnalyticsEditor.RegisterService("coded", "Coded");
                AnalyticsEditor.ConfigureService("coded", eventCodes: new AnalyticsEventCodeRule(code => code.Length == 6 ? null : "bad code", AnalyticsStandardEvent.Purchase));
                var entry = new AnalyticsEventEntry { id = 123, name = "test_event" };
                settings.Events.Add(entry);
                AnalyticsEventCodes.Set(entry.codes, "coded", false, "abc123");
                var purchase = new AnalyticsStandardEventCode { standardEvent = AnalyticsStandardEvent.Purchase };
                settings.standardEventCodes.Add(purchase);
                AnalyticsEventCodes.Set(purchase.codes, "coded", false, "abc123");
                Assert.That(AnalyticsEventCodeRule.Issues(settings).Count(issue => issue.Blocking), Is.EqualTo(1));
                AnalyticsEventCodes.Set(purchase.codes, "coded", false, "def456");
                Assert.That(AnalyticsEventCodeRule.Issues(settings).Any(issue => issue.Blocking), Is.False);
                AnalyticsEventCodes.Set(entry.codes, "coded", true, "bad");
                Assert.That(AnalyticsEventCodeRule.Issues(settings).Single(issue => issue.Blocking).FieldPath, Does.EndWith(".ios"));
            } finally {
                AnalyticsEditor.services.Clear(); AnalyticsEditor.services.AddRange(old);
                Object.DestroyImmediate(settings);
            }
        }
    }
}