using System;
using System.Collections.Generic;
using System.Linq;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Analytics.Editor {
    [Serializable]
    internal sealed class AnalyticsEventCodeInput {
        public enum Platform { Android, IOS }
        public string service;
        public int eventId;
        public bool standard;
        public AnalyticsStandardEvent standardEvent;
        public Platform platform;
        public string code;
    }

    internal sealed class AnalyticsEventCodeAction : ICoreAction {
        internal const string Id = "analytics.event-code.set";
        public ActionDescriptor Descriptor { get; } = new() {
            id = Id, kind = ActionKind.Mutation, headless = true, requiresRequestId = true, undo = true,
            description = "Set or clear one installed service's Android or iOS dashboard event code",
            sideEffects = "Saves one Analytics settings field with Undo; does not generate event names or contact services"
        };
        public ActionPlan Preview(string inputJson) {
            var input = ActionInput.Parse<AnalyticsEventCodeInput>(inputJson);
            var settings = RequireSettings(input);
            var path = AssetDatabase.GetAssetPath(settings);
            return new ActionPlan { actionId = Id, inputJson = inputJson, revision = Revision.Current(), preparationJson = Preparation(inputJson),
                changes = new List<FileChange> { new(path, AnalyticsSetupBackend.FileHash(path), "", "update") } };
        }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || plan.actionId != Id || string.IsNullOrEmpty(expectedRevision) || plan.revision != expectedRevision || expectedRevision != Revision.Current() || plan.preparationJson != Preparation(plan.inputJson) || plan.changes == null || plan.changes.Count != 1)
                return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            var input = ActionInput.Parse<AnalyticsEventCodeInput>(plan.inputJson);
            var settings = RequireSettings(input);
            var codes = Codes(settings, input, false);
            var ios = input.platform is AnalyticsEventCodeInput.Platform.IOS;
            if (AnalyticsEventCodes.Get(codes, input.service, ios) == (input.code?.Trim() ?? "")) return new ActionResult { status = "noOp" };
            IssueService.RequireMutation();
            Undo.RecordObject(settings, "Change Analytics Event Code");
            AnalyticsEventCodes.Set(Codes(settings, input, true), input.service, ios, input.code);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            var path = AssetDatabase.GetAssetPath(settings);
            return new ActionResult { status = "applied", changed = true, undo = true, changes = new List<FileChange> { new(path, plan.changes[0].beforeHash, AnalyticsSetupBackend.FileHash(path), "update") }, issuesAfter = AnalyticsSetupBackend.InspectCurrent() };
        }
        private static string Preparation(string inputJson) {
            var input = ActionInput.Serialize(ActionInput.Parse<AnalyticsEventCodeInput>(inputJson));
            return AnalyticsSetupBackend.Hash(System.Text.Encoding.UTF8.GetBytes(AnalyticsSetupBackend.AuthoringState() + "\n" + input));
        }

        private static AnalyticsSettings RequireSettings(AnalyticsEventCodeInput input) {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Change event codes outside Play mode.");
            var service = AnalyticsEditor.services.FirstOrDefault(service => service.Id == input.service && service.EventCodes != null) ?? throw new ArgumentException("Install a service that uses event codes.");
            var settings = AnalyticsSettingsProvider.Find() ?? throw new InvalidOperationException("Create Analytics settings first.");
            if (!AssetDatabase.GetAssetPath(settings).StartsWith("Assets/", StringComparison.Ordinal)) throw new InvalidOperationException("Edit project-owned settings only.");
            if (input.standard && !service.EventCodes.Standards.Contains(input.standardEvent)) throw new ArgumentException("This standard event does not use a code.");
            if (!input.standard && settings.Events.All(entry => entry.Id != input.eventId)) throw new ArgumentException("The event ID is not in the catalog.");
            return settings;
        }
        private static List<AnalyticsPlatformEventCode> Codes(AnalyticsSettings settings, AnalyticsEventCodeInput input, bool create) {
            if (!input.standard) return settings.Events.First(entry => entry.Id == input.eventId).codes;
            var entry = settings.standardEventCodes.FirstOrDefault(entry => entry.standardEvent == input.standardEvent);
            if (entry == null && create) { entry = new AnalyticsStandardEventCode { standardEvent = input.standardEvent }; settings.standardEventCodes.Add(entry); }
            return entry?.codes;
        }
    }
}