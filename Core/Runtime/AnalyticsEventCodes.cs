using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RiseOn.Analytics {
    [Serializable]
    internal sealed class AnalyticsPlatformEventCode {
        [SerializeField] internal string service;
        [SerializeField] internal string android = "";
        [SerializeField] internal string ios = "";
        internal string Get(bool apple) => (apple ? ios : android)?.Trim() ?? "";
    }

    [Serializable]
    internal sealed class AnalyticsStandardEventCode {
        [SerializeField] internal AnalyticsStandardEvent standardEvent;
        [SerializeField] internal List<AnalyticsPlatformEventCode> codes = new();
    }

    /// <summary>Dashboard event codes for services that identify events by a code instead of their name.</summary>
    public static class AnalyticsEventCodes {
        public static string ForEvent(string service, string name, bool ios) {
            return Get(AnalyticsSdk.Settings.Events.FirstOrDefault(entry => entry.Name == name)?.codes, service, ios);
        }

        public static string ForStandardEvent(string service, AnalyticsStandardEvent standardEvent, bool ios) {
            return Get(AnalyticsSdk.Settings.standardEventCodes.FirstOrDefault(entry => entry.standardEvent == standardEvent)?.codes, service, ios);
        }

        internal static string Get(List<AnalyticsPlatformEventCode> codes, string service, bool ios) {
            return codes?.FirstOrDefault(code => code.service == service)?.Get(ios) ?? "";
        }

        internal static void Set(List<AnalyticsPlatformEventCode> codes, string service, bool ios, string value) {
            var code = codes.FirstOrDefault(entry => entry.service == service);
            if (code == null) { code = new AnalyticsPlatformEventCode { service = service }; codes.Add(code); }
            if (ios) code.ios = value?.Trim() ?? "";
            else code.android = value?.Trim() ?? "";
        }
    }
}