# Tài liệu tham chiếu API & cấu trúc code — VuaTiengViet

Tài liệu này mô tả chi tiết các package, lớp chính, các hàm / API công khai, sự kiện, command, và nơi chúng được sử dụng trong codebase hiện tại. Mục tiêu: giúp bạn nắm nhanh surface area của dự án để bảo trì, mở rộng hoặc viết test.

Ngày tạo: 2025-10-05

---

## 1. Thông tin project & packages
File chính: `VuaTiengViet/VuaTiengViet.csproj`

Các package tham chiếu (dòng trong `.csproj`):
- CommunityToolkit.Mvvm (v8.4.0) — MVVM helpers (pattern, attribute, observable helpers).
- CsvHelper (v33.1.0) — đọc/ghi CSV (dự án có thể dùng cho import/export câu hỏi).
- MaterialDesignColors & MaterialDesignThemes (v5.2.1) — giao diện Material cho WPF.
- Microsoft.Data.Sqlite (v8.0.0) — SQLite client.
- Microsoft.Extensions.DependencyInjection & Hosting — (hiện chưa dùng DI nhiều, nhưng package có trong csproj).
- NAudio (v2.2.1) — âm thanh (project có package, assets âm thanh có thể được dùng).
- Newtonsoft.Json (v13.0.4) — JSON (dự án chủ yếu dùng System.Text.Json, nhưng Newtonsoft vẫn được thêm trong csproj).

Tài nguyên copy-to-output: `Assets/**` và `appsettings.json`.

---

## 2. Cấu trúc file quan trọng (chỉ mục và nơi đặt)
- `Services/` — xử lý I/O, persistence, migration, email, logging, helper path, image loader
  - `AuthStore.cs` — quản lý user auth (sqlite-backed). API: load/save, register, login, update password, check tồn tại.
  - `PlayerDataStore.cs` — quản lý PlayerData (sqlite-backed). API: load/save, GetByEmail, GetOrCreate, Upsert.
  - `SqliteMigration.cs` — khởi tạo database, migrate json->sqlite, ensure schema, normalize admin account.
  - `DebugLog.cs` — ghi log local `Data/app.log` (Info, Error).
  - `PathHelpers.cs` — định vị thư mục `Data` (tìm từ AppContext.BaseDirectory lên trên hoặc tạo fallback).
  - `UserPrefsStore.cs` — load/save `playerprefs.json` (SelectedDifficulty, LastEmail, RememberLogin).
  - `EmailOtpSender` + `SmtpConfig` (trong Services) — gửi OTP qua SMTP (đọc `appsettings.json`).
  - `SafeBitmapExtension.cs` — MarkupExtension để nạp ảnh an toàn (tránh crash khi asset mất).

- `DomainModels/` — mô tả các object lưu trữ
  - `AuthUser.cs` — Username, Email, Password, IsAdmin
  - `PlayerData.cs` — Email, Username, Coins, HighestScore, HighestScoreEasy/Normal/Hard, CreatedUtc, UpdatedUtc
  - `PlayerStats.cs` — PlayerName, Coins, HighestScore, CorrectStreak
  - `Question.cs` — Q, Options[], AnswerIndex, Tips, Answer (structure của file câu hỏi)
  - `SmtpConfig.cs` — (nếu có 1 file domain model) — trong code hiện SmtpConfig được định nghĩa trong Services

- `ViewModels/` — logic UI, commands, binding properties
  - `_base.cs` — `ViewModelBase`, `RelayCommand` (ICommand) — cơ bản helper
  - `AuthShellViewModel.cs`, `LoginViewModel.cs` — login/register, OTP flow, events LoginSucceeded/RegistrationSucceeded
  - `UserMenuViewModel.cs` — menu actions, commands, selected difficulty
  - `ProfileViewModel.cs` — đổi mật khẩu, load profile data
  - `Vong1Models.cs` — Vòng 1 game logic (câu hỏi trắc nghiệm, timer, 50:50, skip, score)
  - `Vong2ViewModel.cs` — Vòng 2 game (sắp xếp ký tự), AI assist, timer, commands
  - `LeaderBoardViewModel.cs` — hiển thị leaderboard

- `Views/` — XAML + code-behind
  - `LoginWindow.xaml(.cs)`, `UserMenuWindow.xaml(.cs)`, `Vong1.xaml(.cs)`, `Vong2.xaml(.cs)`, `LeaderBoard.xaml(.cs)`, `Profile.xaml(.cs)`, `RecoveryPassword.xaml(.cs)`, `SuccessPopup.xaml(.cs)`

- `Admin/` — admin UI
  - `AdminPanelWindow.xaml(.cs)`, `ManageUser.xaml(.cs)`, `ManageQuestions.xaml(.cs)` — tools để quản lý user & câu hỏi

