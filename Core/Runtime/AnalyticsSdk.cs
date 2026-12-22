using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using RiseOn.Bootstrap;
using Cysharp.Threading.Tasks;
using RiseOn.Consent;
using UnityEngine;

namespace RiseOn.Analytics {
    /// <summary>
    /// The game's one way to analytics.<br/>
    /// Boot starts Core and each installed service. Calls never have to wait: one made before a service started is kept in call order and sent when it does.<br/>
    /// A wrong event or parameter and a failed delivery are logged as errors, never thrown.<br/>
    /// Unity's thread only.
    /// </summary>
    public static class AnalyticsSdk {
        internal static readonly AnalyticsBootStep boot = new();
        public static BootStep Boot => boot;
        /// <summary>Whether <see cref="Boot"/> succeeded. Events need no check: they wait for their service.</summary>
        public static bool IsReady { get; private set; }

        /// <summary>The most calls a service keeps while it has not started; revenue and purchases are kept beyond it.</summary>
        internal const int WaitingLimit = 256;

        private static readonly List<Sink> sinks = new();

        /// <summary>The Editor's own entry among the services: it prints what the game logs to the Console, and the page filters its events as a service's.</summary>
        internal const string EditorSinkId = "editor";

        private static AnalyticsSettings settings;

        internal static AnalyticsSettings Settings => settings ??= AnalyticsSettings.Load();

        /// <summary>Called by a service's package before the first scene loads; one service per id.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Register(IAnalyticsSink sink) {
            if (sink == null) throw new ArgumentNullException(nameof(sink));
            if (string.IsNullOrWhiteSpace(sink.Id)) throw new ArgumentException("A service needs an id.", nameof(sink));
            if (sinks.Any(other => other.Target.Id == sink.Id)) throw new InvalidOperationException($"{nameof(AnalyticsSdk)}: a service named {sink.Id} is already registered");

            sinks.Add(new Sink(sink));
        }

