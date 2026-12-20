using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RiseOn.Core.Editor;

namespace RiseOn.Analytics.Editor {
    // Project authoring only: no service startup, event delivery, UI or remote calls.
    internal sealed class AnalyticsSetupAction : ICoreAction {
        internal const string Create = "analytics.settings.create";
        internal const string PreviewCatalog = "analytics.catalog.preview";
        internal const string ApplyCatalog = "analytics.catalog.apply";
        internal const string Validate = "analytics.validation.check";
        readonly IAnalyticsSetupBackend backend;
        public ActionDescriptor Descriptor {
            get;
        }
        bool ReadOnly => Descriptor.id is PreviewCatalog or Validate;
        internal AnalyticsSetupAction(string id) : this(id, new AnalyticsSetupBackend()) { }
        internal AnalyticsSetupAction(string id, IAnalyticsSetupBackend backend) {
            if (id is not (Create or PreviewCatalog or ApplyCatalog or Validate))
                throw new ArgumentException("Unknown Analytics setup action.", nameof(id));
            this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
            Descriptor = new ActionDescriptor {
                id = id,
                kind = id is PreviewCatalog or Validate ? ActionKind.Edit : ActionKind.Mutation,
                headless = true,
                requiresRequestId = id is Create or ApplyCatalog,
                requiresRecompile = id == ApplyCatalog,
                description = id switch { Create => "Create authored Analytics settings without replacing an existing asset", PreviewCatalog => "Preview Analytics event catalog outputs without writing", Validate => "Read local Analytics catalog and registered-service setup validation without starting services", _ => "Apply validated Analytics event declarations through the production writer" },
                sideEffects = id is PreviewCatalog or Validate ? "None" : id == Create ? "Creates the Analytics Resources settings asset and Unity metadata" : "Writes authored settings when IDs or unsaved edits need saving, generated event input, local applied checkpoint and Unity metadata; never refactors callers or sends events"
            };
        }
        public ActionPlan Preview(string inputJson) {
            ActionInput.Parse<EmptyActionInput>(inputJson);
            var revision = backend.Revision;
            var state = backend.State;
            var changes = backend.Preview(Descriptor.id);
            if (revision != backend.Revision || state != backend.State)
                throw new InvalidOperationException("Analytics authoring changed during preview. Preview again.");
            return new ActionPlan {
                actionId = Descriptor.id,
                inputJson = inputJson ?? "{}",
                revision = revision,
                preparationJson = state,
                changes = changes,
                requiresRecompile = Descriptor.requiresRecompile && changes.Any(change => change.path == AnalyticsEventsFile.FilePath),
                warnings = changes.Any(change => string.IsNullOrEmpty(change.afterHash)) ? new[] { "Unity serializes settings and metadata during execution; unknown output hashes are empty until readback." } : Array.Empty<string>()
            };
        }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || string.IsNullOrEmpty(expectedRevision) || plan.revision != expectedRevision || expectedRevision != backend.Revision)
                return Error("stalePlan", "Analytics project revision changed. Preview again.");
            if (plan.actionId != Descriptor.id)
                return Error("invalidInput", "The plan belongs to another action.");
            try {
                ActionInput.Parse<EmptyActionInput>(plan.inputJson);
            } catch (ArgumentException) {
                return Error("invalidInput", "Analytics setup requires an empty JSON object.");
            }
            try {
                if (string.IsNullOrEmpty(plan.preparationJson) || plan.preparationJson != backend.State)
                    return Error("stalePlan", "Analytics authoring or local outputs changed. Preview again.");
                if (!ReadOnly && backend.Playing)
                    return Error("unsupportedMode", "Change Analytics settings outside Play mode.");
                var changes = backend.Preview(Descriptor.id);
                if (expectedRevision != backend.Revision || plan.preparationJson != backend.State || !SameChanges(plan.changes, changes))
                    return Error("stalePlan", "Analytics inputs or outputs changed after preview. Preview again.");
                if (Descriptor.id == PreviewCatalog)
                    return new ActionResult { status = "previewed", changes = changes };
                if (Descriptor.id == Validate) {
                    var issues = backend.Inspect();
                    if (expectedRevision != backend.Revision || plan.preparationJson != backend.State)
                        return Error("stalePlan", "Analytics setup changed during validation. Preview again.");
                    if (!issues.complete)
                        return new ActionResult { status = "validationUnavailable", errorCode = "validationUnavailable", message = "Analytics validation could not complete.", issuesAfter = issues };
                    var blocked = issues.issues.Any(issue => issue.blocking);
                    return new ActionResult { status = blocked ? "needsInput" : "validated", errorCode = blocked ? "needsInput" : null, issuesAfter = issues };
                }
                if (changes.Count == 0)
                    return new ActionResult { status = "noOp" };
                backend.Apply(Descriptor.id);
                return new ActionResult { status = "applied", changed = true, changes = backend.Readback(changes), requiresRecompile = changes.Any(change => change.path == AnalyticsEventsFile.FilePath) };
            } catch (InvalidOperationException) {
                return Error("needsInput", "Analytics setup needs valid authored settings. Review settings and preview again; renames/removals use the production refactor workflow.");
            } catch (IOException) {
                return Error("writeFailed", "Analytics project files could not be written. Check file access and preview again.");
            } catch (UnauthorizedAccessException) {
                return Error("writeFailed", "Analytics project files are not writable. Check file access and preview again.");
            }
        }
        static bool SameChanges(List<FileChange> first, List<FileChange> second) => first != null && second != null && first.Count == second.Count && first.Zip(second,
            (a, b) => a != null && b != null && a.path == b.path && a.beforeHash == b.beforeHash && a.afterHash == b.afterHash && a.operation == b.operation).All(equal => equal);
        static ActionResult Error(string code, string message) => new() { status = code, errorCode = code, message = message };
    }
    internal interface IAnalyticsSetupBackend {
        string Revision {
            get;
        }
        string State {
            get;
        }
        bool Playing {
            get;
        }
        List<FileChange> Preview(string id);
        void Apply(string id);
        List<FileChange> Readback(List<FileChange> changes);
        IssueSnapshot Inspect();
    }
}