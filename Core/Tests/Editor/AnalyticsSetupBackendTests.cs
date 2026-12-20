using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RiseOn.Analytics.Editor;
using RiseOn.Core.Editor;
using RiseOn.Core.TestSupport;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Analytics.Tests {
    [Category("UnityRequired")]
    public sealed class AnalyticsSetupBackendTests {
        sealed class CheckpointGuard : IDisposable {
            readonly string path; readonly byte[] bytes;
            internal CheckpointGuard(string path) {
                this.path = path;
                bytes = File.Exists(path) ? File.ReadAllBytes(path) : null;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
            }
            public void Dispose() {
                if (bytes == null)
                    File.Delete(path);
                else
                    File.WriteAllBytes(path, bytes);
            }
        }
        [TestCase("rename")]
        [TestCase("remove")]
        [TestCase("malformed")]
        public void ExistingGeneratedMembersFailClosedBeforeInteractiveAnalysis(string edit) {
            var settings = ScriptableObject.CreateInstance<AnalyticsSettings>();
            using var file = new FileGuard(AnalyticsEventsFile.FilePath);
            try {
                File.WriteAllText(AnalyticsEventsFile.FilePath, edit == "malformed" ? "not a catalog" : "1206\tprobe\tdescription\n");
                if (edit != "remove")
                    settings.events.Add(new AnalyticsEventEntry { id = 1206, name = edit == "rename" ? "changed" : "probe" });
                Assert.That(AnalyticsEventsFile.HeadlessMutationProblem(settings), Is.Not.Null);
                Assert.That(File.ReadAllText(AnalyticsEventsFile.FilePath), Does.Contain(edit == "malformed" ? "not a catalog" : "probe"));
            } finally { UnityEngine.Object.DestroyImmediate(settings); }
        }
        [TestCase(false)]
        [TestCase(true)]
        public void DeletedOrTruncatedGeneratedFileStillUsesTheAppliedSnapshotToRejectRemoval(bool truncated) {
            var settings = ScriptableObject.CreateInstance<AnalyticsSettings>();
            using var file = new FileGuard(AnalyticsEventsFile.FilePath);
            using var checkpoint = new CheckpointGuard(AnalyticsEventsFile.AppliedPath);
            try {
                if (truncated)
                    File.WriteAllText(AnalyticsEventsFile.FilePath, "");
                else
                    File.Delete(AnalyticsEventsFile.FilePath);
                File.WriteAllText(AnalyticsEventsFile.AppliedPath, "{\"file\":\"1206\\tprobe\\tdescription\\n\",\"events\":[]}");
                Assert.That(AnalyticsEventsFile.HeadlessMutationProblem(settings), Is.Not.Null);
            } finally { UnityEngine.Object.DestroyImmediate(settings); }
        }
        [Test]
        public void ProductionReadbackReturnsDiskHashAndRefusesMissingOutput() {
            const string path = "Library/RiseOn/AnalyticsReadbackTest.txt";
            using var guard = new CheckpointGuard(path);
            var backend = new AnalyticsSetupBackend();
            var changes = new List<FileChange> { new(path, "prior", "", "create") };
            File.WriteAllText(path, "production-readback");
            var result = backend.Readback(changes).Single();
            Assert.That(result.afterHash, Is.EqualTo(AnalyticsSetupBackend.FileHash(path)));
            Assert.That(result.afterHash, Is.Not.Empty);
            Assert.That(result.beforeHash, Is.EqualTo("prior"));
            Assert.That(changes[0].afterHash, Is.Empty);
            File.Delete(path);
            Assert.Throws<IOException>(() => backend.Readback(changes));
        }
        [Test]
        public void ProductionWriterKeepsIdsAndReadbackMatchesGeneratedCatalog() {
            const string settingsPath = "Assets/AnalyticsHeadlessWriterProbe.asset";
            using var file = new FileGuard(AnalyticsEventsFile.FilePath, settingsPath);
            using var checkpoint = new CheckpointGuard(AnalyticsEventsFile.AppliedPath);
            Assert.That(File.Exists(settingsPath), Is.False, "Keep existing consumer assets untouched.");
            var settings = ScriptableObject.CreateInstance<AnalyticsSettings>();
            AssetDatabase.CreateAsset(settings, settingsPath);
            var held = AnalyticsEditor.services.ToArray();
            try {
                AnalyticsEditor.services.Clear();
                settings.events.Add(new AnalyticsEventEntry { id = 1206, name = "headless_probe", description = "safe description" });
                File.Delete(AnalyticsEventsFile.FilePath);
                File.Delete(AnalyticsEventsFile.AppliedPath);
                AnalyticsEventsFile.ReloadCheckpoint();
                Assert.That(AnalyticsEventsFile.HeadlessMutationProblem(settings), Is.Null);
                AnalyticsEventsFile.Sync(settings);
                Assert.That(settings.events.Single().id, Is.EqualTo(1206));
                Assert.That(File.ReadAllText(AnalyticsEventsFile.FilePath), Is.EqualTo("1206\theadless_probe\tsafe description\n"));
                Assert.That(AnalyticsEventsFile.IsSnapshotCurrent(settings), Is.True);
                var readback = new AnalyticsSetupBackend().Readback(new List<FileChange> { new(AnalyticsEventsFile.FilePath, "", "", "create"), new(AnalyticsEventsFile.AppliedPath, "", "", "create") });
                Assert.That(readback.All(change => change.afterHash == AnalyticsSetupBackend.FileHash(change.path) && change.afterHash.Length == 64), Is.True);
            } finally { AnalyticsEventsFile.ReloadCheckpoint(); AnalyticsEditor.services.Clear(); AnalyticsEditor.services.AddRange(held); AssetDatabase.DeleteAsset(settingsPath); }
        }
        [Test]
        public void RoutingOnlyCheckpointDoesNotRewriteCurrentGeneratedInput() {
            const string settingsPath = "Assets/AnalyticsHeadlessRoutingProbe.asset";
            using var file = new FileGuard(AnalyticsEventsFile.FilePath, settingsPath);
            using var checkpoint = new CheckpointGuard(AnalyticsEventsFile.AppliedPath);
            Assert.That(File.Exists(settingsPath), Is.False, "Keep existing consumer assets untouched.");
            var settings = ScriptableObject.CreateInstance<AnalyticsSettings>();
            AssetDatabase.CreateAsset(settings, settingsPath);
            var held = AnalyticsEditor.services.ToArray();
            try {
                AnalyticsEditor.services.Clear();
                settings.events.Add(new AnalyticsEventEntry { id = 1206, name = "routing_probe" });
                File.WriteAllText(AnalyticsEventsFile.FilePath, "1206\trouting_probe\t\n");
                AnalyticsEventsFile.ReloadCheckpoint();
                AnalyticsEventsFile.Remember(settings);
                var stamp = new DateTime(2020, 1, 2, 3, 4, 6, DateTimeKind.Utc);
                File.SetLastWriteTimeUtc(AnalyticsEventsFile.FilePath, stamp);
                settings.events[0].SetSends("private_adapter", false);
                Assert.That(AnalyticsEventsFile.IsSnapshotCurrent(settings), Is.False);
                AnalyticsEventsFile.Sync(settings);
                Assert.That(File.GetLastWriteTimeUtc(AnalyticsEventsFile.FilePath), Is.EqualTo(stamp));
                Assert.That(AnalyticsEventsFile.IsSnapshotCurrent(settings), Is.True);
            } finally { AnalyticsEventsFile.ReloadCheckpoint(); AnalyticsEditor.services.Clear(); AnalyticsEditor.services.AddRange(held); AssetDatabase.DeleteAsset(settingsPath); }
        }

        [Test]
        public void ProductionMutationBackendRequiresCoreTransaction() {
            Assert.Throws<InvalidOperationException>(() => new AnalyticsSetupBackend().Apply(AnalyticsSetupAction.Create));
        }
    }
}