# RiseOn.Analytics.Firebase

Firebase Analytics (Google gọi là Google Analytics) làm một dịch vụ của
[`com.riseon.analytics`](https://github.com/riseongamestudio/Analytics/blob/main/Core/README.md).

Package `com.riseon.analytics.firebase`, namespace `RiseOn.Analytics.Firebase`.

## Mục lục

- [Yêu cầu](#yêu-cầu)
- [Cài đặt](#cài-đặt)
- [Gửi gì](#gửi-gì)
- [Luật tên của Firebase](#luật-tên-của-firebase)
- [Consent](#consent)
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
| [Odin Inspector](https://odininspector.com) | Cài tay từ Asset Store | Pack không dùng Odin, nhưng mọi pack RiseOn đều cần nó, để cài đặt như nhau |
| `com.riseon.analytics` 5.0.0 | Tự cài theo `package.json` | API mà game gọi |
| `com.riseon.firebase` 6.0.0 | Tự cài theo `package.json` | Khởi động Firebase; project phải có file cấu hình Firebase của game |
| `com.google.firebase.analytics` 13.17.0 | Tự cài theo `package.json`, từ registry RiseOn | Firebase Analytics SDK |
| `com.cysharp.unitask` 2.5.11 | Tự cài theo `package.json`, từ OpenUPM | Các hàm `async` |

"Tự cài" là Package Manager tự lấy theo version từ Unity Registry và các registry khai
trong manifest, cả khi cài pack bằng git URL. Odin không có trên UPM nên phải cài vào
project trước. Thiếu Odin thì project báo một lỗi từ
`RiseOn.Analytics.Firebase.Requirements`.

Dev build Android/iOS để dùng SDK; Editor kiểm dữ liệu và preview. Desktop/WebGL vẫn build được mà không cần khóa/config mobile; adapter ghi một lỗi khi khởi tạo và không gọi SDK. Step trả NotApplicable và sink trả Unsupported cả trên WebGL; nhánh compile không tham chiếu SDK ở target đó.

Consent mode của Analytics theo UMP của `com.riseon.consent`: bật **consent mode**
trong AdMob > Privacy & messaging (xem [Consent](#consent)).

## Cài đặt

**Registry RiseOn** (khuyên dùng): thêm registry RiseOn với scope `com.riseon`,
`com.google.firebase`, và OpenUPM với scope `com.cysharp`, `com.google`, vào
`Packages/manifest.json`, rồi thêm package. Registry nào khai scope cụ thể hơn được
ưu tiên, nên các gói `com.google.firebase` lấy từ registry RiseOn dù OpenUPM khai
`com.google`. Trang cài đặt của `com.riseon.analytics` cũng có nút **Install** cho
pack này.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    {
      "name": "RiseOn",
      "url": "https://upm.riseongamestudio.com",
      "scopes": ["com.riseon", "com.google.firebase"]
    },
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": ["com.cysharp", "com.google"]
    }
  ],
  "dependencies": {
    "com.riseon.analytics.firebase": "5.0.0"
  }
}
```
<!-- /riseon:self-install -->

**Git URL**: phụ thuộc vẫn lấy theo version từ registry, nên manifest cần đủ các
registry như ví dụ trên, vì SDK Firebase chỉ có trên registry RiseOn. Rồi
*Package Manager → + → Add package from git URL*:

```
https://github.com/riseongamestudio/Analytics.git?path=/Firebase
```

**Thư mục local**:
`"com.riseon.analytics.firebase": "file:D:/path/to/Analytics/Firebase"`.

## Tổng quan

Dev cài adapter này để `AnalyticsSdk` gửi dữ liệu tới Firebase Analytics. Dev dùng `FirebaseAnalyticsSdk.Boot` trong namespace `RiseOn.Analytics.Firebase`; step Background khai Requires thật với Analytics Core, Consent và Firebase.

## Hướng dẫn nhanh

1. Dev thêm file cấu hình Firebase cho app Android/iOS theo [Firebase Core](https://github.com/riseongamestudio/Firebase/blob/main/Core/README.md).
2. Dev bật consent mode trong AdMob > Privacy & messaging theo mục [Consent](#consent).
3. Dev mở RiseOn > Analytics, chọn Firebase cho event và gọi API theo [Core](https://github.com/riseongamestudio/Analytics/blob/main/Core/README.md#dùng-trong-game).
4. Dev chỉ bật Google Play Linked khi project Firebase đã liên kết Google Play; xử lý lỗi khởi động qua Firebase Core và lỗi dispatch qua task Analytics.

## Gửi gì

| Lời gọi | Firebase nhận |
|---|---|
| `AnalyticsSdk.Log` | `LogEvent` với đúng tên và tham số |
| `AnalyticsSdk.LogAdRevenue` | Sự kiện `ad_impression`: `ad_platform` (mediation), `ad_source` (mạng thắng), `ad_format`, `ad_unit_name`, `value`, `currency` |
| `AnalyticsSdk.LogPurchase` | iOS: `LogAppleTransactionAsync(transactionId)`, vì Unity IAP 5 dùng StoreKit 2 mà Firebase không tự thấy. Android, ô **Google Play Linked** bật: không gọi gì; Firebase tự ghi giao dịch Google Play sau khi liên kết project Firebase với Google Play (Firebase console > Project settings > Integrations), gọi thêm sẽ tính trùng doanh thu. Ô đó tắt (mặc định): sự kiện `in_app_purchase` với `product_name`, `value`, `currency`, `quantity`, như tài liệu Firebase cho Unity hướng dẫn |
| `AnalyticsSdk.SetUserId`, `SetUserProperty` | `SetUserId`, `SetUserProperty` |

Hai event chuẩn (doanh thu quảng cáo, giao dịch) chỉ gửi khi Firebase Analytics được tick
ở dòng đó trong bảng **Standard Events** của trang Analytics.

Ô **Google Play Linked** nằm trong dòng Firebase Analytics ở mục Services của trang
Analytics, lưu vào `Assets/RiseOn/Analytics.Firebase/Resources/RiseOnFirebaseAnalyticsSettings.asset`.

Game chờ outcome của `FirebaseAnalyticsSdk.Boot.WhenReady()` trước khi gửi dữ liệu. Step Failed giữ exception gốc và cho Retry; Editor preview qua cùng step, không gọi Firebase native. API trước readiness nhận lỗi ngay.

## Luật tên của Firebase

Tên sự kiện sai luật thì trang Analytics báo ngay ở mục **Events** và build dừng.
Khi dev `await Log`, task fault ở mọi loại build khi gặp (theo tài liệu
`FirebaseAnalytics.Event`):

- Tên sự kiện và tên tham số: 1–40 ký tự chữ, số hoặc `_`, bắt đầu bằng chữ,
  không bắt đầu bằng `firebase_`, `google_`, `ga_`.
- Tên sự kiện Firebase giữ riêng (`first_open`, `session_start`, `error`…).
- Quá 25 tham số, chuỗi dài hơn 100 ký tự, một tham số xuất hiện hai lần.

Dev đặt thuộc tính bằng tên 1–24 ký tự bắt đầu bằng chữ, tránh các tiền tố trên và
`first_open_time`, `first_visit_time`, `last_deep_link_referrer`, `user_id`,
`first_open_after_install`. Giá trị tối đa 36 ký tự; `null` xóa thuộc tính.
Tên hoặc giá trị sai làm lời gọi fault trước khi tới SDK; tham số default/null/trùng
cũng được `Check` báo thành lỗi dữ liệu.

## Consent

Dev bật consent mode trong AdMob trước khi chạy app. Dev cần Firebase sẵn sàng trước lần UMP đầu thì cấu hình Consent chạy sau Firebase trên trang Bootstrapper; adapter chỉ chạy sau cả ba prerequisite của nó. Dev xử lý startup/recovery qua Bootstrapper, không gọi PopResultAsync hoặc đăng ký gate runtime.

Pack không gọi `SetConsent`. Ở nơi luật EU áp dụng, UMP tự cập nhật consent mode
của Analytics khi consent mode bật trong AdMob (Android cần UMP từ 3.2.0, iOS từ
3.0.0; `com.riseon.consent` dùng Android 4.0.0, iOS 3.1). Nơi khác, Analytics dùng
mặc định là được phép.

Dev bấm **Create Firebase settings** tại trang Analytics khi cần chỉnh Google Play Linked; mở trang không tạo asset. Settings nghiệp vụ được lưu tại `Assets/RiseOn/Analytics.Firebase/Resources/`.

## Thành phần

| Thành phần | Dành cho |
|---|---|
| [FirebaseAnalyticsSink](Runtime/FirebaseAnalyticsSink.cs) | Tác giả adapter đọc cách chuyển dữ liệu sau Boot |
| [Trang Firebase Analytics](Editor/FirebaseAnalyticsEditor.cs) | Dev cấu hình liên kết Google Play |

## Lịch sử thay đổi

Xem [CHANGELOG.md](CHANGELOG.md).

## Profile khởi động

Dev cấu hình bật/tắt, chặn/nền, predecessor, weight, text, action lỗi và ngưỡng chậm trong **Project Settings > RiseOn > Bootstrapper**, theo từng profile. Pack chỉ khai `CreateDefaults()` và dependency bắt buộc; settings nghiệp vụ vẫn thuộc pack này.

Auto mặc định kích hoạt boot một lần từ scene đầu tiên (scene chưa gán dùng Default). Dev muốn kích hoạt chủ động tắt Auto và gọi `BootSdk.Start(BootProfiles.Gameplay)` sau khi Apply profile keys; hàm trả ngay cùng `BootRun` khi gọi lại cùng profile. Dev `await BootSdk.Completed` để chờ bước chặn hoặc gọi `WhenReady()` trên BootStep tương ứng của pack để đọc kết quả bước. Chờ trước kích hoạt hoặc bước bị tắt báo lỗi rõ; profile khác sau kích hoạt bị từ chối. Dev đọc Snapshot/Report để xem cả bước nền.

## Giấy phép

MIT, xem [LICENSE.md](LICENSE.md).
