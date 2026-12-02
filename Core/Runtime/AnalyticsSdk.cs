using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using RiseOn.Consent;
using UnityEngine;

namespace RiseOn.Analytics {
    /// <summary>
    /// The game's one way to analytics.<br/>
    /// Every call goes to each installed service: a service starts on its own once what it needs is ready, and gets what came before then.<br/>
    /// Await every call to observe validation, startup and native failures; an event a service would refuse faults before dispatch.<br/>
    /// Unity's thread only.
    /// </summary>
    public static class AnalyticsSdk {
        // Exceeding the pending limit faults the new call without dropping older calls.
        private const int QueueLimit = 1000;

        private static readonly List<Sink> sinks = new();

        /// <summary>The Editor's own entry among the services: it prints what the game logs to the Console, and the page filters its events as a service's.</summary>
        internal const string EditorSinkId = "editor";

        private static AnalyticsSettings settings;

        internal static AnalyticsSettings Settings => settings ??= AnalyticsSettings.Load();

        /// <summary>Called by a service's package before the first scene loads; one service per id.</summary>
        public static void Register(IAnalyticsSink sink) {
            if (sink == null) throw new ArgumentNullException(nameof(sink));
            if (string.IsNullOrWhiteSpace(sink.Id)) throw new ArgumentException("A service needs an id.", nameof(sink));
            if (sinks.Any(other => other.Target.Id == sink.Id)) throw new InvalidOperationException($"{nameof(AnalyticsSdk)}: a service named {sink.Id} is already registered");

            // The Editor has none of the services' native SDKs: a service there only checks the events it would get.
            var entry = new Sink(sink);
            sinks.Add(entry);
            entry.Start();
        }

        /// <summary>The registered service's startup outcome; faults with its original startup exception. Multiple observers may await it.</summary>
        public static UniTask<AnalyticsStartResult> WaitUntilStartedAsync(string id) {
            return sinks.FirstOrDefault(sink => sink.Target.Id == id)?.Ready
                ?? UniTask.FromException<AnalyticsStartResult>(new ArgumentException($"No analytics service named {id} is registered.", nameof(id)));
        }

        /// <param name="event">One of the events of Project Settings > RiseOn > Analytics; a number outside the generated enum faults the returned task.</param>
        public static UniTask Log(AnalyticsEvent @event, params AnalyticsParameter[] parameters) {
            var name = AnalyticsEventNames.Of(@event);
            if (name == null) return UniTask.FromException(new ArgumentException($"Unknown analytics event {(int)@event}.", nameof(@event)));

            IReadOnlyList<AnalyticsParameter> snapshot = Array.AsReadOnly(parameters == null ? Array.Empty<AnalyticsParameter>() : (AnalyticsParameter[])parameters.Clone());
            if (Application.isEditor && Settings.Sends(EditorSinkId, @event)) Debug.Log($"{nameof(AnalyticsSdk)}: {name} {string.Join(", ", snapshot)}");
            var targets = sinks.Where(sink => Settings.Sends(sink.Target.Id, @event)).ToArray();
            var problems = new List<string>();
            try {
                foreach (var sink in targets) problems.AddRange(sink.Target.Check(name, snapshot).Select(problem => $"{sink.Target.Id}: {problem}"));
            } catch (Exception exception) {
                return UniTask.FromException(exception);
            }
            if (problems.Count > 0) return UniTask.FromException(new ArgumentException($"Analytics event {name} was not sent:\n- " + string.Join("\n- ", problems)));
            return UniTask.WhenAll(targets.Select(sink => sink.Call(target => target.Log(name, snapshot))));
        }

        /// <summary>As <see cref="Log(AnalyticsEvent, AnalyticsParameter[])"/> with one parameter.</summary>
        public static UniTask Log(AnalyticsEvent @event, string parameterName, string parameterValue) => Log(@event, new AnalyticsParameter(parameterName, parameterValue));

        /// <summary>As <see cref="Log(AnalyticsEvent, AnalyticsParameter[])"/> with one parameter.</summary>
        public static UniTask Log(AnalyticsEvent @event, string parameterName, long parameterValue) => Log(@event, new AnalyticsParameter(parameterName, parameterValue));

        /// <summary>As <see cref="Log(AnalyticsEvent, AnalyticsParameter[])"/> with one parameter.</summary>
        public static UniTask Log(AnalyticsEvent @event, string parameterName, double parameterValue) => Log(@event, new AnalyticsParameter(parameterName, parameterValue));

