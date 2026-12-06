using Sirenix.OdinInspector;
using UnityEngine;
using RiseOn.Bootstrapper;

namespace RiseOn.Analytics.AppsFlyer {
    /// <summary>
    /// AppsFlyer's keys for this game, edited in Project Settings > RiseOn > Analytics and kept in a Resources asset the build carries: the dev key is in every app that uses AppsFlyer, so it is no secret.
    /// </summary>
    internal sealed class AppsFlyerSettings : ScriptableObject {
        private static AppsFlyerSettings current;
        internal static AppsFlyerSettings Current => current ? current : current = Load();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { current = null; }

        [SerializeField, HideInInspector]
        internal BootStepSettings boot = CreateBoot();
        private static BootStepSettings CreateBoot() {
            var result = new BootStepSettings { Background = true };
            result.Stages.Add(new("Initialize", "Preparing analytics"));
            return result;
        }

        public const string ResourceName = "RiseOnAppsFlyerSettings";

        [SerializeField, Delayed, LabelText("Dev Key"), Tooltip("AppsFlyer > App settings > Dev key; blank disables AppsFlyer on Android and iOS.")]
        internal string devKey;

        [SerializeField, Delayed, LabelText("App Store ID"), Tooltip("The numbers of the App Store link, without \"id\"; blank disables AppsFlyer on iOS.")]
        internal string appleAppId;

        [SerializeField, LabelText("SDK Log"), Tooltip("AppsFlyer's own log, in Development Builds only.")]
        private bool debugLog;

        /// <summary>AppsFlyer > App settings > Dev key, the same for both platforms.</summary>
        public string DevKey => devKey?.Trim() ?? "";

        /// <summary>The App Store's numeric app id, without "id".</summary>
        public string AppleAppId => appleAppId?.Trim() ?? "";

        /// <summary>The SDK's own log, in Development Builds only.</summary>
        public bool DebugLog => debugLog;

        /// <summary>Null when enabled; otherwise the intentional opt-out reason for this target.</summary>
        public string DisabledReason(bool ios) {
            if (DevKey.Length == 0) return "Dev Key is empty";
            return ios && AppleAppId.Length == 0 ? "App Store ID is empty on iOS" : null;
        }

        public static AppsFlyerSettings Load() {
            var asset = Resources.Load<AppsFlyerSettings>(ResourceName);
            return asset ? asset : CreateInstance<AppsFlyerSettings>();
        }
    }
}