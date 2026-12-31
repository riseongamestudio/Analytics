using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using RiseOn.Analytics.Firebase.Editor;
using UnityEditor.Build;

namespace RiseOn.Analytics.Firebase.Tests {
    internal sealed class CollectionBuildTests {
        [TestCase("")]
        [TestCase("<meta-data android:name='firebase_analytics_collection_enabled' android:value='true' />")]
        [TestCase("<meta-data android:name='firebase_analytics_collection_enabled' android:value='false' /><meta-data android:name='firebase_analytics_collection_enabled' android:value='true' />")]
        public void AndroidDefaultIsOffWithoutChangingOtherMetadata(string metadata) {
            XNamespace android = "http://schemas.android.com/apk/res/android";
            XNamespace tools = "http://schemas.android.com/tools";
            var document = XDocument.Parse("<manifest xmlns:android='" + android + "'><application><meta-data android:name='other' android:value='true' />" + metadata + "</application></manifest>");
            FirebaseAnalyticsBuild.SetAndroidCollectionOff(document);
            var entries = document.Root.Element("application").Elements("meta-data").ToArray();
            Assert.That(entries.Single(node => (string)node.Attribute(android + "name") == FirebaseAnalyticsBuild.AndroidKey).Attribute(android + "value").Value, Is.EqualTo("false"));
            Assert.That(entries.Single(node => (string)node.Attribute(android + "name") == "other").Attribute(android + "value").Value, Is.EqualTo("true"));
            Assert.That(entries.Single(node => (string)node.Attribute(android + "name") == FirebaseAnalyticsBuild.AndroidKey).Attribute(tools + "replace").Value, Does.Contain("android:value"));
            var once = document.ToString();
            FirebaseAnalyticsBuild.SetAndroidCollectionOff(document);
            Assert.That(document.ToString(), Is.EqualTo(once));
        }

        [Test]
        public void AndroidMissingApplicationFailsExplicitly() {
            Assert.Throws<BuildFailedException>(() => FirebaseAnalyticsBuild.SetAndroidCollectionOff(XDocument.Parse("<manifest />")));
        }

        [Test]
        public void AndroidResourceOverrideBecomesBooleanAndKeepsOtherMergeRules() {
            XNamespace android = "http://schemas.android.com/apk/res/android";
            XNamespace tools = "http://schemas.android.com/tools";
            var document = XDocument.Parse("<manifest xmlns:android='" + android + "' xmlns:tools='" + tools + "'><application><meta-data android:name='firebase_analytics_collection_enabled' android:resource='@bool/collect' tools:node='remove' tools:replace='android:label' /></application></manifest>");
            FirebaseAnalyticsBuild.SetAndroidCollectionOff(document);
            var entry = document.Root.Element("application").Element("meta-data");
            Assert.That(entry.Attribute(android + "resource"), Is.Null);
            Assert.That(entry.Attribute(tools + "node"), Is.Null);
            Assert.That(entry.Attribute(tools + "replace").Value, Is.EqualTo("android:label,android:value"));
        }
    }
}