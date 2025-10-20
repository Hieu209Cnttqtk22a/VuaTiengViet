# BÁO CÁO DỰ ÁN VuaTiengViet - GAME TRÍ TUỆ TIẾNG VIỆT

<div align="center">
  
![VuaTiengViet Logo](VuaTiengViet/Assets/logo.png)

**Phát triển bởi:** Nguyễn Minh Hiếu & Tạ Việt Quang Khải  
**Ngôn ngữ:** C# - WPF .NET 8.0  
**Năm:** 2025

</div>

---

## 📋 MỤC LỤC

1. [Công cụ và Công nghệ](#1-công-cụ-và-công-nghệ)
2. [Giao diện chính của ứng dụng](#2-giao-diện-chính-của-ứng-dụng)
3. [Chức năng chi tiết của ứng dụng](#3-chức-năng-chi-tiết-của-ứng-dụng)
4. [Kết luận và hướng phát triển](#4-kết-luận-và-hướng-phát-triển)
5. [Tài liệu tham khảo](#5-tài-liệu-tham-khảo)

---

## 1. CÔNG CỤ VÀ CÔNG NGHỆ

### 1.1 Nền tảng phát triển

**🖥️ Framework chính:**
- **WPF (Windows Presentation Foundation)** - Framework UI desktop của Microsoft
- **.NET 8.0** - Phiên bản mới nhất của .NET platform
- **C#** - Ngôn ngữ lập trình chính
- **XAML** - Markup language cho giao diện người dùng

**🏗️ Kiến trúc:**
- **MVVM (Model-View-ViewModel)** - Design pattern chính
- **Material Design in XAML** - Framework UI components
- **Dependency Injection** - Quản lý dependencies

### 1.2 Cơ sở dữ liệu

**💾 Database:**
- **SQLite** - Database nhẹ, không cần server
- **Microsoft.Data.Sqlite** (v8.0.0) - Driver kết nối .NET
- **File database:** `Data/player.db`
- **Migration:** Tự động từ JSON legacy sang SQLite

**📊 Cấu trúc database:**
```sql
-- Bảng 1: Quản lý tài khoản người dùng
CREATE TABLE AuthUser (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL,
    Email TEXT NOT NULL,
    Password TEXT NOT NULL,
    IsAdmin INTEGER NOT NULL
);

-- Bảng 2: Dữ liệu tiến độ game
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

### 1.3 Thư viện và API

**📦 NuGet Packages:**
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

**🔧 Chức năng API:**
- **NAudio** - Xử lý âm thanh và hiệu ứng
- **SMTP Email** - Gửi OTP cho đăng ký và khôi phục mật khẩu
- **JSON Processing** - Lưu trữ câu hỏi và cài đặt
- **CSV Helper** - Import/Export dữ liệu

### 1.4 Yêu cầu hệ thống

**💻 Yêu cầu tối thiểu:**
- **OS:** Windows 10/11 (64-bit)
- **.NET Runtime:** .NET 8.0 Desktop Runtime
- **RAM:** 4GB trở lên
- **Dung lượng:** 100MB trống

**⚙️ Công cụ phát triển:**
- **Visual Studio 2022** (Community/Professional/Enterprise)
- **Git** - Version control
- **Windows SDK** - Cho WPF development

---

## 2. GIAO DIỆN CHÍNH CỦA ỨNG DỤNG

### 2.1 Màn hình đăng nhập (LoginWindow)

**🔐 Tính năng chính:**
- Đăng nhập bằng Email/Username và Password
- Đăng ký tài khoản mới với xác thực OTP qua email
- Khôi phục mật khẩu
- Ghi nhớ thông tin đăng nhập
- Chuyển đổi tab Login/Register

**🎨 Thiết kế UI:**
- Material Design styling
- Tab navigation (Đăng nhập / Đăng ký)
- Form validation real-time
- OTP verification workflow
- Responsive design

```
┌─────────────────────────────────────┐
│  🎯 VuaTiengViet - Game Trí Tuệ     │
├─────────────────────────────────────┤
│  [Đăng nhập] [Đăng ký]              │
│                                     │
│  Email/Username: [____________]     │
│  Mật khẩu:       [____________]     │
│                                     │
│  ☐ Ghi nhớ đăng nhập               │
│                                     │
│  [    ĐĂNG NHẬP    ]               │
│                                     │
│  Quên mật khẩu?                    │
└─────────────────────────────────────┘
```

### 2.2 Menu chính (UserMenuWindow)

**🏠 Layout chính:**
- Avatar và thông tin người chơi
- Số coins hiện tại
- Lựa chọn độ khó (Easy/Normal/Hard)
- Truy cập vào các vòng chơi
- Menu điều hướng

**⚡ Chức năng:**
- Hiển thị thống kê cá nhân
- Lựa chọn game mode
- Truy cập hồ sơ và bảng xếp hạng
- Đăng xuất

```
┌─────────────────────────────────────┐
│ 👤 Xin chào, [Username]  💰 [Coins] │
├─────────────────────────────────────┤
│                                     │
│   🎯 CHỌN VÒN CHƠI                  │
│                                     │
│   [   VÒNG 1   ]  [   VÒNG 2   ]   │
│                                     │
│   🎚️ CHỌN ĐỘ KHÓ:                  │
│   ○ Dễ    ○ Bình thường   ○ Khó     │
│                                     │
│   📊 [Bảng xếp hạng] 👤 [Hồ sơ]     │
│                                     │
│   🚪 [Đăng xuất]                    │
└─────────────────────────────────────┘
```

### 2.3 Giao diện game Vòng 1 (Vong1.xaml)

**🎮 Gameplay:**
- Hiển thị câu hỏi và 4 lựa chọn (A, B, C, D)
- Countdown timer
- Hệ thống điểm và coins
- Gợi ý 50-50 và Skip

**📊 HUD (Head-Up Display):**
- Điểm hiện tại
- Thời gian còn lại
- Câu hỏi số X/tổng số
- Buttons trợ giúp

```
┌─────────────────────────────────────┐
│ ⏰ 00:45  📊 Điểm: 150  Câu: 5/10   │
├─────────────────────────────────────┤
│                                     │
│ ❓ Từ nào sau đây là từ Hán Việt?   │
│                                     │
│ [A] Cây cối        [B] Học hành     │
│                                     │
│ [C] Ăn uống        [D] Ngủ nghỉ     │
│                                     │
│ 💡 [50-50] ⏭️ [Skip] 🏠 [Menu]      │
│                                     │
│ 💰 Chi phí: 50 coins                │
└─────────────────────────────────────┘
```

### 2.4 Giao diện game Vòng 2 (Vong2.xaml)

**🎯 Gameplay đặc biệt:**
- Điền từ vào chỗ trống
- Pool characters để chọn
- AI Assistant gợi ý
- Mechanism ghép chữ

**🧩 UI Components:**
- Answer slots (các ô trả lời)
- Character pool (kho ký tự)
- AI hint button
- Progress tracking

```
┌─────────────────────────────────────┐
│ ⏰ 01:30  📊 Điểm: 200  Câu: 3/8    │
├─────────────────────────────────────┤
│                                     │
│ ❓ Điền từ: "Học __ để biết"        │
│                                     │
│ Đáp án: [H] [ỏ] [_] [_]             │
│                                     │
│ Gợi ý: Từ chỉ việc học tập          │
│                                     │
│ Pool: [i] [h] [ỏ] [n] [c] [k] [o]   │
│                                     │
│ 🤖 [AI Gợi ý] ✅ [Xác nhận]        │
│                                     │
│ 💰 Chi phí AI: 30 coins             │
└─────────────────────────────────────┘
```

### 2.5 Admin Panel (AdminPanelWindow)

**🛠️ Giao diện quản trị:**
- Dashboard tổng quan
- Quản lý câu hỏi
- Quản lý người dùng
- Thống kê hệ thống

```
┌─────────────────────────────────────┐
│ 🔧 ADMIN PANEL - VuaTiengViet       │
├─────────────────────────────────────┤
│                                     │
│ 📋 [Quản lý câu hỏi]               │
│ 👥 [Quản lý người dùng]            │
│ 📊 [Thống kê hệ thống]             │
│                                     │
│ 📈 Tổng quan:                      │
│ • Tổng users: 150                  │
│ • Câu hỏi: 300                     │
│ • Games đã chơi: 1,250             │
│                                     │
│ 🏠 [Về trang chính]                │
└─────────────────────────────────────┘
```

---

## 3. CHỨC NĂNG CHI TIẾT CỦA ỨNG DỤNG

### 3.1 Hệ thống xác thực người dùng

**🔐 Đăng ký tài khoản:**

*Workflow đăng ký:*
1. Người dùng nhập thông tin cơ bản (Username, Email, Password)
2. Xác thực email qua OTP (6 digits)
3. Hệ thống gửi email chứa mã OTP
4. Người dùng nhập OTP để xác minh
5. Tạo tài khoản và chuyển hướng đăng nhập

```
Bước 1: Điền thông tin
┌─────────────────────────────────────┐
│ Username:     [JohnDoe_____]        │
│ Email:        [john@email.com____]   │
│ Password:     [••••••••]            │
│ Confirm:      [••••••••]            │
│ ☑ Tôi đồng ý với điều khoản        │
│ [Gửi OTP] (30s)                    │
└─────────────────────────────────────┘

Bước 2: Xác thực OTP
┌─────────────────────────────────────┐
│ 📧 OTP đã được gửi đến email        │
│                                     │
│ Nhập mã OTP: [1][2][3][4][5][6]    │
│                                     │
│ [XÁC THỰC] [Gửi lại OTP]           │
│                                     │
│ ⏰ Mã hết hạn trong: 04:35          │
└─────────────────────────────────────┘
```

**🔑 Đăng nhập:**

*Tính năng:*
- Đăng nhập bằng Email HOẶC Username
- Ghi nhớ thông tin đăng nhập
- Khôi phục mật khẩu qua email
- Validation real-time

**Demo đăng nhập:**
```
┌─────────────────────────────────────┐
│ Email/Username: [john@email.com]    │
│ Password:       [••••••••]          │
│                                     │
│ ☑ Ghi nhớ đăng nhập                │
│                                     │
│ [     ĐĂNG NHẬP     ]              │
│                                     │
│ 🔗 Quên mật khẩu?                  │
│                                     │
│ ✅ Đăng nhập thành công!            │
└─────────────────────────────────────┘
```

### 3.2 Game Vòng 1 - Trắc nghiệm

**🎯 Cơ chế chơi:**
- Câu hỏi trắc nghiệm 4 lựa chọn (A, B, C, D)
- 3 độ khó: Easy (10 câu), Normal (15 câu), Hard (20 câu)
- Thời gian giới hạn mỗi câu: 60s (Easy), 45s (Normal), 30s (Hard)
- Hệ thống điểm: +10 đúng, -5 sai, +5 bonus nếu trả lời nhanh

**🎮 Demo gameplay Vòng 1:**

*Câu hỏi độ khó Easy:*
```
┌─────────────────────────────────────┐
│ ⏰ 00:54  📊 80pts  🏆 Dễ  Câu 3/10  │
├─────────────────────────────────────┤
│                                     │
│ ❓ Câu hỏi: Từ "học hành" thuộc     │
│    loại từ nào trong tiếng Việt?    │
│                                     │
│ [A] Từ đơn          [B] Từ ghép     │ ✓ Chọn B
│                                     │
│ [C] Từ láy          [D] Từ Hán Việt │
│                                     │
│ 💡 [50-50] ⏭️ [Skip] 🆘 [Gợi ý]     │
│    50 coins  30 coins   20 coins    │
│                                     │
│ 🎯 Trả lời nhanh = bonus điểm!      │
└─────────────────────────────────────┘

Kết quả:
┌─────────────────────────────────────┐
│ ✅ CHÍNH XÁC! (+10 điểm)           │
│ 💰 Bonus nhanh: +5 điểm            │
│ 🏆 Tổng điểm: 95                   │
│                                     │
│ [Câu tiếp theo] (3s)                │
└─────────────────────────────────────┘
```

**🛟 Hệ thống trợ giúp:**

*50-50 Lifeline:*
```
Trước khi dùng 50-50:
[A] Từ đơn     [B] Từ ghép  
[C] Từ láy     [D] Từ Hán Việt

Sau khi dùng 50-50 (loại bỏ 2 đáp án sai):
[A] -------    [B] Từ ghép  
[C] -------    [D] Từ Hán Việt
💡 Đã sử dụng 50-50 (-50 coins)
```

### 3.3 Game Vòng 2 - Điền từ

**🧩 Cơ chế chơi:**
- Điền từ vào chỗ trống từ pool characters
- AI Assistant gợi ý thông minh
- Tips text hướng dẫn
- Drag & drop hoặc click để điền

**🎮 Demo gameplay Vòng 2:**

*Câu hỏi điền từ:*
```
┌─────────────────────────────────────┐
│ ⏰ 01:15  📊 120pts  🔥 Khó  Câu 4/8 │
├─────────────────────────────────────┤
│                                     │
│ ❓ Hoàn thành câu tục ngữ:          │
│    "Học __ để biết, biết để __"     │
│                                     │
│ 💭 Gợi ý: Về việc học tập và ứng    │
│          dụng kiến thức             │
│                                     │
│ 📝 Đáp án:                         │
│    [H][ỏ][_][_] để biết,            │ 
│    biết để [_][_][_]                │
│                                     │
│ 🔤 Pool: [i] [h] [ỏ] [n] [c] [k]    │
│         [o] [à] [m] [ụ] [g] [t]     │
│                                     │
│ 🤖 [AI Gợi ý - 30💰] ✅ [Xác nhận]  │
└─────────────────────────────────────┘

AI Assistant:
┌─────────────────────────────────────┐
│ 🤖 Gợi ý AI: Từ đầu tiên kết thúc   │
│    bằng "ỏi", từ thứ hai bắt đầu    │
│    bằng "l" và có nghĩa "thực hiện" │
│                                     │
│ 💡 Còn lại: 2 ký tự cho mỗi từ      │
│                                     │
│ [Đóng] (-30 coins)                  │
└─────────────────────────────────────┘
```

### 3.4 Hệ thống điểm và Coins

**💰 Coin Economy:**

*Cách kiếm coins:*
- Hoàn thành câu hỏi đúng: +10 coins
- Bonus trả lời nhanh: +5 coins  
- Hoàn thành vòng: +50 coins (Easy), +100 (Normal), +200 (Hard)
- Đăng nhập hàng ngày: +20 coins

*Cách tiêu coins:*
- 50-50 Lifeline: 50 coins
- Skip Question: 30 coins
- AI Hint (Vòng 2): 30 coins
- Extra Time: 20 coins

**🏆 Hệ thống điểm:**

```
Bảng điểm chi tiết:
┌─────────────────────────────────────┐
│ 📊 THỐNG KÊ GAME                    │
├─────────────────────────────────────┤
│ Độ khó: Hard ⭐⭐⭐                │
│ Câu trả lời đúng: 18/20            │
│ Thời gian: 08:45                   │
│                                     │
│ 📈 Chi tiết điểm:                   │
│ • Câu đúng: 18 × 10 = 180pts       │
│ • Bonus nhanh: 12 × 5 = 60pts      │
│ • Penalty sai: 2 × (-5) = -10pts   │
│ • Bonus hoàn thành: +50pts         │
│                                     │
│ 🎯 TỔNG ĐIỂM: 280                  │
│ 💰 Coins nhận được: +150           │
│                                     │
│ 🏅 NEW HIGH SCORE! (Cũ: 245)       │
└─────────────────────────────────────┘
```

### 3.5 Bảng xếp hạng (LeaderBoard)

**🏆 Ranking System:**

```
┌─────────────────────────────────────┐
│ 🏆 BẢNG XẾP HẠNG                   │
├─────────────────────────────────────┤
│ 🎚️ [Tất cả] [Dễ] [TB] [Khó]        │
│                                     │
│ #  👤 Tên          📊 Điểm  🏅 Rank  │
│ ────────────────────────────────── │
│ 1  🥇 ProGamer     2,850   Vua      │ ← Bạn
│ 2  🥈 StudyHard    2,720   Master   │
│ 3  🥉 QuickMind    2,650   Master   │
│ 4  4️⃣  SmartGirl   2,180   Expert   │
│ 5  5️⃣  BookWorm    1,950   Expert   │
│ ...                                 │
│ 25 🎯 You          1,420   Advanced │
│ ────────────────────────────────── │
│                                     │
│ 🎖️ Hạng của bạn: #25/1,247         │
│ 📈 Cần 180 điểm để lên Expert       │
│                                     │
│ [🔄 Làm mới] [🏠 Về menu]           │
└─────────────────────────────────────┘
```

**🎖️ Ranking Tiers:**
- 🥉 **Newbie**: 0 - 500 điểm
- 🥈 **Advanced**: 500 - 1,000 điểm  
- 🥇 **Expert**: 1,000 - 2,000 điểm
- 💎 **Master**: 2,000 - 3,000 điểm
- 👑 **Vua**: 3,000+ điểm

### 3.6 Quản lý hồ sơ cá nhân (Profile)

**👤 Personal Dashboard:**

```
┌─────────────────────────────────────┐
│ 👤 HỒ SƠ CÁ NHÂN                   │
├─────────────────────────────────────┤
│                                     │
│ 📸 [Avatar]    📝 Thông tin:        │
│               • Username: JohnDoe   │
│               • Email: john@***     │
│               • Ngày tham gia:      │
│                 15/03/2025          │
│                                     │
│ 📊 Thống kê game:                   │
│ • Tổng games: 47                   │
│ • Win rate: 76.6%                  │
│ • Điểm cao nhất: 1,420             │
│ • Coins hiện tại: 890 💰           │
│                                     │
│ 🏆 Thành tích:                      │
│ • First Win      ✅               │
│ • Perfect Game   ✅               │
│ • Speed Runner   ❌               │
│ • Coin Collector ✅               │
│                                     │
│ [✏️ Chỉnh sửa] [🔑 Đổi MK] [💾 Lưu] │
└─────────────────────────────────────┘
```

### 3.7 Admin Panel - Quản lý hệ thống

**🛠️ Quản lý câu hỏi:**

```
┌─────────────────────────────────────┐
│ 📋 QUẢN LÝ CÂU HỎI                  │
├─────────────────────────────────────┤
│ 📁 File: [vong1_questions_hard.json ▼] │
│                                     │
│ ID | Câu hỏi        | Đáp án | Độ khó │
│ ─────────────────────────────────── │
│ 1  │ Từ "bánh mì"... │   B   │ Hard  │
│ 2  │ Câu ca dao...   │   A   │ Hard  │
│ 3  │ Nghĩa của...    │   D   │ Hard  │
│                                     │
│ [➕ Thêm] [✏️ Sửa] [🗑️ Xóa] [💾 Lưu] │
│                                     │
│ ➕ Thêm câu hỏi mới:                │
│ Câu hỏi: [_________________________] │
│ A: [_______] B: [_______]           │
│ C: [_______] D: [_______]           │
│ Đáp án đúng: [B ▼] Độ khó: [Hard ▼] │
│                                     │
│ [✅ Lưu câu hỏi] [❌ Hủy]           │
└─────────────────────────────────────┘
```

**👥 Quản lý người dùng:**

```
┌─────────────────────────────────────┐
│ 👥 QUẢN LÝ NGƯỜI DÙNG               │
├─────────────────────────────────────┤
│ 🔍 Tìm kiếm: [john____________] [🔍] │
│                                     │
│ ID | Username  | Email      | Admin  │
│ ─────────────────────────────────── │
│ 1  │ admin     │ admin@...  │   ✅   │
│ 2  │ john_doe  │ john@...   │   ❌   │
│ 3  │ mary123   │ mary@...   │   ❌   │
│                                     │
│ [👑 Set Admin] [🚫 Ban] [🗑️ Delete] │
│                                     │
│ 📊 Thống kê:                       │
│ • Tổng users: 1,247                │
│ • Active users: 892                │
│ • Admins: 3                        │
│ • Banned: 15                       │
│                                     │
│ [📥 Export] [📊 Reports] [🏠 Home]  │
└─────────────────────────────────────┘
```

---

## 4. KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN

### 4.1 Những gì đã hoàn thành

**✅ Core Features đã triển khai:**

**🎮 Game Engine:**
- ✅ Hệ thống 2 vòng chơi (Vòng 1: Trắc nghiệm, Vòng 2: Điền từ)
- ✅ 3 mức độ khó (Easy/Normal/Hard) với thời gian và số câu khác nhau
- ✅ Scoring system với bonus trả lời nhanh
- ✅ Coin economy hoàn chỉnh với lifelines
- ✅ AI Assistant cho Vòng 2

**👤 User Management:**
- ✅ Authentication system (Login/Register/Password Recovery)
- ✅ Email OTP verification
- ✅ User profiles với statistics
- ✅ Leaderboard system với ranking tiers

**💾 Data Management:**
- ✅ SQLite database với 2 bảng chính (AuthUser, PlayerData)
- ✅ Auto-migration từ JSON legacy sang SQLite
- ✅ Question management system (JSON-based)
- ✅ User preferences persistence

**🛠️ Admin System:**
- ✅ Admin panel với role-based access
- ✅ Question CRUD operations
- ✅ User management dashboard
- ✅ System statistics

**🎨 UI/UX:**
- ✅ Material Design với WPF
- ✅ Responsive layouts
- ✅ Animation và transitions
- ✅ Dark/Light theme support

### 4.2 Đánh giá chất lượng dự án

**🎯 Điểm mạnh:**

1. **Kiến trúc vững chắc:**
   - MVVM pattern implementation chuẩn
   - Separation of concerns rõ ràng
   - Dependency injection
   - Clean code architecture

2. **Database Design:**
   - Normalized SQLite schema
   - Migration strategy cho backward compatibility
   - Transaction-based operations
   - Data integrity validation

3. **User Experience:**
   - Intuitive interface design
   - Real-time validation
   - Progressive disclosure
   - Accessibility considerations

4. **Security & Privacy:**
   - Local data storage (không cloud dependencies)
   - Input validation & sanitization
   - Error handling graceful
   - Admin role separation

**⚠️ Limitations hiện tại:**

1. **Security:**
   - Plain text password storage (cần hash)
   - Không có rate limiting cho login attempts
   - Lack of input encryption

2. **Performance:**
   - Load-all data pattern (không scale với nhiều users)
   - Không có connection pooling
   - Missing database indexes

3. **Features:**
   - Single-player only (không multiplayer)
   - Limited question types
   - No audio/video content support

### 4.3 Hướng phát triển tương lai

**🚀 Phase 1: Security & Performance (3-6 tháng)**

**🔒 Security Enhancements:**
```csharp
// Password hashing implementation
public class SecureAuthStore : AuthStore
{
    public string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password, 12);
    }
    
    public bool VerifyPassword(string password, string hash)
    {
        return BCrypt.Net.BCrypt.Verify(password, hash);
    }
}

// Session management
public class SessionManager
{
    public string GenerateJWT(AuthUser user) { ... }
    public bool ValidateSession(string token) { ... }
    public void InvalidateSession(string userId) { ... }
}
```

**⚡ Performance Optimizations:**
```csharp
// Database optimization
public class OptimizedPlayerDataStore : PlayerDataStore
{
    // Indexed queries thay vì load-all
    public async Task<PlayerData> GetByEmailAsync(string email)
    {
        using var conn = new SqliteConnection(connectionString);
        var sql = "SELECT * FROM PlayerData WHERE Email = @email";
        return await conn.QueryFirstOrDefaultAsync<PlayerData>(sql, new { email });
    }
    
    // Batch operations
    public async Task UpdateScoresAsync(List<ScoreUpdate> updates)
    {
        using var transaction = conn.BeginTransaction();
        // Bulk update logic
    }
}
```

**📊 Phase 2: Advanced Features (6-12 tháng)**

**🎮 Enhanced Gameplay:**

1. **Multiplayer Support:**
```csharp
// Real-time multiplayer với SignalR
public class MultiplayerHub : Hub
{
    public async Task JoinGameRoom(string roomId) { ... }
    public async Task SubmitAnswer(string roomId, string answer) { ... }
    public async Task BroadcastScore(string roomId, ScoreUpdate score) { ... }
}

// Room management
public class GameRoom
{
    public string RoomId { get; set; }
    public List<Player> Players { get; set; }
    public GameState CurrentState { get; set; }
    public Question CurrentQuestion { get; set; }
}
```

2. **Advanced Question Types:**
```csharp
public enum QuestionType
{
    MultipleChoice,    // Hiện tại
    FillInBlank,      // Hiện tại  
    TrueFalse,        // Mới
    Matching,         // Mới
    Ordering,         // Mới
    AudioQuestion,    // Mới
    ImageQuestion     // Mới
}

public class MediaQuestion : Question
{
    public string MediaUrl { get; set; }
    public MediaType Type { get; set; } // Audio, Video, Image
    public TimeSpan Duration { get; set; }
}
```

3. **AI-Powered Features:**
```csharp
// AI question generation
public class AIQuestionGenerator
{
    public async Task<List<Question>> GenerateQuestionsAsync(
        string topic, 
        Difficulty difficulty, 
        int count)
    {
        // Integration với OpenAI/Gemini API
        // Generate contextual Vietnamese questions
    }
}

// Adaptive difficulty
public class AdaptiveDifficultyEngine
{
    public Difficulty CalculateNextDifficulty(PlayerPerformance performance)
    {
        // Machine learning model cho personalized difficulty
    }
}
```

**📱 Phase 3: Platform Expansion (1-2 năm)**

**🌐 Cross-Platform Development:**

1. **Web Version (Blazor WebAssembly):**
```csharp
// Shared business logic
public class SharedGameEngine
{
    // Core game logic có thể share giữa WPF và Blazor
    public GameResult ProcessAnswer(Question question, string answer) { ... }
    public void CalculateScore(GameSession session) { ... }
}

// Blazor components
@page "/game/vong1"
<GameVong1Component @bind-GameState="currentGame" 
                   OnAnswerSubmitted="HandleAnswer" />
```

2. **Mobile App (MAUI):**
```csharp
// Cross-platform mobile với .NET MAUI
public partial class GamePage : ContentPage
{
    public GamePage(GameViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
```

**☁️ Cloud Integration:**

1. **Cloud Database:**
```csharp
// Azure SQL Database integration
public class CloudPlayerDataStore : IPlayerDataStore
{
    private readonly SqlConnection _connection;
    
    public async Task<PlayerData> GetPlayerAsync(string email)
    {
        // Azure SQL queries với Entity Framework Core
    }
    
    public async Task SyncLocalDataAsync()
    {
        // Sync local SQLite với cloud database
    }
}
```

2. **Analytics & Telemetry:**
```csharp
// Application Insights integration
public class GameAnalytics
{
    public void TrackGameStart(string gameMode, Difficulty difficulty) { ... }
    public void TrackQuestionAnswered(string questionId, bool correct, TimeSpan duration) { ... }
    public void TrackUserEngagement(string userId, TimeSpan sessionLength) { ... }
}
```

### 4.4 Roadmap chi tiết

**📅 Timeline Development:**

```
2025 Q1: Security & Performance
├── Password hashing implementation
├── Database optimization (indexes, queries)
├── Rate limiting & brute force protection
└── Session management overhaul

2025 Q2: Enhanced Gameplay
├── New question types (Audio, Image, Matching)
├── Achievement system
├── Daily challenges
└── Streaks & bonuses

2025 Q3: Multiplayer Foundation
├── Real-time game rooms
├── Friend system
├── Tournament mode
└── Chat system

2025 Q4: AI Integration
├── AI question generation
├── Personalized difficulty
├── Smart hints system
└── Performance analytics

2026 Q1: Platform Expansion
├── Blazor WebAssembly version
├── Progressive Web App (PWA)
├── Mobile responsiveness
└── Cross-platform sync

2026 Q2: Advanced Features
├── Voice recognition for pronunciation
├── Video questions & explanations
├── Gamification với RPG elements
└── Community features

2026 Q3: Enterprise Features
├── School/Organization accounts
├── Teacher dashboard
├── Student progress tracking
└── Curriculum integration

2026 Q4: Optimization & Scale
├── Microservices architecture
├── Container deployment
├── Load balancing
└── Global CDN
```

### 4.5 Technical Debt & Improvements

**🔧 Code Quality Improvements:**

1. **Unit Testing Coverage:**
```csharp
[TestFixture]
public class AuthStoreTests
{
    [Test]
    public async Task Register_ValidUser_ReturnsSuccess()
    {
        // Arrange
        var authStore = new AuthStore(testDbPath);
        var user = new AuthUser { Username = "test", Email = "test@test.com", Password = "password123" };
        
        // Act
        var result = authStore.TryAddUser(user, out var errorCode);
        
        // Assert
        Assert.IsTrue(result);
        Assert.IsEmpty(errorCode);
    }
}
```

2. **Integration Testing:**
```csharp
[TestFixture]
public class GameIntegrationTests
{
    [Test]
    public async Task CompleteGameFlow_ValidAnswers_UpdatesScoreCorrectly()
    {
        // End-to-end test cho complete game flow
    }
}
```

3. **Performance Monitoring:**
```csharp
public class PerformanceProfiler
{
    public void MeasureGamePerformance()
    {
        // Memory usage tracking
        // Database query performance
        // UI responsiveness metrics
    }
}
```

---

## 5. TÀI LIỆU THAM KHẢO

### 5.1 Framework & Technology Documentation

**📚 Microsoft Documentation:**
- [WPF Documentation](https://docs.microsoft.com/en-us/dotnet/desktop/wpf/) - Windows Presentation Foundation
- [.NET 8.0 Documentation](https://docs.microsoft.com/en-us/dotnet/core/whats-new/dotnet-8) - Latest .NET features
- [Entity Framework Core](https://docs.microsoft.com/en-us/ef/core/) - ORM framework
- [MVVM Pattern](https://docs.microsoft.com/en-us/dotnet/architecture/maui/mvvm) - Model-View-ViewModel

**🎨 UI Framework:**
- [Material Design in XAML](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit) - UI Components
- [Microsoft Fluent Design](https://www.microsoft.com/design/fluent/) - Design System
- [XAML Controls Gallery](https://github.com/Microsoft/Xaml-Controls-Gallery) - UI Examples

### 5.2 Database & Data Management

**💾 SQLite Resources:**
- [SQLite Official Documentation](https://sqlite.org/docs.html) - Complete SQLite reference
- [Microsoft.Data.Sqlite](https://docs.microsoft.com/en-us/dotnet/standard/data/sqlite/) - .NET SQLite provider
- [SQLite Tutorial](https://www.sqlitetutorial.net/) - Comprehensive tutorial

**🔄 Data Migration:**
- [Database Migration Patterns](https://martinfowler.com/articles/evodb.html) - Martin Fowler's guide
- [SQLite Schema Evolution](https://sqlite.org/lang_altertable.html) - ALTER TABLE documentation

### 5.3 Game Development Resources

**🎮 Game Design Patterns:**
- [Game Programming Patterns](https://gameprogrammingpatterns.com/) - Robert Nystrom
- [Unity Game Design Patterns](https://unity.com/how-to/game-design-patterns) - Design patterns in games
- [Educational Game Design](https://www.edutopia.org/blog/digital-game-design-learning-principles-lessons-andrew-miller) - Learning principles

**🧠 Educational Technology:**
- [Gamification in Education](https://www.researchgate.net/publication/gamification-education) - Academic research
- [Learning Management Systems](https://www.educause.edu/focus-areas-and-initiatives/policy-and-security/educause-policy/issues-and-positions/learning-management-systems) - EDUCAUSE guide

### 5.4 Security & Best Practices

**🔒 Security Guidelines:**
- [OWASP Application Security](https://owasp.org/www-project-application-security-verification-standard/) - Security standards
- [Microsoft Security Development](https://www.microsoft.com/en-us/securityengineering/sdl/) - SDL practices
- [Password Security Guidelines](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html) - OWASP password guide

**✅ Code Quality:**
- [Clean Code Principles](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) - Robert Martin
- [C# Coding Conventions](https://docs.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions) - Microsoft guidelines
- [Unit Testing Best Practices](https://docs.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices) - .NET testing guide

### 5.5 Tools & Development Environment

**⚙️ Development Tools:**
- [Visual Studio 2022](https://docs.microsoft.com/en-us/visualstudio/) - IDE documentation
- [Git Version Control](https://git-scm.com/doc) - Git documentation
- [NuGet Package Manager](https://docs.microsoft.com/en-us/nuget/) - Package management

**🔧 Debugging & Profiling:**
- [Visual Studio Debugger](https://docs.microsoft.com/en-us/visualstudio/debugger/) - Debugging tools
- [PerfView](https://github.com/Microsoft/perfview) - Performance analysis
- [Application Insights](https://docs.microsoft.com/en-us/azure/azure-monitor/app/app-insights-overview) - Telemetry

### 5.6 Project-Specific References

**📁 Internal Documentation:**
- `DOC_ALGORITHMS_EXPLAINED.md` - Game algorithms explanation
- `DOC_API_REFERENCE.md` - Complete API reference
- `Explain/` folder - Detailed file-by-file documentation
- `DATABASE_STRUCTURE.md` - Database schema documentation

**🎯 Game Content Sources:**
- [Vietnamese Language Resources](https://vi.wikipedia.org/wiki/Ti%E1%BA%BFng_Vi%E1%BB%87t) - Language reference
- [Educational Content Guidelines](https://moet.gov.vn/) - Ministry of Education standards
- [Question Bank Templates](./Data/) - JSON question formats

**📧 Contact & Support:**
- Project Repository: [GitHub](https://github.com/Hieu209Cnttqtk22a/VuaTiengViet)
- Developer Contact: Nguyễn Minh Hiếu & Tạ Việt Quang Khải
- Technical Support: [GitHub Issues](https://github.com/Hieu209Cnttqtk22a/VuaTiengViet/issues)

---

<div align="center">

**📝 Báo cáo này được tạo vào tháng 10/2025**  
**🎯 VuaTiengViet - Game Trí Tuệ Tiếng Việt**  
**🏫 Dự án môn học Lập trình Desktop**

---

*© 2025 VuaTiengViet Team. All rights reserved.*

</div>