using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AppsFlyerSDK;
using Cysharp.Threading.Tasks;
using RiseOn.Consent;
using UnityEngine;
using SDK = AppsFlyerSDK.AppsFlyer;

namespace RiseOn.Analytics.AppsFlyer {
    /// <summary>
    /// AppsFlyer, started after the consent flow: where EU rules apply the SDK reads the TCF data the consent form wrote, and on iOS the player has answered the tracking prompt by then, so the first session carries both.
    /// </summary>
    internal sealed class AppsFlyerSink : IAnalyticsSink {
        public const string SinkId = "appsflyer";

        public string Id => SinkId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() {
            AnalyticsSdk.Register(new AppsFlyerSink());
        }

        public IEnumerable<string> Check(string name, IReadOnlyList<AnalyticsParameter> parameters) {
            if (parameters == null) {
                yield return "The parameter list is null";
                yield break;
            }
            if (string.IsNullOrWhiteSpace(name)) yield return "The event name is null or empty";
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var parameter in parameters) {
                if (string.IsNullOrEmpty(parameter.Name)) yield return "A parameter name is null or empty";
                else if (!names.Add(parameter.Name)) yield return $"{parameter.Name} is given twice";
                if (parameter.Kind is AnalyticsValueKind.Text && parameter.Text == null) yield return $"{parameter.Name} has a null text value";
                if (!Enum.IsDefined(typeof(AnalyticsValueKind), parameter.Kind)) yield return $"{parameter.Name} has an unknown value kind";
            }
        }

        public async UniTask<AnalyticsStartResult> StartAsync() {
            var settings = AppsFlyerSettings.Load();
            var ios = Application.platform is RuntimePlatform.IPhonePlayer;
            if (settings.DisabledReason(ios) is { } reason) {
                Debug.Log($"Analytics AppsFlyer: disabled because {reason}.");
                return AnalyticsStartResult.Disabled;
            }

            var consent = ConsentFlow.State ?? throw new InvalidOperationException("ConsentSdk.Boot must complete before AppsFlyer.");

            // Attribution identifies the device for ad networks, which a game for children must not do.
            if (consent.ChildDirected) {
                Debug.LogWarning($"{nameof(AppsFlyerSink)}: the game is for children, AppsFlyer does not start");
                return AnalyticsStartResult.ChildDirected;
            }

            await SDK.init(settings.DevKey, ios ? settings.AppleAppId : null);
            if (!SDK.isRPCBridgeAvailable()) {
                throw new InvalidOperationException("AppsFlyer's native bridge is missing from the build.");
            }

            if (settings.DebugLog && Debug.isDebugBuild) await SDK.enableDebug(true);
            await SDK.enableTCFDataCollection(true);
            await SDK.start();
            return AnalyticsStartResult.Started;
        }

        public UniTask ApplyConsent(ConsentState consent) { return UniTask.CompletedTask; }

        public async UniTask Log(string name, IReadOnlyList<AnalyticsParameter> parameters) {
            await SDK.logEvent(name, parameters.ToDictionary(parameter => parameter.Name, parameter => parameter.ValueText));
        }

        public async UniTask LogAdRevenue(AdRevenue revenue) {
            var data       = new AFAdRevenueData(revenue.Network, Mediation(revenue.Mediation), revenue.Currency, revenue.Value);
            var additional = new Dictionary<string, string> { { AdRevenueScheme.AD_UNIT, revenue.UnitId }, { AdRevenueScheme.AD_TYPE, revenue.Format } };
            if (!string.IsNullOrEmpty(revenue.Placement)) additional[AdRevenueScheme.PLACEMENT] = revenue.Placement;
            await SDK.logAdRevenue(data, additional);

            static MediationNetwork Mediation(string id) {
                return id switch {
                    "admob"     => MediationNetwork.GoogleAdMob
                  , "max"       => MediationNetwork.ApplovinMax
                  , "levelplay" => MediationNetwork.IronSource
                  , _           => MediationNetwork.Custom
                };
            }
        }

        public async UniTask LogPurchase(PurchaseRevenue purchase) {
            await SDK.logEvent(AFInAppEvents.PURCHASE, new Dictionary<string, string> {
                { AFInAppEvents.REVENUE, purchase.Value.ToString(CultureInfo.InvariantCulture) }
              , { AFInAppEvents.CURRENCY, purchase.Currency }
              , { AFInAppEvents.QUANTITY, purchase.Quantity.ToString(CultureInfo.InvariantCulture) }
              , { AFInAppEvents.CONTENT_ID, purchase.ProductId }
              , { AFInAppEvents.ORDER_ID, purchase.TransactionId }
            });
        }

        public async UniTask SetUserId(string id) {
            await SDK.setCustomerUserId(id);
        }

        // AppsFlyer keeps no user properties.
        public UniTask SetUserProperty(string name, string value) { return UniTask.CompletedTask; }

    }
}