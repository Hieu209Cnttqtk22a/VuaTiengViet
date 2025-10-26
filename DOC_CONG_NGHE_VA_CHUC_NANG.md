# Công nghệ sử dụng và chức năng của dự án VuaTiengViet

Cập nhật: 2025-10-26

Tài liệu này đi sâu vào mục đích sử dụng từng công nghệ/thư viện và cách chúng được áp dụng trong mã nguồn, kèm mô tả chức năng chính theo module, luồng hoạt động, dữ liệu, và cấu hình vận hành.

Ví dụ tên file trong tài liệu đều nằm trong thư mục `VuaTiengViet/` nếu không ghi rõ đường dẫn khác.

## Tổng quan nhanh (stack & mô-đun)

- Nền tảng: .NET 8 (Windows), WPF/XAML, kiến trúc MVVM.
- Dữ liệu: SQLite (Microsoft.Data.Sqlite), JSON (System.Text.Json) + tệp `Data/*`.
- UI/UX: Material Design in XAML (đã tham chiếu), converters và trợ lý XAML tùy chỉnh.
- Email: SMTP (System.Net.Mail) đọc cấu hình từ `appsettings.json` (Microsoft.Extensions.Configuration).
- Tiện ích: Logging, PathHelpers định vị thư mục dữ liệu, DispatcherTimer cho gameplay 60 FPS.

Tham chiếu gói NuGet xem `VuaTiengViet.csproj` (PackageReference).

## Công nghệ: mục đích và cách dùng trong dự án

### WPF (.NET 8) + XAML

- Mục đích: xây dựng ứng dụng desktop Windows có UI hiện đại, hỗ trợ binding dữ liệu 2 chiều, styles, resources.
- Cách dùng trong project:
  - Điểm vào ứng dụng: `App.xaml` (StartupUri=`Views/LoginWindow.xaml`), `App.xaml.cs` khởi động, migrate dữ liệu JSON→SQLite, nạp prefs, thiết lập “shutdown guard timer”.
  - Views XAML: `Views/*.xaml` (LoginWindow, UserMenuWindow, LeaderBoard, Profile, RecoveryPassword, …) kết hợp code-behind `.xaml.cs` để bắt sự kiện UI tối thiểu (logic chính nằm ở ViewModel).
  - Converters/Assistants dùng trong XAML: `Utils/*.cs` (BoolInverseConverter, BoolToVisibilityInverseConverter, SecondsToLeftConverter, TimeToColorBrushConverter, PasswordBoxAssistant…).
  - Tài nguyên UI: csproj khai báo `Assets/**/*` là Resource/Content để có thể tham chiếu Pack URI trong XAML.

### Kiến trúc MVVM + RelayCommand

- Mục đích: tách UI (View) khỏi logic (ViewModel), dễ test và mở rộng.
- Cách dùng:
  - Base và ICommand: `ViewModels/_base.cs` cung cấp `ViewModelBase` và `RelayCommand` nhẹ, dùng xuyên suốt trong các ViewModel để khai báo lệnh (Command) và Raise PropertyChanged.
  - Các ViewModel chính:
    - `LoginViewModel` (đăng nhập/đăng ký/OTP/khôi phục), `UserMenuViewModel` (menu người dùng), `ProfileViewModel`, `LeaderBoardViewModel`.
    - Gameplay: `Vong1ViewModel` (trắc nghiệm), `Vong2ViewModel` (xếp chữ theo tips), `Vong3ViewModel` (tìm từ trên lưới).
  - Binding: Commands như `LoginCommand`, `RegisterCommand`, `ConfirmCommand`, … được gắn vào button/menu; thuộc tính bindable có `INotifyPropertyChanged` để UI cập nhật theo thời gian thực.
  - CommunityToolkit.Mvvm đã tham chiếu sẵn (mở rộng tương lai); hiện tại dự án dùng `RelayCommand` tự viết để tối giản phụ thuộc API.

### SQLite (Microsoft.Data.Sqlite)

