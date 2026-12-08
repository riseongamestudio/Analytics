# Lịch sử thay đổi

Mọi thay đổi đáng kể của `com.riseon.analytics` được ghi ở đây. Định dạng theo
[Keep a Changelog](https://keepachangelog.com/vi/1.1.0/), đánh số theo
[Semantic Versioning](https://semver.org/lang/vi/).

## [Unreleased]

## [5.0.0] - 2026-12-08


### Thay đổi

- Dev cấu hình lịch boot theo profile của Bootstrapper 4.0.0; pack khai mặc định qua `CreateDefaults()` và giữ cấu hình nghiệp vụ riêng.
- Consumer nhận lỗi rõ khi chờ trước kích hoạt hoặc khi profile tắt step; dependency RiseOn khớp các version đã kiểm trong sandbox local.

## [4.0.2] - 2026-12-08

### Sửa

- Người bảo trì dùng Utils 6.0.0 cho helper test và điều phối rename dùng chung; không còn bản sao FileGuard hoặc compiler runner trong pack.


## [4.0.1] - 2026-12-07

### Thay đổi

- Developer cài Bootstrapper 3.0.1 và Utils 5.1.3 theo bảng README; Utils 5.1.3 chạy phân tích CodeRename của nút Apply event names trong thời hạn.
- Developer có Boot Analytics Failed kèm Retry, hoặc một adapter báo Failed rồi Retry, thấy lỗi đó đúng một lần; doanh thu IAP/Ads đang chờ Core và người chờ `Ready` vẫn nhận exception.

## [4.0.0] - 2026-12-06

- Dev dùng bridge IAP/Ads mặc định để giữ doanh thu trong lúc Core/Consent hoặc adapter chưa sẵn sàng; mỗi adapter Started nhận một lần, lỗi/hủy có nguyên nhân và nội dung doanh thu. API game vẫn báo lỗi sớm; bridge không tự retry lời gọi lỗi hoặc lưu qua phiên.
- Dev vẫn Revert/Discard tên event trùng, rỗng hoặc sai định dạng; Apply và refactor bị chặn riêng khi validation lỗi. Rời trang báo lỗi tên và cho Discard/Keep; Discard không sửa scripts hoặc standard-event settings.

- Dev thay startup tự động và hàng đợi bằng `AnalyticsSdk.Boot` sau Consent và BootStep của từng adapter; API gọi trước readiness nhận lỗi ngay. Dev xử lý startup/recovery qua Bootstrapper.
- Dev build desktop/WebGL mà không cấu hình mobile; mỗi pack ghi một lỗi tại khởi tạo, không chặn prebuild và không gọi SDK native.
- Dev import asset giữ nguyên additionalfile và ID; dev mở trang để chọn Apply hoặc Refactor thay vì tự ghi catalog khi import.
- Dev tạo settings bằng nút tại `Assets/RiseOn/Analytics/Resources/`; dev tự chuyển asset cũ từ `Assets/RiseOn/Resources/` bằng Project window, giữ `.meta`. Mở trang không tạo hoặc di chuyển asset.
- Dev bấm Apply event names chỉ ghi tên/catalog; Preview xem usages và Refactor sửa source riêng. Revert event edits chỉ khôi phục authoring chưa Apply; rời trang có hộp Apply/Discard nói đúng phạm vi. Dev chuyển additionalfile cũ vào `Assets/RiseOn/Analytics/Generated/` trước khi Apply để không có hai catalog; tool không tự chuyển.
- Dev cài `com.riseon.consent` tối thiểu 5.0.0, `com.riseon.utils` tối thiểu 5.1.1, `com.riseon.bootstrapper` tối thiểu 3.0.0.


## [3.0.2] - 2026-12-04

### Bảo trì

- Người bảo trì đọc helper `LoadApplied` ngay cuối `RevertProblem` dưới dạng static local; Revert vẫn tạo snapshot độc lập cho mỗi lần khôi phục.
- Người bảo trì đọc `Sends` với thân khối và dùng tên hằng `Message`/`Least` theo PascalCase; định tuyến sự kiện và bố cục trang cài đặt giữ nguyên.

## [3.0.1] - 2026-12-03

### Sửa

- Dev dùng Revert nhiều lần để khôi phục cùng baseline của sự kiện, gồm ID, mô tả và định tuyến từng dịch vụ; sửa sau Revert và Undo/Redo giữ snapshot độc lập.
- Dev bấm Edit ở lỗi cấu hình dịch vụ để mở cả mục Services khi mục này đang gập.

## [3.0.0] - 2026-12-03

### Đồng bộ chung

- Người dùng mở tài liệu package anh em qua liên kết GitHub đầy đủ khi đọc README trong tarball cài độc lập.

- Người bảo trì tạo script trong assembly tích hợp Ads/IAP với root namespace khớp tên assembly; namespace tường minh của API hiện có giữ nguyên.

- Người bảo trì dùng launcher, checklist và workflow lint/release cùng revision UPM có kiểm SHA/digest. Dev chạy `python tools/riseon.py check` theo CONTRIBUTING; repo nguồn giữ tooling ngoài archive package.

- Người dùng tra repository nguồn từ metadata package và cài đúng version của manifest trong ví dụ README. Người bảo trì kiểm bytes C# trong worktree, Git blob và archive trước khi phát hành; version giữ nguyên tới bước phát hành.

### Đổi

- Dev gọi `await AnalyticsSdk.Log/LogAdRevenue/LogPurchase/SetUserId/SetUserProperty` để nhận lỗi ở mọi build. Lời gọi chờ startup giữ snapshot tham số; giới hạn 1000 lời gọi chưa hoàn tất từ chối lời gọi mới thay vì bỏ lời gọi cũ.
- Dev viết sink đổi `StartAsync` sang `UniTask<AnalyticsStartResult>`; dùng `Started` hoặc chính sách `ChildDirected`, throw lỗi kỹ thuật. Mọi hàm dispatch và `ApplyConsent` trả `UniTask`; hai hàm revenue nhận struct theo giá trị, bỏ `in` ở implementation.
- Dev theo dõi startup bằng `WaitUntilStartedAsync(id)`; lỗi đến task startup và các caller đang chờ. Cầu nối Ads/IAP và consent chuyển lỗi tới `UniTaskScheduler.UnobservedTaskException`; dev xử lý tại bộ giám sát lỗi của game.
- Dev build player chỉ trên Android/iOS; target khác dừng build. Editor giữ kiểm dữ liệu và Console preview.
- Dev nâng dependency `com.riseon.utils` và `com.riseon.consent` lên tối thiểu 3.0.0; xem migration của từng gói. Version package và documentationUrl giữ tới bước phát hành.
- Dev đổi tên event bằng Preview renames → Refactor AnalyticsEvent → Apply; Apply/import chỉ ghi file event, không tự sửa caller. Refactor dùng symbol và kiểm source chưa đổi từ preview.

### Sửa

- Người bảo trì đọc `AnalyticsSettingsProvider.Find()` với thân khối thống nhất cùng các method bên cạnh.
- Người bảo trì đọc helper chỉ dùng bởi một hàm ngay cuối hàm đó dưới dạng `static local function`; helper dùng chung giữ ở cấp class.
- Dev chỉ gửi event tới một dịch vụ thì trang chỉ áp luật tên của dịch vụ đó; identifier C# vẫn luôn được kiểm.
- Dev Alt+click Services hoặc dòng dịch vụ để đồng bộ cây con; adapter tùy biến truyền callback `expand` cho `AnalyticsEditor.RegisterService`.
- Dev xóa event đang dùng được xem source/asset/scene usage và chọn xác nhận trước khi Undo của bảng xóa dòng.
- Các assembly cầu nối Ads/IAP có `AlwaysLinkAssembly`; field dùng bởi Editor tham chiếu qua `nameof`, giữ nguyên serialized key.

## [2.1.0] - 2026-11-28

### Thêm

- WebGL và bản build desktop: game build được mà không phải gỡ pack. Trên nền tảng ngoài
  Android và iOS, mỗi dịch vụ ghi một lỗi lúc khởi động rồi bỏ mọi lời gọi tới nó, thay
  vì khởi động dịch vụ.

### Đổi

- Phụ thuộc `com.riseon.consent` 2.1.0, bản build được cho WebGL. Consent 2.0.0 là bản
  major: game đang dùng Consent 1.x cần xem CHANGELOG của gói đó.

## [2.0.1] - 2026-11-27

### Sửa

- Bảng **Standard Events** trên trang settings: khi tiêu đề cột đổi giữa nằm ngang và
  nằm dọc, trang vẽ lại ngay thay vì đứng ở bố cục cũ tới khi di chuột.
- Phụ thuộc `com.riseon.utils` 2.1.0.

## [2.0.0] - 2026-11-26

### Thêm

- `AnalyticsSdk.Log(event, name, value)` cho sự kiện một tham số, với giá trị chuỗi,
  số nguyên hoặc số thực.
- Bảng **Standard Events** trên trang settings: mỗi dịch vụ, và Console của Editor,
  nhận event chuẩn Ad Revenue và Purchase hay không. Trước đó mọi dịch vụ luôn nhận.
  Enum `AnalyticsStandardEvent` liệt kê các dòng.
- Trang báo đỏ khi một sự kiện của game trùng tên event chuẩn của một dịch vụ đang
  nhận dòng đó, và sự kiện đó gửi tới dịch vụ đó, vì sẽ bị đếm hai lần.
- `AnalyticsEditor.RegisterService` nhận `standardEvents`, và `icon` làm đầu cột của dịch vụ
  trong hai bảng; AppsFlyer và Firebase Analytics có sẵn logo.
- Doanh thu quảng cáo tự gửi từ pack Ads mang `placement` của lần hiện (`AdImpression.Placement`):
  placement game truyền cho ad full-screen tới các dịch vụ nhận nó, như AppsFlyer. Phần nối
  với pack Ads chỉ bật với `com.riseon.ads` 3.0.0 trở lên; project còn Ads 2.0.0 thì doanh
  thu quảng cáo không tự gửi tới khi nâng Ads.

### Đổi

- Lời gọi `Log` truyền hai tham số viết tắt, như `Log(e, new("a", 1), new("b", 2))`, không
  còn compile (CS0121): viết `new AnalyticsParameter("a", 1)`. Một tham số, hay ba trở lên,
  vẫn viết tắt được.
- Mục **Events** thành bảng: mỗi dòng một sự kiện, mỗi cột một dịch vụ như bảng
  Standard Events, tick ở ô nào thì dịch vụ đó nhận sự kiện đó. Ô **Events: All /
  Selected** và list riêng trong từng dịch vụ ở mục Services bỏ. Asset cũ mất lựa chọn
  đó (trường `sinkEvents`), nên mọi dịch vụ nhận mọi sự kiện cho tới khi bỏ tick lại
  trong bảng.
- Dòng Editor ở mục Services bỏ, cùng ô Log in Editor (trường `logInEditor`): Console in
  dòng nào thì do ô cột Editor của dòng đó. Asset từng tắt Log in Editor thì Console in
  lại, tới khi bỏ tick cột Editor.
- Mục **Integrations** bỏ: hai ô Ad Revenue from Ads, Purchases from IAP chuyển vào bảng
  Standard Events, sau các cột ở dòng Ad Revenue và Purchase, đổi tên thành **Link RiseOn
  Ads** và **Link RiseOn Iap**. Giá trị đã lưu giữ nguyên.
- Phụ thuộc RiseOn lên bản phát hành cùng đợt: `com.riseon.utils` 2.0.0.

## [1.0.2] - 2026-11-20

### Đổi

- Cần Unity 6000.3, bản đang dùng để phát triển, thay cho 6000.0 chưa từng được thử:
  `package.json` ghi `unity`, nên Package Manager không cài pack vào project Unity cũ
  hơn.
- Phụ thuộc RiseOn lên bản phát hành cùng đợt: `com.riseon.consent` 1.0.2,
  `com.riseon.utils` 1.0.18.

## [1.0.1] - 2026-11-20

### Sửa

- Project chưa có Odin Inspector: mọi assembly của pack dùng Odin được bỏ qua, và chỉ còn một lỗi
  nói pack cần Odin; trước đó project báo thêm hàng loạt lỗi compile khó hiểu.

## [1.0.0] - 2026-11-20

Bản đầu tiên.