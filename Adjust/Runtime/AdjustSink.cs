using System;
using System.Collections.Generic;
using System.Globalization;
using AdjustSdk;
using Cysharp.Threading.Tasks;
using RiseOn.Consent;
using UnityEngine;
using SDK = AdjustSdk.Adjust;

namespace RiseOn.Analytics.Adjust {
    internal sealed class AdjustSink : IAnalyticsSink {
        public const string SinkId = "adjust";
        public string Id => SinkId;
        private bool started;
        private bool measurementAllowed;
        private static bool IOS => Application.platform is RuntimePlatform.IPhonePlayer;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() { AnalyticsSdk.Register(new AdjustSink()); }

        public IEnumerable<string> Check(string name, IReadOnlyList<AnalyticsParameter> parameters) {
            if (string.IsNullOrWhiteSpace(name)) yield return "The event name is empty";
            if (parameters == null) { yield return "The parameter list is null"; yield break; }
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var parameter in parameters) {
                if (string.IsNullOrEmpty(parameter.Name)) yield return "A parameter name is empty";
                else if (!names.Add(parameter.Name)) yield return parameter.Name + " is given twice";
                if (!Enum.IsDefined(typeof(AnalyticsValueKind), parameter.Kind)) yield return "An unknown parameter value kind";
                if (parameter.Kind is AnalyticsValueKind.Text && parameter.Text == null) yield return "A text parameter is null";
            }
        }

        public UniTask<AnalyticsStartResult> StartAsync() {
            var settings = AdjustSettings.Load();
            var state = ConsentSdk.State;
            if (StartPolicy(settings, IOS, state) is { } skipped) return UniTask.FromResult(skipped);
            var consent = state.Value;
            ApplyPrivacy(consent);
            SDK.InitSdk(Configuration(settings, IOS, Application.isEditor || Debug.isDebugBuild, consent.ChildDirected));
            started = true;
            return UniTask.FromResult(AnalyticsStartResult.Started);
        }

        internal static AnalyticsStartResult? StartPolicy(AdjustSettings settings, bool ios, ConsentState? consent) {
            if (settings.AppToken(ios).Length == 0) return AnalyticsStartResult.Disabled;
            if (AdjustSettings.AppTokenProblem(settings.AppToken(ios)) is { } problem) throw new InvalidOperationException(problem);
            if (consent == null) throw new InvalidOperationException("ConsentSdk.Boot must complete before Adjust.");
            return consent.Value.ChildDirected ? AnalyticsStartResult.ChildDirected : null;
        }

        internal static AdjustConfig Configuration(AdjustSettings settings, bool ios, bool debug, bool childDirected) {
            return new AdjustConfig(settings.AppToken(ios), settings.Environment(debug), true) {
                LogLevel = settings.LogLevel(debug),
                IsCoppaComplianceEnabled = childDirected,
                IsPlayStoreKidsComplianceEnabled = childDirected && !ios,
                IsAppTrackingTransparencyUsageEnabled = false,
                IsDeferredDeeplinkOpeningEnabled = false
            };
        }

        internal static bool MeasurementAllowed(ConsentState consent) => !consent.ChildDirected && (!consent.GdprApplies || consent.HasUserConsent);
        internal static AdjustThirdPartySharing Sharing(ConsentState consent) {
            var allowed = !consent.GdprApplies && MeasurementAllowed(consent) && !consent.DoNotSell && consent.TrackingAuthorized;
            var sharing = new AdjustThirdPartySharing(allowed);
            sharing.AddGranularOption("google_dma", "eea", consent.GdprApplies ? "1" : "0");
            sharing.AddGranularOption("google_dma", "ad_user_data", allowed ? "1" : "0");
            sharing.AddGranularOption("google_dma", "ad_personalization", allowed ? "1" : "0");
            return sharing;
        }

        private void ApplyPrivacy(ConsentState consent) {
            measurementAllowed = MeasurementAllowed(consent);
            SDK.TrackThirdPartySharing(Sharing(consent));
            SDK.TrackMeasurementConsent(measurementAllowed);
        }

        public UniTask ApplyConsent(ConsentState consent) {
            ApplyPrivacy(consent);
            return UniTask.CompletedTask;
        }

        public UniTask Log(string name, IReadOnlyList<AnalyticsParameter> parameters) {
            var code = AnalyticsEventCodes.ForEvent(Id, name, IOS);
            if (!started || !measurementAllowed || code.Length == 0) return UniTask.CompletedTask;
            if (AdjustSettings.EventCodeProblem(code) is { } problem) throw new ArgumentException(problem, nameof(name));
            var data = new AdjustEvent(code);
            foreach (var parameter in parameters) data.AddCallbackParameter(parameter.Name, parameter.ValueText);
            SDK.TrackEvent(data);
            return UniTask.CompletedTask;
        }

        internal static AdjustAdRevenue AdData(AdRevenue revenue) {
            var source = revenue.Mediation switch { "admob" => "admob_sdk", "max" => "applovin_max_sdk", "levelplay" => "ironsource_sdk", _ => throw new ArgumentException("Unknown ad revenue mediation: " + revenue.Mediation) };
            var data = new AdjustAdRevenue(source) { AdRevenueNetwork = revenue.Network, AdRevenueUnit = revenue.UnitId, AdRevenuePlacement = revenue.Placement };
            data.SetRevenue(revenue.Value, revenue.Currency);
            if (!string.IsNullOrEmpty(revenue.Format)) data.AddCallbackParameter("ad_format", revenue.Format);
            return data;
        }

        public UniTask LogAdRevenue(AdRevenue revenue) {
            if (started && measurementAllowed) SDK.TrackAdRevenue(AdData(revenue));
            return UniTask.CompletedTask;
        }

        internal static AdjustEvent PurchaseData(string code, PurchaseRevenue purchase) {
            if (AdjustSettings.EventCodeProblem(code) is { } problem) throw new ArgumentException(problem, nameof(code));
            if (string.IsNullOrWhiteSpace(purchase.TransactionId)) throw new ArgumentException("Adjust purchase reporting needs the store order or transaction ID for deduplication.", nameof(purchase));
            var data = new AdjustEvent(code) { DeduplicationId = purchase.TransactionId, ProductId = purchase.ProductId };
            data.SetRevenue((double)purchase.Value, purchase.Currency);
            data.AddCallbackParameter("quantity", purchase.Quantity.ToString(CultureInfo.InvariantCulture));
            return data;
        }

        public UniTask LogPurchase(PurchaseRevenue purchase) {
            var code = AnalyticsEventCodes.ForStandardEvent(Id, AnalyticsStandardEvent.Purchase, IOS);
            if (started && measurementAllowed && code.Length > 0) SDK.TrackEvent(PurchaseData(code, purchase));
            return UniTask.CompletedTask;
        }

        public UniTask SetUserId(string id) {
            if (started && (measurementAllowed || string.IsNullOrEmpty(id))) {
                if (string.IsNullOrEmpty(id)) SDK.RemoveExternalUserId();
                else SDK.SetExternalUserId(id);
            }
            return UniTask.CompletedTask;
        }

        public UniTask SetUserProperty(string name, string value) { return UniTask.CompletedTask; }
    }
}