- `Utils/` — converters & helpers cho XAML
  - `PasswordBoxAssistant.cs`, `BoolToOpacityConverter.cs`, `BoolToVisibilityInverseConverter.cs`, `BoolInverseConverter.cs`, `FractionToWidthConverter.cs`, `HalfWidthConverter.cs`, `SecondsToLeftConverter.cs`, `TimeToColorBrushConverter.cs`.

- `Data/` — dữ liệu: `player.db`, `playerdata.json`, `playerauth.json` (legacy), `playerprefs.json`, `vong1_questions_*.json`, `vong2_question_*.json`.

---

## 3. Services — API chi tiết
Dưới đây mô tả các lớp dịch vụ (services) và các phương thức công khai, ý nghĩa, và file nơi định nghĩa.

### 3.1 AuthStore (Services/AuthStore.cs)
Mục đích: Lưu/đọc tài khoản, đăng ký, đăng nhập, update password. Hiện triển khai ghi/đọc tới SQLite DB (do `SqliteMigration`).

Public surface (hàm quan trọng):
- Constructor: `AuthStore(string? customPath = null)` — khởi tạo; đảm bảo database tồn tại gọi `SqliteMigration.EnsureDatabase()`; customPath nếu muốn dùng file JSON cũ (tương thích).
- `List<AuthUser> LoadAll()` — đọc tất cả auth users từ bảng `AuthUser` (SQLite). Trả về List<AuthUser> (không ném ngoại lệ ra ngoài; catch và trả list rỗng).
- `void SaveAll(List<AuthUser> users)` — ghi/replace toàn bộ records vào DB (DELETE rồi INSERT mỗi user).
- `bool EmailExists(string email)` — kiểm tra tồn tại theo email (case-insensitive)
- `bool UsernameExists(string username)` — kiểm tra username
- `bool TryAddUser(AuthUser user, out string errorCode)` — thêm user nếu không trùng; trả errorCode = "Email" | "Username" | "".
- `void AddUser(AuthUser u)` — tương thích cũ, gọi TryAddUser và bỏ qua trả về.
- `AuthUser? AuthenticateByEmail(string email, string password, bool requireAdmin = false)` — xác thực email + password; requireAdmin bắt buộc admin.
- `bool ExistsEmail/ExistsUserName(...)` và Async wrappers: `ExistsEmailAsync`, `TryLoginAsync`, `RegisterAsync`, `UpdatePasswordAsync`.
- `bool Register(string username, string email, string password, out string errorCode, bool isAdmin = false)` — wrapper sync dùng TryAddUser.
- `AuthUser? TryLogin(string userOrEmail, string password, bool requireAdmin = false)` — login bằng username hoặc email.
- `bool UpdatePassword(string email, string newPassword)` — cập nhật password theo email.

Ghi chú: Password ở dạng plain string trong DB hiện tại (không hash). Nếu muốn an toàn, cần migrate sang hashed passwords (bcrypt/Argon2).

Nơi dùng: `ViewModels/LoginViewModel.cs`, `ViewModels/AuthShellViewModel.cs`, `Views` (LoginWindow), `Admin/ManageUser.xaml.cs`.

---

### 3.2 PlayerDataStore (Services/PlayerDataStore.cs)
Mục đích: Lưu/đọc dữ liệu profile của người chơi, coins, điểm cao.

Public API:
- Constructor `PlayerDataStore(string? customPath = null)` — đảm bảo DB tồn tại qua `SqliteMigration.EnsureDatabase()` (còn dùng `customPath` cho legacy json compatibility).
- `List<PlayerData> LoadAll()` — load records từ `PlayerData` table.
- `void SaveAll(List<PlayerData> list)` — ghi toàn bộ records (DELETE + INSERT) vào DB.
- `PlayerData? GetByEmail(string email)` — trả về player theo email (case-insensitive).
- `PlayerData GetOrCreate(string email, string username)` — lấy hoặc tạo mới, đồng bộ username nếu khác. Ghi CreatedUtc/UpdatedUtc. Nếu username trống cố gắng lấy từ `AuthUser` table.
- `void Upsert(PlayerData data)` — insert or update record (update UpdatedUtc).

Nơi dùng: `ViewModels/*` (LoginViewModel dùng GetOrCreate; ProfileViewModel; Vong1ViewModel/Vong2ViewModel set Player profile), Admin: `ManageUser.xaml.cs` (save/load players).

---

### 3.3 SqliteMigration (Services/SqliteMigration.cs)
Mục đích: Khởi tạo database schema, migrate data từ JSON cũ sang SQLite, đảm bảo admin account tồn tại.

Public API:
- `string GetDbPath()` — path tới `Data/player.db`.
- `void EnsureDatabase()` — tạo file DB (nếu chưa), tạo bảng `AuthUser` và `PlayerData`, thêm cột mới nếu thiếu, seed admin account mặc định `admin@gmail.com` nếu DB mới.
- `void MigrateFromJson()` — đọc `playerauth.json` và `playerdata.json` rồi insert vào DB.
- `void NormalizeAdminAccount()` — xử lý trùng lặp admin (`admin@example.com` vs `admin@gmail.com`) và đảm bảo ít nhất 1 admin.