- Mục đích: lưu trữ an toàn, có cấu trúc cho tài khoản và tiến trình người chơi, thay thế JSON thuần.
- Cách dùng:
  - Khởi tạo & migrate: `Services/SqliteMigration.cs` tạo bảng nếu chưa có, thêm cột mới khi nâng cấp, seed admin khi DB mới (email `admin@gmail.com`, mật khẩu `admin123` — hãy đổi sau login lần đầu).
  - Sơ đồ chính:
    - `AuthUser(Id, Username, Email, Password, IsAdmin)`
    - `PlayerData(Id, Email, Username, Coins, HighestScore, HighestScoreEasy, HighestScoreNormal, HighestScoreHard, CreatedUtc, UpdatedUtc)`
  - Truy cập: `AuthStore` và `PlayerDataStore` dùng `SqliteConnection`, `SqliteCommand` với tham số hóa (`$e`, `$u`, …) để chống SQL Injection; đóng/mở kết nối trong khối `using` đảm bảo giải phóng tài nguyên.
  - Di trú: `SqliteMigration.MigrateFromJson()` chuyển dữ liệu cũ từ `Data/playerauth.json` và `Data/playerdata.json` sang DB khi phát hiện DB chưa tồn tại.

### JSON (System.Text.Json) và cấu trúc dữ liệu câu hỏi

- Mục đích: lưu câu hỏi gameplay theo độ khó và cấu hình người dùng (`playerprefs.json`).
- Cách dùng:
  - Đọc câu hỏi: `Vong1ViewModel`, `Vong2ViewModel`, `Vong3ViewModel` nạp JSON từ `Data/` với `JsonSerializer` (tùy chọn `AllowTrailingCommas`, `ReadCommentHandling=Skip`).
  - Mẫu dữ liệu:
    - Vòng 1 (trắc nghiệm): mảng `Question { Q, Options[4], AnswerIndex }`.
    - Vòng 2 (xếp chữ): `Question { Q, Tips, Answer }` — `Tips` cung cấp tập ký tự nguồn, `Answer` là đáp án đúng.
    - Vòng 3 (word search): JSON có `chars` (pool ký tự) và `questions` với trường `Answers` là từ cần tìm.
  - `Newtonsoft.Json` đã tham chiếu để tương thích/tiện ích mở rộng, nhưng code hiện tại ưu tiên `System.Text.Json`.

### Cấu hình ứng dụng (Microsoft.Extensions.Configuration)

- Mục đích: nạp cấu hình từ `appsettings.json` (được copy sang output khi build) cho các dịch vụ, đặc biệt SMTP.
- Cách dùng: `DomainModels/SmtpConfig.cs` (namespace Services) tạo `ConfigurationBuilder().AddJsonFile("appsettings.json")` và bind section `Smtp` sang class `SmtpConfig`.

### SMTP (System.Net.Mail) để gửi OTP/khôi phục mật khẩu

- Mục đích: xác minh email khi đăng ký, và gửi mật khẩu mới khi khôi phục.
- Cách dùng:
  - Gửi OTP: `EmailOtpSender.SendOtpAsync(to, code)`; kiểm tra `IsConfigured(out why)` trước khi gửi; áp dụng TLS 1.2+ và Gmail App Password (16 ký tự) khi dùng Gmail.
  - Khôi phục: `Views/RecoveryPassword.xaml.cs` tạo mật khẩu mạnh bằng `RandomNumberGenerator`, gửi email và cập nhật mật khẩu trong `AuthStore` nếu gửi thành công.
  - Cấu hình mẫu (điền giá trị thực của bạn, không commit mật khẩu lên repo):

```json
{
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "UseSsl": true,
    "Username": "your@gmail.com",
    "Password": "your_16_char_app_password",
    "FromEmail": "your@gmail.com",
    "FromDisplay": "VuaTiengViet Support"
  }
}
```

### Material Design in XAML, NAudio, CsvHelper, DI/Hosting

