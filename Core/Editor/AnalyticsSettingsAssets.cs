using System.IO;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Analytics.Editor {
    internal static class AnalyticsSettingsAssets {
        internal static T Create<T>(string pack, string name) where T : ScriptableObject {
            var found = SettingsAssetUtility.Find<T>(name);
            if (found) return found;
            var path = $"Assets/RiseOn/{pack}/Resources/{name}.asset";
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            AssetDatabase.Refresh();
            var settings = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(settings, path);
            AssetDatabase.SaveAssets();
            return settings;
        }

        internal static void Move<T>(string pack, string name) where T : ScriptableObject {
            var from = SettingsAssetUtility.FindPath<T>(name);
            if (from == null) return;
            var path = $"Assets/RiseOn/{pack}/Resources/{name}.asset";
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            AssetDatabase.Refresh();
            var error = AssetDatabase.MoveAsset(from, path);
            if (!string.IsNullOrEmpty(error)) Debug.LogError(error);
        }
    }
}