Nơi dùng: constructors của `AuthStore`, `PlayerDataStore`, manual calls.

---

### 3.4 EmailOtpSender & SmtpConfig (Services/EmailOtpSender in same file as SmtpConfig)
Mục đích: gửi OTP qua SMTP để xác minh email (đăng ký / reset mật khẩu).

API chính:
- `SmtpConfig` (class) — Host, Port, UseSsl, Username, Password, FromEmail, FromDisplay
- `bool IsConfigured(out string reason)` — kiểm tra cấu hình có hợp lệ (host, port, username, password, fromEmail) và điều kiện Gmail (FromEmail == Username, app password length check)
- `Task SendOtpAsync(string toEmail, string otp6)` — gửi email OTP (HTML) async; ném `InvalidOperationException` nếu SMTP chưa cấu hình.
- `string Flatten(Exception ex)` — utility flatten exception chain (dùng để hiển thị lỗi gửi email)

Config đọc từ `appsettings.json` (nếu có) thông qua `Microsoft.Extensions.Configuration`.

Nơi dùng: `ViewModels/LoginViewModel.cs` (SendOtpAsync, VerifyOtp flow).

---

### 3.5 DebugLog (Services/DebugLog.cs)
Mục đích: append log vào `Data/app.log`.
API:
- `void Info(string msg)`
- `void Error(string msg, Exception? ex = null)`

Nơi dùng: khắp project (ViewModels, Views, Services) để trace hành vi.

---

### 3.6 PathHelpers (Services/PathHelpers.cs)
Mục đích: tìm hoặc tạo thư mục `Data` dựa trên AppContext.BaseDirectory hoặc root project.
API:
- `static string FindDataFolder()` — trả về đường dẫn đến thư mục Data, tạo nếu cần.

Nơi dùng: hầu hết services & viewmodels để xác định các file JSON/DB.

---

### 3.7 UserPrefsStore (Services/UserPrefsStore.cs)
Mục đích: lưu các preference nhẹ (remember login, last email, selected difficulty).
API:
- `UserPrefs Load()` — đọc `playerprefs.json`.
- `void Save(UserPrefs prefs)` — ghi `playerprefs.json`.

Model `UserPrefs` có các field: LastEmail, RememberLogin, SelectedDifficulty.

Nơi dùng: `LoginViewModel` (Load prefs, Save), `UserMenuViewModel` (load SelectedDifficulty), `Vong1/Vong2` viewmodels.

---

### 3.8 SafeBitmapExtension (Services/SafeBitmapExtension.cs)
MarkupExtension giúp nạp ảnh an toàn trong XAML. Trả null nếu nạp thất bại.

Nơi định nghĩa: `Services/SafeBitmapExtension.cs`.

---

## 4. Domain models — chi tiết
Tất cả nằm trong `DomainModels/`.

### 4.1 AuthUser (DomainModels/AuthUser.cs)
Properties:
- `string Username` (alias `UserName` bằng JsonIgnore để tương thích code cũ)
- `string Email`
- `string Password` (plain-text trong DB hiện tại)
- `bool IsAdmin`

Được sử dụng trong: `AuthStore`, `ViewModels`, `Admin/ManageUser`.

### 4.2 PlayerData (DomainModels/PlayerData.cs)
Properties:
- `string Email`
- `string Username` (alias UserName)
- `int Coins`
- `int HighestScore`
- `int HighestScoreEasy/Normal/Hard`
- `DateTime CreatedUtc, UpdatedUtc`

Sử dụng: `PlayerDataStore`, `ViewModels` (Vong1/Vong2/Profile), `Admin/ManageUser`.

### 4.3 PlayerStats (DomainModels/PlayerStats.cs)
Lightweight runtime model: PlayerName, Coins, HighestScore, CorrectStreak; helper `ResetForNewGame()`.

### 4.4 Question (DomainModels/Question.cs)
Fields:
- `string? Q` — nội dung câu hỏi / prompt
- `string[]? Options` — chỉ dành cho Vòng 1 (trắc nghiệm)
- `int AnswerIndex` — chỉ số đáp án đúng (JsonIgnore viết default khi rỗng)
- `string? Tips` — gợi ý (dùng Vòng 2 để tách ký tự)
- `string? Answer` — đáp án text

Sử dụng: `Vong1ViewModel`, `Vong2ViewModel`, `ManageQuestions`.

---

## 5. ViewModels — API & điểm chú ý
Đây là nơi logic UI tập trung; các hàm/command quan trọng và file chứa.

