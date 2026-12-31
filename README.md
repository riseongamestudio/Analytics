# RiseOn Analytics

RiseOn analytics packages for Unity. Each directory is an independently installed/versioned UPM package.

| Directory | Package | Purpose |
|---|---|---|
| [Core](Core/README.md) | com.riseon.analytics | Static AnalyticsSdk sends events, ad/purchase revenue, and player properties to installed services; settings declare AnalyticsEvent names and per-service routing |
| [Firebase](Firebase/README.md) | com.riseon.analytics.firebase | Firebase Analytics service |
| [AppsFlyer](AppsFlyer/README.md) | com.riseon.analytics.appsflyer | AppsFlyer service |
| [Adjust](Adjust/README.md) | com.riseon.analytics.adjust | Attribution, platform event tokens, ad revenue and purchase deduplication |

## Dependencies

Unity 6000.7.0f1 is the minimum supported Editor. The modules share the read-only `analytics` AI diagnostics provider; collecting issues never starts services or applies authoring edits.

Install licensed Odin Inspector from Asset Store before any package; it is unavailable through UPM. Each child README lists its dependencies. Publishers wait for dependencies in the same wave to be served before adapters.

UPM installs the dependencies listed in each `package.json`. Registry scopes:

| Registry | URL | Scopes |
|---|---|---|
| RiseOn | https://upm.riseongamestudio.com | com.riseon, com.google.firebase, appsflyer-unity-plugin, com.adjust |
| OpenUPM | https://package.openupm.com | com.cysharp, com.google |

## Publishing

Use package-prefixed tags: `<package-id>/<version>`. Approve and serve the Adjust SDK mirror before publishing its adapter.

## License

MIT; see [LICENSE.md](LICENSE.md).
