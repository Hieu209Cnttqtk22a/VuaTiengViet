# Cấu trúc và vận hành Database trong VuaTiengViet

Tài liệu này tổng hợp tất cả nội dung liên quan đến cơ sở dữ liệu trong project: công nghệ sử dụng, vị trí file DB, cách tạo bảng, migrate dữ liệu, seeding, và các lớp truy cập dữ liệu (AuthStore, PlayerDataStore), cũng như các điểm tích hợp trong ứng dụng.

## Tổng quan
- Công nghệ: SQLite (package NuGet `Microsoft.Data.Sqlite`).
- File cơ sở dữ liệu: `player.db` nằm trong thư mục `Data/` của ứng dụng.
- Đường dẫn thư mục `Data/` được xác định bởi `PathHelpers.FindDataFolder()` để đảm bảo chạy được cả khi debug từ source lẫn khi publish.

Liên quan trong mã nguồn:
- Gói: `VuaTiengViet/VuaTiengViet.csproj` có tham chiếu `Microsoft.Data.Sqlite`.
- Định vị thư mục dữ liệu: `VuaTiengViet/Services/PathHelpers.cs`.
- Khởi tạo/migrate DB: `VuaTiengViet/Services/SqliteMigration.cs`.
- Truy cập người dùng: `VuaTiengViet/Services/AuthStore.cs`.
- Truy cập điểm số/người chơi: `VuaTiengViet/Services/PlayerDataStore.cs`.
- Gọi đảm bảo DB khi khởi động: `VuaTiengViet/App.xaml.cs`.

## Vị trí và cách tìm thư mục Data
`PathHelpers.FindDataFolder()` triển khai:
1) Dò ngược từ `AppContext.BaseDirectory` để tìm thư mục `Data/` sẵn có (trường hợp chạy từ project).  
2) Nếu không có, tìm thư mục có chứa file `*.csproj` và tạo `Data/` bên cạnh.  
3) Cuối cùng, tạo `Data/` cạnh executable làm phương án dự phòng.

File DB được lấy bằng: `Path.Combine(PathHelpers.FindDataFolder(), "player.db")`.

## Tạo database và schema (SqliteMigration.EnsureDatabase)
Class: `VuaTiengViet/Services/SqliteMigration.cs`.

Chức năng chính:
- Đảm bảo tồn tại file DB và thư mục chứa.
- Mở kết nối SQLite: `new SqliteConnection($"Data Source={db}")`.
- Tạo bảng nếu chưa có bằng cách thực thi câu lệnh SQL qua `SqliteCommand`.
- Phương thức: sử dụng ADO.NET với `cmd.CommandText` và `cmd.ExecuteNonQuery()` để thực thi SQL trực tiếp (không dùng ORM như Entity Framework).

### Bảng 1: AuthUser (Người dùng và xác thực)
Lưu thông tin đăng nhập, phân quyền admin.

```sql
CREATE TABLE IF NOT EXISTS AuthUser (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL,
    Email TEXT NOT NULL,
    Password TEXT NOT NULL,
    IsAdmin INTEGER NOT NULL
);
```

**Cấu trúc các cột:**

| Cột | Kiểu dữ liệu | Ràng buộc | Mô tả |
|-----|-------------|-----------|-------|
| `Id` | INTEGER | PRIMARY KEY AUTOINCREMENT | ID tự động tăng, khóa chính |
| `Username` | TEXT | NOT NULL | Tên người dùng (hiển thị) |
| `Email` | TEXT | NOT NULL | Email đăng nhập (unique logic) |
| `Password` | TEXT | NOT NULL | Mật khẩu (plaintext - cần hash) |
| `IsAdmin` | INTEGER | NOT NULL | Quyền admin: 1=admin, 0=user thường |

**Ghi chú:**
- Email dùng làm định danh chính để liên kết với `PlayerData`.
- Mật khẩu hiện lưu plaintext, khuyến nghị hash trong tương lai.
- `IsAdmin`: SQLite không có BOOLEAN, dùng INTEGER (1/0).

### Bảng 2: PlayerData (Dữ liệu người chơi)
Lưu điểm số, tiến trình, coins, và thời gian tạo/cập nhật.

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

**Cấu trúc các cột:**

| Cột | Kiểu dữ liệu | Ràng buộc | Mô tả |
|-----|-------------|-----------|-------|
| `Id` | INTEGER | PRIMARY KEY AUTOINCREMENT | ID tự động tăng, khóa chính |
| `Email` | TEXT | NOT NULL | Email người chơi (liên kết với AuthUser) |
| `Username` | TEXT | nullable | Tên hiển thị (đồng bộ từ AuthUser) |
| `Coins` | INTEGER | nullable | Số coins/tiền ảo trong game |
| `HighestScore` | INTEGER | nullable | Điểm cao nhất tổng (deprecated, dùng theo độ khó) |
| `HighestScoreEasy` | INTEGER | DEFAULT 0 | Điểm cao nhất ở độ khó Dễ |
| `HighestScoreNormal` | INTEGER | DEFAULT 0 | Điểm cao nhất ở độ khó Trung Bình |
| `HighestScoreHard` | INTEGER | DEFAULT 0 | Điểm cao nhất ở độ khó Khó |
| `CreatedUtc` | TEXT | nullable | Thời gian tạo (ISO 8601 UTC) |
| `UpdatedUtc` | TEXT | nullable | Thời gian cập nhật lần cuối (ISO 8601 UTC) |

