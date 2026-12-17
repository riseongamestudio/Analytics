using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
#if UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS || UNITY_STANDALONE
using Firebase.Analytics;
#endif
using RiseOn.Consent;
using RiseOn.Firebase;
using UnityEngine;

namespace RiseOn.Analytics.Firebase {
    /// <summary>
    /// Firebase Analytics, which Google calls Google Analytics.<br/>
    /// It starts with com.riseon.firebase's app.<br/>
    /// UMP owns Google's advertising consent mode. This sink applies the game's analytics collection policy after Consent.
    /// </summary>
    internal sealed class FirebaseAnalyticsSink : IAnalyticsSink {
        public const string SinkId = "firebase";

        // FirebaseAnalytics.logEvent's rules: firebase.google.com/docs/reference/android/com/google/firebase/analytics/FirebaseAnalytics.Event
        private static readonly Regex namePattern = new(@"^[A-Za-z][A-Za-z0-9_]{0,39}\z");

        private static readonly Regex userPropertyNamePattern = new(@"^[A-Za-z][A-Za-z0-9_]{0,23}\z");

        private static readonly string[] reservedPrefixes = { "firebase_", "google_", "ga_" };

        private static readonly HashSet<string> reservedEvents = new() {
            "ad_activeview", "ad_click", "ad_exposure", "ad_query", "ad_reward", "adunit_exposure", "app_background", "app_clear_data"
          , "app_exception", "app_remove", "app_store_refund", "app_store_subscription_cancel", "app_store_subscription_convert"
          , "app_store_subscription_renew", "app_update", "app_upgrade", "dynamic_link_app_open", "dynamic_link_app_update"
          , "dynamic_link_first_open", "error", "first_open", "first_visit", "notification_dismiss", "notification_foreground"
          , "notification_open", "notification_receive", "os_update", "session_start", "session_start_with_rollout", "user_engagement"
        };

        private static readonly HashSet<string> reservedUserProperties = new() { "first_open_time", "first_visit_time", "last_deep_link_referrer", "user_id", "first_open_after_install" };

        private const int MaxParameters = 25;
        private const int MaxTextLength = 100;

        public string Id => SinkId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() {
            AnalyticsSdk.Register(new FirebaseAnalyticsSink());
        }

        /// <summary>Why Firebase refuses an event of this name; the settings page checks each event with it too.</summary>
        internal static IEnumerable<string> EventNameProblems(string name) {
            if (!namePattern.IsMatch(name ?? "")) yield return $"\"{name}\" is not an event name: 1 to 40 letters, digits or _, starting with a letter";
            if (reservedEvents.Contains(name)) yield return $"{name} is reserved by Firebase";
            if (reservedPrefixes.Any(prefix => name?.StartsWith(prefix) == true)) yield return $"{name} starts with a prefix Firebase reserves";
        }

        public IEnumerable<string> Check(string name, IReadOnlyList<AnalyticsParameter> parameters) {
            if (parameters == null) {
                yield return "The parameter list is null";
                yield break;
            }
            foreach (var problem in EventNameProblems(name)) yield return problem;
            if (parameters.Count > MaxParameters) yield return $"{parameters.Count} parameters, Firebase keeps {MaxParameters}";

            foreach (var parameter in parameters) {
                if (!namePattern.IsMatch(parameter.Name ?? "")) yield return $"\"{parameter.Name}\" is not a parameter name: 1 to 40 letters, digits or _, starting with a letter";
                if (reservedPrefixes.Any(prefix => parameter.Name?.StartsWith(prefix) == true)) yield return $"{parameter.Name} starts with a prefix Firebase reserves";
                if (parameter.Kind is AnalyticsValueKind.Text && parameter.Text == null) yield return $"{parameter.Name} has a null text value";
                if (parameter.Kind is AnalyticsValueKind.Text && parameter.Text != null && parameter.Text.Length > MaxTextLength) yield return $"{parameter.Name} is {parameter.Text.Length} characters, Firebase cuts it to {MaxTextLength}";
            }

            foreach (var parameter in parameters) {
                if (!Enum.IsDefined(typeof(AnalyticsValueKind), parameter.Kind)) yield return $"{parameter.Name} has an unknown value kind";
            }

            foreach (var duplicate in parameters.GroupBy(parameter => parameter.Name).Where(group => group.Count() > 1).Select(group => group.Key)) {
                yield return $"{duplicate} is given twice";
            }
        }

        public async UniTask<AnalyticsStartResult> StartAsync() {
            if (!FirebaseSdk.IsReady) throw new InvalidOperationException("FirebaseSdk.Boot must succeed before Firebase Analytics.");
            var consent = ConsentFlow.State ?? throw new InvalidOperationException("ConsentSdk.Boot must succeed before Firebase Analytics.");
            await ApplyConsent(consent);
            return consent.ChildDirected ? AnalyticsStartResult.ChildDirected : AnalyticsStartResult.Started;
        }

