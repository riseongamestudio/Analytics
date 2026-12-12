# RiseOn Analytics

RiseOn analytics packages for Unity. Each directory is an independently installed/versioned UPM package.

| Directory | Package | Purpose |
|---|---|---|
| [Core](Core/README.md) | com.riseon.analytics | Static AnalyticsSdk sends events, ad/purchase revenue, and player properties to installed services; settings declare AnalyticsEvent names and per-service routing |
| [Firebase](Firebase/README.md) | com.riseon.analytics.firebase | Firebase Analytics, called Google Analytics by Google |
| [AppsFlyer](AppsFlyer/README.md) | com.riseon.analytics.appsflyer | AppsFlyer service |

## Dependencies

Install licensed Odin Inspector from Asset Store before any package; it is unavailable through UPM. Each child README lists exact direct dependencies matching its package.json. Publishers wait for dependencies in the same wave to be served before adapters.

| Package | Direct dependency | Minimum version | Purpose |
|---|---|---|---|
| Core | com.riseon.consent | 6.0.0 | Consent decisions |
| Core | com.riseon.utils | 6.0.0 | Settings/refactoring |
| Core | com.cysharp.unitask | 2.5.11 | Unity async |
| Core | com.riseon.bootstrapper | 4.0.0 | Boot/recovery |
| Firebase | com.riseon.analytics | 5.0.0 | Core APIs/readiness |
| Firebase | com.riseon.firebase | 6.1.0 | Firebase startup |
| Firebase | com.google.firebase.analytics | 13.17.0 | Vendor SDK |
| Firebase | com.cysharp.unitask | 2.5.11 | Unity async |
| Firebase | com.riseon.consent | 6.0.1 | Consent decisions |
| Firebase | com.riseon.bootstrapper | 4.0.2 | Boot/recovery |
| AppsFlyer | com.riseon.analytics | 5.0.0 | Core APIs/readiness |
| AppsFlyer | appsflyer-unity-plugin | 7.0.2 | Vendor SDK |
| AppsFlyer | com.cysharp.unitask | 2.5.11 | Unity async |
| AppsFlyer | com.riseon.consent | 6.0.0 | Consent decisions |
| AppsFlyer | com.riseon.bootstrapper | 4.0.0 | Boot/recovery |

UPM installs direct dependencies from package.json. Registry scopes:

| Registry | URL | Scopes |
|---|---|---|
| RiseOn | https://upm.riseongamestudio.com | com.riseon, com.google.firebase, appsflyer-unity-plugin |
| OpenUPM | https://package.openupm.com | com.cysharp, com.google |

## Publishing

Use package-prefixed tags, for example com.riseon.analytics/1.0.0, com.riseon.analytics.firebase/1.0.0, and com.riseon.analytics.appsflyer/1.0.0.

## License

MIT; see [LICENSE.md](LICENSE.md).
