using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Analytics.Editor {
    /// <summary>What stops the events from compiling into <see cref="AnalyticsEvent"/> or from reaching a service, each with the name to edit.</summary>
    internal static class AnalyticsEventRules {
        // A member the generator can write, in ASCII, as every service's narrower rule is.
        private static readonly Regex member = new(@"^[A-Za-z_][A-Za-z0-9_]*\z");

        public static IEnumerable<SettingsIssue> Issues(AnalyticsSettings settings) {
            var events = settings.Events;
            for (var i = 0; i < events.Count; i++) {
                var name = events[i].Name ?? "";
                var path = Path(i);
                if (!member.IsMatch(name)) {
                    yield return Issue(settings, $"\"{name}\" is not an event name: a letter or underscore, then letters, digits or underscores.", path).WithIdentity("event.name", path, "An Analytics event name must start with a letter or underscore and contain only letters, digits or underscores.");
                    continue;
                }

                if (name == "value__") yield return Issue(settings, "C# keeps value__ for itself in every enum, so no event can be value__.", path).WithIdentity("event.reserved", path, "An Analytics event uses an enum-reserved name.");

                // Each installed service's own rules, as it would refuse the event at run time.
                for (var serviceIndex = 0; serviceIndex < AnalyticsEditor.services.Count; serviceIndex++) {
                    var service = AnalyticsEditor.services[serviceIndex];
                    if (service.EventProblems == null || !events[i].Sends(service.Id)) continue;
                    // Structural slots only: names and validator prose must not reach subjects, even as hashes.
                    // Count every returned problem so repeated text cannot merge distinct diagnostics.
                    var problemIndex = 0;
                    foreach (var problem in service.EventProblems(name)) {
                        var subject = path + "/service[" + serviceIndex + "]/problem[" + problemIndex++ + "]";
                        yield return Issue(settings, $"{service.Title}: {problem}.", path)
                            .WithIdentity("event.service", subject, "An Analytics event is rejected by an enabled service; review its event naming rules in Analytics settings.");
                    }
                }
            }

            // An event of the game's named as a service's standard event, sent to a service that also takes that standard event, counts twice.
            for (var i = 0; i < events.Count; i++) {
                var name = events[i].Name ?? "";
                foreach (var service in AnalyticsEditor.services) {
                    foreach (AnalyticsStandardEvent standard in Enum.GetValues(typeof(AnalyticsStandardEvent))) {
                        if (service.StandardEventName(standard) != name || !settings.Takes(service.Id, standard) || !events[i].Sends(service.Id)) continue;

                        yield return Issue(settings, $"{service.Title} gets {name} twice, as its {ObjectNames.NicifyVariableName(standard.ToString())} standard event and as this event: untick it in the Standard Events table to log {name} as the game's own event, or rename the event.", Path(i)).WithIdentity("event.standard-duplicate", SettingsIssueIdentity.HashSubject(service.Id + "\n" + Path(i) + "\n" + standard), "An Analytics event also reaches a service through a standard event; review event routing to avoid double counting.");
                    }
                }
            }

            foreach (var group in events.Select((entry, index) => (entry.Name, Index: index)).GroupBy(entry => entry.Name).Where(group => group.Count() > 1)) {
                yield return Issue(settings, $"The event {group.Key} is listed {group.Count()} times.", Path(group.Last().Index))
                    .WithIdentity("event.duplicate-name", Path(group.Last().Index), "An Analytics event name is listed more than once.");
            }

            // NewId never repeats an id of the list it adds to, so only two branches meet here. Each id may be saved in enum fields on its
            // branch, so only a person can tell which event keeps it.
            foreach (var group in events.Select((entry, index) => (entry.Id, entry.Name, Index: index)).Where(entry => entry.Id > 0).GroupBy(entry => entry.Id).Where(group => group.Count() > 1)) {
                yield return Issue(settings, $"Events {string.Join(", ", group.Select(entry => entry.Name))} share the id {group.Key}. Remove the one serialized enum fields do not mean and add it again for a new id.", Path(group.Last().Index))
                    .WithIdentity("event.duplicate-id", Path(group.Last().Index), "Analytics events share a serialized enum ID; review which event retains the ID before recreating the other.");
            }

            static string Path(int index) {
                return $"{nameof(AnalyticsSettings.events)}.Array.data[{index}].{nameof(AnalyticsEventEntry.name)}";
            }

            static SettingsIssue Issue(AnalyticsSettings settings, string message, string path) {
                return new(BuildTarget.NoTarget, true, message, fieldAsset: settings, fieldPath: path);
            }
        }
    }
}