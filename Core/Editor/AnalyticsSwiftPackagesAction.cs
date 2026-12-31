using System;
using System.Collections.Generic;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Analytics.Editor {
    internal sealed class AnalyticsSwiftPackagesAction : ICoreAction {
        private const string SettingsPath = "ProjectSettings/GvhProjectSettings.xml";
        public ActionDescriptor Descriptor { get; } = new() {
            id = AnalyticsIosDependencies.EnableAction, kind = ActionKind.Mutation, headless = true, requiresRequestId = true,
            description = "Enable Swift Package Manager for the whole project",
            sideEffects = "Changes iOS Resolver dependency resolution for every package in this project"
        };
        public ActionPlan Preview(string inputJson) {
            ActionInput.Parse<EmptyActionInput>(inputJson);
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Change dependency resolution outside Play mode.");
            return new ActionPlan { actionId = Descriptor.id, inputJson = "{}", revision = Revision.Current(),
                preparationJson = AnalyticsIosDependencies.SwiftPackagesEnabled.ToString(),
                changes = AnalyticsIosDependencies.SwiftPackagesEnabled ? new List<FileChange>() : new List<FileChange> { new(SettingsPath, AnalyticsSetupBackend.FileHash(SettingsPath), "", System.IO.File.Exists(SettingsPath) ? "update" : "create") } };
        }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || plan.actionId != Descriptor.id || string.IsNullOrEmpty(expectedRevision) || plan.revision != expectedRevision || expectedRevision != Revision.Current()
                || plan.preparationJson != AnalyticsIosDependencies.SwiftPackagesEnabled.ToString()) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            ActionInput.Parse<EmptyActionInput>(plan.inputJson);
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Change dependency resolution outside Play mode.");
            if (AnalyticsIosDependencies.SwiftPackagesEnabled) return new ActionResult { status = "noOp" };
            if (plan.changes == null || plan.changes.Count != 1 || plan.changes[0].path != SettingsPath
                || plan.changes[0].beforeHash != AnalyticsSetupBackend.FileHash(SettingsPath)) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            IssueService.RequireMutation();
            AnalyticsIosDependencies.EnableSwiftPackages();
            return new ActionResult { status = "applied", changed = true, changes = new List<FileChange> {
                new(SettingsPath, plan.changes[0].beforeHash, AnalyticsSetupBackend.FileHash(SettingsPath), plan.changes[0].operation)
            } };
        }
    }
}