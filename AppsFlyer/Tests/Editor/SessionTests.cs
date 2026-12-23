using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using AppsFlyerSDK;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using SDK = AppsFlyerSDK.AppsFlyer;

namespace RiseOn.Analytics.AppsFlyer.Tests {
    internal sealed class SessionTests {
        private static readonly PropertyInfo client = typeof(AppsFlyerRPCClient).GetProperty("instance", BindingFlags.Static | BindingFlags.NonPublic);

        private sealed class Native : IAppsFlyerRPCClient {
            public readonly List<string> Calls = new();
            public bool IsBridgeAvailable => true;
            public void ExecuteFire(string method, Dictionary<string, object> parameters = null) => Calls.Add(method);
            public object Execute(string method, Dictionary<string, object> parameters = null) { Calls.Add(method); return null; }
            public void InitBridge(string callbackObjectName) { }
        }

        [Test] public async Task EveryReadyReportStartsOneSession() {
            var previous = client.GetValue(null);
            var native = new Native();
            client.SetValue(null, native);
            SDK receiver = null;
            try {
                var start = typeof(AppsFlyerSink).GetMethod("StartSdk", BindingFlags.Static | BindingFlags.NonPublic);
                // A retried startup must not subscribe twice.
                await (UniTask)start.Invoke(null, new object[] { "key", null, false });
                await (UniTask)start.Invoke(null, new object[] { "key", null, false });
                receiver = (SDK)typeof(AppsFlyerSink).GetField("receiver", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                Assert.That(SDK.CallBackObjectName, Is.EqualTo(receiver.gameObject.name), "Native events must be routed to the receiver.");
                Assert.That(native.Calls.Last(), Is.EqualTo("registerSessionReadyListener"));
                Assert.That(native.Calls, Has.None.EqualTo("start"), "A session starts only after the SDK reports ready.");

                receiver.onRPCEvent("{\"event\":\"onSessionReady\"}");
                Assert.That(native.Calls.Count(call => call == "start"), Is.EqualTo(1), "Cold start");
                receiver.onRPCEvent("{\"event\":\"onSessionReady\"}");
                Assert.That(native.Calls.Count(call => call == "start"), Is.EqualTo(2), "Return to the app");
            } finally {
                client.SetValue(null, previous);
                if (receiver != null) UnityEngine.Object.DestroyImmediate(receiver.gameObject);
            }
        }
    }
}