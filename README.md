# RiseOn Analytics

Bộ package analytics của RiseOn cho Unity. Mỗi thư mục là một package UPM riêng,
cài và đánh version độc lập.

| Thư mục | Package | Nội dung |
|---|---|---|
| [Core](Core/README.md) | `com.riseon.analytics` | `AnalyticsSdk`: một API static gửi sự kiện, doanh thu quảng cáo, giao dịch mua và thuộc tính người chơi tới mọi dịch vụ đã cài. Trang cài đặt khai báo sự kiện của game (enum `AnalyticsEvent`) và chọn sự kiện cho từng dịch vụ |
| [Firebase](Firebase/README.md) | `com.riseon.analytics.firebase` | Firebase Analytics (Google gọi là Google Analytics) làm một dịch vụ |
| [AppsFlyer](AppsFlyer/README.md) | `com.riseon.analytics.appsflyer` | AppsFlyer làm một dịch vụ |

## Phụ thuộc

Dev cài Odin Inspector từ Asset Store trước khi cài **mọi package** trong repo; Odin không có trên UPM.

Dev đọc bảng sau cho từng dependency trực tiếp; version khớp `package.json`. Người phát hành chờ bản cùng đợt served trước khi phát hành adapter.

| Pack dùng | Dependency | Version tối thiểu | Cách có | Dùng cho |
|---|---|---|---|---|
| `com.riseon.analytics` | `com.riseon.consent` | 6.0.0 | UPM theo package.json | Quyết định consent |
| `com.riseon.analytics` | `com.riseon.utils` | 6.0.0 | UPM theo package.json | Editor settings và refactor |
| `com.riseon.analytics` | `com.cysharp.unitask` | 2.5.11 | UPM theo package.json | Async Unity |
| `com.riseon.analytics` | `com.riseon.bootstrapper` | 4.0.0 | UPM theo package.json | BootStep và recovery |
| `com.riseon.analytics.firebase` | `com.riseon.analytics` | 5.0.0 | UPM theo package.json | API và readiness Core |
| `com.riseon.analytics.firebase` | `com.riseon.firebase` | 6.0.0 | UPM theo package.json | Khởi tạo Firebase |
| `com.riseon.analytics.firebase` | `com.google.firebase.analytics` | 13.17.0 | UPM theo package.json | Firebase Analytics SDK |
| `com.riseon.analytics.firebase` | `com.cysharp.unitask` | 2.5.11 | UPM theo package.json | Async Unity |
| `com.riseon.analytics.firebase` | `com.riseon.consent` | 6.0.0 | UPM theo package.json | Quyết định consent |
| `com.riseon.analytics.firebase` | `com.riseon.bootstrapper` | 4.0.0 | UPM theo package.json | BootStep và recovery |
| `com.riseon.analytics.appsflyer` | `com.riseon.analytics` | 5.0.0 | UPM theo package.json | API và readiness Core |
| `com.riseon.analytics.appsflyer` | `appsflyer-unity-plugin` | 7.0.2 | UPM theo package.json | AppsFlyer SDK |
| `com.riseon.analytics.appsflyer` | `com.cysharp.unitask` | 2.5.11 | UPM theo package.json | Async Unity |
| `com.riseon.analytics.appsflyer` | `com.riseon.consent` | 6.0.0 | UPM theo package.json | Quyết định consent |
| `com.riseon.analytics.appsflyer` | `com.riseon.bootstrapper` | 4.0.0 | UPM theo package.json | BootStep và recovery |

Scoped registry cần có:

| Registry | URL | Scope |
|---|---|---|
| RiseOn | `https://upm.riseongamestudio.com` | `com.riseon`, `com.google.firebase`, `appsflyer-unity-plugin` |
| OpenUPM | `https://package.openupm.com` | `com.cysharp`, `com.google` |

## Phát hành

Tag có tiền tố tên package: `com.riseon.analytics/1.0.0`,
`com.riseon.analytics.firebase/1.0.0`, `com.riseon.analytics.appsflyer/1.0.0`.

## Giấy phép

MIT, xem [LICENSE.md](LICENSE.md).