### 5.1 LoginViewModel (ViewModels/LoginViewModel.cs)
Tính năng chính:
- Login + Remember Login (UserPrefsStore)
- Register flow với OTP: SendOtpCommand, VerifyOtpCommand, RegisterCommand
- Events: `LoginSucceeded` (AuthUser, PlayerData), `RegistrationSucceeded` (string message), `RecoveryRequested`
- Commands: `LoginCommand`, `RegisterCommand`, `SendOtpCommand`, `VerifyOtpCommand`, `SetTabCommand`, `OpenRecoveryCommand`.
- OTP logic: tạo 6 chữ số dùng RandomNumberGenerator, _otpSecret/_otpExpiresAtUtc; gửi bằng `EmailOtpSender.SendOtpAsync`.
- Validation: email regex, password min length (>=8), confirm pw match, AcceptTerms flag.

---

### New: Analytics / Telemetry (Services/AnalyticsService.cs)

I added a lightweight `AnalyticsService` and enhanced `DebugLog` to support structured event logging:

- `Services/DebugLog.cs` now exposes `LogEvent(string eventName, object? payload = null)` which appends JSON-lines to `Data/app_events.log` (UTC timestamps).
- `Services/AnalyticsService.cs` provides `LogEvent(string, object?)` and `LogError(string, Exception?)` which:
  - write locally via `DebugLog.LogEvent(...)` (always available), and
  - optionally POST the event to a remote endpoint if `Analytics:Endpoint` is set in `appsettings.json` (appsettings.json is optional and is .gitignored).

Usage example in code (already wired in views):
```
AnalyticsService.LogEvent("Vong1_GameStarted", new { difficulty = "Dễ" });
AnalyticsService.LogEvent("Vong1_GameEnded", new { score = 120 });
```

Config: add to `appsettings.json` (optional):
```
"Analytics": {
  "Endpoint": "https://your-analytics-endpoint.example.com/collect"
}
```

Notes:
- Events are saved locally to `Data/app_events.log` for offline analysis.
- Remote POST is fire-and-forget with basic logging on failures.
- This is intentionally lightweight — suitable for early-stage telemetry and debugging.

Sử dụng: `Views/LoginWindow.xaml.cs` (subscribe to `LoginSucceeded`, `RegistrationSucceeded`, `RecoveryRequested`).

Edge: OTP config checks `EmailOtpSender.IsConfigured(out why)` đọc `appsettings.json`.

### 5.2 AuthShellViewModel (ViewModels/AuthShellViewModel.cs)
Một biến thể MVVM dùng cho shell; cung cấp `LoginCommand`, `RegisterCommand`, events `OnLoginSucceeded`, `OnRegisterSucceeded`, `OnPlayerLoaded`.
Validation: basic email format and password rules.

### 5.3 UserMenuViewModel (ViewModels/UserMenuViewModel.cs)
- Holds `AuthUser` & `PlayerData` and exposes commands: Play, Leaderboard, Shop, AdminPanel (only if IsAdmin), Logout, Exit, Recovery, Profile, Difficulty selection.
- SelectedDifficulty persisted in `UserPrefsStore`.
- Events to open different windows.

### 5.4 ProfileViewModel (ViewModels/ProfileViewModel.cs)
- Loads player/profile info from `PlayerDataStore` and `AuthStore`.
- SavePassword(newPassword) — validate length >=6 then update via `AuthStore.SaveAll(users)`.
- Exposes Rank, IsAdmin, RankDisplay computed from players sorted by HighestScore.

### 5.5 LeaderBoardViewModel (ViewModels/LeaderBoardViewModel.cs)
- Loads `PlayerData` via `PlayerDataStore.LoadAll()` and builds `LeaderBoardItems` sorted by selected difficulty.
- Exposes `SelectedDifficulty`, `RefreshLeaderBoard`, `GetScoreForDifficulty`.
- Ignores admin accounts (via `AuthStore.LoadAll()` IsAdmin flag) when building list.

### 5.6 Vong1ViewModel (ViewModels/Vong1Models.cs)
- Rất nhiều logic: quản lý pools (easy/normal/hard) đọc từ `Data/vong1_questions_*.json` via `PathHelpers.FindDataFolder()` + Json deserialization.
- Xây danh sách câu theo phân bố (_distEasy/_distNormal/_distHard) tùy difficulty, SampleDistinct tránh trùng.
- Trò chơi: timer (DispatcherTimer ~60FPS), RemainingSeconds, Score, OptionStates (OptionVisualState[]), 50:50 (Can5050, FiftyFifty()), Skip, NextQuestion(), Answering logic.
- Events: `OnGameEnded`, `OnToast`.
- Player profile integration: `PlayerDataStore` để lưu Coins/HighestScore.

File lớn (~900+ lines): nhiều helper functions (KeyFor, BuildQuestionListForDifficulty, Sampling, Shuffle, Timer etc.).