        public UniTask ApplyConsent(ConsentState consent) {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            ApplyCollection(consent, FirebaseAnalytics.SetAnalyticsCollectionEnabled);
#endif
            return UniTask.CompletedTask;
        }

        internal static void ApplyCollection(ConsentState consent, Action<bool> setEnabled) {
            setEnabled(!consent.ChildDirected && (!consent.GdprApplies || consent.HasUserConsent));
        }

#if UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS || UNITY_STANDALONE
        public UniTask Log(string name, IReadOnlyList<AnalyticsParameter> parameters) {
            FirebaseAnalytics.LogEvent(name, parameters.Select(ToParameter).ToArray());
            return UniTask.CompletedTask;

            static Parameter ToParameter(AnalyticsParameter parameter) {
                return parameter.Kind switch {
                    AnalyticsValueKind.Integer => new Parameter(parameter.Name, parameter.Integer)
                  , AnalyticsValueKind.Number  => new Parameter(parameter.Name, parameter.Number)
                  , AnalyticsValueKind.Text    => new Parameter(parameter.Name, parameter.Text)
                  , _                          => throw new ArgumentOutOfRangeException(nameof(parameter))
                };
            }
        }

        public UniTask LogAdRevenue(AdRevenue revenue) {
            var parameters = new List<Parameter> {
                new(FirebaseAnalytics.ParameterAdPlatform, revenue.Mediation ?? "")
              , new(FirebaseAnalytics.ParameterAdSource, revenue.Network ?? "")
              , new(FirebaseAnalytics.ParameterAdFormat, revenue.Format ?? "")
              , new(FirebaseAnalytics.ParameterAdUnitName, revenue.UnitId ?? "")
              , new(FirebaseAnalytics.ParameterValue, revenue.Value)
              , new(FirebaseAnalytics.ParameterCurrency, revenue.Currency ?? "")
            };

            FirebaseAnalytics.LogEvent(FirebaseAnalytics.EventAdImpression, parameters.ToArray());
            return UniTask.CompletedTask;
        }

        // Google Play purchases reach Analytics on their own once the Firebase project is linked to Play, else as the in_app_purchase
        // event the app logs; App Store ones made with StoreKit 2, which Unity IAP 5 uses, only through LogAppleTransactionAsync:
        // firebase.google.com/docs/analytics/unity/measure-in-app-purchases
        public UniTask LogPurchase(PurchaseRevenue purchase) {
            if (Application.platform is RuntimePlatform.Android) {
                if (FirebaseAnalyticsSettings.Load().GooglePlayLinked) return UniTask.CompletedTask;

                FirebaseAnalytics.LogEvent(FirebaseAnalytics.EventInAppPurchase, new Parameter(FirebaseAnalytics.ParameterProductName, purchase.ProductId ?? ""),
                                           new Parameter(FirebaseAnalytics.ParameterValue, (double) purchase.Value), new Parameter(FirebaseAnalytics.ParameterCurrency, purchase.Currency ?? ""),
                                           new Parameter(FirebaseAnalytics.ParameterQuantity, purchase.Quantity));
                return UniTask.CompletedTask;
            }

            if (Application.platform is not RuntimePlatform.IPhonePlayer) throw new PlatformNotSupportedException();

            if (string.IsNullOrEmpty(purchase.TransactionId)) throw new ArgumentException("An Apple purchase needs a transaction id.", nameof(purchase));
            return FirebaseAnalytics.LogAppleTransactionAsync(purchase.TransactionId).AsUniTask();
        }

        public UniTask SetUserId(string id) {
            FirebaseAnalytics.SetUserId(id);
            return UniTask.CompletedTask;
        }

        // setUserProperty's rules: a name of 1 to 24 letters, digits or _, a value of up to 36 characters.
        public UniTask SetUserProperty(string name, string value) {
            if (reservedUserProperties.Contains(name ?? "") || !userPropertyNamePattern.IsMatch(name ?? "") || reservedPrefixes.Any(prefix => name?.StartsWith(prefix) == true)) {
                throw new ArgumentException($"\"{name}\" is not a user property name Firebase takes.", nameof(name));
            }
            if (value?.Length > 36) throw new ArgumentException("A Firebase user property value exceeds 36 characters.", nameof(value));
            FirebaseAnalytics.SetUserProperty(name, value);
            return UniTask.CompletedTask;
        }
#else
        public UniTask Log(string name, IReadOnlyList<AnalyticsParameter> parameters) { throw new PlatformNotSupportedException(); }
        public UniTask LogAdRevenue(AdRevenue revenue) { throw new PlatformNotSupportedException(); }
        public UniTask LogPurchase(PurchaseRevenue purchase) { throw new PlatformNotSupportedException(); }
        public UniTask SetUserId(string id) { throw new PlatformNotSupportedException(); }
        public UniTask SetUserProperty(string name, string value) { throw new PlatformNotSupportedException(); }
#endif
    }
}