**Ghi chú:**
- `Email` là khóa logic liên kết với `AuthUser.Email`.
- Các cột `HighestScore*` được thêm sau bằng `ALTER TABLE` trong migration.
- Thời gian lưu dạng TEXT theo chuẩn ISO 8601 (ví dụ: `2025-10-27T10:30:00Z`).

### Cách tạo bảng trong code
Định nghĩa trong: `VuaTiengViet/Services/SqliteMigration.cs`, phương thức `EnsureDatabase()`.

**Pattern sử dụng:**
```csharp
using var cmd = conn.CreateCommand();
cmd.CommandText = "CREATE TABLE IF NOT EXISTS ...";
cmd.ExecuteNonQuery();
```

**Lý do dùng SQL trực tiếp thay vì ORM:**
- Project sử dụng `Microsoft.Data.Sqlite` (ADO.NET provider thuần), không dùng Entity Framework Core.
- SQL trực tiếp cho phép kiểm soát chính xác schema và migration.
- Phù hợp với app nhỏ, schema đơn giản, không cần dependency nặng.

- Bổ sung cột mới cho DB cũ (nếu thiếu) bằng `ALTER TABLE ... ADD COLUMN` trong các khối `try/catch`:
  - `HighestScoreEasy`, `HighestScoreNormal`, `HighestScoreHard`.

- Seed lần đầu: nếu DB mới tạo và `AuthUser` rỗng, chèn tài khoản admin mặc định và một bản ghi `PlayerData` tương ứng (transaction bảo đảm atomicity):
  - `AuthUser`: Username=`admin`, Email=`admin@gmail.com`, Password=`admin123`, IsAdmin=1.
  - `PlayerData`: `Email=admin@gmail.com`, `Username=admin`, `Coins=0`, `HighestScore=0`, `CreatedUtc/UpdatedUtc` = ISO 8601.

Lưu ý: mật khẩu hiện lưu dạng text; có thể cân nhắc hash mật khẩu trong tương lai.

## Migrate từ JSON sang SQLite (SqliteMigration.MigrateFromJson)
- Dùng khi phát hiện `Data/playerauth.json` hoặc `Data/playerdata.json` tồn tại mà `player.db` chưa có.
- Đọc JSON cũ (`AuthUser`, `PlayerData`) và chèn sang DB bằng câu lệnh `INSERT` có tham số trong một transaction.
- Gọi tự động trong `App.xaml.cs` khi khởi động ứng dụng lần đầu (xem phần tiếp theo).

Các lệnh `INSERT` sử dụng tham số hóa để an toàn:
```sql
INSERT INTO AuthUser (Username,Email,Password,IsAdmin) VALUES ($u,$e,$p,$a);
INSERT INTO PlayerData (Email,Username,Coins,HighestScore,CreatedUtc,UpdatedUtc) VALUES ($e,$u,$c,$h,$cu,$uu);
```

## Chuẩn hóa tài khoản admin (SqliteMigration.NormalizeAdminAccount)
- Hợp nhất/đảm bảo ít nhất một tài khoản admin tồn tại.
- Chuyển `admin@example.com` → `admin@gmail.com` nếu cần, xóa trùng lặp, và nếu chưa có admin thì tạo/đôn quyền.

## Khởi tạo ở thời điểm chạy (App.xaml.cs)
- Trong `OnStartup`:
  - Nếu phát hiện JSON cũ và chưa có DB: gọi `SqliteMigration.MigrateFromJson()`.
  - Luôn gọi `SqliteMigration.EnsureDatabase()` và `SqliteMigration.NormalizeAdminAccount()` để chắc chắn schema đầy đủ và tài khoản admin hợp lệ.

## Lớp truy cập dữ liệu
### AuthStore (người dùng, đăng nhập)
- File: `VuaTiengViet/Services/AuthStore.cs`.
- Các chức năng chính:
  - `LoadAll()`: đọc tất cả bản ghi từ `AuthUser`.
  - `SaveAll(List<AuthUser>)`: xóa toàn bộ rồi chèn lại (trong transaction).
  - `EmailExists`, `UsernameExists` + `TryAddUser`, `Register`: kiểm tra trùng và thêm mới.
  - `TryLogin(userOrEmail, password, requireAdmin)`: đăng nhập bằng Username hoặc Email.
  - `UpdatePassword(email, newPassword)`: cập nhật mật khẩu.