### 5.7 Vong2ViewModel (ViewModels/Vong2ViewModel.cs)
- Game sắp xếp ký tự: `Characters` (CharSlot), `CurrentAnswerChars`, `AnswerSlots`, `ConfirmAnswer`, `UndoLast`, `Skip`, `UseAI()` (AI assist logic), timer.
- AI assist: chi phí 30 coins (bỏ qua nếu IsAdmin), pushes 1 correct char, hoặc nếu >60% filled auto-skip without points.
- Exposes `StartGame`, `NextQuestion`, `LoadQuestions`, `SetPlayerProfile`, `SkipToQuestion(int)` (admin-only).

---

## 6. Views (Windows & code-behind) — hành vi & kết nối
Các file XAML + code-behind (.xaml.cs) chứa UI và subscribe các event từ viewmodels.

- `LoginWindow.xaml.cs` — tạo `LoginViewModel`, subscribe `LoginSucceeded` để mở `UserMenuWindow`. Handlers để mởi `RecoveryPassword` window. Gọi `Show()`/`Hide()` khi điều hướng.
- `UserMenuWindow` — (không liệt kê chi tiết ở trên) dùng `UserMenuViewModel` và xử lý đóng/đăng xuất.
- `Vong1.xaml.cs` — nhiều UI effects (ShowPopup, animation), bắt event từ Vong1ViewModel.OnGameEnded và OnToast. Button handlers (BtnA/BtnB/BtnC/BtnD, Btn5050, BtnSkip, BtnPause/Resume/Replay/Exit).
- `Vong2.xaml.cs` — tương tự Vong1 nhưng cho Vòng 2; AI assist repurposes 50:50 button. Admin-only SkipToQuestion overlay.
- `LeaderBoard.xaml.cs` — init DataContext = LeaderBoardViewModel; customize rank badges visuals.
- `Profile.xaml.cs` — toggling password visibility via overlay TextBox, Save button calls `ProfileViewModel.SavePassword`.
- `ManageUser.xaml.cs` — admin grid management: load from AuthStore & PlayerDataStore, add/cancel new rows, delete selected users, validation (empty email, duplicates), SaveAll writes to both stores.
- `ManageQuestions.xaml.cs` — admin UI to edit question JSON files under `Data/`, file selection, add/delete rows, validation: for Vong2 require AnswerText & Tips; for Vong1 ensure 4 options and AnswerIndex in 0..3.

---

## 7. Utils (XAML converters & helpers)
Các file trong `Utils/`:
- `PasswordBoxAssistant.cs` — attached properties để binding password (BoundPassword + BindPassword).
- `BoolToOpacityConverter`, `BoolToVisibilityInverseConverter`, `BoolInverseConverter` — converters cho binding.
- `FractionToWidthConverter.cs` (IMultiValueConverter) — dùng cho tính width thanh timer (trackWidth*(remaining/total)).
- `HalfWidthConverter` — trả nửa width.
- `SecondsToLeftConverter` — convert seconds -> Canvas.Left cho marker.
- `TimeToColorBrushConverter` — IMultiValueConverter, chuyển remaining/total (+markers) thành LinearGradientBrush với palette green->yellow->red, có accent gần milestone.

Nơi dùng: XAML binding trong Views (Timer bars, visibility, opacity, color brush).

---

## 8. Admin tools
- `AdminPanelWindow` — opens `ManageUser` and `ManageQuestions`.

### ManageUser
File: `Admin/ManageUser.xaml.cs`.
- Loads auth & player data and hiển thị `DataGrid` (rows: `PlayerAdminRow` model defined inside file).
- Hỗ trợ add new, cancel new, delete selected, select all, validation before save: non-empty email, simple email format check, duplicate emails.
- SaveAll merges rows into `AuthStore.SaveAll()` và `PlayerDataStore.SaveAll()`.

### ManageQuestions
File: `Admin/ManageQuestions.xaml.cs`.
- Tìm tất cả file `vong1_questions_*.json`, `vong2_question_*.json`, `questions_*.json` trong `Data/`.
- Load JSON -> `List<Question>`, hiển thị trong DataGrid, edit, add, delete.
- Validate rows before save; serialize back with System.Text.Json.

---

## 9. Dữ liệu & file on-disk
- SQLite DB: `Data/player.db` (bảng `AuthUser`, `PlayerData`).
- Legacy JSON (project supports migration): `Data/playerauth.json`, `Data/playerdata.json`.
- Prefs: `Data/playerprefs.json`.
- Questions: `Data/vong1_questions_easy.json`, `Data/vong1_questions_normal.json`, `Data/vong1_questions_hard.json`, `Data/vong2_question_*.json`.
- Log: `Data/app.log`.

---

## 10. Chạy & cấu hình
- Cấu hình SMTP: `appsettings.json` (optional) — section `Smtp` có thể chứa Host, Port, Username, Password, FromEmail, FromDisplay.
- Để server email hoạt động chuẩn với Gmail, cần app password 16 ký tự, FromEmail == Username.

Chạy ứng dụng (từ solution root):
```powershell
# từ folder chứa .sln
dotnet run --project VuaTiengViet\VuaTiengViet.csproj
```

