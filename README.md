# RiseOn Analytics

RiseOn analytics packages for Unity. Each directory is an independently installed/versioned UPM package.

| Directory | Package | Purpose |
|---|---|---|
| [Core](Core/README.md) | com.riseon.analytics | Static AnalyticsSdk sends events, ad/purchase revenue, and player properties to installed services; settings declare AnalyticsEvent names and per-service routing |
| [Firebase](Firebase/README.md) | com.riseon.analytics.firebase | Firebase Analytics, called Google Analytics by Google |
| [AppsFlyer](AppsFlyer/README.md) | com.riseon.analytics.appsflyer | AppsFlyer service |

## Dependencies

Unity 6000.7.0f1 is the minimum supported Editor. Use the exact package.json versions below. The three modules share the read-only `analytics` AI diagnostics provider; collecting issues never starts services or applies authoring edits.

Install licensed Odin Inspector from Asset Store before any package; it is unavailable through UPM. Each child README lists exact direct dependencies matching its package.json. Publishers wait for dependencies in the same wave to be served before adapters.

| Package | Direct dependency | Exact version |
|---|---|---|
| Core | com.riseon.consent | 7.0.0 |
| Core | com.riseon.core | 8.0.0 |
| Core | com.cysharp.unitask | 2.5.11 |
| Core | com.riseon.bootstrap | 6.0.0 |
| Firebase | com.riseon.analytics | 6.0.0 |
| Firebase | com.riseon.firebase | 8.0.0 |
| Firebase | com.google.firebase.analytics | 13.17.0 |
| Firebase | com.cysharp.unitask | 2.5.11 |
| Firebase | com.riseon.consent | 7.0.0 |
| Firebase | com.riseon.bootstrap | 6.0.0 |
| AppsFlyer | com.riseon.analytics | 6.0.0 |
| AppsFlyer | appsflyer-unity-plugin | 7.0.2 |
| AppsFlyer | com.cysharp.unitask | 2.5.11 |
| AppsFlyer | com.riseon.consent | 7.0.0 |
| AppsFlyer | com.riseon.bootstrap | 6.0.0 |

UPM installs direct dependencies from package.json. Registry scopes:

| Registry | URL | Scopes |
|---|---|---|
| RiseOn | https://upm.riseongamestudio.com | com.riseon, com.google.firebase, appsflyer-unity-plugin |
| OpenUPM | https://package.openupm.com | com.cysharp, com.google |

## Publishing

Use package-prefixed tags, for example com.riseon.analytics/1.0.0, com.riseon.analytics.firebase/1.0.0, and com.riseon.analytics.appsflyer/1.0.0.

## License

MIT; see [LICENSE.md](LICENSE.md).
