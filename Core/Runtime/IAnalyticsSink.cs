using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using RiseOn.Consent;

namespace RiseOn.Analytics {
    /// <summary>
    /// One analytics service.<br/>
    /// Its package registers it with <see cref="AnalyticsSdk.Register"/> before the first scene; <see cref="AnalyticsSdk"/> starts it right away and hands it every call, on Unity's thread, only after it started.
    /// </summary>
    public interface IAnalyticsSink {
        /// <summary>The name the project settings know it by, e.g. firebase.</summary>
        string Id { get; }

        /// <summary>What this service would refuse or cut in the event; every Log call faults before dispatch when any receiving service reports a problem.</summary>
        IEnumerable<string> Check(string name, IReadOnlyList<AnalyticsParameter> parameters);

        /// <summary>
        /// Waits for dependencies, then returns Started or the intentional ChildDirected policy; technical failures must throw.
        /// </summary>
        UniTask<AnalyticsStartResult> StartAsync();

        /// <summary>The player changed their choices in the privacy options form, after the service started.</summary>
        UniTask ApplyConsent(ConsentState consent);

        UniTask Log(string name, IReadOnlyList<AnalyticsParameter> parameters);
        UniTask LogAdRevenue(AdRevenue revenue);
        UniTask LogPurchase(PurchaseRevenue purchase);
        UniTask SetUserId(string id);
        UniTask SetUserProperty(string name, string value);
    }
}