---

## 11. Ghi chú bảo mật & nâng cấp cần ưu tiên
- Passwords được lưu plain text trong SQLite (AuthUser.Password). Nên migrate sang hashed passwords (bcrypt/Argon2). Cần thêm migration: new column PasswordHash và back-compat strategy.
- SMTP credentials có thể nằm trong `appsettings.json` — không commit vào git.

Nâng cấp ưu tiên:
- Hash password + migrate.
- Unit tests cho `AuthStore` và `PlayerDataStore`.
- Tạo small wrapper/abstraction `IAuthStore` và `IPlayerDataStore` để dễ mock và test.
- Thêm retry/timeout rõ ràng cho Email sending (hiện dùng SmtpClient with Timeout 20000ms).

---

## 12. Quick reference: hàm/command/event chính (một dòng)
- `AuthStore.LoadAll()` — đọc users
- `AuthStore.TryAddUser(u, out err)` — thêm user kiểm tra trùng
- `AuthStore.TryLogin(userOrEmail, password)` — login
- `AuthStore.UpdatePassword(email, newPw)` — update pw
- `PlayerDataStore.LoadAll()` — đọc players
- `PlayerDataStore.GetOrCreate(email, username)` — lấy hoặc tạo player
- `SqliteMigration.EnsureDatabase()` — tạo DB/schema + seed admin
- `EmailOtpSender.SendOtpAsync(toEmail, otp6)` — gửi OTP
- `LoginViewModel.SendOtpCommand` / `VerifyOtpCommand` / `RegisterCommand` / `LoginCommand`
- `Vong1ViewModel.Answer(index)` / `NextQuestion()` / `FiftyFifty()` / `Skip()` / events `OnGameEnded`, `OnToast`
- `Vong2ViewModel.ConfirmAnswer()` / `UseAI()` / `SkipToQuestion(int)`
- Admin: `ManageUser.SaveAll()` và `ManageQuestions.BtnSave_Click` -> write JSON

---

## 13. Gợi ý cấu trúc test & extension
- Tạo project test (xUnit): `VuaTiengViet.Tests`
  - Test `AuthStore` behavior: Register, duplicate email/username, TryLogin, UpdatePassword.
  - Test `PlayerDataStore`: GetOrCreate, Upsert.
  - Mock PathHelpers.FindDataFolder() bằng temp folder và khởi tạo DB bằng `SqliteMigration.EnsureDatabase()` để kiểm thử.
- Refactor nhỏ: tách logic I/O khỏi constructors để dễ inject environment path (hiện có optional customPath param trong stores — hữu ích cho tests).

---

## 14. Tài liệu nhanh: nơi tìm hàm trong code
- Services:
  - `Services/AuthStore.cs`
  - `Services/PlayerDataStore.cs`
  - `Services/SqliteMigration.cs`
  - `Services/EmailOtpSender` (cùng file SmtpConfig)
  - `Services/DebugLog.cs`, `Services/PathHelpers.cs`, `Services/UserPrefsStore.cs`, `Services/SafeBitmapExtension.cs`

- DomainModels: `DomainModels/*.cs` (AuthUser, PlayerData, PlayerStats, Question)
- ViewModels: `ViewModels/*.cs` (LoginViewModel, Vong1Models, Vong2ViewModel, LeaderBoardViewModel, ProfileViewModel, UserMenuViewModel, AuthShellViewModel)
- Views: `Views/*.xaml.cs` (code-behind)
- Admin: `Admin/ManageUser.xaml.cs`, `Admin/ManageQuestions.xaml.cs`
- Utils converters: `Utils/*.cs`

---

## 15. Kết luận & bước tiếp theo
Tôi đã tạo tài liệu `DOC_API_REFERENCE.md` (file này). Nội dung trên là bản mô tả chi tiết các API/hàm/feature chính và vị trí trong project. Gợi ý tiếp theo tôi có thể làm cho bạn (chọn 1 trong):
- Tạo test unit cho `AuthStore` & `PlayerDataStore` (tạo test project + tests cơ bản) và chạy.
- Triển khai hashing password migration (migrate DB & update AuthStore).
- Viết script import CSV questions (dùng CsvHelper) và giao diện trong `ManageQuestions`.

Bạn muốn tôi làm bước nào tiếp theo?

---

## 16. Ý tưởng thuật toán (Algorithm ideas)

Phần này mô tả các thuật toán chính đang được sử dụng trong project, các lựa chọn thiết kế thuật toán hiện tại, phân tích độ phức tạp, và đề xuất cải tiến (với pseudocode khi hữu ích). Mục tiêu: giúp bạn hiểu rõ hơn về mặt kỹ thuật, tối ưu hoá hiệu năng, dễ bảo trì và mở rộng.

