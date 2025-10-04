# 🎯 VuaTiengViet - Game Trí Tuệ Tiếng Việt

<div align="center">
  <img src="VuaTiengViet/Assets/logo.png" alt="VuaTiengViet Logo" width="1500" height="1500"/>
  
  [![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com/)
  [![WPF](https://img.shields.io/badge/WPF-Windows-0078D4?style=for-the-badge&logo=windows)](https://docs.microsoft.com/en-us/dotnet/desktop/wpf/)
  [![Material Design](https://img.shields.io/badge/Material%20Design-UI-4285F4?style=for-the-badge&logo=material-design)](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit)
  [![SQLite](https://img.shields.io/badge/SQLite-Database-003B57?style=for-the-badge&logo=sqlite)](https://sqlite.org/)
  [![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=c-sharp)](https://docs.microsoft.com/en-us/dotnet/csharp/)
  [![XAML](https://img.shields.io/badge/XAML-UI-0C54C2?style=for-the-badge)](https://docs.microsoft.com/en-us/dotnet/desktop/wpf/xaml/)
</div>

## 📋 Giới Thiệu

**VuaTiengViet** là một ứng dụng game trí tuệ tiếng Việt được phát triển bằng WPF .NET 8.0. Game mang đến trải nghiệm học tập và giải trí thú vị thông qua các câu hỏi về tiếng Việt với nhiều mức độ khó khác nhau.

> **⚠️ Lưu ý về Windows Defender**: Đây là ứng dụng giáo dục hợp pháp. Nếu Windows Defender cảnh báo, vui lòng thêm vào danh sách ngoại lệ. Ứng dụng chỉ truy cập file dữ liệu game local và không thu thập thông tin cá nhân.

## ✨ Tính Năng Chính

### 🎮 Game Play
- **2 Vòng Chơi Chính**: Vong1 và Vong2 với cơ chế chơi khác nhau
- **3 Mức Độ Khó**: Easy, Normal, Hard
- **Hệ Thống Điểm**: Tích lũy điểm cao và cạnh tranh với người chơi khác
- **Hệ Thống Coins**: Thu thập xu để mở khóa tính năng
- **Gợi Ý (Tips)**: Hỗ trợ người chơi khi gặp khó khăn

### 👤 Quản Lý Người Dùng
- **Đăng Ký/Đăng Nhập**: Hệ thống xác thực người dùng an toàn
- **Khôi Phục Mật Khẩu**: Tính năng lấy lại mật khẩu qua email (cần cấu hình SMTP)
- **Hồ Sơ Cá Nhân**: Xem và chỉnh sửa thông tin người dùng
- **Bảng Xếp Hạng**: Theo dõi thứ hạng và thành tích

### 🛠️ Quản Trị Hệ Thống
- **Admin Panel**: Giao diện quản trị dành cho admin
- **Quản Lý Câu Hỏi**: Thêm, sửa, xóa câu hỏi theo từng vòng và độ khó
- **Quản Lý Người Dùng**: Quản lý tài khoản người chơi
- **Thống Kê**: Xem báo cáo và thống kê hệ thống

## 🔒 Bảo Mật & Quyền Riêng Tư

- **Dữ liệu local**: Tất cả dữ liệu game được lưu trữ local trong thư mục Data
- **Không thu thập thông tin**: Ứng dụng KHÔNG gửi dữ liệu người dùng đi đâu
- **Email tùy chọn**: Tính năng email chỉ dùng để khôi phục mật khẩu (cần cấu hình)
- **Mã nguồn mở**: Code có thể được kiểm tra và xác minh

## 🏗️ Kiến Trúc Kỹ Thuật

### Frontend
- **Framework**: WPF (Windows Presentation Foundation)
- **Design Pattern**: MVVM (Model-View-ViewModel)
- **UI Framework**: Material Design in XAML
- **Dependency Injection**: Microsoft.Extensions.DependencyInjection

### Backend & Database
- **Database**: SQLite với Microsoft.Data.Sqlite (local storage cho game saves)
- **Data Migration**: Tự động migrate từ JSON sang SQLite cho backward compatibility
- **Audio**: NAudio cho xử lý âm thanh
- **JSON Processing**: Newtonsoft.Json

### Libraries & Packages
```xml
<PackageReference Include="CommunityToolkit.Mvvm" Version="8.4.0" />
<PackageReference Include="CsvHelper" Version="33.1.0" />
<PackageReference Include="MaterialDesignColors" Version="5.2.1" />
<PackageReference Include="MaterialDesignThemes" Version="5.2.1" />
<PackageReference Include="Microsoft.Data.Sqlite" Version="8.0.0" />
<PackageReference Include="NAudio" Version="2.2.1" />
<PackageReference Include="Newtonsoft.Json" Version="13.0.4" />
```

## 📁 Cấu Trúc Project Chi Tiết

```
VuaTiengViet/
├── 📁 Admin/                           # Giao diện quản trị hệ thống
│   ├── 🪟 AdminPanelWindow.xaml        # Cửa sổ chính admin panel
│   ├── 📝 AdminPanelWindow.xaml.cs     # Logic admin panel
│   ├── 🪟 ManageQuestions.xaml         # Quản lý câu hỏi
│   ├── 📝 ManageQuestions.xaml.cs      # Logic quản lý câu hỏi
│   ├── 🪟 ManageUser.xaml              # Quản lý người dùng
│   └── 📝 ManageUser.xaml.cs           # Logic quản lý người dùng
├── 📁 Assets/                          # Tài nguyên ứng dụng
│   ├── 🖼️ logo.png                     # Logo ứng dụng
│   └── 📄 README.md                    # Hướng dẫn assets
├── 📁 Data/                            # Dữ liệu ứng dụng
│   ├── 📊 player.db                    # Database SQLite chính
│   ├── ⚙️ playerprefs.json             # Cài đặt người dùng
│   ├── 📋 app.log                      # Log hệ thống
│   ├── ❓ vong1_questions_easy.json    # Câu hỏi vòng 1 - dễ
│   ├── ❓ vong1_questions_normal.json  # Câu hỏi vòng 1 - trung bình
│   ├── ❓ vong1_questions_hard.json    # Câu hỏi vòng 1 - khó
│   ├── ❓ vong2_question_easy.json     # Câu hỏi vòng 2 - dễ
│   ├── ❓ vong2_question_normal.json   # Câu hỏi vòng 2 - trung bình
│   └── ❓ vong2_question_hard.json     # Câu hỏi vòng 2 - khó
├── 📁 DomainModels/                    # Models dữ liệu
│   ├── 👤 AuthUser.cs                  # Model người dùng xác thực
│   ├── 🎮 PlayerData.cs                # Dữ liệu người chơi
│   ├── 📊 PlayerStats.cs               # Thống kê người chơi
│   ├── ❓ Question.cs                  # Model câu hỏi
│   └── 📧 SmtpConfig.cs                # Cấu hình email SMTP
├── 📁 Services/                        # Business Logic & Services
│   ├── 🔐 AuthStore.cs                 # Dịch vụ xác thực người dùng
│   ├── 📋 DebugLog.cs                  # Hệ thống logging
│   ├── 📂 PathHelpers.cs               # Utility đường dẫn file
│   ├── 💾 PlayerDataStore.cs           # Lưu trữ dữ liệu người chơi
│   ├── 🖼️ SafeBitmapExtension.cs       # Extension xử lý ảnh an toàn
│   ├── 🗃️ SqliteMigration.cs           # Migration database
│   └── ⚙️ UserPrefsStore.cs            # Lưu trữ cài đặt người dùng
├── 📁 Utils/                           # Utilities & Converters
│   ├── 🔄 BoolInverseConverter.cs       # Converter bool đảo ngược
│   ├── 🔄 BoolToOpacityConverter.cs     # Converter bool sang opacity
│   ├── 🔄 BoolToVisibilityInverseConverter.cs # Converter bool sang visibility
│   ├── � FractionToWidthConverter.cs   # Converter phân số sang width
│   ├── 🔄 HalfWidthConverter.cs         # Converter một nửa width
│   ├── 🔒 PasswordBoxAssistant.cs       # Helper cho PasswordBox
│   ├── ⏱️ SecondsToLeftConverter.cs     # Converter thời gian còn lại
│   └── 🎨 TimeToColorBrushConverter.cs  # Converter thời gian sang màu
├── �📁 ViewModels/                      # MVVM ViewModels
│   ├── 🏗️ _base.cs                     # Base ViewModel
│   ├── 🔐 AuthShellViewModel.cs         # ViewModel shell xác thực
│   ├── 🏆 LeaderBoardViewModel.cs       # ViewModel bảng xếp hạng
│   ├── 🚪 LoginViewModel.cs             # ViewModel đăng nhập/đăng ký
│   ├── 👤 ProfileViewModel.cs           # ViewModel hồ sơ cá nhân
│   ├── 🏠 UserMenuViewModel.cs          # ViewModel menu chính
│   ├── 🎯 Vong1Models.cs               # ViewModels vòng 1
│   └── 🎯 Vong2ViewModel.cs            # ViewModels vòng 2
└── 📁 Views/                          # XAML Views & UI
    ├── 🏆 LeaderBoard.xaml             # Giao diện bảng xếp hạng
    ├── 📝 LeaderBoard.xaml.cs          # Logic bảng xếp hạng
    ├── 🚪 LoginWindow.xaml             # Giao diện đăng nhập/đăng ký
    ├── 📝 LoginWindow.xaml.cs          # Logic đăng nhập/đăng ký
    ├── 👤 Profile.xaml                 # Giao diện hồ sơ cá nhân
    ├── 📝 Profile.xaml.cs              # Logic hồ sơ cá nhân
    ├── 🔑 RecoveryPassword.xaml        # Giao diện khôi phục mật khẩu
    ├── 📝 RecoveryPassword.xaml.cs     # Logic khôi phục mật khẩu
    ├── ✅ SuccessPopup.xaml            # Popup thông báo thành công
    ├── 📝 SuccessPopup.xaml.cs         # Logic popup thành công
    ├── 🏠 UserMenuWindow.xaml          # Giao diện menu chính
    ├── 📝 UserMenuWindow.xaml.cs       # Logic menu chính
    ├── 🎯 Vong1.xaml                   # Giao diện trò chơi vòng 1
    ├── 📝 Vong1.xaml.cs                # Logic trò chơi vòng 1
    ├── 🎯 Vong2.xaml                   # Giao diện trò chơi vòng 2
    └── 📝 Vong2.xaml.cs                # Logic trò chơi vòng 2
```

## 🚀 Cài Đặt & Chạy

### Yêu Cầu Hệ Thống
- Windows 10/11
- .NET 8.0 Runtime
- Visual Studio 2022 (cho development)

### Cách Chạy
**Sử dụng Visual Studio**:
   - Mở file `VuaTiengViet.sln`
   - Nhấn F5 để chạy

## 🎯 Cách Chơi

1. **Đăng Ký/Đăng Nhập**: Tạo tài khoản hoặc đăng nhập
2. **Chọn Vòng Chơi**: Vong1 hoặc Vong2
3. **Chọn Độ Khó**: Easy, Normal, hoặc Hard
4. **Trả Lời Câu Hỏi**: Chọn đáp án đúng trong thời gian quy định
5. **Sử Dụng Gợi Ý**: Dùng coins để mua gợi ý khi cần
6. **Xem Kết Quả**: Kiểm tra điểm số và thứ hạng

## � Lưu Ý Bảo Mật & Khắc Phục Sự Cố

### False Positive với Windows Defender
Ứng dụng **VuaTiengViet** có thể bị Windows Defender phát hiện nhầm là phần mềm độc hại (false positive) do các yếu tố sau:
- **Tính năng gửi email SMTP**: Ứng dụng sử dụng SMTP để gửi OTP đăng ký và khôi phục mật khẩu, có thể được coi là hành vi đáng ngờ.
- **Truy cập database SQLite**: Ứng dụng lưu trữ dữ liệu cục bộ, có thể bị nhầm lẫn với truy cập file hệ thống.
- **Các thư viện bên thứ ba**: Như NAudio (xử lý âm thanh) hoặc Microsoft.Data.Sqlite.

**Quan trọng**: Đây là false positive, ứng dụng hoàn toàn an toàn và không chứa mã độc.

### Cách Khắc Phục
Nếu Windows Defender chặn ứng dụng:

1. **Thêm ngoại lệ (Exclusions)**:
   - Mở **Windows Security** > **Virus & threat protection** > **Manage settings**.
   - Cuộn xuống **Exclusions** > **Add or remove exclusions**.
   - Chọn **Add an exclusion** > **Folder** > Chọn thư mục chứa executable (ví dụ: `bin\Debug\net8.0-windows`).

2. **Tắt tạm thời Real-time protection** (chỉ khi cần test):
   - Trong **Windows Security** > **Virus & threat protection** > **Manage settings**.
   - Tắt **Real-time protection**.
   - Chạy ứng dụng, sau đó bật lại.

3. **Ký số executable** (nâng cao):
   - Sử dụng certificate để ký số file `.exe` (yêu cầu certificate hợp lệ).
   - Giảm khả năng false positive từ Defender.

Nếu vấn đề vẫn tiếp diễn, hãy kiểm tra log hệ thống hoặc liên hệ tác giả.

## 👨‍💻 Tác Giả

- **Nguyễn Minh Hiếu 20/9** - *Developer & UI Designer*
- **Tạ Việt Quang Khải** - *Developer & UI Designer*

---

<div align="center">
  <b>🌟 Nếu project hữu ích, hãy cho chúng tôi một star! 🌟</b>
</div>
