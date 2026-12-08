# Lịch sử thay đổi

Mọi thay đổi đáng kể của `com.riseon.analytics.firebase` được ghi ở đây. Định dạng theo
[Keep a Changelog](https://keepachangelog.com/vi/1.1.0/), đánh số theo
[Semantic Versioning](https://semver.org/lang/vi/).

## [Unreleased]

## [5.0.0] - 2026-12-08


### Thay đổi

- Dev cấu hình lịch boot theo profile của Bootstrapper 4.0.0; pack khai mặc định qua `CreateDefaults()` và giữ cấu hình nghiệp vụ riêng.
- Consumer nhận lỗi rõ khi chờ trước kích hoạt hoặc khi profile tắt step; dependency RiseOn khớp các version đã kiểm trong sandbox local.

## [4.0.1] - 2026-12-07

### Thay đổi

- Developer cài Bootstrapper 3.0.1 theo bảng README.

## [4.0.0] - 2026-12-06

- Dev dùng `FirebaseAnalyticsSdk.Boot` (Background), Requires Core, Consent và Firebase; dev bỏ gate/PopResultAsync và chờ outcome Boot trước dispatch.
- Dev build desktop/WebGL mà không cấu hình mobile; mỗi pack ghi một lỗi tại khởi tạo, không chặn prebuild và không gọi SDK native.
- Dev tạo settings bằng nút tại `Assets/RiseOn/Analytics.Firebase/Resources/`; dev tự chuyển asset cũ từ `Assets/RiseOn/Resources/` bằng Project window, giữ `.meta`. Mở trang không tạo hoặc di chuyển asset.
- Dev cài `com.riseon.analytics` tối thiểu 4.0.0, `com.riseon.firebase` tối thiểu 5.0.0, `com.riseon.consent` tối thiểu 5.0.0, `com.riseon.bootstrapper` tối thiểu 3.0.0.


## [3.0.0] - 2026-12-03

### Đồng bộ chung

- Người dùng mở tài liệu package anh em qua liên kết GitHub đầy đủ khi đọc README trong tarball cài độc lập.

- Người bảo trì dùng launcher, checklist và workflow lint/release cùng revision UPM có kiểm SHA/digest. Dev chạy `python tools/riseon.py check` theo CONTRIBUTING; repo nguồn giữ tooling ngoài archive package.

- Người dùng tra repository nguồn từ metadata package và cài đúng version của manifest trong ví dụ README. Người bảo trì kiểm bytes C# trong worktree, Git blob và archive trước khi phát hành; version giữ nguyên tới bước phát hành.

### Đổi

- Dev nâng `com.riseon.analytics` và `com.riseon.firebase` lên tối thiểu 3.0.0, `await` API Analytics để xử lý lỗi; adapter dùng contract sink mới, không có shim.
- Dev chỉ build Android/iOS. Adapter đăng ký Consent pre-request gate chờ Firebase khởi tạo thành công trước UMP, không thêm dependency ngược từ Consent tới Firebase.

### Sửa

- Người bảo trì đọc helper chỉ dùng bởi một hàm ngay cuối hàm đó dưới dạng `static local function`; helper dùng chung giữ ở cấp class.
- Dev truyền default/null/trùng tham số được nhận lỗi dữ liệu qua `Check`, không gặp null dereference.
- Dev đặt user property được kiểm thêm năm tên Firebase giữ chỗ; giá trị null vẫn xóa thuộc tính hợp lệ. Lỗi validation/native trả về caller thay vì chỉ log.
- Bootstrap Firebase Analytics có `AlwaysLinkAssembly`; Alt+click Services truyền tới cây settings của adapter.

## [2.1.0] - 2026-11-28

### Thêm

- WebGL: game build được mà không phải gỡ pack. Bản build WebGL không có dịch vụ Firebase
  Analytics, vì SDK Firebase cho Unity không có bản WebGL.

### Đổi

- Phụ thuộc `com.riseon.firebase` 2.0.0, bản major: game gọi `FirebaseInit` cần xem
  CHANGELOG của gói đó. Phụ thuộc `com.riseon.analytics` 2.1.0.

## [2.0.0] - 2026-11-26

### Đổi

- Giao dịch Android: pack giờ log `in_app_purchase` cho mỗi giao dịch, trừ khi ô mới
  **Google Play Linked** (dòng Firebase Analytics ở mục Services của trang Analytics,
  tắt sẵn) được bật; bản 1.0.2 không gửi gì trên Android. Game có project Firebase đã
  liên kết Google Play (Firebase console > Project settings > Integrations) thì bật ô
  này khi nâng cấp, không thì doanh thu bị đếm hai lần.
- Ô đó lưu vào asset mới `Assets/RiseOn/Resources/RiseOnFirebaseAnalyticsSettings.asset`;
  asset nằm ngoài thư mục `Resources` thì trang báo lỗi và build dừng.
- Trên trang Analytics, dịch vụ tên là Firebase Analytics thay cho Google Analytics, theo
  tên package, và cột của nó trong bảng Events, Standard Events có logo Firebase.
- Phụ thuộc lên bản phát hành cùng đợt: `com.riseon.analytics` 2.0.0, `com.riseon.firebase`
  1.0.3.

## [1.0.2] - 2026-11-20

### Đổi

- Cần Unity 6000.3, bản đang dùng để phát triển, thay cho 6000.0 chưa từng được thử:
  `package.json` ghi `unity`, nên Package Manager không cài pack vào project Unity cũ
  hơn.
- Phụ thuộc RiseOn lên bản phát hành cùng đợt: `com.riseon.analytics` 1.0.2,
  `com.riseon.firebase` 1.0.2.

## [1.0.1] - 2026-11-20

### Sửa

- Project chưa có Odin Inspector: mọi assembly của pack dùng Odin được bỏ qua, và chỉ còn một lỗi
  nói pack cần Odin; trước đó project báo thêm hàng loạt lỗi compile khó hiểu.

## [1.0.0] - 2026-11-20

Bản đầu tiên.