- Material Design: cung cấp theme/control Material; đã tham chiếu (`MaterialDesignThemes`, `MaterialDesignColors`) để áp dụng style hiện đại cho UI. Có thể import ResourceDictionary vào App hoặc từng View khi cần.
- NAudio: xử lý âm thanh (ví dụ hiệu ứng đúng/sai, nhạc nền). Dự án đã tham chiếu, có thể tích hợp ở Views theo nhu cầu.
- CsvHelper: phục vụ import/export dữ liệu (ví dụ câu hỏi) trong màn quản trị; hiện diện như tiện ích sẵn sàng.
- DI/Hosting: `Microsoft.Extensions.DependencyInjection/Hosting` đã có, thuận tiện chuyển dần sang DI cho Services/ViewModels nếu mở rộng.

## Dữ liệu & PathHelpers: mục đích và cách dùng

- Mục đích: thống nhất nơi đặt dữ liệu người dùng (DB, JSON, log) cả khi chạy từ IDE hoặc bản phát hành.
- Cách dùng: `Services/PathHelpers.cs` lần theo thư mục `Data` từ `AppContext.BaseDirectory` lên các cấp; nếu không có sẽ tạo mới cạnh `.csproj` hoặc cạnh executable. Tất cả services (AuthStore, PlayerDataStore, UserPrefsStore, SqliteMigration) đều dựa vào PathHelpers.

Nội dung thư mục `Data/`:
- `player.db` (SQLite), `playerprefs.json`, `app.log` (log), các tệp câu hỏi: `vong1_questions_{easy,normal,hard}.json`, `vong2_question_{easy,normal,hard}.json`, `vong3_question_{easy,normal,hard}.json`.

## Chức năng: mục đích và cách triển khai

### 1) Xác thực người dùng và quản lý tài khoản

- Mục đích: kiểm soát truy cập, phân quyền admin, trải nghiệm khôi phục an toàn.
- Cách hoạt động chi tiết:
  - Đăng ký (LoginViewModel.Register):
    1) Nhập Username/Email/Password, tick chấp nhận điều khoản.
    2) Gửi OTP (SendOtpCommand): sinh mã 6 chữ số (`RandomNumberGenerator`), hiệu lực 5 phút; gửi qua `EmailOtpSender` (đếm ngược resend 60s bằng `DispatcherTimer`).
    3) Xác minh OTP (VerifyOtpCommand) → chỉ cho phép đăng ký khi đã verified.
    4) Kiểm tra trùng Username/Email bằng `AuthStore` → ghi vào DB.
    5) Tạo hồ sơ người chơi tương ứng trong `PlayerDataStore` nếu chưa có.
  - Đăng nhập (LoginViewModel.Login): xác thực email+password (hoặc username+password) qua `AuthStore`; `UserPrefsStore` ghi nhớ email nếu bật “Remember me”; phát sự kiện `LoginSucceeded(user, player)` để chuyển màn.
  - Khôi phục mật khẩu (RecoveryPassword): sinh mật khẩu mạnh 12 ký tự (ít nhất 1 chữ hoa, 1 ký tự đặc biệt, 1 chữ số), gửi email kèm HTML template đẹp, sau đó cập nhật DB.
  - Hồ sơ (ProfileViewModel): tải `PlayerData` dựa theo email hiện hành (từ `Application.Current.Properties`), hiển thị Rank (tính theo HighestScore), đổi mật khẩu qua `AuthStore.SaveAll`.
  - Bảng xếp hạng (LeaderBoardViewModel): load tất cả `PlayerData`, loại admin (dựa theo `AuthStore`), sắp theo điểm; hỗ trợ lọc theo độ khó.

### 2) Gameplay và kinh tế trong game (coins)

  - Chọn độ khó: prefs `SelectedDifficulty` lưu trong `playerprefs.json` và `App.Properties` để dùng xuyên màn.
  - Thời gian & điểm: mỗi vòng dùng `DispatcherTimer` tick ~60 FPS, chấm điểm theo khoảng thời gian còn lại (V1: 0–20s, V2/V3: 0–30s) nhân hệ số độ khó (Dễ=1.0, Trung bình=1.2, Khó=1.5).
  - Coins & streak: cứ 3 câu liên tiếp đúng sẽ thưởng coins (V1: +5, V2: +10). Các kỹ năng trợ giúp tiêu tốn coins (trừ admin).

