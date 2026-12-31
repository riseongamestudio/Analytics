using System;
using System.Collections.Generic;
using System.Linq;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Analytics.Editor {
    /// <summary>A service's dashboard code validation and the standard events that need codes.</summary>
    public sealed class AnalyticsEventCodeRule {
        internal readonly Func<string, string> Problem;
        internal readonly AnalyticsStandardEvent[] Standards;
        public AnalyticsEventCodeRule(Func<string, string> problem, params AnalyticsStandardEvent[] standardEvents) {
            Problem = problem ?? throw new ArgumentNullException(nameof(problem));
            Standards = standardEvents ?? Array.Empty<AnalyticsStandardEvent>();
        }

        internal static IEnumerable<SettingsIssue> Issues(AnalyticsSettings settings) {
            foreach (var service in AnalyticsEditor.services.Where(service => service.EventCodes != null)) {
                foreach (var ios in new[] { false, true }) {
                    var platform = ios ? BuildTarget.iOS : BuildTarget.Android;
                    var enabled = service.Enabled?.Invoke(platform) ?? true;
                    var codes = new Dictionary<string, string>(StringComparer.Ordinal);
                    var entries = settings.Events.Select((entry, index) => (entry.codes, Path: $"events.Array.data[{index}].codes", Title: entry.Name, Enabled: entry.Sends(service.Id))).ToList();
                    foreach (var standard in service.EventCodes.Standards) {
                        var entry = settings.standardEventCodes.FirstOrDefault(entry => entry.standardEvent == standard);
                        var index = settings.standardEventCodes.FindIndex(entry => entry.standardEvent == standard);
                        entries.Add((entry?.codes, $"{nameof(AnalyticsSettings.standardEventCodes)}.Array.data[{index}].codes", standard.ToString(), settings.Takes(service.Id, standard)));
                    }
                    foreach (var entry in entries) {
                        var code = AnalyticsEventCodes.Get(entry.codes, service.Id, ios);
                        var subject = service.Id + "/" + platform + "/" + entry.Path;
                        var codeIndex = entry.codes?.FindIndex(code => code.service == service.Id) ?? -1;
                        var field = entry.Path + $".Array.data[{codeIndex}]." + (ios ? nameof(AnalyticsPlatformEventCode.ios) : nameof(AnalyticsPlatformEventCode.android));
                        if (code.Length == 0) {
                            continue;
                        }
                        if (service.EventCodes.Problem(code) is { } problem) yield return new SettingsIssue(platform, enabled, $"{service.Title}: {entry.Title}: {problem}", fieldAsset: settings, fieldPath: field)
                            .WithIdentity("event.code.invalid", SettingsIssueIdentity.HashSubject(subject), "An event code is malformed; edit its platform code in Analytics settings.");
                        if (codes.TryGetValue(code, out var first)) yield return new SettingsIssue(platform, enabled, $"{service.Title}: {entry.Title} and {first} use the same {platform} code.", fieldAsset: settings, fieldPath: field)
                            .WithIdentity("event.code.duplicate", SettingsIssueIdentity.HashSubject(subject), "Two events share a platform code; assign distinct dashboard event codes.");
                        else codes.Add(code, entry.Title);
                    }
                }
            }
        }
    }
}