        /// <summary>Starts a registered service from its BootStep, after Core and its declared prerequisites.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static UniTask<AnalyticsStartResult> StartAsync(string id, CancellationToken token = default) {
            if (!IsReady) throw new InvalidOperationException("Run AnalyticsSdk.Boot before starting an analytics service: its BootStep must require it.");
            var sink = sinks.FirstOrDefault(entry => entry.Target.Id == id);
            if (sink == null) throw new ArgumentException($"No analytics service named {id} is registered.", nameof(id));
            return sink.StartAsync(token);
        }

        internal static void Initialize() {
            if (IsReady) return;
            if (Application.isEditor || Application.platform is RuntimePlatform.Android or RuntimePlatform.IPhonePlayer) {
                if (ConsentSdk.State == null) throw new InvalidOperationException("ConsentSdk.Boot must complete before AnalyticsSdk.Boot.");
                ConsentSdk.StateChanged += ApplyConsent;
            } else Debug.LogError($"Analytics: {Application.platform} is unsupported; analytics services do not start.");
            IsReady = true;
        }

        internal static void ReportFailedBoot(Exception error) {
            var count = sinks.Sum(sink => sink.Waiting);
            if (count > 0) Debug.LogError($"{nameof(AnalyticsSdk)}: startup failed with {count} calls waiting; they are sent only if a Retry succeeds. {error.Message}");
        }

        private static void ApplyConsent(ConsentState consent) {
            var call = new Call("the consent change", false, target => target.ApplyConsent(consent));
            foreach (var sink in sinks.Where(sink => sink.IsStarted)) sink.Send(call);
        }

        /// <param name="event">One of the events of Project Settings > RiseOn > Analytics.</param>
        public static void Log(AnalyticsEvent @event, params AnalyticsParameter[] parameters) {
            var name = AnalyticsEventNames.Of(@event);
            if (name == null) {
                Debug.LogError($"{nameof(AnalyticsSdk)}: event {(int)@event} is unknown and was not sent. Pass an AnalyticsEvent member, and apply event names in Project Settings > RiseOn > Analytics.");
                return;
            }

            IReadOnlyList<AnalyticsParameter> snapshot = Array.AsReadOnly(parameters == null ? Array.Empty<AnalyticsParameter>() : (AnalyticsParameter[])parameters.Clone());
            if (Application.isEditor && Settings.Sends(EditorSinkId, @event)) Debug.Log($"{nameof(AnalyticsSdk)}: {name} {string.Join(", ", snapshot)}");
            var targets = sinks.Where(sink => Settings.Sends(sink.Target.Id, @event)).ToArray();
            var problems = snapshot.Where(parameter => parameter.Kind is AnalyticsValueKind.Number && !double.IsFinite(parameter.Number))
                .Select(parameter => $"{parameter.Name} is {parameter.ValueText}; pass a finite number").ToList();
            try {
                foreach (var sink in targets) problems.AddRange(sink.Target.Check(name, snapshot).Select(problem => $"{sink.Target.Id}: {problem}"));
            } catch (Exception exception) {
                problems.Add(exception.ToString());
            }
            if (problems.Count > 0) {
                Debug.LogError($"{nameof(AnalyticsSdk)}: event {name} was not sent. Fix the call, or the event in Project Settings > RiseOn > Analytics:\n- " + string.Join("\n- ", problems));
                return;
            }

            Send(targets, new Call("event " + name, false, target => target.Log(name, snapshot)));
        }

        /// <summary>As <see cref="Log(AnalyticsEvent, AnalyticsParameter[])"/> with one parameter.</summary>
        public static void Log(AnalyticsEvent @event, string parameterName, string parameterValue) => Log(@event, new AnalyticsParameter(parameterName, parameterValue));

        /// <summary>As <see cref="Log(AnalyticsEvent, AnalyticsParameter[])"/> with one parameter.</summary>
        public static void Log(AnalyticsEvent @event, string parameterName, long parameterValue) => Log(@event, new AnalyticsParameter(parameterName, parameterValue));

        /// <summary>As <see cref="Log(AnalyticsEvent, AnalyticsParameter[])"/> with one parameter.</summary>
        public static void Log(AnalyticsEvent @event, string parameterName, double parameterValue) => Log(@event, new AnalyticsParameter(parameterName, parameterValue));

        /// <summary>
        /// An ad's revenue, to each service the Standard Events table of Project Settings > RiseOn > Analytics ticks, through its standard call: Firebase Analytics' ad_impression, AppsFlyer's logAdRevenue.<br/>
        /// com.riseon.ads calls it for every ad it shows, unless the page's Link RiseOn Ads is off.
        /// </summary>
        public static void LogAdRevenue(in AdRevenue revenue) {
            if (Application.isEditor && Settings.Takes(EditorSinkId, AnalyticsStandardEvent.AdRevenue)) Debug.Log($"{nameof(AnalyticsSdk)}: ad revenue {revenue}");

            var copy = revenue;
            Send(sinks.Where(sink => Settings.Takes(sink.Target.Id, AnalyticsStandardEvent.AdRevenue)), new Call("ad revenue " + copy, true, target => target.LogAdRevenue(copy)));
        }

        /// <summary>
        /// A store purchase, once, after the store confirmed it, to each service the Standard Events table of Project Settings > RiseOn > Analytics ticks, through its standard call: Firebase Analytics' in_app_purchase, AppsFlyer's af_purchase.<br/>
        /// com.riseon.iap calls it for every purchase it confirms, unless the page's Link RiseOn Iap is off.
        /// </summary>
        public static void LogPurchase(in PurchaseRevenue purchase) {
            if (Application.isEditor && Settings.Takes(EditorSinkId, AnalyticsStandardEvent.Purchase)) Debug.Log($"{nameof(AnalyticsSdk)}: purchase {purchase}");

            var copy = purchase;
            Send(sinks.Where(sink => Settings.Takes(sink.Target.Id, AnalyticsStandardEvent.Purchase)), new Call("purchase " + copy, true, target => target.LogPurchase(copy)));
        }

        public static void SetUserId(string id) {
            Send(sinks, new Call("the user id", false, target => target.SetUserId(id)));
        }

        public static void SetUserProperty(string name, string value) {
            Send(sinks, new Call("user property " + name, false, target => target.SetUserProperty(name, value)));
        }

        private static void Send(IEnumerable<Sink> targets, Call call) {
            foreach (var sink in targets.ToArray()) sink.Send(call);
        }

        // Static state outlives a play session when the Editor skips the domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics() {
            ConsentSdk.StateChanged -= ApplyConsent;
            foreach (var sink in sinks) sink.Cancel();
            sinks.Clear();
            settings = null;
            IsReady = false;
        }

        private readonly struct Call {
            public readonly string Description;
            public readonly bool Revenue;
            public readonly Func<IAnalyticsSink, UniTask> Run;

            public Call(string description, bool revenue, Func<IAnalyticsSink, UniTask> run) {
                Description = description;
                Revenue = revenue;
                Run = run;
            }
        }

        private sealed class Sink {
            public readonly IAnalyticsSink Target;
            private readonly Queue<Call> waiting = new();
            private UniTaskCompletionSource<AnalyticsStartResult> ready;
            // Null until a start succeeds; a failed one leaves the calls waiting for a Retry.
            private AnalyticsStartResult? outcome;
            private bool starting;
            private bool canceled;
            private bool flushing;
            private bool full;
            public bool IsStarted => outcome is AnalyticsStartResult.Started;
            public int Waiting => waiting.Count;

            public Sink(IAnalyticsSink target) {
                Target = target;
                NewAttempt();
            }

            private void NewAttempt() {
                ready = new();
                Settle(ready.Task).Forget();
            }

            // Also observes a failed attempt, so that its finalizer does not log it again.
            private async UniTaskVoid Settle(UniTask<AnalyticsStartResult> attempt) {
                AnalyticsStartResult result;
                try {
                    result = await attempt;
                } catch (OperationCanceledException) {
                    return;
                } catch (Exception error) {
                    if (waiting.Count > 0) Debug.LogError($"Analytics {Target.Id}: the start failed with {waiting.Count} calls waiting; they are sent only if a Retry succeeds. {error.Message}");
                    return;
                }

                outcome = result;
                if (result is not AnalyticsStartResult.Started) {
                    waiting.Clear();
                    return;
                }

                flushing = true;
                while (waiting.Count > 0) Deliver(waiting.Dequeue()).Forget();
                flushing = false;
            }

            public void Send(Call call) {
                if (outcome is { } result) {
                    if (result is not AnalyticsStartResult.Started) return;
                    // A call made by one that is being flushed goes after those still waiting.
                    if (!flushing) {
                        Deliver(call).Forget();
                        return;
                    }
                } else if (!call.Revenue && waiting.Count >= WaitingLimit) {
                    if (!full) Debug.LogWarning($"Analytics {Target.Id}: {WaitingLimit} calls are waiting for its start, so later ones are not kept, revenue aside. Check that its BootStep is in the boot profile.");
                    full = true;
                    return;
                }

                waiting.Enqueue(call);
            }

            private async UniTaskVoid Deliver(Call call) {
                try {
                    await call.Run(Target);
                } catch (Exception error) {
                    Debug.LogError($"Analytics {Target.Id}: {call.Description} was not delivered. {error}");
                }
            }

            public UniTask<AnalyticsStartResult> StartAsync(CancellationToken token) => StartAsync(token, Application.isEditor, Application.platform);
            // Capture the platform policy once; the attempt owns its outcome across the native await.
            private async UniTask<AnalyticsStartResult> StartAsync(CancellationToken token, bool isEditor, RuntimePlatform platform) {
                token.ThrowIfCancellationRequested();
                if (starting) return await ready.Task;
                starting = true;
                if (ready.Task.Status is not UniTaskStatus.Pending) NewAttempt();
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

            // Boot reports this failure and callers of StartAsync receive it.
            public void Fail(Exception error) => ready.TrySetException(error);

            public void Cancel() {
                canceled = true;
                waiting.Clear();
                ready.TrySetCanceled();
            }
        }
    }
}