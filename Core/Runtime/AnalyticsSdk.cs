using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using RiseOn.Bootstrap;
using Cysharp.Threading.Tasks;
using RiseOn.Consent;
using UnityEngine;

namespace RiseOn.Analytics {
    /// <summary>
    /// The game's one way to analytics.<br/>
    /// Boot starts Core and each installed service; calls before readiness fail immediately.<br/>
    /// Await every call to observe validation, startup and native failures; an event a service would refuse faults before dispatch.<br/>
    /// Unity's thread only.
    /// </summary>
    public static class AnalyticsSdk {
        internal static readonly AnalyticsBootStep boot = new();
        public static BootStep Boot => boot;
        private static bool started;
        private static UniTaskCompletionSource bridgeReady = new();
        private static CancellationTokenSource bridgeLifetime = new();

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

            sinks.Add(new Sink(sink));
        }

        /// <summary>Starts a registered service from its BootStep, after Core and its declared prerequisites.</summary>
        public static UniTask<AnalyticsStartResult> StartAsync(string id, CancellationToken token = default) {
            EnsureStarted();
            var sink = sinks.FirstOrDefault(entry => entry.Target.Id == id);
            if (sink == null) throw new ArgumentException($"No analytics service named {id} is registered.", nameof(id));
            return sink.StartAsync(token);
        }

        internal static void Initialize() {
            if (started) return;
            if (Application.isEditor || Application.platform is RuntimePlatform.Android or RuntimePlatform.IPhonePlayer) {
                if (ConsentFlow.State == null) throw new InvalidOperationException("ConsentSdk.Boot must complete before AnalyticsSdk.Boot.");
                ConsentFlow.StateChanged += ApplyConsent;
            } else Debug.LogError($"Analytics: {Application.platform} is unsupported; analytics services do not start.");
            started = true;
            bridgeReady.TrySetResult();
        }

        internal static void FailBridges(Exception error) {
            bridgeReady.TrySetException(error);
            Observe(bridgeReady.Task);
        }

        // A Retry replaces the failed source; reading it now keeps its finalizer from logging the error as unobserved. Awaiters still receive it.
        private static void Observe(UniTask task) {
            try { task.GetAwaiter().GetResult(); } catch (Exception) { }
        }

        internal static void BeginBoot() {
            if (!started && bridgeReady.Task.Status is not UniTaskStatus.Pending) bridgeReady = new();
        }

        internal static UniTask BridgePurchase(PurchaseRevenue purchase) {
            return DispatchBridge(AnalyticsStandardEvent.Purchase, purchase.ToString(), target => target.LogPurchase(purchase));
        }

        internal static UniTask BridgeAdRevenue(AdRevenue revenue) {
            return DispatchBridge(AnalyticsStandardEvent.AdRevenue, revenue.ToString(), target => target.LogAdRevenue(revenue));
        }

        private static async UniTask DispatchBridge(AnalyticsStandardEvent kind, string revenue, Func<IAnalyticsSink, UniTask> call) {
            // Retain confirmed revenue through Core/Consent and each adapter's first outcome.
            // A failed service must not prevent a healthy service from receiving its copy.
            var lifetime = bridgeLifetime.Token;
            try { await bridgeReady.Task.AttachExternalCancellation(lifetime); }
            catch (Exception error) { throw new InvalidOperationException($"Analytics {kind} bridge did not reach Core readiness: {revenue}.", error); }
            if (Application.isEditor && Settings.Takes(EditorSinkId, kind)) Debug.Log($"{nameof(AnalyticsSdk)}: {kind} {revenue}");
            var targets = sinks.Where(sink => Settings.Takes(sink.Target.Id, kind)).ToArray();
            await UniTask.WhenAll(targets.Select(sink => Send(sink, lifetime, call, kind, revenue)));

            static async UniTask Send(Sink sink, CancellationToken lifetime, Func<IAnalyticsSink, UniTask> call, AnalyticsStandardEvent kind, string revenue) {
                try {
                    await sink.Ready.AttachExternalCancellation(lifetime);
                    await sink.Call(call);
                } catch (Exception error) {
                    throw new InvalidOperationException($"Analytics {kind} bridge to {sink.Target.Id} did not deliver revenue: {revenue}.", error);
                }
            }
        }

        private static void EnsureStarted() {
            if (!started) throw new InvalidOperationException("Run AnalyticsSdk.Boot and the analytics adapter steps before calling AnalyticsSdk.");
        }

        private static UniTask Dispatch(IEnumerable<Sink> targets, Func<IAnalyticsSink, UniTask> call) {
            EnsureStarted();
            var entries = targets.ToArray();
            foreach (var entry in entries) entry.EnsureReady();
            return UniTask.WhenAll(entries.Select(entry => entry.Call(call)));
        }

        private static void ApplyConsent(ConsentState consent) {
            Dispatch(sinks.Where(sink => sink.IsReady), target => target.ApplyConsent(consent)).Forget();
        }

        /// <summary>The registered service's startup outcome; faults with its original startup exception. Multiple observers may await it.</summary>
        public static UniTask<AnalyticsStartResult> WaitUntilStartedAsync(string id) {
            EnsureStarted();
            var sink = sinks.FirstOrDefault(entry => entry.Target.Id == id);
            if (sink == null) return UniTask.FromException<AnalyticsStartResult>(new ArgumentException($"No analytics service named {id} is registered.", nameof(id)));
            if (!sink.HasStarted) return UniTask.FromException<AnalyticsStartResult>(new InvalidOperationException($"Run the {id} analytics BootStep before waiting for startup."));
            return sink.Ready;
        }

