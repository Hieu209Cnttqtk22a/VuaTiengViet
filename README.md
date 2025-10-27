# 🎯 VuaTiengViet - Game Trí Tuệ Tiếng Việt

<div align="center">
   <img src="VuaTiengViet/Assets/logo.png" alt="VuaTiengViet Logo" width="1024"/>
  
   [![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com/)
   [![WPF](https://img.shields.io/badge/WPF-Windows-0078D4?style=for-the-badge&logo=windows)](https://learn.microsoft.com/dotnet/desktop/wpf/)
   [![Material Design](https://img.shields.io/badge/Material%20Design-UI-4285F4?style=for-the-badge&logo=material-design)](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit)
   [![SQLite](https://img.shields.io/badge/SQLite-Database-003B57?style=for-the-badge&logo=sqlite)](https://sqlite.org/)
   [![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=c-sharp)](https://learn.microsoft.com/dotnet/csharp/)
   [![XAML](https://img.shields.io/badge/XAML-UI-0C54C2?style=for-the-badge)](https://learn.microsoft.com/dotnet/desktop/wpf/xaml/)
</div>

## 📋 Giới thiệu

VuaTiengViet là game trí tuệ tiếng Việt trên Windows (.NET 8 + WPF), giúp luyện tập từ vựng/khả năng ngôn ngữ qua nhiều cơ chế chơi và mức độ khó. Dữ liệu và tài khoản được lưu cục bộ (SQLite) — không thu thập dữ liệu cá nhân.

> Lưu ý Windows Defender: Đây là ứng dụng giáo dục hợp pháp. Nếu bị cảnh báo nhầm, hãy thêm thư mục build vào Exclusions (chi tiết bên dưới).

## ✨ Tính năng chính

### 🎮 Gameplay (3 vòng)
- Vòng 1: Trắc nghiệm 4 đáp án, có 50:50 (tối đa 5 lần/ván, tốn 30 coins, admin miễn phí).
- Vòng 2: Xếp ký tự theo Tips để tạo đáp án; AI Assist đẩy 1 ký tự đúng (tối đa 5 lần/ván, tốn 30 coins; >60% sẽ auto-skip câu).
- Vòng 3: Tìm từ trên lưới ký tự theo 4 hướng; Tip bật sáng 1 ô đúng (tốn 50 coins, admin miễn phí).

Chung: 3 mức độ khó (Dễ/Trung Bình/Khó) với hệ số điểm 1.0/1.2/1.5; tính điểm theo thời gian còn lại; thưởng coins mỗi 3 câu đúng liên tiếp.

### 👤 Người dùng
- Đăng ký có OTP email (6 chữ số, hiệu lực 5 phút), đăng nhập bằng Email hoặc Username.
- Khôi phục mật khẩu qua email (cần cấu hình SMTP).
- Hồ sơ cá nhân (điểm cao, thứ hạng) và Bảng xếp hạng theo độ khó.

### 🛠️ Quản trị (Admin)
- Màn quản trị nội dung: Quản lý câu hỏi cho **3 vòng chơi** (Vòng 1 & 2 trong tab riêng, Vòng 3 trong tab riêng).
  - **Tab Vòng 1 & 2**: CRUD câu hỏi trắc nghiệm và xếp chữ (thêm/xóa/sửa câu hỏi, lưu về JSON).
  - **Tab Vòng 3**: CRUD danh sách đáp án cho vòng tìm từ (format JSON đơn giản: `{ "chars": "...", "questions": [{"Answers": "..."}, ...] }`).
- Màn quản trị tài khoản: Quản lý người dùng, phân quyền admin, chỉnh sửa điểm/coins.
- Seed admin mặc định khi DB mới (email `admin@gmail.com`, mật khẩu `admin123` — **hãy đổi ngay sau lần đầu đăng nhập**).

## 🏗️ Công nghệ & gói NuGet

- .NET 8 (Windows), WPF, MVVM (RelayCommand tự viết; CommunityToolkit.Mvvm đã tham chiếu sẵn).
- UI: Material Design in XAML; Converters/Assistants tuỳ chỉnh trong `Utils/`.
- Dữ liệu: 
  - **SQLite** (Microsoft.Data.Sqlite) - Database chính lưu AuthUser, PlayerData
  - **JSON** (System.Text.Json) - Lưu câu hỏi game và cài đặt người dùng
  - PathHelpers định vị `Data/` thông minh
- Cấu hình: Microsoft.Extensions.Configuration (nạp `appsettings.json`).
- Email: System.Net.Mail + cấu hình SMTP từ `appsettings.json`.
- Âm thanh/Dữ liệu: NAudio, CsvHelper (sẵn sàng dùng cho hiệu ứng âm thanh, import/export câu hỏi).

### Database Schema (SQLite)

**Bảng AuthUser** - Xác thực và phân quyền:
```sql
CREATE TABLE AuthUser (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL,
    Email TEXT NOT NULL,
    Password TEXT NOT NULL,
    IsAdmin INTEGER NOT NULL
);
```

**Bảng PlayerData** - Dữ liệu người chơi:
```sql
CREATE TABLE PlayerData (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Email TEXT NOT NULL,
    Username TEXT,
    Coins INTEGER,
    HighestScore INTEGER,
    HighestScoreEasy INTEGER DEFAULT 0,
    HighestScoreNormal INTEGER DEFAULT 0,
    HighestScoreHard INTEGER DEFAULT 0,
    CreatedUtc TEXT,
    UpdatedUtc TEXT
);
```

Chi tiết: xem `DOC_DATABASE.md` để biết cấu trúc đầy đủ, migration, và cách sử dụng AuthStore/PlayerDataStore.

Trích từ csproj:
```xml
<PackageReference Include="CommunityToolkit.Mvvm" Version="8.4.0" />
<PackageReference Include="CsvHelper" Version="33.1.0" />
<PackageReference Include="MaterialDesignColors" Version="5.2.1" />
<PackageReference Include="MaterialDesignThemes" Version="5.2.1" />
<PackageReference Include="Microsoft.Data.Sqlite" Version="8.0.0" />
<PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="9.0.9" />
<PackageReference Include="Microsoft.Extensions.Hosting" Version="9.0.9" />
<PackageReference Include="NAudio" Version="2.2.1" />
<PackageReference Include="Newtonsoft.Json" Version="13.0.4" />
```

## 📁 Cấu trúc project chi tiết

### Thư mục và file chính

```
VuaTiengViet/
├── 📂 Admin/                           # Quản trị hệ thống
│   ├── AdminPanelWindow.xaml           # Cửa sổ chính admin panel
│   ├── AdminPanelWindow.xaml.cs        # Logic: điều hướng, quản lý menu quản trị
│   ├── ManageQuestions.xaml            # Giao diện CRUD câu hỏi (2 tab: Vòng 1&2, Vòng 3)
│   ├── ManageQuestions.xaml.cs         # Logic: tải/thêm/xoá/sửa câu hỏi JSON theo vòng
│   │                                   # - Tab 1: Vòng 1 & 2 (trắc nghiệm, xếp chữ)
│   │                                   # - Tab 2: Vòng 3 (danh sách đáp án tìm từ)
│   ├── ManageUser.xaml                 # Giao diện CRUD tài khoản, phân quyền admin
│   └── ManageUser.xaml.cs              # Logic: quản lý người dùng từ DB (AuthUser, PlayerData)
│
├── 📂 Assets/                          # Tài nguyên ứng dụng
│   ├── logo.png                        # Logo ứng dụng (tham chiếu trong XAML)
│   └── (các ảnh/icon khác)
│
├── 📂 Data/                            # Dữ liệu cục bộ (tạo tự động nếu không có)
│   ├── player.db                       # Cơ sở dữ liệu SQLite (AuthUser, PlayerData)
│   ├── playerprefs.json                # Cài đặt người dùng (email nhớ, độ khó, v.v.)
│   ├── app.log                         # Nhật ký hoạt động (Info/Error)
│   ├── vong1_questions_easy.json       # Câu trắc nghiệm vòng 1 - độ khó "Dễ"
│   ├── vong1_questions_normal.json     # Câu trắc nghiệm vòng 1 - độ khó "Trung bình"
│   ├── vong1_questions_hard.json       # Câu trắc nghiệm vòng 1 - độ khó "Khó"
│   ├── vong2_question_easy.json        # Câu xếp chữ vòng 2 - độ khó "Dễ"
│   ├── vong2_question_normal.json      # Câu xếp chữ vòng 2 - độ khó "Trung bình"
│   ├── vong2_question_hard.json        # Câu xếp chữ vòng 2 - độ khó "Khó"
│   ├── vong3_question_easy.json        # Câu tìm từ vòng 3 - độ khó "Dễ"
│   ├── vong3_question_normal.json      # Câu tìm từ vòng 3 - độ khó "Trung bình"
│   ├── vong3_question_hard.json        # Câu tìm từ vòng 3 - độ khó "Khó"
│   └── (playerauth.json, playerdata.json - dữ liệu cũ JSON, tự động migrate sang DB)
│
├── 📂 DomainModels/                    # Models dữ liệu domain
│   ├── AuthUser.cs                     # Model: người dùng (Username, Email, Password, IsAdmin)
│   ├── PlayerData.cs                   # Model: dữ liệu người chơi (Email, Coins, điểm theo vòng/độ khó, v.v.)
│   ├── PlayerStats.cs                  # Model: thống kê (tuỳ chọn, dự trữ)
│   ├── Question.cs                     # Model: câu hỏi (Q, Options, AnswerIndex/Answer, Tips)
│   └── SmtpConfig.cs                   # Cấu hình SMTP + lớp EmailOtpSender (gửi OTP/email)
│
├── 📂 Services/                        # Business logic, truy cập dữ liệu
│   ├── AuthStore.cs                    # CRUD người dùng (SQLite): login, register, kiểm tra trùng, đổi mật khẩu
│   ├── PlayerDataStore.cs              # CRUD dữ liệu người chơi: tạo/cập nhật hồ sơ, upsert điểm/coins
│   ├── SqliteMigration.cs              # Khởi tạo DB, migrate JSON→SQLite, seed admin, đảm bảo schema
│   │                                   # - EnsureDatabase(): Tạo bảng AuthUser, PlayerData nếu chưa có
│   │                                   # - MigrateFromJson(): Chuyển dữ liệu JSON cũ sang SQLite
│   │                                   # - NormalizeAdminAccount(): Đảm bảo có ít nhất 1 admin
│   ├── PathHelpers.cs                  # Định vị thư mục Data (thông minh: tìm upward từ csproj/exe)
│   ├── UserPrefsStore.cs               # Lưu/tải cài đặt người dùng từ playerprefs.json
│   ├── DebugLog.cs                     # Ghi log vào app.log (thread-safe, try/catch để không crash)
│   ├── NavigationService.cs            # (tuỳ chọn) Điều hướng window
│   └── SafeBitmapExtension.cs          # (tuỳ chọn) Xử lý ảnh an toàn trong XAML
│
├── 📂 Utils/                           # Converters, Assistants, Helpers cho XAML/UI
│   ├── BoolInverseConverter.cs         # Convert: bool → !bool (ẩn/hiện nút khi NOT điều kiện)
│   ├── BoolToOpacityConverter.cs       # Convert: bool → opacity (mờ/sáng)
│   ├── BoolToVisibilityInverseConverter.cs # Convert: bool → Visibility.Collapsed (ngược chiều)
│   ├── FractionToWidthConverter.cs     # Convert: double (0.0-1.0) → chiều rộng phần trăm
│   ├── HalfWidthConverter.cs           # Convert: double → 50% chiều rộng
│   ├── PasswordBoxAssistant.cs         # Attached behavior để bind password (WPF security)
│   ├── SecondsToLeftConverter.cs       # Convert: int giây → "X seconds left"
│   └── TimeToColorBrushConverter.cs    # Convert: thời gian còn lại → màu (đỏ nếu sắp hết)
│
├── 📂 ViewModels/                      # MVVM ViewModels (INotifyPropertyChanged)
│   ├── _base.cs                        # Base class: ViewModelBase + RelayCommand (ICommand tự viết)
│   ├── LoginViewModel.cs               # ViewModel đăng nhập/đăng ký/OTP/khôi phục mật khẩu
│   │                                   # - Commands: Login, Register, SendOTP, VerifyOTP, OpenRecovery
│   │                                   # - Properties: email, password, OTP code, verification state
│   ├── AuthShellViewModel.cs           # (tuỳ chọn) ViewModel shell xác thực
│   ├── UserMenuViewModel.cs            # ViewModel menu chính sau đăng nhập
│   │                                   # - Commands: PlayVong1, PlayVong2, PlayVong3, Leaderboard, Profile, AdminPanel, Logout
│   │                                   # - Properties: tên người chơi, rank, coins, độ khó đã chọn
│   ├── ProfileViewModel.cs             # ViewModel hồ sơ cá nhân
│   │                                   # - Hiển thị: email, tên, rank, điểm cao theo vòng/độ khó
│   │                                   # - Command: đổi mật khẩu
│   ├── LeaderBoardViewModel.cs         # ViewModel bảng xếp hạng
│   │                                   # - Load tất cả người chơi (loại admin), sắp theo điểm, lọc độ khó
│   │                                   # - ObservableCollection<LeaderBoardPlayerDisplay>
│   ├── Vong1Models.cs                  # Vong1ViewModel: trắc nghiệm 4 đáp án
│   │                                   # - Commands: Answer (chọn đáp án), FiftyFifty, Skip, ReplaceCurrentQuestion (admin)
│   │                                   # - Logic: phân phối câu (Easy→Normal→Hard), tính điểm theo thời gian + độ khó
│   │                                   # - Properties: câu hỏi hiện tại, đáp án, trạng thái option (Normal/Correct/Wrong/Disabled)
│   ├── Vong2ViewModel.cs               # Vong2ViewModel: xếp ký tự thành đáp án
│   │                                   # - Commands: AddCharacter, RemoveCharacter, Confirm, UseAI, Skip
│   │                                   # - Logic: sinh CharSlot từ Tips, AnswerSlots để xếp
│   │                                   # - Properties: CharSlot/AnswerSlot collections, hiển thị chuỗi xếp được
│   ├── Vong3ViewModel.cs               # Vong3ViewModel: tìm từ trên lưới
│   │                                   # - Commands: ConfirmAnswer, SkipCurrentQuestion, ApplyTipSelection
│   │                                   # - Logic: sinh lưới chữ (10x10), chèn từ theo 4 hướng, xác nhận path
│   │                                   # - Properties: grid Cells, TargetWord, SolutionPath, thời gian
│   └── (Vong1ViewModel được khai báo trong Vong1Models.cs)
│
├── 📂 Views/                           # XAML Windows/UserControls (UI)
│   ├── LoginWindow.xaml                # Cửa sổ đăng nhập/đăng ký/khôi phục (tab)
│   ├── LoginWindow.xaml.cs             # Code-behind: tối thiểu, chủ yếu binding với LoginViewModel
│   ├── UserMenuWindow.xaml             # Cửa sổ menu chính (nút Vong1/2/3, Leaderboard, Profile, Admin, Logout)
│   ├── UserMenuWindow.xaml.cs          # Code-behind: điều hướng mở cửa sổ Vong/Admin
│   ├── LeaderBoard.xaml                # Giao diện bảng xếp hạng (DataGrid hoặc ItemsControl)
│   ├── LeaderBoard.xaml.cs             # Code-behind: tải dữ liệu, lọc theo độ khó
│   ├── Profile.xaml                    # Giao diện hồ sơ cá nhân (hiển thị rank, thống kê)
│   ├── Profile.xaml.cs                 # Code-behind: tải ProfileViewModel
│   ├── RecoveryPassword.xaml           # Giao diện khôi phục mật khẩu
│   ├── RecoveryPassword.xaml.cs        # Code-behind: sinh mật khẩu mạnh, gửi email qua SMTP
│   ├── SuccessPopup.xaml               # Popup hiển thị thông báo thành công
│   └── SuccessPopup.xaml.cs            # Code-behind: đơn giản (tự đóng sau timeout)
│
├── 📂 VongViews/                       # (Tuỳ chọn) Tách riêng UI các vòng để code sạch
│   ├── Vong1View.xaml                  # Trắc nghiệm
│   ├── Vong1View.xaml.cs               # Logic hiển thị nút 50:50, skip, đáp án
│   ├── Vong2View.xaml                  # Xếp chữ
│   ├── Vong2View.xaml.cs               # Logic drag/drop CharSlots → AnswerSlots
│   ├── Vong3View.xaml                  # Tìm từ
│   └── Vong3View.xaml.cs               # Logic click ô trên lưới, highlight path tìm được
│
├── 📄 App.xaml                         # Ứng dụng gốc: StartupUri, Resources (converters, styles)
├── 📄 App.xaml.cs                      # Code-behind: OnStartup (migrate JSON→DB, load prefs, khởi động guard timer)
├── 📄 AssemblyInfo.cs                  # Thông tin Assembly: version, author, description
├── 📄 VuaTiengViet.csproj              # Project file: target framework, NuGet packages, copy appsettings.json
├── 📄 appsettings.json                 # (Copy từ build) Cấu hình SMTP, đọc bởi SmtpConfig
└── 📄 VuaTiengViet.csproj.user         # (Không commit) Cài đặt dự án người dùng
```

### Mô tả chi tiết các thư mục

#### **DomainModels/**
- Chứa entities/data transfer objects (DTOs): `AuthUser`, `PlayerData`, `Question`, `SmtpConfig`.
- `AuthUser`: properties (Username, Email, Password, IsAdmin).
- `PlayerData`: properties (Email, Username, Coins, HighestScore, HighestScoreEasy/Normal/Hard, CreatedUtc, UpdatedUtc).
- `Question`: properties (Q, Options[], AnswerIndex, Tips, Answer).
- `SmtpConfig`: static class `EmailOtpSender` để gửi OTP/email.

#### **Services/**
- **AuthStore.cs**: Quản lý xác thực.
  - `LoadAll()` → nạp toàn bộ users từ SQLite.
  - `TryAddUser()` → kiểm tra trùng email/username trước thêm.
  - `TryLogin()` → xác thực bằng (Email hoặc Username) + Password.
  - `UpdatePassword()` → đổi mật khẩu.
  - `Register()` → đăng ký user mới (tuỳ ý IsAdmin).
- **PlayerDataStore.cs**: Quản lý dữ liệu người chơi.
  - `GetOrCreate()` → lấy hoặc tạo mới profile khi login.
  - `Upsert()` → thêm/cập nhật dữ liệu người chơi (cộng coins, cập nhật điểm).
- **SqliteMigration.cs**: Khởi tạo/nâng cấp DB.
  - `EnsureDatabase()` → tạo bảng nếu chưa có, seed admin mặc định lần đầu.
  - `MigrateFromJson()` → chuyển dữ liệu JSON cũ → SQLite.
- **PathHelpers.cs**: Định vị `Data/` thích hợp (tìm upward từ base directory, hoặc tạo mới).
- **UserPrefsStore.cs**: Lưu cài đặt người dùng (email nhớ, độ khó đã chọn) vào `playerprefs.json`.
- **DebugLog.cs**: Ghi log toàn cầu vào `app.log` (thread-safe).

#### **ViewModels/**
- **LoginViewModel**: Quản lý luồng đăng nhập/đăng ký/OTP/recovery.
  - `LoginCommand` → xác thực, tải ProfileData, trigger `LoginSucceeded` event.
  - `RegisterCommand` → kiểm tra OTP verified → thêm user → tạo profile.
  - `SendOtpCommand` → sinh OTP 6 chữ số, gửi qua `EmailOtpSender`, đếm ngược 60s.
  - `VerifyOtpCommand` → so sánh OTP nhập với `_otpSecret`.
- **UserMenuViewModel**: Menu chính sau login.
  - `PlayCommand` → trigger event `PlayRequested` (code-behind xử lý mở Vong1/2/3).
  - Properties: `PlayerName`, `Rank`, `Coins`, `SelectedDifficulty`.
- **Vong1ViewModel**: Gameplay vòng 1.
  - Phân phối câu hỏi: Easy→Normal→Hard (tương ứng 15/5/0 cho Dễ, 15/8/2 cho TB, 12/12/6 cho Khó).
  - `Answer(int chosen)` → tính điểm theo thời gian + độ khó multiplier.
  - `FiftyFifty()` → ẩn 2 đáp án sai, trừ 30 coins.
  - Timer 60 FPS cập nhật thời gian còn lại.
- **Vong2ViewModel**: Xếp chữ.
  - Sinh `CharSlot` từ `Tips`; người chơi kéo vào `AnswerSlots`.
  - `UseAI()` → đẩy 1 ký tự đúng (trừ 30 coins); nếu >60% auto-skip.
- **Vong3ViewModel**: Tìm từ.
  - Sinh lưới, chèn từ, cho phép chọn path 4 hướng, xác nhận.
  - `ApplyTipSelection()` → bật sáng 1 ô đúng (trừ 50 coins).
- **LeaderBoardViewModel**: Tải/lọc/sắp xếp bảng xếp hạng.
- **ProfileViewModel**: Hiển thị hồ sơ, cho phép đổi mật khẩu.

#### **Utils/**
- Converters XAML: Bool↔Visibility, Opacity, TimeSpan→Color, v.v.
- PasswordBoxAssistant: Attached behavior để bind password box (WPF không cho direct binding vì bảo mật).

#### **Views/**
- XAML: UI khai báo (DataBinding tới ViewModel).
- Code-behind: Tối thiểu; chủ yếu dùng để bắt tương tác phức tạp không thể bind (ví dụ drag/drop, click cell).

#### **Admin/, Data/, Assets/**
- Admin/: Giao diện quản trị CRUD.
- Data/: Dữ liệu (DB, JSON, log).
- Assets/: Logo và tài nguyên UI.

## 🚀 Cài đặt & chạy

### Yêu cầu
- Windows 10/11
- .NET 8 Runtime
- Visual Studio 2022 (cho development) hoặc sử dụng script build

### Phương pháp 1: Chạy bằng Visual Studio
1. Mở `VuaTiengViet.sln` trong Visual Studio 2022
2. Nhấn F5 để build và chạy

### Phương pháp 2: Chạy nhanh bằng BuildAndRun.bat
Script tự động build và chạy project (Windows PowerShell):

```batch
# Chạy từ thư mục gốc project
.\BuildAndRun.bat
```

**Chức năng của BuildAndRun.bat:**
1. **[0/4]** - Tự động đóng tất cả instance VuaTiengViet.exe đang chạy (tránh conflict khi build)
2. **[1/4]** - Clean build cũ (`dotnet clean`)
3. **[2/4]** - Build project với configuration Release (`dotnet build`)
4. **[3/4]** - Chạy ứng dụng từ `bin/Release/net8.0-windows/VuaTiengViet.exe`

### Build thủ công
```powershell
# Clean project
dotnet clean VuaTiengViet.sln --configuration Release

# Build project
dotnet build VuaTiengViet.sln --configuration Release

# Run
.\VuaTiengViet\bin\Release\net8.0-windows\VuaTiengViet.exe
```

## ⚙️ Cấu hình SMTP (để dùng OTP/khôi phục)

Tạo file `appsettings.json` cạnh executable (được copy từ dự án khi build) với nội dung:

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

Lưu ý Gmail cần App Password 16 ký tự và FromEmail = Username.

## � Cách chơi nhanh

1) Đăng ký/đăng nhập (OTP email khi đăng ký lần đầu).  
2) Chọn vòng chơi và độ khó (được nhớ trong `playerprefs.json`).  
3) Trả lời trong thời gian quy định để tối đa điểm; dùng trợ giúp (50:50/AI/Tip) nếu có đủ coins.  
4) Xem điểm và thứ hạng trong Leaderboard.

## 💾 Dữ liệu & di trú

### Cấu trúc dữ liệu
- **Database SQLite**: `Data/player.db` - Lưu tài khoản và tiến trình người chơi
  - Bảng `AuthUser`: Username, Email, Password (plaintext - khuyến nghị hash), IsAdmin
  - Bảng `PlayerData`: Email, Username, Coins, điểm cao theo độ khó, thời gian tạo/cập nhật
- **Cài đặt người dùng**: `Data/playerprefs.json` - Email nhớ, độ khó đã chọn
- **Câu hỏi game**: 
  - Vòng 1: `vong1_questions_easy/normal/hard.json`
  - Vòng 2: `vong2_question_easy/normal/hard.json`
  - Vòng 3: `vong3_question_easy/normal/hard.json`
- **Log ứng dụng**: `Data/app.log`

### Migration tự động
- Lần đầu chạy, nếu phát hiện `playerauth.json`/`playerdata.json` cũ và chưa có `player.db`, ứng dụng sẽ **tự động migrate sang SQLite**.
- Seed admin mặc định khi DB mới: `admin@gmail.com` / `admin123` (**hãy đổi mật khẩu ngay sau lần đầu đăng nhập**).

### Backup & Restore
- **Backup**: Sao chép toàn bộ thư mục `Data/`
- **Restore**: Dán thư mục `Data/` vào vị trí tương ứng

Chi tiết về database schema, migration, và CRUD operations: xem `DOC_DATABASE.md`

## 🔒 Bảo mật & quyền riêng tư

- Ứng dụng chạy cục bộ; không gửi dữ liệu cá nhân ra ngoài.  
- Email chỉ để xác minh/khôi phục, cần cấu hình SMTP hợp lệ.  
- Windows Defender có thể cảnh báo nhầm do SMTP/ghi file: thêm thư mục build vào Exclusions:
   - Windows Security → Virus & threat protection → Manage settings → Exclusions → Add an exclusion → Folder → chọn `bin/Debug/net8.0-windows` (hoặc thư mục phát hành).

## 🧰 Khắc phục sự cố (FAQ)

### Email & OTP
- **Không gửi được email OTP**: 
  - Kiểm tra `appsettings.json` có đúng cú pháp
  - Dùng App Password 16 ký tự cho Gmail (không dùng mật khẩu thường)
  - Đảm bảo `FromEmail` = `Username` trong config SMTP
  - Kiểm tra mạng không chặn port 587 (SMTP)
  
### Dữ liệu
- **Không thấy câu hỏi**: 
  - Kiểm tra thư mục `Data/` có các file `vong*_*.json`
  - PathHelpers tự động tìm/tạo `Data/` gần `.csproj` hoặc `.exe`
- **Không hiện leaderboard**: 
  - Đảm bảo `player.db` tồn tại và có dữ liệu trong bảng `PlayerData`
  - Tài khoản admin không hiển thị trong leaderboard (by design)
- **Mất dữ liệu sau update**: 
  - Backup thư mục `Data/` trước khi update
  - Kiểm tra migration đã chạy thành công (xem `app.log`)

### Build & Run
- **BuildAndRun.bat báo lỗi**: 
  - Đảm bảo đã cài .NET 8 SDK (`dotnet --version`)
  - Chạy PowerShell với quyền user bình thường (không cần admin)
  - Nếu process không đóng được, tắt thủ công VuaTiengViet.exe trong Task Manager
- **Lỗi "File đang được sử dụng" khi build**: 
  - BuildAndRun.bat tự động đóng các instance đang chạy
  - Hoặc tắt thủ công tất cả VuaTiengViet.exe trước khi build

### Windows Defender
- **Ứng dụng bị chặn**: Thêm exclusion cho thư mục build
  - Windows Security → Virus & threat protection → Manage settings
  - Exclusions → Add an exclusion → Folder
  - Chọn `bin/Debug/net8.0-windows` hoặc `bin/Release/net8.0-windows`

## � Tài liệu bổ sung

- **`DOC_DATABASE.md`**: Cấu trúc database chi tiết, schema SQL, migration, CRUD operations
- **`DOC_API_REFERENCE.md`**: API reference cho các services và ViewModels
- **`DOC_ALGORITHMS_EXPLAINED.md`**: Giải thích thuật toán game logic
- **`DOC_CONG_NGHE_VA_CHUC_NANG.md`**: Tài liệu tiếng Việt về công nghệ và chức năng
- **`FUTURE_DEVELOPMENT_ROADMAP.md`**: Kế hoạch phát triển tương lai

## �👨‍💻 Tác giả

- **Nguyễn Minh Hiếu 20/9** — Developer & UI Designer  
- **Tạ Việt Quang Khải** — Developer & UI Designer

## 📝 License

Dự án giáo dục, không thu thập dữ liệu cá nhân, chạy hoàn toàn offline (trừ tính năng email OTP/khôi phục).

---

<div align="center">
   <b>🌟 Nếu project hữu ích, hãy cho chúng tôi một star! 🌟</b>
   <br><br>
   <sub>Phát triển với ❤️ bằng .NET 8 + WPF</sub>
</div>