- Vòng 1 — Trắc nghiệm (ViewModels/Vong1Models.cs):
  - Xây danh sách câu hỏi theo phân phối: Dễ→TB→Khó (Easy 15/Normal 5/Hard 0 cho Dễ; 15/8/2 cho TB; 12/12/6 cho Khó). Đảm bảo không trùng câu giữa các khối và có thể “resample” khi chơi lại.
  - 50:50 (tối đa 5 lần/ván): ẩn 2 đáp án sai ngẫu nhiên; trừ 30 coins (admin miễn). Command: `FiftyFifty()`.
  - Skip: bỏ qua câu hiện tại (không cộng điểm), reset streak. Admin có thể `SkipToQuestion(index)` tới câu bất kỳ.

  - Sinh các `CharSlot` từ `Tips` (bỏ dấu `/`), người chơi lấp đầy `AnswerSlots` theo thứ tự để tạo đáp án.
  - AI Assist: `UseAI()` đẩy 1 ký tự đúng tiếp theo; tốn 30 coins (admin miễn); nếu tỷ lệ lấp >60% sau khi dùng sẽ auto-skip (không tính điểm); giới hạn 5 lần/ván.
  - Undo/Skip/Reshuffle câu hiện tại đều có sẵn; admin có thể `SkipToQuestion()`.

  - Xây danh sách câu hỏi theo phân phối: Dễ→TB→Khó (Easy 15/Normal 5/Hard 0 cho Dễ; 15/8/2 cho TB; 12/12/6 cho Khó), không trùng câu giữa các khối và “resample” mỗi lần chơi lại.
  - Lưới ký tự sinh ngẫu nhiên; từ mục tiêu được chèn theo 1 trong 4 hướng (ngang/dọc/chéo). Người chơi chọn chuỗi ô liên tiếp tạo thành từ.
  - Tip gợi ý: `ApplyTipSelection()` tự chọn 1 ô đúng kế tiếp trong đường lời giải; tốn 50 coins (admin miễn).

- Vòng 2 — Xếp chữ (ViewModels/Vong2ViewModel.cs):
  - Sinh các `CharSlot` từ `Tips` (bỏ dấu `/`), người chơi lấp đầy `AnswerSlots` theo thứ tự để tạo đáp án.
  - AI Assist: `UseAI()` đẩy 1 ký tự đúng tiếp theo; tốn 30 coins (admin miễn); nếu tỷ lệ lấp >60% sau khi dùng sẽ auto-skip (không tính điểm); giới hạn 5 lần/ván.
  - Undo/Skip/Reshuffle câu hiện tại đều có sẵn; admin có thể `SkipToQuestion()`.

- Vòng 3 — Tìm từ (ViewModels/Vong3ViewModel.cs):
  - Xây danh sách câu hỏi theo phân phối: Dễ→TB→Khó (Easy 15/Normal 5/Hard 0 cho Dễ; 15/8/2 cho TB; 12/12/6 cho Khó), không trùng câu giữa các khối và “resample” mỗi lần chơi lại.
  - Lưới ký tự sinh ngẫu nhiên; từ mục tiêu được chèn theo 1 trong 4 hướng (ngang/dọc/chéo). Người chơi chọn chuỗi ô liên tiếp tạo thành từ.
  - Tip gợi ý: `ApplyTipSelection()` tự chọn 1 ô đúng tiếp theo trong đường lời giải; tốn 50 coins (admin miễn).
### 3) Quản trị (Admin)

- Mục đích: quản lý nội dung câu hỏi và người dùng.
- Cách hoạt động:
  - Giao diện: `Admin/AdminPanelWindow.*`, `Admin/ManageQuestions.*`, `Admin/ManageUser.*` (tùy chỉnh thao tác CRUD, import/export CSV nếu cần).
  - Admin được đánh dấu bởi `AuthUser.IsAdmin = 1` trong DB. Mặc định tạo khi DB mới lần đầu. Có thể chuyển quyền qua màn quản trị hoặc script.

