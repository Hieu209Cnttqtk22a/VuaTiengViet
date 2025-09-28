# 🎯 VuaTiengViet - Game Trí Tuệ Tiếng Việt

<div align="center">
  <img src="VuaTiengViet/Assets/logo.png" alt="VuaTiengViet Logo" width="200"/>
  
  [![.NET](https://img.shields.io/badge/.NET-8.0-blue.svg)](https://dotnet.microsoft.com/)
  [![WPF](https://img.shields.io/badge/WPF-Windows-blue.svg)](https://docs.microsoft.com/en-us/dotnet/desktop/wpf/)
  [![Material Design](https://img.shields.io/badge/Material%20Design-UI-green.svg)](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit)
  [![SQLite](https://img.shields.io/badge/SQLite-Database-orange.svg)](https://sqlite.org/)
</div>

## 📋 Giới Thiệu

**VuaTiengViet** là một ứng dụng game trí tuệ tiếng Việt được phát triển bằng WPF .NET 8.0. Game mang đến trải nghiệm học tập và giải trí thú vị thông qua các câu hỏi về tiếng Việt với nhiều mức độ khó khác nhau.

## ✨ Tính Năng Chính

### 🎮 Game Play
- **2 Vòng Chơi Chính**: Vong1 và Vong2 với cơ chế chơi khác nhau
- **3 Mức Độ Khó**: Easy, Normal, Hard
- **Hệ Thống Điểm**: Tích lũy điểm cao và cạnh tranh với người chơi khác
- **Hệ Thống Coins**: Thu thập xu để mở khóa tính năng
- **Gợi Ý (Tips)**: Hỗ trợ người chơi khi gặp khó khăn

### 👤 Quản Lý Người Dùng
- **Đăng Ký/Đăng Nhập**: Hệ thống xác thực người dùng an toàn
- **Khôi Phục Mật Khẩu**: Tính năng lấy lại mật khẩu qua email
- **Hồ Sơ Cá Nhân**: Xem và chỉnh sửa thông tin người dùng
- **Bảng Xếp Hạng**: Theo dõi thứ hạng và thành tích

### 🛠️ Quản Trị Hệ Thống
- **Admin Panel**: Giao diện quản trị dành cho admin
- **Quản Lý Câu Hỏi**: Thêm, sửa, xóa câu hỏi
- **Quản Lý Người Dùng**: Quản lý tài khoản người chơi
- **Thống Kê**: Xem báo cáo và thống kê hệ thống

## 🏗️ Kiến Trúc Kỹ Thuật

### Frontend
- **Framework**: WPF (Windows Presentation Foundation)
- **Design Pattern**: MVVM (Model-View-ViewModel)
- **UI Framework**: Material Design in XAML
- **Dependency Injection**: Microsoft.Extensions.DependencyInjection

### Backend & Database
- **Database**: SQLite với Microsoft.Data.Sqlite
- **Data Migration**: Tự động migrate từ JSON sang SQLite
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

## 📁 Cấu Trúc Project

```
VuaTiengViet/
├── 📁 Admin/                    # Giao diện quản trị
│   ├── AdminPanelWindow.xaml
│   ├── ManageQuestions.xaml
│   └── ManageUser.xaml
├── 📁 Assets/                   # Tài nguyên (logo, hình ảnh)
├── 📁 Data/                     # Dữ liệu game
│   ├── player.db               # Database SQLite
│   ├── playerprefs.json        # Cài đặt người dùng
│   └── vong*_questions_*.json  # Dữ liệu câu hỏi
├── 📁 DomainModels/            # Models dữ liệu
│   ├── AuthUser.cs
│   ├── PlayerData.cs
│   ├── Question.cs
│   └── PlayerStats.cs
├── 📁 Services/                # Business Logic
│   ├── AuthStore.cs
│   ├── PlayerDataStore.cs
│   ├── SqliteMigration.cs
│   └── UserPrefsStore.cs
├── 📁 Utils/                   # Utilities & Converters
├── 📁 ViewModels/              # MVVM ViewModels
└── 📁 Views/                   # XAML Views
    ├── LoginWindow.xaml
    ├── UserMenuWindow.xaml
    ├── Vong1.xaml
    ├── Vong2.xaml
    ├── LeaderBoard.xaml
    └── Profile.xaml
```

## 🚀 Cài Đặt & Chạy

### Yêu Cầu Hệ Thống
- Windows 10/11
- .NET 8.0 Runtime
- Visual Studio 2022 (cho development)

### Cách Chạy
1. **Clone repository**:
   ```bash
   git clone https://github.com/Hieu209Cnttqtk22a/VuaTiengViet.git
   cd VuaTiengViet
   ```

2. **Build và chạy**:
   ```bash
   dotnet build
   dotnet run --project VuaTiengViet/VuaTiengViet.csproj
   ```

3. **Hoặc sử dụng Visual Studio**:
   - Mở file `VuaTiengViet.sln`
   - Nhấn F5 để chạy

## 🎯 Cách Chơi

1. **Đăng Ký/Đăng Nhập**: Tạo tài khoản hoặc đăng nhập
2. **Chọn Vòng Chơi**: Vong1 hoặc Vong2
3. **Chọn Độ Khó**: Easy, Normal, hoặc Hard
4. **Trả Lời Câu Hỏi**: Chọn đáp án đúng trong thời gian quy định
5. **Sử Dụng Gợi Ý**: Dùng coins để mua gợi ý khi cần
6. **Xem Kết Quả**: Kiểm tra điểm số và thứ hạng

## 📊 Screenshots

<!-- Thêm screenshots nếu có -->
*Screenshots sẽ được cập nhật...*

## 🤝 Đóng Góp

Chúng tôi hoan nghênh mọi đóng góp! Để đóng góp:

1. Fork repository
2. Tạo feature branch (`git checkout -b feature/AmazingFeature`)
3. Commit changes (`git commit -m 'Add some AmazingFeature'`)
4. Push to branch (`git push origin feature/AmazingFeature`)
5. Tạo Pull Request

## 📝 License

Distributed under the MIT License. See `LICENSE` for more information.

## 👨‍💻 Tác Giả

- **Hieu209Cnttqtk22a** - *Developer* - [GitHub](https://github.com/Hieu209Cnttqtk22a)

## 📞 Liên Hệ

Project Link: [https://github.com/Hieu209Cnttqtk22a/VuaTiengViet](https://github.com/Hieu209Cnttqtk22a/VuaTiengViet)

---

<div align="center">
  <b>🌟 Nếu project hữu ích, hãy cho chúng tôi một star! 🌟</b>
</div>