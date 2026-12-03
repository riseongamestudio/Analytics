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
| Unity 6000.3 | | Bản đang dùng để phát triển |
| [Odin Inspector](https://odininspector.com) | Cài tay từ Asset Store | Các mục của AppsFlyer trên trang Analytics |
| `com.riseon.analytics` 3.0.0 | Tự cài theo `package.json` | API mà game gọi |
| `appsflyer-unity-plugin` 7.0.2 | Tự cài theo `package.json`, từ registry RiseOn | AppsFlyer SDK |
| `com.cysharp.unitask` 2.5.11 | Tự cài theo `package.json`, từ OpenUPM | Các hàm `async` |

"Tự cài" là Package Manager tự lấy theo version từ Unity Registry và các registry khai
trong manifest, cả khi cài pack bằng git URL. Odin không có trên UPM nên phải cài vào
project trước. Thiếu Odin thì project báo một lỗi từ
`RiseOn.Analytics.AppsFlyer.Requirements`.

Dev chỉ build Android/iOS; Editor kiểm dữ liệu và preview, không khởi động SDK native.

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
    "com.riseon.analytics.appsflyer": "2.0.1"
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

Dev cài adapter này để `AnalyticsSdk` gửi sự kiện và doanh thu tới AppsFlyer. Adapter dùng consent chung trước khi khởi động; dev cấu hình Dev Key và App Store ID tại trang Analytics.

## Hướng dẫn nhanh

1. Dev cài Analytics Core và adapter này, rồi mở Project Settings > RiseOn > Analytics.
2. Dev điền Dev Key và App Store ID trong Services > AppsFlyer; sửa các lỗi đầu trang trước khi build.
3. Dev khai báo event, bấm Apply, rồi gọi và `await AnalyticsSdk.Log(...)` theo [hướng dẫn Core](https://github.com/riseongamestudio/Analytics/blob/main/Core/README.md#dùng-trong-game).
4. Dev theo dõi `await AnalyticsSdk.WaitUntilStartedAsync("appsflyer")` và xử lý lỗi task; `ChildDirected` cho biết dịch vụ chủ động không chạy cho trẻ em.

## Cài đặt của project

Nằm trong dòng **AppsFlyer** của mục **Services**, trang Project Settings > RiseOn >
Analytics, lưu vào `Assets/RiseOn/Resources/RiseOnAppsFlyerSettings.asset`; Inspector
của asset chỉ có nút mở trang đó:

| Mục | Ý nghĩa |
|---|---|
| Dev Key | AppsFlyer > App settings > Dev key, chung cho hai nền tảng. Trống thì build dừng |
| App Store ID | Phần số trong link App Store, không có chữ `id`. Trống hoặc có ký tự khác số thì build iOS dừng |
| SDK Log | Log riêng của SDK AppsFlyer, chỉ trong Development Build |

Build iOS còn dừng khi External Dependency Manager (từ 1.2.187) lấy thư viện iOS qua
Swift Package Manager: theo cách đó framework của AppsFlyer 7 được link động mà không
nhúng vào app, nên game crash ngay khi mở. Nút **Use CocoaPods** trên trang tắt Swift
Package Manager, lưu vào `ProjectSettings/GvhProjectSettings.xml`.

Dev key nằm trong mọi app dùng AppsFlyer, không phải bí mật.

## Khởi động

Tự chạy, sau khi luồng consent xong: `init`, `enableTCFDataCollection(true)`,
`start`.
Ở nơi luật EU áp dụng, SDK đọc dữ liệu TCF mà form consent đã ghi; trên iOS người
chơi đã trả lời popup ATT, nên phiên đầu tiên có đủ cả hai.

Game cho trẻ em (`Child Directed` trong Consent) thì AppsFlyer không khởi động;
`await AnalyticsSdk.WaitUntilStartedAsync("appsflyer")` trả `ChildDirected`.
Dev `await` API Analytics để nhận lỗi key, native bridge hoặc dispatch; SDK hoàn tất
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

## Thành phần

| Thành phần | Dành cho |
|---|---|
| [AppsFlyerSink](Runtime/AppsFlyerSink.cs) | Adapter chuyển lời gọi Analytics sang SDK |
| [Trang AppsFlyer](Editor/AppsFlyerAnalyticsEditor.cs) | Dev sửa khóa và cấu hình build iOS |

## Lịch sử thay đổi

Xem [CHANGELOG.md](CHANGELOG.md).

## Giấy phép

MIT, xem [LICENSE.md](LICENSE.md).