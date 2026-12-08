# Lịch sử thay đổi

Mọi thay đổi đáng kể của `com.riseon.analytics.appsflyer` được ghi ở đây. Định dạng theo
[Keep a Changelog](https://keepachangelog.com/vi/1.1.0/), đánh số theo
[Semantic Versioning](https://semver.org/lang/vi/).

## [Unreleased]

## [4.0.0] - 2026-12-08


### Thay đổi

- Dev cấu hình lịch boot theo profile của Bootstrapper 4.0.0; pack khai mặc định qua `CreateDefaults()` và giữ cấu hình nghiệp vụ riêng.
- Consumer nhận lỗi rõ khi chờ trước kích hoạt hoặc khi profile tắt step; dependency RiseOn khớp các version đã kiểm trong sandbox local.

## [3.0.1] - 2026-12-07

### Thay đổi

- Developer cài Bootstrapper 3.0.1 theo bảng README.

## [3.0.0] - 2026-12-06

- Dev dùng `AppsFlyerAnalyticsSdk.Boot` (Background), Requires Core và Consent; dev chờ outcome Boot trước dispatch. Khóa trống trả Disabled; lỗi kỹ thuật giữ nguyên trong Failed.
- Dev build desktop/WebGL mà không cấu hình mobile; mỗi pack ghi một lỗi tại khởi tạo, không chặn prebuild và không gọi SDK native.
- Dev tạo settings bằng nút tại `Assets/RiseOn/Analytics.AppsFlyer/Resources/`; dev tự chuyển asset cũ từ `Assets/RiseOn/Resources/` bằng Project window, giữ `.meta`. Mở trang không tạo hoặc di chuyển asset.
- Dev cài `com.riseon.analytics` tối thiểu 4.0.0, `com.riseon.consent` tối thiểu 5.0.0, `com.riseon.bootstrapper` tối thiểu 3.0.0.


## [2.0.2] - 2026-12-03

### Sửa

- Dev tra bảng phụ thuộc trong README của AppsFlyer và README gốc dùng Analytics Core tối thiểu 3.0.1, khớp `package.json` và hướng dẫn nâng cấp.

## [2.0.1] - 2026-12-03

### Đổi

- Dev nâng `com.riseon.analytics` lên tối thiểu 3.0.1 để Edit mở mục Services khi mục này đang gập; API và dữ liệu settings giữ nguyên.

### Sửa

- Dev bấm Create and Edit ở lỗi thiếu Dev Key hoặc App Store ID để tạo settings rồi mở Services → AppsFlyer và focus đúng ô; khi asset đã có, dev dùng Edit. Trang chỉ thu thập lỗi thì không tạo asset.

## [2.0.0] - 2026-12-03

### Đồng bộ chung

- Người dùng mở tài liệu package anh em qua liên kết GitHub đầy đủ khi đọc README trong tarball cài độc lập.

- Người bảo trì dùng launcher, checklist và workflow lint/release cùng revision UPM có kiểm SHA/digest. Dev chạy `python tools/riseon.py check` theo CONTRIBUTING; repo nguồn giữ tooling ngoài archive package.

- Người bảo trì dùng feature define riêng `ANALYTICS_APPSFLYER_SUPPORT_EDM_SPM` cho kiểm cấu hình Swift Package Manager; không dùng define chung giữa các pack.

### Đồng bộ chung

- Người dùng tra repository nguồn từ metadata package và cài đúng version của manifest trong ví dụ README. Người bảo trì kiểm bytes C# trong worktree, Git blob và archive trước khi phát hành; version giữ nguyên tới bước phát hành.

### Đổi

- Dev nâng `com.riseon.analytics` lên tối thiểu 3.0.0 và `await` API Analytics để nhận lỗi startup/native. Adapter dùng contract sink mới; `ChildDirected` là kết quả chính sách riêng, lỗi kỹ thuật làm task fault.
- Dev chỉ build Android/iOS; Editor giữ kiểm dữ liệu và preview.

### Sửa

- Người bảo trì đọc helper chỉ dùng bởi một hàm ngay cuối hàm đó dưới dạng `static local function`; helper dùng chung giữ ở cấp class.
- Dev gửi tham số null/default hoặc trùng tên nhận lỗi từ `Check` trước khi tạo dictionary; không tự chọn một giá trị để bỏ qua lỗi trùng.
- Bootstrap có `AlwaysLinkAssembly`; Alt+click Services truyền tới cây settings của adapter; field Editor dùng `nameof` và giữ nguyên serialized key.

## [1.0.3] - 2026-11-26

### Thêm

- Trang Analytics chặn sự kiện của game tên `af_purchase` khi AppsFlyer đang nhận
  dòng Purchase của bảng Standard Events và sự kiện đó gửi tới AppsFlyer.
- Build iOS dừng khi External Dependency Manager lấy thư viện iOS qua Swift Package
  Manager, vì cách đó làm game crash ngay khi mở; nút **Use CocoaPods** trên trang
  Analytics tắt nó.

### Đổi

- Cột của AppsFlyer trong bảng Events, Standard Events của trang Analytics có logo
  AppsFlyer.
- Phụ thuộc lên bản phát hành cùng đợt: `com.riseon.analytics` 2.0.0.

## [1.0.2] - 2026-11-20

### Đổi

- Cần Unity 6000.3, bản đang dùng để phát triển, thay cho 6000.0 chưa từng được thử:
  `package.json` ghi `unity`, nên Package Manager không cài pack vào project Unity cũ
  hơn.
- Phụ thuộc RiseOn lên bản phát hành cùng đợt: `com.riseon.analytics` 1.0.2.

## [1.0.1] - 2026-11-20

### Sửa

- Project chưa có Odin Inspector: mọi assembly của pack dùng Odin được bỏ qua, và chỉ còn một lỗi
  nói pack cần Odin; trước đó project báo thêm hàng loạt lỗi compile khó hiểu.

## [1.0.0] - 2026-11-20

Bản đầu tiên.