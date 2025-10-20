# Cấu trúc Database SQLite - VuaTiengViet

## Tổng quan
Project VuaTiengViet sử dụng SQLite database với file `player.db` để lưu trữ dữ liệu người dùng và tiến độ chơi game. Database được quản lý hoàn toàn bởi class `SqliteMigration.cs`.

## Vị trí database
- **File database**: `Data/player.db`
- **Đường dẫn**: Được xác định bởi `PathHelpers.FindDataFolder()` + `"player.db"`

## Số lượng bảng: **2 bảng chính**

---

## 1. Bảng `AuthUser` - Quản lý tài khoản người dùng

### Cấu trúc bảng:
```sql
CREATE TABLE IF NOT EXISTS AuthUser (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL,
    Email TEXT NOT NULL,
    Password TEXT NOT NULL,
    IsAdmin INTEGER NOT NULL
);
```

### Chi tiết các cột:
| Cột | Kiểu dữ liệu | Ràng buộc | Mô tả |
|-----|-------------|-----------|-------|
| `Id` | INTEGER | PRIMARY KEY AUTOINCREMENT | Khóa chính, tự động tăng |
| `Username` | TEXT | NOT NULL | Tên người dùng |
| `Email` | TEXT | NOT NULL | Email đăng nhập (unique trong logic) |
| `Password` | TEXT | NOT NULL | Mật khẩu (plain text) |
| `IsAdmin` | INTEGER | NOT NULL | Cờ admin (0=user, 1=admin) |

### Mục đích sử dụng:
- Lưu trữ thông tin đăng nhập của người chơi
- Phân quyền admin/user thường
- Hỗ trợ đăng ký, đăng nhập, đổi mật khẩu

### Dữ liệu mẫu:
```sql
-- Tài khoản admin mặc định (được tạo tự động)
INSERT INTO AuthUser (Username,Email,Password,IsAdmin) 
VALUES ('admin','admin@gmail.com','admin123',1);
```

---

## 2. Bảng `PlayerData` - Lưu tiến độ chơi game

### Cấu trúc bảng:
```sql
CREATE TABLE IF NOT EXISTS PlayerData (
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

### Chi tiết các cột:
| Cột | Kiểu dữ liệu | Ràng buộc | Mô tả |
|-----|-------------|-----------|-------|
| `Id` | INTEGER | PRIMARY KEY AUTOINCREMENT | Khóa chính, tự động tăng |
| `Email` | TEXT | NOT NULL | Email liên kết với AuthUser |
| `Username` | TEXT | NULL | Tên người chơi (có thể khác Username trong AuthUser) |
| `Coins` | INTEGER | NULL | Số xu trong game |
| `HighestScore` | INTEGER | NULL | Điểm cao nhất (legacy) |
| `HighestScoreEasy` | INTEGER | DEFAULT 0 | Điểm cao nhất độ khó Dễ |
| `HighestScoreNormal` | INTEGER | DEFAULT 0 | Điểm cao nhất độ khó Bình thường |
| `HighestScoreHard` | INTEGER | DEFAULT 0 | Điểm cao nhất độ khó Khó |
| `CreatedUtc` | TEXT | NULL | Thời gian tạo (ISO format) |
| `UpdatedUtc` | TEXT | NULL | Thời gian cập nhật cuối (ISO format) |

### Mục đích sử dụng:
- Lưu trữ tiến độ chơi game của người dùng
- Theo dõi điểm cao nhất theo từng độ khó
- Quản lý xu (coins) trong game
- Hỗ trợ bảng xếp hạng

### Dữ liệu mẫu:
```sql
-- Hồ sơ admin mặc định
INSERT INTO PlayerData (Email,Username,Coins,HighestScore,CreatedUtc,UpdatedUtc) 
VALUES ('admin@gmail.com','admin',0,0,'2025-01-01T00:00:00.000Z','2025-01-01T00:00:00.000Z');
```

---

## Quá trình Migration và Schema Evolution

### 1. Tạo database mới:
- `EnsureDatabase()`: Tạo 2 bảng cơ bản nếu chưa tồn tại
- Seed tài khoản admin mặc định nếu database trống
- Thêm các cột mới cho database cũ (backward compatibility)

### 2. Migration từ JSON cũ:
- `MigrateFromJson()`: Chuyển dữ liệu từ `playerauth.json` và `playerdata.json` sang SQLite
- Chỉ chạy khi phát hiện file JSON tồn tại nhưng database chưa có

### 3. Normalizing Admin:
- `NormalizeAdminAccount()`: Chuẩn hóa tài khoản admin
- Gộp các admin trùng lặp (`admin@example.com` → `admin@gmail.com`)
- Đảm bảo luôn có ít nhất 1 admin trong hệ thống

### 4. Schema Evolution:
Các cột được thêm dần qua thời gian (dùng ALTER TABLE):
```sql
-- Thêm điểm theo độ khó (version mới)
ALTER TABLE PlayerData ADD COLUMN HighestScoreEasy INTEGER DEFAULT 0;
ALTER TABLE PlayerData ADD COLUMN HighestScoreNormal INTEGER DEFAULT 0;
ALTER TABLE PlayerData ADD COLUMN HighestScoreHard INTEGER DEFAULT 0;
```

---

## Quan hệ giữa các bảng

### Liên kết logic:
- `AuthUser.Email` ↔ `PlayerData.Email` (one-to-one)
- Mỗi user đăng nhập có 1 hồ sơ game tương ứng
- Không có FOREIGN KEY constraint (để đơn giản)

### Đồng bộ dữ liệu:
- Khi đăng ký: tạo cả `AuthUser` và `PlayerData`
- Khi đăng nhập: dùng `PlayerDataStore.GetOrCreate()` để đảm bảo hồ sơ tồn tại

---

## Lưu ý triển khai

### Bảo mật:
- ⚠️ **Mật khẩu lưu plain text** (không hash)
- Tài khoản admin mặc định: `admin@gmail.com` / `admin123`
- Cần đổi mật khẩu admin sau lần đăng nhập đầu tiên

### Performance:
- Không có index ngoài PRIMARY KEY
- Có thể thêm index cho `Email` nếu dữ liệu lớn
- Transactions được sử dụng cho data integrity

### Backup & Recovery:
- File `player.db` có thể được backup/restore trực tiếp
- Migration từ JSON legacy được hỗ trợ tự động

### Mở rộng:
- Có thể thêm bảng mới cho features như: leaderboard, achievements, game history
- Schema evolution được hỗ trợ qua ALTER TABLE với try/catch

---

## Files liên quan
- `Services/SqliteMigration.cs`: Quản lý schema và migration
- `Services/AuthStore.cs`: CRUD operations cho AuthUser
- `Services/PlayerDataStore.cs`: CRUD operations cho PlayerData
- `DomainModels/AuthUser.cs`: Entity model cho bảng AuthUser
- `DomainModels/PlayerData.cs`: Entity model cho bảng PlayerData