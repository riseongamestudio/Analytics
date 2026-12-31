using System;
using System.Collections.Generic;
using System.Text;
using RiseOn.Analytics.Editor;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Analytics.Adjust.Editor {
    [Serializable]
    internal sealed class AdjustSettingsInput {
        [Secret] public string androidAppToken;
        [Secret] public string iosAppToken;
        public AdjustSettings.EnvironmentMode? environment;
        public AdjustSettings.LogMode? logLevel;
    }

    internal sealed class AdjustSettingsAction : ICoreAction {
        internal const string Id = "analytics.adjust.settings.set";
        public ActionDescriptor Descriptor { get; } = new() {
            id = Id, kind = ActionKind.Mutation, headless = true, requiresRequestId = true, undo = true,
            description = "Set Adjust platform app tokens and environment/log overrides; omitted values stay unchanged",
            sideEffects = "Saves project-owned Adjust settings with Undo; tokens use Core's masked input lease and no SDK starts"
        };
        private static AdjustSettings Find() {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Change Adjust settings outside Play mode.");
            var settings = SettingsAssetUtility.Find<AdjustSettings>(AdjustSettings.ResourceName);
            if (!settings) throw new InvalidOperationException("Create Adjust settings first.");
            if (!AssetDatabase.GetAssetPath(settings).StartsWith("Assets/", StringComparison.Ordinal)) throw new InvalidOperationException("Edit project-owned settings only.");
            return settings;
        }
        private static string State(AdjustSettings settings) {
            var path = AssetDatabase.GetAssetPath(settings);
            return AnalyticsSetupBackend.Hash(Encoding.UTF8.GetBytes(path + "\n" + EditorJsonUtility.ToJson(settings) + "\n" + EditorUtility.IsDirty(settings) + "\n" + AnalyticsSetupBackend.FileHash(path) + "\n" + AnalyticsSetupBackend.FileHash(path + ".meta")));
        }
        public ActionPlan Preview(string inputJson) {
            ActionInput.Parse<AdjustSettingsInput>(inputJson);
            var settings = Find();
            var path = AssetDatabase.GetAssetPath(settings);
            return new ActionPlan { actionId = Id, inputJson = inputJson, revision = Revision.Current(), preparationJson = State(settings), changes = new List<FileChange> { new(path, AnalyticsSetupBackend.FileHash(path), "", "update") } };
        }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || plan.actionId != Id || string.IsNullOrEmpty(expectedRevision) || plan.revision != expectedRevision || expectedRevision != Revision.Current() || plan.changes == null || plan.changes.Count != 1) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            var input = ActionInput.Parse<AdjustSettingsInput>(plan.inputJson);
            var settings = Find();
            if (plan.preparationJson != State(settings)) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            var android = input.androidAppToken?.Trim() ?? settings.androidAppToken;
            var ios = input.iosAppToken?.Trim() ?? settings.iosAppToken;
            var environment = input.environment ?? settings.environment;
            var log = input.logLevel ?? settings.logLevel;
            if (android == settings.androidAppToken && ios == settings.iosAppToken && environment == settings.environment && log == settings.logLevel) return new ActionResult { status = "noOp" };
            IssueService.RequireMutation();
            Undo.RecordObject(settings, "Change Adjust Settings");
            settings.androidAppToken = android; settings.iosAppToken = ios; settings.environment = environment; settings.logLevel = log;
            EditorUtility.SetDirty(settings); AssetDatabase.SaveAssetIfDirty(settings);
            var path = AssetDatabase.GetAssetPath(settings);
            return new ActionResult { status = "applied", changed = true, undo = true, changes = new List<FileChange> { new(path, plan.changes[0].beforeHash, AnalyticsSetupBackend.FileHash(path), "update") }, issuesAfter = AnalyticsSetupBackend.InspectCurrent() };
        }
    }
}