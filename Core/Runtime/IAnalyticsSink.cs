using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using RiseOn.Consent;

namespace RiseOn.Analytics {
    /// <summary>
    /// One analytics service.<br/>
    /// Its package registers it before the first scene and starts it through its BootStep; calls made before it started are sent to it then.
    /// </summary>
    public interface IAnalyticsSink {
        /// <summary>The name the project settings know it by, e.g. firebase, appsflyer or adjust.</summary>
        string Id { get; }

        /// <summary>What this service would refuse or cut in the event; an event is not sent, and one error names it, when any receiving service reports a problem.</summary>
        IEnumerable<string> Check(string name, IReadOnlyList<AnalyticsParameter> parameters);

        /// <summary>
        /// Returns Started, ChildDirected or Disabled after checking enablement and dependencies; technical failures must throw.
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