### 4) Logging, cấu hình & tiện ích

- Logging: `Services/DebugLog.cs` ghi `Data/app.log` (Info/Error), dùng lock để thread-safe; try/catch để không làm crash UI.
- PathHelpers: đảm bảo mọi dịch vụ truy cập đúng `Data/` kể cả khi chạy từ thư mục tạm của WPF.
- Converters & Assistants: giảm code-behind UI, giúp binding/hiển thị thuận tiện (ẩn/hiện theo bool, tô màu theo thời gian, v.v.).

## Hướng dẫn cấu hình nhanh & dữ liệu mẫu

### SMTP (OTP/khôi phục)

1) Tạo file `appsettings.json` cạnh `VuaTiengViet.exe` (được copy tự động khi build) với nội dung:

```json
{
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "UseSsl": true,
    "Username": "your@gmail.com",
    "Password": "your_16_char_app_password",
    "FromEmail": "your@gmail.com",
    "FromDisplay": "VuaTiengViet Support"
  }
}
```

2) Gmail yêu cầu App Password (16 ký tự) và FromEmail = Username.

### Câu hỏi (Data/*)

- Vòng 1 (ví dụ 1 item):

```json
[
  { "Q": "Từ đồng nghĩa của 'dũng cảm'?", "Options": ["can đảm", "nhút nhát", "rụt rè", "yếu đuối"], "AnswerIndex": 0 }
]
```

- Vòng 2 (ví dụ 1 item):

```json
[
  { "Q": "Xếp chữ thành từ", "Tips": "/C/AN/DA/M", "Answer": "CANDAM" }
]
```

- Vòng 3 (ví dụ 1 file):

```json
{
  "chars": "ABCDEFGHIJKLMNOPQRSTUVWXYZ",
  "questions": [ { "Answers": "VIET" }, { "Answers": "NGU" } ]
}
```

## Ghi chú vận hành & bảo mật

- Dữ liệu chỉ lưu local trong `Data/`. Ứng dụng không gửi dữ liệu cá nhân ra ngoài.
- Lần đầu tạo DB: hệ thống có thể seed admin mặc định (`admin@gmail.com`/`admin123`). Hãy đăng nhập và đổi mật khẩu ngay.
- Windows Defender có thể cảnh báo do thao tác SMTP/ghi file (false positive). Có thể thêm thư mục build vào Exclusions khi phát triển.

## Điểm kỹ thuật đáng chú ý

- SQL tham số hóa: mọi truy vấn INSERT/UPDATE/SELECT đều dùng parameter để an toàn.
- Timer 60 FPS: `DispatcherTimer` tick 16ms để cập nhật đồng hồ và UI mượt.
- Đồng bộ tên người chơi: `PlayerDataStore.GetOrCreate` cố gắng lấy `Username` từ `AuthUser` nếu `PlayerData` thiếu.
- Prefs hợp nhất: khi lưu `UserPrefsStore.Save`, logic hợp nhất để không ghi đè các trường khác (ví dụ SelectedDifficulty).

## Mở rộng trong tương lai (gợi ý ngắn)

- Áp dụng DI thật sự: đăng ký `AuthStore`, `PlayerDataStore` qua IServiceCollection và Inject vào ViewModels.
- Thêm unit tests cho tính điểm, phân phối câu hỏi, AI Assist, 50:50.
- Bổ sung âm thanh sự kiện (NAudio) và import/export CSV câu hỏi (CsvHelper) ở màn quản trị.

---

Tài liệu liên quan:
- `README.md` — giới thiệu tổng quan, hướng dẫn chạy
- `DOC_API_REFERENCE.md` — API/ViewModel chi tiết
- `DOC_ALGORITHMS_EXPLAINED.md` — giải thích thuật toán/logic trò chơi