        /// <summary>
        /// An ad's revenue, to each service the Standard Events table of Project Settings > RiseOn > Analytics ticks, through its standard call: Firebase Analytics' ad_impression, AppsFlyer's logAdRevenue.<br/>
        /// com.riseon.ads calls it for every ad it shows, unless the page's Link RiseOn Ads is off.
        /// </summary>
        public static UniTask LogAdRevenue(in AdRevenue revenue) {
            if (Application.isEditor && Settings.Takes(EditorSinkId, AnalyticsStandardEvent.AdRevenue)) Debug.Log($"{nameof(AnalyticsSdk)}: ad revenue {revenue}");

            var copy = revenue;
            return UniTask.WhenAll(sinks.Where(sink => Settings.Takes(sink.Target.Id, AnalyticsStandardEvent.AdRevenue)).Select(sink => sink.Call(target => target.LogAdRevenue(copy))));
        }

        /// <summary>
        /// A store purchase, once, after the store confirmed it, to each service the Standard Events table of Project Settings > RiseOn > Analytics ticks, through its standard call: Firebase Analytics' in_app_purchase, AppsFlyer's af_purchase.<br/>
        /// com.riseon.iap calls it for every purchase it confirms, unless the page's Link RiseOn Iap is off.
        /// </summary>
        public static UniTask LogPurchase(in PurchaseRevenue purchase) {
            if (Application.isEditor && Settings.Takes(EditorSinkId, AnalyticsStandardEvent.Purchase)) Debug.Log($"{nameof(AnalyticsSdk)}: purchase {purchase}");

            var copy = purchase;
            return UniTask.WhenAll(sinks.Where(sink => Settings.Takes(sink.Target.Id, AnalyticsStandardEvent.Purchase)).Select(sink => sink.Call(target => target.LogPurchase(copy))));
        }

        public static UniTask SetUserId(string id) {
            return UniTask.WhenAll(sinks.Select(sink => sink.Call(target => target.SetUserId(id))));
        }

        public static UniTask SetUserProperty(string name, string value) {
            return UniTask.WhenAll(sinks.Select(sink => sink.Call(target => target.SetUserProperty(name, value))));
        }

        // Static state outlives a play session when the Editor skips the domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            foreach (var sink in sinks) sink.Cancel();
            sinks.Clear();
            settings = null;
        }

        // After every SubsystemRegistration, the consent flow's reset of its own event included.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ListenToConsent() {
            ConsentFlow.StateChanged += ApplyConsent;

            static void ApplyConsent(ConsentState consent) {
                UniTask.WhenAll(sinks.Select(sink => sink.Call(target => target.ApplyConsent(consent)))).Forget();
            }
        }

        private sealed class Sink {
            public readonly IAnalyticsSink Target;
            private readonly UniTaskCompletionSource<AnalyticsStartResult> ready = new();
            private int pending;

            public UniTask<AnalyticsStartResult> Ready => ready.Task;

            public Sink(IAnalyticsSink target) {
                Target = target;
            }

            public void Start() {
                StartAsync(this).Forget();

                static async UniTask StartAsync(Sink sink) {
                    try {
                        if (Application.isEditor) {
                            sink.ready.TrySetResult(AnalyticsStartResult.EditorPreview);
                            return;
                        }
                        if (Application.platform is not RuntimePlatform.Android and not RuntimePlatform.IPhonePlayer) throw new PlatformNotSupportedException($"Analytics does not run on {Application.platform}.");
                        var result = await sink.Target.StartAsync();
                        if (result is not AnalyticsStartResult.Started and not AnalyticsStartResult.ChildDirected) throw new InvalidOperationException($"{sink.Target.Id} returned an invalid startup result: {result}.");
                        sink.ready.TrySetResult(result);
                    } catch (Exception exception) {
                        // Observers and every waiting call receive the original error.
                        sink.ready.TrySetException(exception);
                        Debug.LogException(exception);
                    }
                }
            }

            public async UniTask Call(Func<IAnalyticsSink, UniTask> call) {
                if (pending >= QueueLimit) throw new InvalidOperationException($"{Target.Id} already has {QueueLimit} pending calls.");
                pending++;
                try {
                    var result = await ready.Task;
                    if (result is AnalyticsStartResult.Started) await call(Target);
                } finally {
                    pending--;
                }
            }

            public void Cancel() {
                ready.TrySetCanceled();
            }
        }
    }
}