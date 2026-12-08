# RiseOn.Analytics

Dev dùng API static `AnalyticsSdk` để gửi sự kiện, doanh thu và thuộc tính người chơi tới các dịch vụ đã cài. Dev cài Bootstrapper để chạy Core và adapter qua các BootStep có prerequisite rõ ràng.

Package `com.riseon.analytics`, namespace `RiseOn.Analytics`.

## Mục lục

- [Yêu cầu](#yêu-cầu)
- [Cài đặt](#cài-đặt)
- [Dùng trong game](#dùng-trong-game)
- [Cài đặt của project](#cài-đặt-của-project)
- [Sự kiện](#sự-kiện)
- [Khi có lỗi](#khi-có-lỗi)
- [Viết dịch vụ mới](#viết-dịch-vụ-mới)
- [Tổng quan](#tổng-quan)
- [Hướng dẫn nhanh](#hướng-dẫn-nhanh)
- [Thành phần](#thành-phần)
- [Lịch sử thay đổi](#lịch-sử-thay-đổi)
- [Giấy phép](#giấy-phép)

## Yêu cầu

| Phụ thuộc | Cách có | Dùng cho |
|---|---|---|
| `com.riseon.bootstrapper` 4.0.0 | Tự cài theo `package.json` | Dev cấu hình và theo dõi các BootStep |
| Unity 6000.3 | | Bản đang dùng để phát triển |
| [Odin Inspector](https://odininspector.com) | Cài tay từ Asset Store | Các mục của trang cài đặt |
| `com.riseon.consent` 6.0.0 | Tự cài theo `package.json` | Dịch vụ nào cần (AppsFlyer) chờ người chơi trả lời form consent và popup ATT; người chơi đổi lựa chọn sau đó thì dịch vụ được báo |
| `com.riseon.utils` 6.0.0 | Tự cài theo `package.json` | Các mục của trang cài đặt |
| `com.cysharp.unitask` 2.5.11 | Tự cài theo `package.json`, từ OpenUPM | Các hàm `async` |
| Ít nhất một dịch vụ | [`com.riseon.analytics.firebase`](https://github.com/riseongamestudio/Analytics/blob/main/Firebase/README.md) (Firebase Analytics) hoặc [`com.riseon.analytics.appsflyer`](https://github.com/riseongamestudio/Analytics/blob/main/AppsFlyer/README.md) (AppsFlyer): nút **Install** trên thanh của dịch vụ ở trang cài đặt, hoặc thêm vào manifest | Nơi sự kiện được gửi tới |

"Tự cài" là Package Manager tự lấy theo version từ Unity Registry và các registry khai
trong manifest, cả khi cài pack bằng git URL. Odin không có trên UPM nên phải cài vào
project trước. Thiếu Odin thì project báo một lỗi từ `RiseOn.Analytics.Requirements`.

Dev build Android/iOS để gửi analytics. Desktop/WebGL vẫn build được mà không cần cấu hình dịch vụ mobile; Core và mỗi adapter ghi một lỗi lúc khởi tạo, không gửi dữ liệu. Mỗi step trả `NotApplicable`; startup của sink trả `Unsupported`, kể cả Firebase trên WebGL.
Editor cho phép kiểm dữ liệu và ghi Console, không gọi SDK native.

## Cài đặt

**Registry RiseOn** (khuyên dùng): thêm registry RiseOn với scope `com.riseon`, và
OpenUPM với scope `com.cysharp`, `com.google` (UniTask, External Dependency Manager
của `com.riseon.consent`), vào `Packages/manifest.json`, rồi thêm package:

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    {
      "name": "RiseOn",
      "url": "https://upm.riseongamestudio.com",
      "scopes": ["com.riseon"]
    },
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": ["com.cysharp", "com.google"]
    }
  ],
  "dependencies": {
    "com.riseon.analytics": "5.0.0"
  }
}
```
<!-- /riseon:self-install -->

**Git URL**: phụ thuộc vẫn lấy theo version từ registry, nên manifest cần OpenUPM như ví
dụ trên; `com.riseon.utils` và `com.riseon.consent` lấy từ registry RiseOn, hoặc cài
bằng git URL trước theo thứ tự này. Rồi *Package Manager → + → Add package from git
URL*:

```
https://github.com/riseongamestudio/Analytics.git?path=/Core
```

**Thư mục local**: `"com.riseon.analytics": "file:D:/path/to/Analytics/Core"`.

## Tổng quan

Dev để `AnalyticsSdk.Boot` chạy sau `ConsentSdk.Boot`. Dev dùng `FirebaseAnalyticsSdk.Boot` và `AppsFlyerAnalyticsSdk.Boot` từ namespace adapter tương ứng; Firebase còn yêu cầu `FirebaseInit.Boot`. Các step Analytics mặc định Background. Game chờ các step cần dùng bằng `WhenReady()` và xử lý outcome trước khi gửi dữ liệu; gọi trước readiness nhận lỗi ngay, không xếp hàng. Dev cấu hình stage/progress/recovery trên trang Bootstrapper và cấu hình event tại Project Settings > RiseOn > Analytics.

## Hướng dẫn nhanh

<a id="dùng-trong-game"></a>

```csharp
await AnalyticsSdk.Log(AnalyticsEvent.level_complete);
await AnalyticsSdk.Log(AnalyticsEvent.level_fail, "level_id", "w1_l3");
await AnalyticsSdk.Log(AnalyticsEvent.level_start, new AnalyticsParameter("level_id", "w1_l3"), new AnalyticsParameter("retry", 2));
await AnalyticsSdk.SetUserProperty("cohort", "b");
```

- Sự kiện khai báo ở mục **Events** của trang cài đặt; bấm **Apply event names** thì mỗi tên
  thành một thành viên của enum `AnalyticsEvent` (xem [Sự kiện](#sự-kiện)).
- Tham số có ba kiểu: chuỗi, số nguyên, số thực. Số luôn gửi theo dạng
  `InvariantCulture`, không phụ thuộc ngôn ngữ máy.
- Một tham số thì truyền thẳng tên và giá trị. Đúng hai tham số thì phải viết
  `new AnalyticsParameter(...)`: viết tắt `new(...)` thì C# không biết chọn hàm nào
  và báo lỗi CS0121. Ba tham số trở lên thì viết tắt được.
- Gọi từ thread của Unity.
- Game chờ Core và các adapter nhận outcome cho phép chạy trước khi gửi; lời gọi trước readiness trả lỗi rõ. Dev xử lý Failed bằng Retry của Bootstrapper. SDK native không có API hủy startup nên attempt đang chạy chờ SDK trả lời, không khởi tạo thêm attempt song song.
- Dev gọi các hàm trong một hàm `async UniTask`, `await` task và xử lý lỗi tại luồng gọi.
  `Log` chụp bản sao tham số trước khi kiểm và dispatch; dev có thể dùng lại mảng sau lời gọi.
- Dev theo dõi khởi động bằng `await AnalyticsSdk.WaitUntilStartedAsync("appsflyer")`
  (hoặc ID dịch vụ khác). Kết quả là `Started`, `ChildDirected` khi AppsFlyer chủ động
  không chạy cho trẻ em, `Disabled` khi khóa AppsFlyer trống, `Unsupported` trên target ngoài mobile, hoặc `EditorPreview` trong Editor. Lỗi kỹ thuật làm task fault.
- Project cài `com.riseon.ads` thì doanh thu mọi lần hiện quảng cáo tự gửi đi, game
  không gọi `LogAdRevenue`; game tự log thì bỏ tick **Link RiseOn Ads** ở dòng Ad Revenue
  của bảng Standard Events.
- Project cài `com.riseon.iap` thì mọi giao dịch cửa hàng đã xác nhận tự gửi đi, game
  không gọi `LogPurchase`; game tự log thì bỏ tick **Link RiseOn Iap** ở dòng Purchase
  của bảng Standard Events.
  Game tự log thì chỉ gọi `LogPurchase` khi cửa hàng đã xác nhận giao dịch, mỗi giao
  dịch một lần.
- `LogAdRevenue` và `LogPurchase` gửi qua hàm chuẩn của từng dịch vụ, tới các dịch vụ
  được tick trong bảng **Standard Events** (xem [Event chuẩn](#event-chuẩn)).

## Cài đặt của project

Mở bằng menu **RiseOn > Analytics**, hoặc Edit > Project Settings > RiseOn >
Analytics. Trang này lưu vào `Assets/RiseOn/Analytics/Resources/RiseOnAnalyticsSettings.asset`.
Inspector của asset chỉ có nút mở trang này.

| Mục | Ý nghĩa |
|---|---|
| Services | Mỗi dịch vụ đã cài, và mỗi dịch vụ của pack chưa cài, một dòng, xếp theo tên. Dòng của dịch vụ thuộc pack có ở cột giá trị: phiên bản trong project, **Install** khi chưa cài (Core từ registry thì chọn phiên bản; Core là thư mục local thì lấy thư mục `AppsFlyer`, `Firebase` cạnh `Core`), **Update** khi có bản mới hơn, **Uninstall** khi manifest ghi package đó. Thanh của mục có **Update All** và nút đọc lại phiên bản. Dịch vụ chưa cài chỉ có tên; dịch vụ đã cài có ô riêng thì gập mở các ô đó dưới tên |
| Standard Events | Bảng event chuẩn, gập được: pack Ads, IAP có tự gửi không, và dịch vụ nào nhận, xem [Event chuẩn](#event-chuẩn) |
| Events | Bảng các sự kiện game log, và dịch vụ nào nhận từng sự kiện, xem [Sự kiện](#sự-kiện) |

## Event chuẩn

Event chuẩn là event mà mỗi dịch vụ có sẵn hàm riêng, nuôi báo cáo có sẵn của dịch vụ
đó. Mục **Standard Events** là bảng mỗi dòng một event chuẩn, hiện có **Ad Revenue**
và **Purchase**. Mỗi cột một dịch vụ đã cài, cột **Editor** đầu tiên; đầu cột là
icon của dịch vụ, rê chuột hiện tên. Tick ở ô nào thì dịch vụ đó nhận dòng đó qua hàm
chuẩn của nó; mặc định tick hết, kể cả dòng thêm về sau. Cột Editor là Console in ra
khi game chạy trong Editor, không cần cài; Editor không gửi gì lên dịch vụ, vì SDK của
các dịch vụ là native. Không muốn Console in dòng nào thì bỏ tick ô Editor của dòng đó.

Sau các cột, dòng Ad Revenue có ô **Link RiseOn Ads**, dòng Purchase có ô **Link
RiseOn Iap**. Tick (mặc định) thì pack đó tự gửi: `com.riseon.ads` gửi
doanh thu mỗi lần hiện quảng cáo, `com.riseon.iap` gửi mỗi giao dịch đã xác nhận. Bỏ
tick khi game tự gọi `LogAdRevenue` hay `LogPurchase`. Project chưa có pack đó thì ô
tắt và không đổi được.

Dev để cầu nối giữ doanh thu đã nhận trong phiên cho tới khi Core/Consent và từng
adapter có kết quả startup; giao dịch IAP vẫn được cấp/xác nhận ngay, không chờ Analytics.
Mỗi adapter `Started` nhận đúng một lời gọi; `Disabled`, `ChildDirected`, `Unsupported`
và `EditorPreview` kết thúc mà không gửi native. Dev theo dõi lỗi bridge kèm dịch vụ,
nội dung doanh thu và nguyên nhân gốc qua `UniTaskScheduler.UnobservedTaskException`
nếu startup/dispatch thất bại hoặc phiên bị hủy. Bridge không tự gửi lại sau lỗi,
không lưu hàng đợi qua lần mở app và không cam kết server đã nhận. API gọi trực tiếp
từ game vẫn báo lỗi trước readiness; dev chờ Boot của Core và adapter trước khi gọi.

| | Firebase Analytics | AppsFlyer |
|---|---|---|
| Ad Revenue | Sự kiện `ad_impression` | Hàm `logAdRevenue`, không phải sự kiện |
| Purchase | Android: Analytics tự ghi khi Firebase đã liên kết Google Play, không thì pack log `in_app_purchase` (ô **Google Play Linked** trong dòng Firebase Analytics của Services). iOS: `LogAppleTransactionAsync` | Sự kiện `af_purchase` |

Muốn log event chuẩn theo cách riêng của game, ví dụ `ad_impression` kèm tham số
thêm: bỏ tick dịch vụ đó ở dòng tương ứng, thêm sự kiện cùng tên ở mục **Events** rồi
tự gọi `Log`. Còn tick mà vẫn có sự kiện cùng tên gửi tới dịch vụ đó thì bị đếm hai
lần, nên trang báo đỏ và build dừng.


## Sự kiện

Mục **Events** là bảng sự kiện game log, mỗi dòng một sự kiện: **Name** là tên gửi
lên dịch vụ và cũng là tên thành viên trong `AnalyticsEvent` (trùng từ khóa C# thì
thêm `@`), rồi các cột dịch vụ như bảng Standard Events: tick ở ô nào thì dịch vụ đó
nhận sự kiện đó; cuối dòng là **Description**, thành doc comment của thành viên đó. Nút **+** trên
thanh thêm dòng mới, tick sẵn mọi dịch vụ. Dịch vụ cài về sau nhận mọi sự kiện cho
tới khi bỏ tick. Dữ liệu người chơi (`SetUserId`, `SetUserProperty`) luôn gửi mọi
dịch vụ.

Mỗi sự kiện có một số ngẫu nhiên cố định. Field `AnalyticsEvent` lưu số đó, nên đổi
tên hay xóa sự kiện khác không làm field trỏ sai.

Sửa trên trang ghi thẳng vào asset; Ctrl+Z hoàn tác. Ghi file sự kiện thì Unity
compile lại, nên khi danh sách khác file, trang báo vàng kèm hai nút:

- **Preview event usages**: dev xem các file có tham chiếu đúng symbol `AnalyticsEvent`.
  **Refactor event usages** ghi những file đã preview dưới `Assets` và package embedded;
  preview hết hiệu lực nếu source đổi. Dev refactor trước khi Apply sinh enum mới.
- **Apply event names**: dev ghi riêng file sự kiện; script gọi không tự đổi theo.
- **Revert event edits**: đưa danh sách về lần cuối trang thấy nó khớp file; mọi sửa sau đó mất,
  Ctrl+Z lấy lại được. Bản đó lưu trong `Library/` của máy này, nên nút mờ khi máy
  chưa giữ bản nào, hoặc khi file đổi từ chỗ khác (pull, merge).

Rời trang lúc còn báo vàng thì Unity hỏi **Apply event names** hay **Discard event edits** (Discard làm như
Revert); không Revert được thì hỏi **Apply event names** hay **Keep event edits**, và build dừng tới khi ghi.

Lỗi hiện ở đầu trang kèm nút **Edit** đưa tới dòng đó; còn lỗi thì không ghi file và
build dừng:

| Lỗi | Dev làm gì |
|---|---|
| Tên không phải chữ cái hoặc `_` rồi chữ, số, `_` | Sửa tên |
| Tên sai luật của một dịch vụ nhận sự kiện đó, như Firebase Analytics: tối đa 40 ký tự, bắt đầu bằng chữ cái, không phải tên Firebase giữ chỗ (`first_open`, `session_start`...), không bắt đầu bằng `firebase_`, `google_`, `ga_` | Sửa tên |
| Tên `value__`, C# giữ cho mọi enum | Sửa tên |
| Hai dòng cùng tên | Xóa một dòng |
| Tên trùng tên event chuẩn của một dịch vụ đang tick dòng đó ở bảng Standard Events, và dịch vụ đó nhận sự kiện này | Bỏ tick ở bảng Standard Events, hoặc đổi tên |
| Hai sự kiện cùng số (hai nhánh merge trúng cùng số ngẫu nhiên) | Xóa sự kiện mà field enum đã lưu không trỏ tới rồi thêm lại để có số mới |
| File sự kiện chưa theo asset (trên trang chỉ báo vàng) | Bấm **Apply event names** hoặc **Revert event edits** |

Source generator của pack đọc
`Assets/RiseOn/Analytics/Generated/Events.RiseOnAnalyticsGenerator.additionalfile` rồi sinh
`AnalyticsEvent` lúc compile, không ra file `.cs`. Asset được import (pull, merge) giữ nguyên file và ID; dev mở trang để chọn Apply hoặc Preview/Refactor. File có dòng hỏng
(thường do conflict khi merge) thì compile báo `RISEONAN001`: mở trang, bấm **Apply event names**.

Khi dev xóa một event, pack tìm tham chiếu trong source, scene đang mở/chưa lưu,
prefab và ScriptableObject dưới `Assets`. Nếu tìm được, hộp xác nhận liệt kê nơi dùng;
Cancel giữ nguyên danh sách, Remove xóa qua Undo của bảng. Dev tự cập nhật nơi dùng.

## Khi có lỗi

| Trường hợp | Pack làm gì |
|---|---|
| Sự kiện vi phạm luật của một dịch vụ nhận nó | Task `Log` fault với danh sách lỗi trước khi gửi tới bất kỳ dịch vụ nào; dev xử lý tại caller ở mọi loại build |
| Dịch vụ không khởi động được | BootStep trả Failed với exception gốc và action Retry; dev xử lý trên Bootstrapper, không biến lỗi SDK thành Disabled |
| AppsFlyer chủ động không chạy cho trẻ em | Startup trả `ChildDirected`; lời gọi tới dịch vụ đó kết thúc mà không gọi native |
| Một lời gọi tới SDK ném lỗi | Task lời gọi fault; các dịch vụ khác đã nhận lời gọi có thể vẫn hoàn tất, dev không retry toàn bộ một cách mù quáng |
| `Log` nhận số không thuộc `AnalyticsEvent` | Task fault với `ArgumentException` |
| Gọi trước Boot hoặc trước adapter ready | Lời gọi nhận InvalidOperationException; dev chờ outcome của BootStep |
| Thiếu thiết lập bắt buộc trên Android/iOS | Build dừng; dev sửa thiết lập của dịch vụ đang bật |
| Target desktop/WebGL | Build qua; Core và adapter ghi một lỗi lúc khởi tạo, dịch vụ đã đăng ký trả `Unsupported`, lời gọi kết thúc không dispatch |
| Dev Key trống, hoặc App Store ID trống trên iOS | AppsFlyer trả `Disabled` tại step sau Consent; lời gọi kết thúc không dispatch, các dịch vụ khác vẫn chạy |

Các cầu nối Ads/IAP và thay đổi consent gọi qua `Forget()`: lỗi đến
`UniTaskScheduler.UnobservedTaskException`. Dev giám sát sự kiện đó tại bộ xử lý lỗi
của game, hoặc tắt cầu nối rồi tự `await` lời gọi để xử lý ngay tại caller.
Dev đọc exception gốc từ failure của BootStep; pack không đổi lỗi kỹ thuật thành chính sách trẻ em.

Dev dùng adapter Firebase với prerequisite Core, Consent và Firebase thật. Dev cần Firebase có trước UMP để nhận consent mode tại lần hỏi đầu thì cấu hình Consent chạy sau Firebase trên trang Bootstrapper.

## Viết dịch vụ mới

Tác giả adapter cài `IAnalyticsSink`, đăng ký trước scene đầu, rồi khai BootStep thuộc adapter với `Requires(AnalyticsSdk.Boot)` và prerequisite SDK thật. Step gọi `AnalyticsSdk.StartAsync(id)`; đăng ký không khởi động SDK:

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
private static void Register() => AnalyticsSdk.Register(new MySink());
```

Sink trả `UniTask<AnalyticsStartResult>` từ `StartAsync`; lỗi kỹ thuật phải throw,
`ChildDirected` chỉ dùng cho quyết định chính sách; `Disabled` dùng khi dịch vụ chủ động tắt theo cấu hình. Core trả `Unsupported` trước khi gọi sink trên target ngoài mobile. Mọi phương thức dispatch trả
`UniTask`, hoàn tất sau khi bridge chấp nhận lời gọi; pack không cam kết server đã nhận.
`LogAdRevenue` và `LogPurchase` của sink nhận struct theo giá trị.

Phần Editor gọi `AnalyticsEditor.RegisterService` trong một
`[InitializeOnLoadMethod]` để có dòng trong mục Services và chặn build khi thiếu
thiết lập. Dịch vụ có luật riêng cho tên sự kiện thì truyền `eventProblems`, để trang
báo lỗi từng sự kiện vi phạm. Hàm chuẩn nào của dịch vụ gửi sự kiện có tên thì khai
tên đó trong `standardEvents`, để trang chặn sự kiện của game trùng tên. `icon` là
logo của dịch vụ, vẽ ở đầu cột của nó trong bảng Events và Standard Events; không có
thì cột ghi tên dịch vụ. Dev truyền callback `expand` để Alt+click Services hoặc
dòng dịch vụ đồng bộ trạng thái mọi field con, kể cả cây settings đang gập.

Dev bấm **Create Analytics settings** để tạo asset; mở trang không tự ghi project. Dev lưu catalog Events trong `Assets/RiseOn/Analytics/Generated/`; Apply sinh code theo cấu hình hiện tại.

## Thành phần

| Thành phần | Dành cho |
|---|---|
| [AnalyticsSdk](Runtime/AnalyticsSdk.cs) | Dev gửi sự kiện và theo dõi dịch vụ |
| [IAnalyticsSink](Runtime/IAnalyticsSink.cs) | Dev triển khai dịch vụ mới |
| [Trang Analytics](Editor/AnalyticsSettingsProvider.cs) | Dev cấu hình và sinh enum event |

Người bảo trì kiểm bản này cùng Utils 6.0.0; project kiểm phát hành cài Utils từ registry RiseOn theo bảng dependency. Người viết test dùng assembly `RiseOn.Utils.TestSupport` để bảo vệ file/meta và dọn folder do test tạo.

## Lịch sử thay đổi

Xem [CHANGELOG.md](CHANGELOG.md).

## Profile khởi động

Dev cấu hình bật/tắt, chặn/nền, predecessor, weight, text, action lỗi và ngưỡng chậm trong **Project Settings > RiseOn > Bootstrapper**, theo từng profile. Pack chỉ khai `CreateDefaults()` và dependency bắt buộc; settings nghiệp vụ vẫn thuộc pack này.

Auto mặc định kích hoạt boot một lần từ scene đầu tiên (scene chưa gán dùng Default). Dev muốn kích hoạt chủ động tắt Auto và gọi `BootSdk.Start(BootProfiles.Gameplay)` sau khi Apply profile keys; hàm trả ngay cùng `BootRun` khi gọi lại cùng profile. Dev `await BootSdk.Completed` để chờ bước chặn hoặc gọi `WhenReady()` trên BootStep tương ứng của pack để đọc kết quả bước. Chờ trước kích hoạt hoặc bước bị tắt báo lỗi rõ; profile khác sau kích hoạt bị từ chối. Dev đọc Snapshot/Report để xem cả bước nền.

## Giấy phép

MIT, xem [LICENSE.md](LICENSE.md).