1) Chọn & phân phối câu hỏi (Vòng 1)
 - Hiện trạng: Vong1ViewModel tải 3 pool (easy/normal/hard), hợp nhất vào `_allQuestions` (unique theo KeyFor), sau đó áp phân phối (_distEasy/_distNormal/_distHard) và dùng các hàm SampleDistinct / TakeFromPoolsDistinct để lấy bộ câu không trùng.
 - Thuật toán chính: lấy mẫu ngẫu nhiên không lặp (sampling without replacement) từ nhiều nguồn ưu tiên.
 - Độ phức tạp: tạo danh sách union O(N) (N = tổng câu), sau đó shuffle O(N) hoặc sampling O(k) cho k câu cần lấy. Tổng O(N) chuẩn bị + O(k) lấy mẫu.
 - Vấn đề & cải tiến:
   * Với pool lớn, đọc toàn bộ JSON vào memory có thể tốn bộ nhớ. Cải tiến: stream đọc JSON và build index/metadata (ví dụ: chỉ giữ key + offset trên đĩa) để sample bằng phương pháp reservoir sampling hoặc bằng chọn ngẫu nhiên chỉ những mục cần thiết.
   * Để đảm bảo không lặp qua nhiều lượt chơi, duy trì metadata sử dụng Bloom filter hoặc hash set nhưng lưu trên disk (cache) để tránh chọn lại toàn bộ các câu đã xuất hiện gần đây.
 - Pseudocode (simple sampling without replacement):
   ```text
   function sampleDistinct(sourceList, count, excludeSet):
       pool = [x in sourceList if KeyFor(x) not in excludeSet]
       if pool.size <= count: return pool
       // Fisher-Yates partial shuffle
       for i in 0..count-1:
           j = random(i, pool.size-1)
           swap(pool[i], pool[j])
       return pool[0..count-1]
   ```

2) Xáo trộn & sắp xếp (Shuffle)
 - Hiện trạng: shuffle dùng LINQ OrderBy(_ => rng.Next()) ở một số nơi và Fisher-Yates cho shuffle nội bộ.
 - Độ phức tạp: Fisher-Yates O(n), OrderBy-rng O(n log n) (không tối ưu) — nên thống nhất dùng Fisher-Yates khi cần shuffle thực sự.
 - Đề xuất: thay thế mọi OrderBy(_ => rng.Next()) bằng Fisher-Yates để đảm bảo hiệu năng và phân bố ngẫu nhiên đúng.

3) Timer & loop game (~60 FPS)
 - Hiện trạng: DispatcherTimer interval ~16ms (60FPS) để cập nhật RemainingSeconds, vẽ hiệu ứng mượt.
 - Lưu ý thuật toán: cập nhật dựa trên delta-time (DateTime.Now - lastTick) để đảm bảo tính chính xác khi Tick bị gián đoạn.
 - Độ phức tạp: O(1) mỗi tick; cần đảm bảo xử lý nhẹ trong tick (không block UI thread).
 - Cải tiến: di chuyển tính toán nặng (ví dụ logging/analytics) ra background thread; throttle các cập nhật UI (ví dụ cập nhật text chỉ mỗi 100ms thay vì mọi tick).

4) 50:50 (FiftyFifty) và loại đáp án
 - Hiện trạng: hàm FiftyFifty chọn 2 đáp án sai để disable; thực thi trên OptionStates array.
 - Thuật toán: chọn ngẫu nhiên 2 index khác đáp án đúng.
 - Pseudocode:
   ```text
   function fiftyFifty(correctIndex, optionsCount=4):
       candidates = [i for i in 0..optionsCount-1 if i != correctIndex]
       shuffle(candidates)
       disabled = candidates[0..(candidatesToDisable-1)]
       return disabled
   ```
 - Độ phức tạp: O(m) where m = optionsCount (thường 4)

5) AI assist (Vòng 2)
 - Hiện trạng: UseAI() tìm ký tự phù hợp chưa dùng (Characters where !IsTaken && Value == needed) và push vào answer; nếu >60% filled thì auto-skip.
 - Thuật toán: greedy chọn ký tự có OriginalIndex nhỏ nhất (hoặc khác) để duy trì tính ổn định giao diện.
 - Phân tích: O(c) per use (c = số ký tự trong pool, thường nhỏ). Chi phí coins được kiểm tra trước.
 - Cải tiến: nếu cần AI phức tạp hơn, xây mô hình gợi ý dựa trên n-gram hoặc thống kê tần suất (dùng tập câu hỏi để huấn luyện), hoặc dùng beam search cho multi-step hints.

6) Leaderboard & sorting
 - Hiện trạng: tải toàn bộ PlayerData, filter admin, sort theo HighestScore hoặc theo SelectedDifficulty mapping.
 - Độ phức tạp: O(P log P) với P = số player; tốt cho P nhỏ (<10k). Nếu P lớn (>100k), cần pagination & index ở DB.
 - Cải tiến:
   * Dùng SQLite ORDER BY và LIMIT/OFFSET cho pagination, tránh load toàn bộ vào memory.
   * Giữ cache top-N in-memory và chỉ refresh incremental khi có update (Upsert) để hiển thị nhanh.

