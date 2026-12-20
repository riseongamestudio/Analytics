using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Analytics.Editor {
    internal sealed class AnalyticsSetupBackend : IAnalyticsSetupBackend {
        internal const string SettingsPath = "Assets/RiseOn/Analytics/Resources/" + AnalyticsSettings.ResourceName + ".asset";
        public string Revision => RiseOn.Core.Editor.Revision.Current();
        public bool Playing => EditorApplication.isPlayingOrWillChangePlaymode;
        public string State => AuthoringState();
        internal static string AuthoringState() {
            var settings = AnalyticsSettingsProvider.Find();
            var path = settings ? AssetDatabase.GetAssetPath(settings) : SettingsPath;
            return Hash(Encoding.UTF8.GetBytes((settings ? AssetDatabase.AssetPathToGUID(path) + "\n" + path + "\n" + EditorJsonUtility.ToJson(settings) + "\n" + EditorUtility.IsDirty(settings) : "absent")
                + "\n" + EditorApplication.isPlayingOrWillChangePlaymode
                + "\n" + string.Join("\n", new[] { path, AnalyticsEventsFile.FilePath, AnalyticsEventsFile.AppliedPath }.Select(output => output + ":" + FileHash(output) + ":" + FileHash(output + ".meta")))
                + "\n" + string.Join("\n", AnalyticsEditor.services.Select(service => service.Id + ":" + service.Package + ":" + service.EventProblems?.Method + ":" + service.Issues?.Method))
                + "\n" + JsonUtility.ToJson(InspectCurrent())));
        }
        public List<FileChange> Preview(string id) {
            if (id == AnalyticsSetupAction.Validate)
                return new List<FileChange>();
            var settings = AnalyticsSettingsProvider.Find();
            if (id == AnalyticsSetupAction.Create) {
                if (settings)
                    return new List<FileChange>();
                RequireFree(SettingsPath);
                var created = new List<FileChange> { Change(SettingsPath) };
                AddMetadata(created, new[] { SettingsPath });
                return Sorted(created);
            }
            if (!settings)
                throw new InvalidOperationException("Create Analytics settings before applying the event catalog.");
            ValidateCatalog(settings);
            var catalogChanged = !AnalyticsEventsFile.IsCurrent(settings) || settings.Events.Any(entry => entry.Id <= 0);
            var snapshotChanged = !AnalyticsEventsFile.IsSnapshotCurrent(settings);
            var changes = new List<FileChange>();
            if (settings.Events.Any(entry => entry.Id <= 0) || EditorUtility.IsDirty(settings))
                changes.Add(Change(AssetDatabase.GetAssetPath(settings)));
            if (catalogChanged)
                changes.Add(Change(AnalyticsEventsFile.FilePath));
            // A current catalog with no local checkpoint needs no write, matching the UI writer.
            if (catalogChanged || snapshotChanged && File.Exists(AnalyticsEventsFile.AppliedPath))
                changes.Add(Change(AnalyticsEventsFile.AppliedPath));
            AddMetadata(changes, changes.Where(change => change.path.StartsWith("Assets/", StringComparison.Ordinal)).Select(change => change.path).ToArray());
            return Sorted(changes);
        }
        public void Apply(string id) {
            IssueService.RequireMutation();
            if (id == AnalyticsSetupAction.Create) {
                AnalyticsSettingsAssets.Create<AnalyticsSettings>("Analytics", AnalyticsSettings.ResourceName);
                return;
            }
            if (id != AnalyticsSetupAction.ApplyCatalog)
                throw new InvalidOperationException("A read-only Analytics action cannot write.");
            var settings = AnalyticsSettingsProvider.Find() ?? throw new InvalidOperationException("Create Analytics settings before applying the event catalog.");
            ValidateCatalog(settings);
            // The disk checkpoint participates in the plan; stale static UI caches are not authority.
            AnalyticsEventsFile.ReloadCheckpoint();
            AnalyticsEventsFile.Sync(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }
        public List<FileChange> Readback(List<FileChange> changes) {
            if (changes.Any(change => !File.Exists(change.path)))
                throw new IOException("An Analytics output was not written.");
            return changes.Select(change => new FileChange(change.path, change.beforeHash, FileHash(change.path), change.operation)).ToList();
        }
        public IssueSnapshot Inspect() => InspectCurrent();
        internal static IssueSnapshot InspectCurrent() {
            var result = new IssueSnapshot();
            result.providers.Add(new ProviderSnapshot("analytics", "RiseOn Analytics"));
            try {
                var source = AnalyticsSettingsProvider.Issues().ToArray();
                result.issues.AddRange(AnalyticsIssueProvider.CollectFrom(() => source, new IssueCollectContext(BuildTarget.NoTarget, "analytics", includeInfo: true)));
                if (source.Any(issue => issue.Blocking && issue.Identity == null))
                    result.issues.Add(new IssueDescriptor("analytics/service/setup-invalid", "analytics.service-setup-invalid", IssueSeverity.Error, true, "all", "An installed Analytics service has blocking local setup issues. Review its settings locally.", "analytics.services"));
                var settings = AnalyticsSettingsProvider.Find();
                if (settings && !AnalyticsEventsFile.IsCurrent(settings))
                    result.issues.Add(new IssueDescriptor("analytics/catalog/stale", "analytics.catalog-stale", IssueSeverity.Error, true, "all", "Analytics event declarations are stale. Preview and apply the event catalog explicitly.", "analytics.catalog"));
                if (!settings)
                    result.issues.Add(new IssueDescriptor("analytics/settings/missing", "analytics.settings-missing", IssueSeverity.Info, false, "all", "No Analytics settings asset exists. Runtime defaults apply.", "analytics.settings"));
                result.issues = result.issues.OrderBy(issue => issue.id, StringComparer.Ordinal).ToList();
            } catch (Exception) {
                result.issues.Clear();
                result.complete = false;
                result.unavailableProviders.Add("analytics");
                result.providerErrors.Add("Analytics validation could not complete. Inspect local settings.");
            }
            return result;
        }
        static void ValidateCatalog(AnalyticsSettings settings) {
            var path = AssetDatabase.GetAssetPath(settings);
            if (!path.StartsWith("Assets/", StringComparison.Ordinal) || SettingsAssetUtility.OutsideResources<AnalyticsSettings>(AnalyticsSettings.ResourceName) != null)
                throw new InvalidOperationException("Analytics settings must be a project-owned Resources asset.");
            if (!AnalyticsEventsFile.CanApply(settings))
                throw new InvalidOperationException("The Analytics event catalog is invalid.");
            if (AnalyticsEventsFile.HeadlessMutationProblem(settings) != null)
                throw new InvalidOperationException("Analytics event renames/removals require the production refactor workflow.");
        }
        static void RequireFree(string path) {
            if (File.Exists(path) || Directory.Exists(path) || File.Exists(path + ".meta") || AssetDatabase.LoadMainAssetAtPath(path) != null)
                throw new InvalidOperationException("Analytics settings output is occupied.");
        }
        static List<FileChange> Sorted(List<FileChange> changes) => changes.OrderBy(change => change.path, StringComparer.Ordinal).ToList();
        static FileChange Change(string path) => new(path, FileHash(path), "", File.Exists(path) ? "update" : "create");
        internal static string FileHash(string path) => File.Exists(path) ? Hash(File.ReadAllBytes(path)) : "";
        internal static string Hash(byte[] bytes) {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        static void AddMetadata(List<FileChange> changes, IEnumerable<string> outputs) {
            foreach (var output in outputs) {
                var path = output;
                while (path.StartsWith("Assets/", StringComparison.Ordinal)) {
                    if (!Path.GetFileName(path).StartsWith(".", StringComparison.Ordinal) && !File.Exists(path + ".meta") && !changes.Any(change => change.path == path + ".meta"))
                        changes.Add(Change(path + ".meta"));
                    path = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "";
                }
            }
        }
    }
}