- Mọi thao tác ghi đều dùng tham số hóa, thực thi trong transaction để an toàn.

Ví dụ thêm user:
```csharp
var auth = new AuthStore();
string err;
var ok = auth.Register("hieu", "hieu@example.com", "pass123", out err, isAdmin: false);
```

### PlayerDataStore (điểm và tiến trình người chơi)
- File: `VuaTiengViet/Services/PlayerDataStore.cs`.
- Các chức năng chính:
  - `LoadAll()`: đọc tất cả người chơi từ `PlayerData`.
  - `SaveAll(List<PlayerData>)`: xóa toàn bộ rồi chèn lại (transaction), cột thời gian lưu ở định dạng ISO 8601.
  - `GetOrCreate(email, username)`: lấy hoặc tạo mới một người chơi (đồng bộ `Username` với `AuthUser` nếu trống).
  - `Upsert(PlayerData)`: cập nhật/tạo mới rồi `SaveAll`.

Ví dụ cập nhật điểm:
```csharp
var store = new PlayerDataStore();
var pd = store.GetOrCreate("hieu@example.com", "Hieu");
pd.HighestScoreNormal = Math.Max(pd.HighestScoreNormal, 1200);
pd.UpdatedUtc = DateTime.UtcNow;
store.Upsert(pd);
```

## Tích hợp UI/Quản trị
- `Admin/ManageUser.xaml(.cs)`: giao diện quản lý người dùng/điểm số.
  - Tải dữ liệu qua `AuthStore` và `PlayerDataStore`.
  - Validate email rỗng/không hợp lệ, phát hiện trùng trong lưới.
  - Lưu: cập nhật AuthUser/PlayerData rồi gọi `SaveAll()` (ghi về SQLite).
  - Xóa: gỡ bản ghi tương ứng trong cả hai bảng và `SaveAll()`.
- `ViewModels/LeaderBoardViewModel.cs`:
  - Đọc leaderboard từ `PlayerDataStore` (SQLite). Nếu DB rỗng, fallback đọc JSON cũ (nếu còn).
  - Loại trừ tài khoản admin khỏi leaderboard.

## Tham chiếu SQL chính
- Tạo bảng: xem trên.
- Thêm cột (nếu thiếu):
```sql
ALTER TABLE PlayerData ADD COLUMN HighestScoreEasy INTEGER DEFAULT 0;
ALTER TABLE PlayerData ADD COLUMN HighestScoreNormal INTEGER DEFAULT 0;
ALTER TABLE PlayerData ADD COLUMN HighestScoreHard INTEGER DEFAULT 0;
```
- Truy vấn đọc:
```sql
SELECT Username,Email,Password,IsAdmin FROM AuthUser;
SELECT Email,Username,Coins,HighestScore,HighestScoreEasy,HighestScoreNormal,HighestScoreHard,CreatedUtc,UpdatedUtc FROM PlayerData;
```
- Ghi/ghi hàng loạt (mẫu):
```sql
DELETE FROM AuthUser;
INSERT INTO AuthUser (Username,Email,Password,IsAdmin) VALUES ($u,$e,$p,$a);

DELETE FROM PlayerData;
INSERT INTO PlayerData (Email,Username,Coins,HighestScore,HighestScoreEasy,HighestScoreNormal,HighestScoreHard,CreatedUtc,UpdatedUtc)
VALUES ($e,$u,$c,$h,$he,$hn,$hh,$cu,$uu);
```

## Bảo mật và lưu ý
- Mật khẩu hiện được lưu dạng văn bản thường trong DB (plaintext). Khuyến nghị chuyển sang hashed password (ví dụ: PBKDF2/BCrypt/Argon2) trong bản nâng cấp tiếp theo.
- Các thao tác `SaveAll` dùng chiến lược xóa rồi chèn lại. Điều này đơn giản hóa dữ liệu trong app single-user, nhưng nếu sau này có concurrency/multi-process, cần chuyển sang `UPDATE`/`INSERT OR REPLACE` theo khóa logic.
- Thời gian (`CreatedUtc`, `UpdatedUtc`) lưu dạng chuỗi ISO 8601 để dễ parse đa nền tảng.

## Sao lưu/khôi phục
- Chỉ cần sao chép thư mục `Data/` (đặc biệt là `player.db`) để backup/restore.
- Khi có `playerauth.json`/`playerdata.json` cũ mà chưa có DB, ứng dụng sẽ tự migrate sang SQLite ở lần chạy đầu.

---
Tài liệu này phản ánh trạng thái ở thời điểm 2025-10-27. Nếu bạn cần mình bổ sung script kiểm thử tự động schema/CRUD hoặc chuyển đổi lưu mật khẩu sang hash, mình có thể triển khai thêm.