        /// <param name="event">One of the events of Project Settings > RiseOn > Analytics; a number outside the generated enum faults the returned task.</param>
        public static UniTask Log(AnalyticsEvent @event, params AnalyticsParameter[] parameters) {
            EnsureStarted();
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
            return Dispatch(targets, target => target.Log(name, snapshot));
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
            EnsureStarted();
            if (Application.isEditor && Settings.Takes(EditorSinkId, AnalyticsStandardEvent.AdRevenue)) Debug.Log($"{nameof(AnalyticsSdk)}: ad revenue {revenue}");

            var copy = revenue;
            return Dispatch(sinks.Where(sink => Settings.Takes(sink.Target.Id, AnalyticsStandardEvent.AdRevenue)), target => target.LogAdRevenue(copy));
        }

        /// <summary>
        /// A store purchase, once, after the store confirmed it, to each service the Standard Events table of Project Settings > RiseOn > Analytics ticks, through its standard call: Firebase Analytics' in_app_purchase, AppsFlyer's af_purchase.<br/>
        /// com.riseon.iap calls it for every purchase it confirms, unless the page's Link RiseOn Iap is off.
        /// </summary>
        public static UniTask LogPurchase(in PurchaseRevenue purchase) {
            EnsureStarted();
            if (Application.isEditor && Settings.Takes(EditorSinkId, AnalyticsStandardEvent.Purchase)) Debug.Log($"{nameof(AnalyticsSdk)}: purchase {purchase}");

            var copy = purchase;
            return Dispatch(sinks.Where(sink => Settings.Takes(sink.Target.Id, AnalyticsStandardEvent.Purchase)), target => target.LogPurchase(copy));
        }

        public static UniTask SetUserId(string id) {
            return Dispatch(sinks, target => target.SetUserId(id));
        }

        public static UniTask SetUserProperty(string name, string value) {
            return Dispatch(sinks, target => target.SetUserProperty(name, value));
        }

        // Static state outlives a play session when the Editor skips the domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics() {
            ConsentFlow.StateChanged -= ApplyConsent;
            Application.quitting -= CancelBridges;
            Application.quitting += CancelBridges;
            CancelBridges();
            bridgeLifetime.Dispose();
            bridgeLifetime = new();
            bridgeReady.TrySetCanceled();
            bridgeReady = new();
            foreach (var sink in sinks) sink.Cancel();
            sinks.Clear();
            settings = null;
            started = false;
        }

        private static void CancelBridges() { bridgeLifetime.Cancel(); }

        private sealed class Sink {
            public readonly IAnalyticsSink Target;
            private UniTaskCompletionSource<AnalyticsStartResult> ready = new();
            private bool starting;
            private bool canceled;
            public bool HasStarted { get; private set; }
            public bool IsReady => ready.Task.Status is UniTaskStatus.Succeeded;
            public UniTask<AnalyticsStartResult> Ready => ready.Task;

            public Sink(IAnalyticsSink target) { Target = target; }

            public UniTask<AnalyticsStartResult> StartAsync(CancellationToken token) => StartAsync(token, Application.isEditor, Application.platform);

            // Capture the platform policy once; the attempt owns its outcome across the native await.
            private async UniTask<AnalyticsStartResult> StartAsync(CancellationToken token, bool isEditor, RuntimePlatform platform) {
                token.ThrowIfCancellationRequested();
                if (starting) return await ready.Task;
                starting = true;
                HasStarted = true;
                if (ready.Task.Status is not UniTaskStatus.Pending) ready = new();
                try {
                    token.ThrowIfCancellationRequested();
                    AnalyticsStartResult result;
                    if (!isEditor && platform is not RuntimePlatform.Android and not RuntimePlatform.IPhonePlayer) {
                        Debug.LogError($"Analytics {Target.Id}: {platform} is unsupported; the native SDK does not start.");
                        result = AnalyticsStartResult.Unsupported;
                    } else if (isEditor) result = AnalyticsStartResult.EditorPreview;
                    // Native startup has no cancellation API; keep one attempt until it finishes.
                    else result = await Target.StartAsync();
                    if (canceled) throw new OperationCanceledException("The analytics session ended during startup.");
                    if (result is not (AnalyticsStartResult.Started or AnalyticsStartResult.ChildDirected or AnalyticsStartResult.Disabled or AnalyticsStartResult.Unsupported or AnalyticsStartResult.EditorPreview))
                        throw new InvalidOperationException($"{Target.Id} returned an invalid startup result: {result}.");
                    ready.TrySetResult(result);
                    return result;
                } catch (Exception error) {
                    Fail(error);
                    starting = false;
                    throw;
                }
            }

            // Boot reports this failure and Ready callers still receive it.
            public void Fail(Exception error) {
                ready.TrySetException(error);
                Observe(ready.Task);
            }

            public void EnsureReady() {
                if (ready.Task.Status is UniTaskStatus.Pending) throw new InvalidOperationException($"Run the {Target.Id} analytics BootStep and wait for it before sending analytics.");
            }

            public async UniTask Call(Func<IAnalyticsSink, UniTask> call) {
                EnsureReady();
                var result = await ready.Task;
                if (result is AnalyticsStartResult.Started) await call(Target);
            }

            public void Cancel() { canceled = true; ready.TrySetCanceled(); }
        }
    }
}