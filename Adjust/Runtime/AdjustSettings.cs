using System.Text.RegularExpressions;
using AdjustSdk;
using Sirenix.OdinInspector;
using UnityEngine;

namespace RiseOn.Analytics.Adjust {
    internal sealed class AdjustSettings : ScriptableObject {
        internal const string ResourceName = "RiseOnAdjustSettings";
        internal enum EnvironmentMode { Automatic, Sandbox, Production }
        internal enum LogMode { Automatic, Verbose, Debug, Info, Warn, Error, Assert, Suppress }
        [SerializeField, LabelText("Android App Token"), Tooltip("Adjust > AppView > All apps > your Android app > App information. Blank disables Android.")]
        internal string androidAppToken;
        [SerializeField, LabelText("iOS App Token"), Tooltip("Adjust > AppView > All apps > your iOS app > App information. Blank disables iOS.")]
        internal string iosAppToken;
        [SerializeField, LabelText("Environment"), Tooltip("Automatic: Sandbox in the Editor and Development builds, Production in release builds.")]
        internal EnvironmentMode environment;
        [SerializeField, LabelText("SDK Log"), Tooltip("Automatic: Verbose in the Editor and Development builds, Suppress in release builds.")]
        internal LogMode logLevel;
        internal static string EventCodeProblem(string code) => Regex.IsMatch(code ?? "", @"^[A-Za-z0-9]{6}\z") ? null : "An Adjust event token must contain six letters or digits.";
        internal static string AppTokenProblem(string token) => Regex.IsMatch(token ?? "", @"^[A-Za-z0-9]{12}\z") ? null : "Adjust App Token must contain twelve letters or digits.";
        internal string AppToken(bool ios) => (ios ? iosAppToken : androidAppToken)?.Trim() ?? "";
        internal AdjustEnvironment Environment(bool debug) => environment switch {
            EnvironmentMode.Sandbox => AdjustEnvironment.Sandbox,
            EnvironmentMode.Production => AdjustEnvironment.Production,
            _ => debug ? AdjustEnvironment.Sandbox : AdjustEnvironment.Production
        };
        internal AdjustLogLevel LogLevel(bool debug) => logLevel is LogMode.Automatic ? debug ? AdjustLogLevel.Verbose : AdjustLogLevel.Suppress : (AdjustLogLevel)(int)logLevel;
        internal static AdjustSettings Load() {
            var settings = Resources.Load<AdjustSettings>(ResourceName);
            return settings ? settings : CreateInstance<AdjustSettings>();
        }
    }
}