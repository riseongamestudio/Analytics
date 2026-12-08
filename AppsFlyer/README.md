# RiseOn.Analytics.AppsFlyer

AppsFlyer làm một dịch vụ của [`com.riseon.analytics`](https://github.com/riseongamestudio/Analytics/blob/main/Core/README.md).

Package `com.riseon.analytics.appsflyer`, namespace `RiseOn.Analytics.AppsFlyer`.

## Mục lục

- [Yêu cầu](#yêu-cầu)
- [Cài đặt](#cài-đặt)
- [Cài đặt của project](#cài-đặt-của-project)
- [Khởi động](#khởi-động)
- [Gửi gì](#gửi-gì)
- [Tổng quan](#tổng-quan)
- [Hướng dẫn nhanh](#hướng-dẫn-nhanh)
- [Thành phần](#thành-phần)
- [Lịch sử thay đổi](#lịch-sử-thay-đổi)
- [Giấy phép](#giấy-phép)

## Yêu cầu

| Phụ thuộc | Cách có | Dùng cho |
|---|---|---|
| `com.riseon.consent` 6.0.0 | Tự cài theo `package.json` | Adapter dùng quyết định Consent trước khi khởi động |
| `com.riseon.bootstrapper` 4.0.0 | Tự cài theo `package.json` | Dev cấu hình và theo dõi các BootStep |
| Unity 6000.3 | | Bản đang dùng để phát triển |
| [Odin Inspector](https://odininspector.com) | Cài tay từ Asset Store | Các mục của AppsFlyer trên trang Analytics |
| `com.riseon.analytics` 5.0.0 | Tự cài theo `package.json` | API mà game gọi |
| `appsflyer-unity-plugin` 7.0.2 | Tự cài theo `package.json`, từ registry RiseOn | AppsFlyer SDK |
| `com.cysharp.unitask` 2.5.11 | Tự cài theo `package.json`, từ OpenUPM | Các hàm `async` |

"Tự cài" là Package Manager tự lấy theo version từ Unity Registry và các registry khai
trong manifest, cả khi cài pack bằng git URL. Odin không có trên UPM nên phải cài vào
project trước. Thiếu Odin thì project báo một lỗi từ
`RiseOn.Analytics.AppsFlyer.Requirements`.

Dev build Android/iOS để dùng SDK; Editor kiểm dữ liệu và preview. Desktop/WebGL vẫn build được mà không cần khóa mobile; adapter ghi một lỗi khi khởi tạo, startup trả `Unsupported` và không gọi SDK.

## Cài đặt

**Registry RiseOn** (khuyên dùng): thêm registry RiseOn với scope `com.riseon`,
`appsflyer-unity-plugin`, và OpenUPM với scope `com.cysharp`, `com.google`, vào
`Packages/manifest.json`, rồi thêm package. Trang cài đặt của `com.riseon.analytics`
cũng có nút **Install** cho pack này.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    {
      "name": "RiseOn",
      "url": "https://upm.riseongamestudio.com",
      "scopes": ["com.riseon", "appsflyer-unity-plugin"]
    },
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": ["com.cysharp", "com.google"]
    }
  ],
  "dependencies": {
    "com.riseon.analytics.appsflyer": "4.0.0"
  }
}
```
<!-- /riseon:self-install -->

**Git URL**: phụ thuộc vẫn lấy theo version từ registry, nên manifest cần đủ các
registry như ví dụ trên, vì SDK AppsFlyer chỉ có trên registry RiseOn. Rồi
*Package Manager → + → Add package from git URL*:

```
https://github.com/riseongamestudio/Analytics.git?path=/AppsFlyer
```

**Thư mục local**:
`"com.riseon.analytics.appsflyer": "file:D:/path/to/Analytics/AppsFlyer"`.

## Tổng quan

Dev cài adapter này để `AnalyticsSdk` gửi sự kiện và doanh thu tới AppsFlyer. Dev dùng `AppsFlyerAnalyticsSdk.Boot` trong namespace `RiseOn.Analytics.AppsFlyer`; step Background Requires Core và Consent; dev cấu hình Dev Key và App Store ID tại trang Analytics.

## Hướng dẫn nhanh

1. Dev cài Analytics Core và adapter này, rồi mở Project Settings > RiseOn > Analytics.
2. Dev điền Dev Key trong Services > AppsFlyer để bật Android; điền thêm App Store ID để bật iOS. Dev để trống khóa tương ứng khi không dùng AppsFlyer trên target đó.
3. Dev khai báo event, bấm Apply event names, rồi gọi và `await AnalyticsSdk.Log(...)` theo [hướng dẫn Core](https://github.com/riseongamestudio/Analytics/blob/main/Core/README.md#dùng-trong-game).
4. Dev theo dõi `await AnalyticsSdk.WaitUntilStartedAsync("appsflyer")` và xử lý lỗi task; `Disabled` cho biết dịch vụ tắt bằng khóa trống, `ChildDirected` cho biết dịch vụ không chạy cho trẻ em.

## Cài đặt của project

Nằm trong dòng **AppsFlyer** của mục **Services**, trang Project Settings > RiseOn >
Analytics, lưu vào `Assets/RiseOn/Analytics.AppsFlyer/Resources/RiseOnAppsFlyerSettings.asset`; Inspector
của asset chỉ có nút mở trang đó:

| Mục | Ý nghĩa |
|---|---|
| Dev Key | AppsFlyer > App settings > Dev key, chung cho hai nền tảng. Trống hoặc chỉ khoảng trắng thì tắt AppsFlyer trên Android và iOS |
| App Store ID | Phần số trong link App Store, không có chữ `id`. Trống hoặc chỉ khoảng trắng thì tắt AppsFlyer trên iOS; khi Dev Key có giá trị, ID có ký tự khác số chặn build iOS |
| SDK Log | Log riêng của SDK AppsFlyer, chỉ trong Development Build |

Build iOS có bật AppsFlyer còn dừng khi External Dependency Manager (từ 1.2.187) lấy thư viện iOS qua
Swift Package Manager: theo cách đó framework của AppsFlyer 7 được link động mà không
nhúng vào app, nên game crash ngay khi mở. Nút **Use CocoaPods** trên trang tắt Swift
Package Manager, lưu vào `ProjectSettings/GvhProjectSettings.xml`.

Dev key nằm trong mọi app dùng AppsFlyer, không phải bí mật.

## Khởi động

Dev không tạo settings hoặc để Dev Key trống thì AppsFlyer trả `Disabled` trên cả hai target; App Store ID trống chỉ tắt iOS. Adapter chuẩn hóa khoảng trắng, ghi info có lý do tại step sau Consent và không gọi SDK; dịch vụ khác vẫn chạy. Editor vẫn preview tên/routing như thường.

Khi khóa đủ cho target, Dev chờ `AppsFlyerAnalyticsSdk.Boot.WhenReady()` trước khi gửi dữ liệu; step chạy sau Core và Consent: `init`, `enableTCFDataCollection(true)`,
`start`.
Ở nơi luật EU áp dụng, SDK đọc dữ liệu TCF mà form consent đã ghi; trên iOS người
chơi đã trả lời popup ATT, nên phiên đầu tiên có đủ cả hai.

Game cho trẻ em (`Child Directed` trong Consent) thì AppsFlyer không khởi động;
`await AnalyticsSdk.WaitUntilStartedAsync("appsflyer")` trả `ChildDirected`.
Dev `await` API Analytics để nhận lỗi native bridge hoặc dispatch; SDK hoàn tất
bridge không chứng minh server đã nhận event. Tham số null/default hoặc trùng tên
được Core từ chối theo lỗi `Check` trước khi tạo dictionary.

## Gửi gì

| Lời gọi | AppsFlyer nhận |
|---|---|
| `AnalyticsSdk.Log` | `logEvent`, giá trị tham số thành chuỗi |
| `AnalyticsSdk.LogAdRevenue` | `logAdRevenue`: mạng thắng, mediation (`admob` → GoogleAdMob, `max` → ApplovinMax, `levelplay` → IronSource, khác → Custom), tiền tệ, doanh thu; kèm `ad_unit`, `ad_type`, `placement` nếu có |
| `AnalyticsSdk.LogPurchase` | Sự kiện `af_purchase` với `af_revenue`, `af_currency`, `af_quantity`, `af_content_id`, `af_order_id` |
| `AnalyticsSdk.SetUserId` | `setCustomerUserId` |
| `AnalyticsSdk.SetUserProperty` | Không gửi; AppsFlyer không có thuộc tính người chơi |

Hai event chuẩn (doanh thu quảng cáo, giao dịch) chỉ gửi khi AppsFlyer được tick ở dòng
đó trong bảng **Standard Events** của trang Analytics. Sự kiện của game gửi tới AppsFlyer
khi ô cột AppsFlyer của sự kiện đó trong bảng **Events** được tick (mặc định tick); bỏ tick
những sự kiện chiến dịch không cần.

Dev bấm **Create AppsFlyer settings** tại trang Analytics để lưu khóa; mở trang không tự tạo asset. Settings nghiệp vụ được lưu tại `Assets/RiseOn/Analytics.AppsFlyer/Resources/`.

## Thành phần

| Thành phần | Dành cho |
|---|---|
| [AppsFlyerSink](Runtime/AppsFlyerSink.cs) | Adapter chuyển lời gọi Analytics sang SDK |
| [Trang AppsFlyer](Editor/AppsFlyerAnalyticsEditor.cs) | Dev sửa khóa và cấu hình build iOS |

## Lịch sử thay đổi

Xem [CHANGELOG.md](CHANGELOG.md).

## Profile khởi động

Dev cấu hình bật/tắt, chặn/nền, predecessor, weight, text, action lỗi và ngưỡng chậm trong **Project Settings > RiseOn > Bootstrapper**, theo từng profile. Pack chỉ khai `CreateDefaults()` và dependency bắt buộc; settings nghiệp vụ vẫn thuộc pack này.

Auto mặc định kích hoạt boot một lần từ scene đầu tiên (scene chưa gán dùng Default). Dev muốn kích hoạt chủ động tắt Auto và gọi `BootSdk.Start(BootProfiles.Gameplay)` sau khi Apply profile keys; hàm trả ngay cùng `BootRun` khi gọi lại cùng profile. Dev `await BootSdk.Completed` để chờ bước chặn hoặc gọi `WhenReady()` trên BootStep tương ứng của pack để đọc kết quả bước. Chờ trước kích hoạt hoặc bước bị tắt báo lỗi rõ; profile khác sau kích hoạt bị từ chối. Dev đọc Snapshot/Report để xem cả bước nền.

## Giấy phép

MIT, xem [LICENSE.md](LICENSE.md).