7) Persistence & Migration (JSON -> SQLite)
 - Hiện trạng: `SqliteMigration.MigrateFromJson()` đọc JSON đầy đủ rồi insert vào DB.
 - Độ phức tạp: O(N) with N records. Việc insert nên dùng transaction (đã dùng) và prepared statements (đã dùng) để nhanh.
 - Cải tiến: nếu file JSON rất lớn, dùng streaming API của System.Text.Json (Utf8JsonReader) để đọc từng object và INSERT theo batch, tránh allocate quá nhiều list.

8) OTP generation & security
 - Hiện trạng: OTP tạo bằng RandomNumberGenerator.GetInt32(0, 1_000_000) -> 6 chữ số; lưu secret tạm thời trong VM với expiresAt.
 - Độ an toàn: RNG crypto-secure tốt; OTP lưu trong process memory (ephemeral). Thời hạn 5 phút hợp lý.
 - Cải tiến: nếu cần robust hơn: lưu OTP (hashed) vào SQLite với TTL và số lần thử; rate-limit per-email; log failed attempts.

9) Password storage (bảo mật)
 - Hiện trạng: mật khẩu lưu plain-text ở DB.
 - Bắt buộc sửa: migrate sang hashing (bcrypt/Argon2). Thiết kế:
   * Thêm cột `PasswordHash` (TEXT) và `PasswordSalt` hoặc dùng built-in hashing algorithm with work factor.
   * Khi đăng nhập: nếu record có PasswordHash, verify; nếu không (legacy plain), verify plain then migrate (hash và ghi vào DB, xóa plain hoặc giữ cho tương thích).
 - Pseudocode migrate-on-login:
   ```text
   function verifyLogin(user, inputPw):
       if user.PasswordHash != null: return verifyHash(inputPw, user.PasswordHash)
       else if user.Password == inputPw:
           user.PasswordHash = hash(inputPw)
           user.Password = null
           Save(user)
           return true
       else return false
   ```

10) Import/Export CSV & parsing (Admin)
 - Hiện trạng: csproj đã include CsvHelper; admin UI hiện chỉnh JSON trực tiếp.
 - Gợi ý: implement import CSV with validation pipeline:
   * Parse CSV row-by-row using CsvHelper (streaming), validate (email format, options count, answer index), accumulate errors, show preview, then commit to JSON/DB in batch.
 - Độ phức tạp: O(R) with R rows.

11) Caching & debounce
 - Cần cache các resource lặp (images, question pools) và debounce các cập nhật UI intensive.
 - Đề xuất: cache BitmapImage trong MemoryCache keyed by path; release when memory high.

12) Concurrency & thread-safety
 - UI đang dùng Dispatcher (UI thread). Các thao tác I/O lớn đã dispatch ra Task.Run trong ViewModels (LoginViewModel làm đúng cho Auth/Player I/O).
 - Lưu ý: các phương thức SaveAll hiện làm DELETE + INSERT; nếu có multi-threaded access, cần lock/transaction (DB đã dùng transaction). Đảm bảo các store không bị gọi đồng thời từ nhiều thread.

13) Logging & telemetry nhẹ
 - Hiện DebugLog append text file; tốt cho debugging local.
 - Gợi ý: bổ sung structured logging (JSON lines) để dễ phân tích; thêm levels và correlation id cho một phiên chơi để trace.

14) Tối ưu hóa I/O cho thiết bị chậm
 - Batch writes: gộp nhiều upsert/insert vào transaction (đã thực hiện). Đối với frequent small writes (ví dụ cập nhật coins sau mỗi câu), dùng debounce (ghi sau x giây hoặc sau N sự kiện) để giảm IO.

15) Độ phức tạp tóm tắt (big-O) cho các thao tác chính
 - Tải tất cả users/players: O(R) đọc DB rồi O(R log R) nếu sort.
 - Build question pool: O(N) to merge + O(k) to sample k câu.
 - Shuffle (Fisher-Yates): O(n).
 - Leaderboard top-K via DB ORDER BY + LIMIT: O(K log N) hoặc DB optimized depending index.

---

## 17. Kết luận thuật toán
Tài liệu này đưa ra bức tranh toàn diện về các thuật toán đang dùng và các điểm có thể cải thiện: đổi OrderBy-rng thành Fisher-Yates, stream/ôm lược JSON lớn, migrate mật khẩu sang hash, dùng SQLite cho pagination & top-K queries, và tách công việc nặng ra background để UI luôn mượt. Nếu bạn muốn, tôi có thể:
- Triển khai hashing mật khẩu (migrate-on-login + batch migration tool).
- Viết unit tests cho các thuật toán sampling & shuffle.
- Viết import CSV streaming với preview errors.

Chọn 1 hành động để tôi bắt đầu thực hiện trên codebase.