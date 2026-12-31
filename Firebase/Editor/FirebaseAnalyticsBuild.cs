using System.IO;
using System.Linq;
using System.Xml.Linq;
using RiseOn.Bootstrap.Editor;
using RiseOn.Consent;
using RiseOn.Firebase;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif
#if UNITY_IOS
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
#endif

namespace RiseOn.Analytics.Firebase.Editor {
    internal sealed class FirebaseAnalyticsBuild : IPreprocessBuildWithReport
#if UNITY_ANDROID
        , IPostGenerateGradleAndroidProject
#endif
    {
        internal const string CollectionStatus = "Collection follows Consent and is off until the player answers";
        internal const string UnmanagedStatus = "Firebase Analytics boot or a prerequisite is disabled or absent. This adapter leaves native collection defaults unchanged; the SDK may collect before Consent. Enable Analytics Firebase and its prerequisites in Bootstrap, or manage collection yourself. If the project or another pack sets collection off, it stays off until your code enables it.";
        internal const string AndroidKey = "firebase_analytics_collection_enabled";
        internal const string IOSKey = "FIREBASE_ANALYTICS_COLLECTION_ENABLED";
        internal static bool ManagesCollection => BootSettingsNavigation.IsEnabled(AnalyticsFirebaseSdk.Boot)
            && BootSettingsNavigation.IsEnabled(AnalyticsSdk.Boot)
            && BootSettingsNavigation.IsEnabled(ConsentSdk.Boot)
            && BootSettingsNavigation.IsEnabled(FirebaseSdk.Boot);

        public int callbackOrder => int.MaxValue - 5;

        public void OnPreprocessBuild(BuildReport report) {
            if (report.summary.platform is not (BuildTarget.Android or BuildTarget.iOS)) return;
            if (!ManagesCollection) {
                Debug.LogWarning("Firebase Analytics: " + UnmanagedStatus);
                return;
            }
            Debug.Log("Firebase Analytics: native collection defaults off until Consent. Run AnalyticsFirebaseSdk.Boot through Bootstrap to apply the answer. A new install stays off if Boot is never started or its selected profile disables Analytics Firebase. Later launches retain the SDK's runtime choice; the build default does not revoke it.");
        }

#if UNITY_ANDROID
        public void OnPostGenerateGradleAndroidProject(string path) {
            if (!ManagesCollection) return;
            var manifestPath = Path.Combine(Directory.GetParent(path).FullName, "launcher/src/main/AndroidManifest.xml");
            var manifest = XDocument.Load(manifestPath);
            SetAndroidCollectionOff(manifest);
            manifest.Save(manifestPath);
        }
#endif

        internal static void SetAndroidCollectionOff(XDocument manifest) {
            XNamespace android = "http://schemas.android.com/apk/res/android";
            XNamespace tools = "http://schemas.android.com/tools";
            var application = manifest.Root?.Element("application") ?? throw new BuildFailedException("Firebase Analytics: Android launcher manifest has no application element.");
            var entries = application.Elements("meta-data").Where(node => (string)node.Attribute(android + "name") == AndroidKey).ToArray();
            var entry = entries.FirstOrDefault();
            foreach (var duplicate in entries.Skip(1)) duplicate.Remove();
            if (entry == null) {
                entry = new XElement("meta-data", new XAttribute(android + "name", AndroidKey));
                application.Add(entry);
            }
            manifest.Root.SetAttributeValue(XNamespace.Xmlns + "tools", tools.NamespaceName);
            entry.Attribute(android + "resource")?.Remove();
            entry.Attribute(tools + "node")?.Remove();
            entry.SetAttributeValue(android + "value", "false");
            var replacements = ((string)entry.Attribute(tools + "replace") ?? "").Split(',').Select(value => value.Trim()).Where(value => value.Length > 0).ToList();
            if (!replacements.Contains("android:value")) replacements.Add("android:value");
            entry.SetAttributeValue(tools + "replace", string.Join(",", replacements));
        }

#if UNITY_IOS
        [PostProcessBuild(int.MaxValue - 5)]
        internal static void OnIOSBuild(BuildTarget target, string path) {
            if (target is not BuildTarget.iOS || !ManagesCollection) return;
            var plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetBoolean(IOSKey, false);
            plist.WriteToFile(plistPath);
        }
#endif
    }
}