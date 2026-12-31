using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Analytics.Editor {
    /// <summary>Project-owned Resources settings creation and moves shared by analytics adapters.</summary>
    public sealed class AnalyticsServiceSettingsAction<T> : ICoreAction where T : ScriptableObject {
        private readonly string pack;
        private readonly string resourceName;
        private readonly bool move;
        public ActionDescriptor Descriptor { get; }
        public AnalyticsServiceSettingsAction(string id, string pack, string resourceName, bool move = false) {
            this.pack = pack; this.resourceName = resourceName; this.move = move;
            Descriptor = new ActionDescriptor { id = id, kind = ActionKind.Mutation, headless = true, requiresRequestId = true,
                description = (move ? "Move " : "Create ") + pack + " Resources settings without replacing an existing asset", sideEffects = move ? "Moves the settings asset and its existing GUID into Resources; never starts an SDK" : "Creates a settings asset and Unity metadata; never starts an SDK" };
        }
        public ActionPlan Preview(string inputJson) {
            ActionInput.Parse<EmptyActionInput>(inputJson);
            var changes = new List<FileChange>();
            var found = SettingsAssetUtility.Find<T>(resourceName);
            var from = found ? AssetDatabase.GetAssetPath(found) : null;
            var destination = $"Assets/RiseOn/{pack}/Resources/{resourceName}.asset";
            if (move && from != null && !from.StartsWith("Assets/", StringComparison.Ordinal)) throw new InvalidOperationException("Move project-owned settings only.");
            if (move ? from != null && from != destination : !found) {
                var path = destination;
                if (move) {
                    changes.Add(new FileChange(from, AnalyticsSetupBackend.FileHash(from), "", "delete"));
                    changes.Add(new FileChange(from + ".meta", AnalyticsSetupBackend.FileHash(from + ".meta"), "", "delete"));
                }
                if (File.Exists(path) || File.Exists(path + ".meta") || Directory.Exists(path)) throw new InvalidOperationException("Settings output is occupied.");
                changes.Add(new FileChange(path, "", "", "create"));
                while (path.StartsWith("Assets/", StringComparison.Ordinal)) {
                    if (!File.Exists(path + ".meta")) changes.Add(new FileChange(path + ".meta", "", "", "create"));
                    path = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "";
                }
            }
            return new ActionPlan { actionId = Descriptor.id, inputJson = inputJson, revision = Revision.Current(), changes = changes };
        }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || plan.actionId != Descriptor.id || string.IsNullOrEmpty(expectedRevision) || plan.revision != expectedRevision || expectedRevision != Revision.Current()) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            if (EditorApplication.isPlayingOrWillChangePlaymode) return new ActionResult { status = "unsupportedMode", errorCode = "unsupportedMode" };
            var current = Preview(plan.inputJson);
            if (plan.changes == null || !plan.changes.Select(change => change.path).SequenceEqual(current.changes.Select(change => change.path))) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            if (current.changes.Count == 0) return new ActionResult { status = "noOp" };
            IssueService.RequireMutation();
            if (move) {
                var from = SettingsAssetUtility.FindPath<T>(resourceName);
                var guid = AssetDatabase.AssetPathToGUID(from);
                AnalyticsSettingsAssets.Move<T>(pack, resourceName);
                var destination = $"Assets/RiseOn/{pack}/Resources/{resourceName}.asset";
                if (string.IsNullOrEmpty(guid) || AssetDatabase.AssetPathToGUID(destination) != guid) throw new IOException("The settings move did not preserve its GUID.");
            } else AnalyticsSettingsAssets.Create<T>(pack, resourceName);
            if (current.changes.Any(change => File.Exists(change.path) == (change.operation == "delete"))) throw new IOException("Settings or metadata was not written as planned.");
            return new ActionResult { status = "applied", changed = true, changes = current.changes.Select(change => new FileChange(change.path, change.beforeHash, AnalyticsSetupBackend.FileHash(change.path), change.operation)).ToList() };
        }
    }
}