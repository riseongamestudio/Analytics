using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RiseOn.Analytics.Editor;
using RiseOn.Core.Editor;
using UnityEngine;

namespace RiseOn.Analytics.Tests {
    public sealed class AnalyticsSetupActionTests {
        sealed class Backend : IAnalyticsSetupBackend {
            internal string revision = "before", state = "authoring";
            internal int writes, inspections;
            internal bool playing;
            internal Exception failure;
            internal Action onPreview, onInspect;
            internal IssueSnapshot snapshot = new();
            internal List<FileChange> changes = new() { new FileChange(AnalyticsEventsFile.FilePath, "old", "", "update") };
            public string Revision => revision;
            public string State => state;
            public bool Playing => playing;
            public List<FileChange> Preview(string id) {
                onPreview?.Invoke();
                return id == AnalyticsSetupAction.Validate ? new List<FileChange>() : changes.Select(c => new FileChange(c.path, c.beforeHash, c.afterHash, c.operation)).ToList();
            }
            public void Apply(string id) {
                writes++;
                if (failure != null)
                    throw failure;
            }
            public List<FileChange> Readback(List<FileChange> entries) => entries.Select(c => new FileChange(c.path, c.beforeHash, "actual-output", c.operation)).ToList();
            public IssueSnapshot Inspect() {
                inspections++;
                onInspect?.Invoke();
                return snapshot;
            }
        }
        [TestCase(AnalyticsSetupAction.Create)]
        [TestCase(AnalyticsSetupAction.PreviewCatalog)]
        [TestCase(AnalyticsSetupAction.ApplyCatalog)]
        [TestCase(AnalyticsSetupAction.Validate)]
        public void DiscoveryRegistersTypedHeadlessActions(string id) {
            Assert.That(ProviderRegistry.TryGetAction(id, out var action), Is.True);
            Assert.That(action, Is.InstanceOf<ITypedCoreAction>());
            Assert.That(action.Descriptor.headless, Is.True);
            Assert.That(action.Descriptor.inputSchema, Is.EqualTo("{}"));
            Assert.That(action.Descriptor.requiresRequestId, Is.EqualTo(id is AnalyticsSetupAction.Create or AnalyticsSetupAction.ApplyCatalog));
        }
        [Test]
        public void ApplyUsesProductionBackendOnceAndReadsActualOutputHash() {
            var backend = new Backend();
            var action = new AnalyticsSetupAction(AnalyticsSetupAction.ApplyCatalog, backend);
            var plan = action.Preview("{}");
            Assert.That(backend.writes, Is.Zero);
            Assert.That(plan.requiresRecompile, Is.True);
            var result = action.Apply(plan, plan.revision);
            Assert.That(result.status, Is.EqualTo("applied"));
            Assert.That(result.changes.Single().afterHash, Is.EqualTo("actual-output"));
            Assert.That(result.changed && result.requiresRecompile, Is.True);
            Assert.That(backend.writes, Is.EqualTo(1));
        }
        [Test]
        public void CatalogPreviewExecutionNeverWritesOrRequestsCompilation() {
            var backend = new Backend();
            var action = new AnalyticsSetupAction(AnalyticsSetupAction.PreviewCatalog, backend);
            var plan = action.Preview("{}");
            var result = action.Apply(plan, plan.revision);
            Assert.That(result.status, Is.EqualTo("previewed"));
            Assert.That(result.changed || plan.requiresRecompile || result.requiresRecompile, Is.False);
            Assert.That(backend.writes, Is.Zero);
        }
        [Test]
        public void CurrentCatalogIsNoOpAndCheckpointOnlyWriteDoesNotRequestCompilation() {
            var backend = new Backend { changes = new List<FileChange>() };
            var action = new AnalyticsSetupAction(AnalyticsSetupAction.ApplyCatalog, backend);
            var result = action.Apply(action.Preview("{}"), backend.revision);
            Assert.That(result.status, Is.EqualTo("noOp"));
            Assert.That(backend.writes, Is.Zero);
            backend.changes.Add(new FileChange(AnalyticsEventsFile.AppliedPath, "old", "", "update"));
            var plan = action.Preview("{}");
            result = action.Apply(plan, plan.revision);
            Assert.That(result.status, Is.EqualTo("applied"));
            Assert.That(plan.requiresRecompile || result.requiresRecompile, Is.False);
        }
        [TestCase("revision")]
        [TestCase("unsaved")]
        [TestCase("output")]
        [TestCase("checkpoint")]
        [TestCase("forged-changes")]
        [TestCase("forged-state")]
        public void StaleOrForgedPlanCannotWrite(string change) {
            var backend = new Backend();
            var action = new AnalyticsSetupAction(AnalyticsSetupAction.ApplyCatalog, backend);
            var plan = action.Preview("{}");
            if (change == "revision")
                backend.revision = "changed";
            if (change is "unsaved" or "checkpoint")
                backend.state = "changed";
            if (change == "output")
                backend.changes[0].beforeHash = "same-length-edit";
            if (change == "forged-changes")
                plan.changes.Clear();
            if (change == "forged-state")
                plan.preparationJson = "forged";
            Assert.That(action.Apply(plan, plan.revision).status, Is.EqualTo("stalePlan"));
            Assert.That(backend.writes, Is.Zero);
        }
        [Test]
        public void JsonRoundTripKeepsUnknownHashEmptyAndPlanApplicable() {
            var backend = new Backend();
            var action = new AnalyticsSetupAction(AnalyticsSetupAction.ApplyCatalog, backend);
            var plan = action.Preview("{}");
            Assert.That(plan.changes[0].afterHash, Is.EqualTo(""));
            var wire = JsonUtility.FromJson<ActionPlan>(JsonUtility.ToJson(plan));
            Assert.That(wire.changes[0].afterHash, Is.EqualTo(""));
            Assert.That(action.Apply(wire, wire.revision).status, Is.EqualTo("applied"));
        }
        [TestCase("{\"force\":true}")]
        [TestCase("{\"force\":true,\"force\":false}")]
        [TestCase("[]")]
        [TestCase("null")]
        public void UnknownInputIsRejectedBeforeWriter(string input) {
            var backend = new Backend();
            var action = new AnalyticsSetupAction(AnalyticsSetupAction.ApplyCatalog, backend);
            Assert.Throws<ArgumentException>(() => action.Preview(input));
            Assert.That(backend.writes, Is.Zero);
        }
        [TestCase(null)]
        [TestCase("")]
        [TestCase("wrong")]
        public void MissingOrWrongExpectedRevisionCannotWrite(string expected) {
            var backend = new Backend();
            var action = new AnalyticsSetupAction(AnalyticsSetupAction.Create, backend);
            Assert.That(action.Apply(action.Preview("{}"), expected).status, Is.EqualTo("stalePlan"));
            Assert.That(backend.writes, Is.Zero);
        }
        [Test]
        public void PlanActionAndInputTamperingAreRejected() {
            var backend = new Backend();
            var action = new AnalyticsSetupAction(AnalyticsSetupAction.ApplyCatalog, backend);
            var plan = action.Preview("{}");
            plan.actionId = AnalyticsSetupAction.Create;
            Assert.That(action.Apply(plan, plan.revision).status, Is.EqualTo("invalidInput"));
            plan.actionId = AnalyticsSetupAction.ApplyCatalog;
            plan.inputJson = "{\"force\":true}";
            Assert.That(action.Apply(plan, plan.revision).status, Is.EqualTo("invalidInput"));
            Assert.That(backend.writes, Is.Zero);
        }
        [Test]
        public void ChangesDuringPreviewOrValidationCannotWrite() {
            var backend = new Backend();
            var action = new AnalyticsSetupAction(AnalyticsSetupAction.ApplyCatalog, backend);
            backend.onPreview = () => backend.state = "changed";
            Assert.Throws<InvalidOperationException>(() => action.Preview("{}"));
            Assert.That(backend.writes, Is.Zero);
            backend.onPreview = null;
            var check = new AnalyticsSetupAction(AnalyticsSetupAction.Validate, backend);
            var plan = check.Preview("{}");
            backend.onInspect = () => backend.state = "changed again";
            Assert.That(check.Apply(plan, plan.revision).status, Is.EqualTo("stalePlan"));
        }
        [Test]
        public void PlayModeRefusesMutationButAllowsReadOnlyValidation() {
            var backend = new Backend { playing = true };
            var action = new AnalyticsSetupAction(AnalyticsSetupAction.ApplyCatalog, backend);
            Assert.That(action.Apply(action.Preview("{}"), backend.revision).status, Is.EqualTo("unsupportedMode"));
            action = new AnalyticsSetupAction(AnalyticsSetupAction.Validate, backend);
            Assert.That(action.Apply(action.Preview("{}"), backend.revision).status, Is.EqualTo("validated"));
            Assert.That(backend.writes, Is.Zero);
        }
        [Test]
        public void ValidationReportsBlockersAndUnavailableInspectionWithoutWrites() {
            var backend = new Backend();
            var action = new AnalyticsSetupAction(AnalyticsSetupAction.Validate, backend);
            backend.snapshot.issues.Add(new IssueDescriptor("safe/id", "safe.rule", IssueSeverity.Error, true, "all", "Safe message"));
            var result = action.Apply(action.Preview("{}"), backend.revision);
            Assert.That(result.status, Is.EqualTo("needsInput"));
            Assert.That(result.issuesAfter, Is.SameAs(backend.snapshot));
            backend.snapshot.complete = false;
            Assert.That(action.Apply(action.Preview("{}"), backend.revision).status, Is.EqualTo("validationUnavailable"));
            Assert.That(backend.writes, Is.Zero);
        }
        [TestCase("safety", "needsInput")]
        [TestCase("io", "writeFailed")]
        [TestCase("access", "writeFailed")]
        public void ExecutionErrorsAreSanitized(string failure, string expected) {
            var backend = new Backend { failure = failure == "safety" ? new InvalidOperationException("PRIVATE EVENT") : failure == "io" ? new IOException("PRIVATE PATH") : new UnauthorizedAccessException("PRIVATE PATH") };
            var action = new AnalyticsSetupAction(AnalyticsSetupAction.ApplyCatalog, backend);
            var result = action.Apply(action.Preview("{}"), backend.revision);
            Assert.That(result.status, Is.EqualTo(expected));
            StringAssert.DoesNotContain("PRIVATE", result.message);
        }
    }
}