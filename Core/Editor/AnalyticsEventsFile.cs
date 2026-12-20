using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using RiseOn.Core.Editor;
using Sirenix.OdinInspector.Editor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Analytics.Editor {
    /// <summary>
    /// The events as the pack's source generator reads them, one "id, name, description" line each, split by tabs; it compiles them into RiseOn.Analytics as <see cref="AnalyticsEvent"/>.<br/>
    /// Written only when Apply is pressed or chosen as the settings page closes; imports leave authoring pending.<br/>
    /// Caller renames require a separate preview and explicit Refactor action.
    /// </summary>
    internal sealed class AnalyticsEventsFile : AssetPostprocessor {
        // Unity hands a project's *.{generator assembly}.additionalfile to that generator.
        internal const string FilePath = "Assets/RiseOn/Analytics/Generated/Events.RiseOnAnalyticsGenerator.additionalfile";

        /// <summary>While the settings page draws: it saves the asset on every edit, and writes the file only when Apply is pressed or chosen as it closes.</summary>
        internal static bool held;

        // The events as they were the last time the page saw them match the file, for Revert. In Library, as only this machine kept them.
        internal const string AppliedPath = "Library/RiseOn/AnalyticsEventsApplied.json";

        private static string  appliedJson;
        private static Applied applied;

        [Serializable]
        private sealed class Applied {
            public string                    file;
            public List<AnalyticsEventEntry> events;
        }

        /// <summary>The file says what the events say.</summary>
        internal static bool IsCurrent(AnalyticsSettings settings) => FileText() == Text(settings);

        /// <summary>Authoring differs from the applied snapshot or cannot be generated, including invalid edits.</summary>
        internal static bool IsPending(AnalyticsSettings settings) => !IsCurrent(settings) || !CanApply(settings) || RevertProblem() == null && Snapshot(settings) != LoadAppliedJson();

        internal static bool CanApply(AnalyticsSettings settings) => !AnalyticsEventRules.Issues(settings).Any();

        internal static bool IsSnapshotCurrent(AnalyticsSettings settings) => File.Exists(AppliedPath) && Snapshot(settings) == File.ReadAllText(AppliedPath);
        internal static void ReloadCheckpoint() { appliedJson = null; applied = null; }
        internal static string HeadlessMutationProblem(AnalyticsSettings settings) {
            var baseline = FileText();
            if (string.IsNullOrWhiteSpace(baseline) && File.Exists(AppliedPath)) {
                try { baseline = JsonUtility.FromJson<Applied>(File.ReadAllText(AppliedPath))?.file ?? throw new InvalidOperationException("The Analytics applied snapshot is malformed."); }
                catch (ArgumentException) { throw new InvalidOperationException("The Analytics applied snapshot is malformed."); }
            }
            var written = new Dictionary<int, string>();
            foreach (var line in baseline.Split('\n')) {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var parts = line.TrimEnd('\r').Split('\t');
                if (parts.Length != 3 || !int.TryParse(parts[0], out var id) || id <= 0 || !written.TryAdd(id, parts[1])) return "The Analytics generated catalog is malformed.";
            }
            var current = settings.Events.Where(entry => entry.Id > 0).ToDictionary(entry => entry.Id, entry => entry.Name);
            return written.Any(pair => !current.TryGetValue(pair.Key, out var name) || name != pair.Value)
                ? "Analytics event renames and removals require the production refactor workflow." : null;
        }

        /// <summary>The events whose name changed since the file was written, by id, as code names them.</summary>
        internal static List<(string From, string To)> Renames(AnalyticsSettings settings) {
            var written = new Dictionary<int, string>();
            foreach (var line in FileText().Split('\n')) {
                var parts = line.Split('\t');
                if (parts.Length == 3 && int.TryParse(parts[0], out var id)) written[id] = parts[1];
            }

            return settings.Events.Where(entry => written.TryGetValue(entry.Id, out var name) && name != entry.Name).Select(entry => (written[entry.Id], entry.Name)).ToList();
        }

        /// <summary>
        /// Writes the file when its text would change and the events have no problem, Unity recompiles after. Caller scripts stay unchanged.
        /// </summary>
        internal static void Sync(AnalyticsSettings settings) {
            if (!CanApply(settings)) return;
            Number(settings);
            if (!IsPending(settings)) return;

            var contents = Text(settings);
            var catalogChanged = FileText() != contents;
            if (catalogChanged) {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.WriteAllText(FilePath, contents, new UTF8Encoding(false));
            }
            Remember(settings);
            // Routing/checkpoint-only edits do not rewrite source or request a refresh.
            if (catalogChanged) AssetDatabase.Refresh();

            /// <summary>Gives an id to the events a hand edit left without one; the page gives the ones its + button adds.</summary>
            static void Number(AnalyticsSettings settings) {
                var asset  = new SerializedObject(settings);
                var events = asset.FindProperty(nameof(AnalyticsSettings.events));
                for (var i = 0; i < events.arraySize; ++i) {
                    var id = events.GetArrayElementAtIndex(i).FindPropertyRelative(nameof(AnalyticsEventEntry.id));
                    if (id.intValue > 0) continue;

                    id.intValue = NewId(settings);
                    asset.ApplyModifiedPropertiesWithoutUndo();
                }

                AssetDatabase.SaveAssetIfDirty(settings);
            }
        }

        /// <summary>Lists source and serialized enum usages before a destructive edit; cancel leaves the asset untouched.</summary>
        internal static bool ConfirmRemoval(IEnumerable<AnalyticsEventEntry> parameters) {
            var removing = parameters.Where(parameter => parameter != null).ToArray();
            if (removing.Length == 0) return true;
            var usages = FindUsages(removing);
            if (usages.Count == 0) return true;
            return EditorUtility.DisplayDialog("Remove analytics events", $"Remove {string.Join(", ", removing.Select(parameter => parameter.Name))}? References must be updated manually.\n\n{string.Join("\n", usages)}", "Remove", "Cancel");

            static SortedSet<string> FindUsages(AnalyticsEventEntry[] removing) {
                var usages = new SortedSet<string>(StringComparer.Ordinal);
                var names = removing.Select(parameter => (From: Enum.GetName(typeof(AnalyticsEvent), parameter.Id), To: "__RiseOnRemoved_" + parameter.Id)).Where(rename => rename.From != null).ToArray();
                foreach (var path in CodeRename.Preview(typeof(AnalyticsEvent), names).Paths) usages.Add(path);
                var ids = new HashSet<int>(removing.Select(parameter => parameter.Id));
                var loaded = new HashSet<UnityEngine.SceneManagement.Scene>();
                for (var i = 0; i < SceneManager.sceneCount; ++i) {
                    var scene = SceneManager.GetSceneAt(i);
                    if (!scene.isLoaded) continue;
                    loaded.Add(scene);
                    InspectScene(scene, scene.path, ids, usages);
                }
                var stage = PrefabStageUtility.GetCurrentPrefabStage();
                if (stage != null && loaded.Add(stage.scene)) InspectScene(stage.scene, stage.assetPath, ids, usages);
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab t:ScriptableObject t:Scene", new[] { "Assets" })) {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)) {
                        var scene = EditorSceneManager.OpenPreviewScene(path);
                        try {
                            InspectScene(scene, path, ids, usages);
                        } finally {
                            EditorSceneManager.ClosePreviewScene(scene);
                        }
                    } else {
                        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path)) Inspect(asset, path, ids, usages);
                    }
                }
                return usages;

                static void InspectScene(Scene scene, string path, HashSet<int> ids, ISet<string> usages) {
                    if (string.IsNullOrEmpty(path)) path = $"Unsaved scene {scene.name} ({scene.handle})";
                    foreach (var root in scene.GetRootGameObjects()) Inspect(root, path, ids, usages);
                }

                static void Inspect(UnityEngine.Object asset, string path, HashSet<int> ids, ISet<string> usages) {
                    if (!asset) return;
                    if (asset is GameObject gameObject) {
                        foreach (var component in gameObject.GetComponentsInChildren<Component>(true)) Inspect(component, path, ids, usages);
                        return;
                    }
                    using var serialized = new SerializedObject(asset);
                    using var tree = PropertyTree.Create(asset);
                    var property = serialized.GetIterator();
                    while (property.Next(true)) {
                        if (property.propertyType is SerializedPropertyType.Enum && tree.GetPropertyAtUnityPath(property.propertyPath)?.ValueEntry?.TypeOfValue == typeof(AnalyticsEvent) && ids.Contains(property.intValue)) usages.Add($"{path}: {asset.name}.{property.propertyPath}");
                    }
                }
            }
        }

        /// <summary>Keeps the events while the file matches them, so <see cref="Revert"/> can come back to them; the page calls it as it draws.</summary>
        internal static void Remember(AnalyticsSettings settings) {
            var json = Snapshot(settings);
            if (json == LoadAppliedJson()) return;

            Directory.CreateDirectory(Path.GetDirectoryName(AppliedPath)!);
            File.WriteAllText(AppliedPath, json, new UTF8Encoding(false));
            appliedJson = json;
            applied     = null;
        }

        /// <summary>Why <see cref="Revert"/> cannot run, as a button's tooltip; null when it can.</summary>
        internal static string RevertProblem() {
            var last = LoadApplied();
            if (last == null) return "Revert is off.\nThis machine kept no events from the last time they matched the events file.";
            if (last.file != FileText()) return "Revert is off.\nThe events file changed elsewhere (a pull, a merge) after this machine last wrote it.";
            return null;

            static Applied LoadApplied() {
                var json = LoadAppliedJson();
                if (json.Length == 0) return null;

                try {
                    applied ??= JsonUtility.FromJson<Applied>(json);
                } catch (ArgumentException) {
                    // A file cut short reads as none.
                    return null;
                }

                return applied;
            }
        }

        /// <summary>Takes the events back to when the file last matched them, with undo; check <see cref="RevertProblem"/> first.</summary>
        internal static void Revert(AnalyticsSettings settings) {
            var last = JsonUtility.FromJson<Applied>(LoadAppliedJson());
            Undo.RecordObject(settings, "Revert Analytics Events");
            settings.Events.Clear();
            settings.Events.AddRange(last.events);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        private static string Snapshot(AnalyticsSettings settings) {
            return JsonUtility.ToJson(new Applied { file = Text(settings), events = settings.Events });
        }

        private static string FileText() {
            return File.Exists(FilePath) ? File.ReadAllText(FilePath) : "";
        }

        private static string LoadAppliedJson() {
            appliedJson ??= File.Exists(AppliedPath) ? File.ReadAllText(AppliedPath) : "";
            return appliedJson;
        }

        /// <summary>
        /// A random positive id no event of <paramref name="settings"/> has.<br/>
        /// Random, as Localization's DistributedUIDGenerator keeps key ids apart across machines, so events that two branches add do not meet on one id; 31 bits, as Unity serializes enums of 32 bits or smaller.
        /// </summary>
        internal static int NewId(AnalyticsSettings settings) {
            while (true) {
                var id = BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0) & int.MaxValue;
                if (id > 0 && settings.Events.All(entry => entry.Id != id)) return id;
            }
        }

        private static string Text(AnalyticsSettings settings) {
            var text = new StringBuilder();
            foreach (var entry in settings.Events.OrderBy(entry => entry.Id)) {
                var description = new string((entry.Description ?? "").Select(c => char.IsControl(c) ? ' ' : c).ToArray()).Trim();
                text.Append($"{entry.Id}\t{entry.Name}\t{description}\n");
            }

            return text.ToString();
        }

        // A pull or a merge changed the settings, or someone deleted the file.
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom) {
            if (held) return;
            if (!imported.Any(path => Path.GetFileNameWithoutExtension(path) is AnalyticsSettings.ResourceName) && !deleted.Contains(FilePath)) return;

            var settings = SettingsAssetUtility.Find<AnalyticsSettings>(AnalyticsSettings.ResourceName);
            if (settings && IsPending(settings)) Debug.LogWarning("Analytics: event changes are pending. Open Project Settings > RiseOn > Analytics to preview refactoring or Apply; importing never changes scripts or assigns numbers.");
        }
    }
}