# SqliteMigration.cs

## Mục đích
- Khởi tạo và nâng cấp cơ sở dữ liệu SQLite (`player.db`) cho trò chơi.
- Cung cấp các tiện ích di trú dữ liệu từ JSON cũ sang database và chuẩn hóa tài khoản admin.

## Nơi được sử dụng
- `App.OnStartup` gọi `EnsureDatabase()` và `NormalizeAdminAccount()`.
- `AuthStore`/`PlayerDataStore` dùng `GetDbPath()` để mở kết nối SQLite.

## Thành phần chính
- `GetDbPath()`: tạo đường dẫn tới `Data/player.db` bằng `PathHelpers`.
- `EnsureDatabase()`: mở kết nối SQLite, tạo bảng `AuthUser`, `PlayerData` nếu chưa có, thêm cột mới khi cần, và seed tài khoản admin khi database mới tạo.
- `MigrateFromJson()`: đọc dữ liệu từ `playerauth.json`, `playerdata.json`, chèn vào SQLite (dùng transaction).
- `NormalizeAdminAccount()`: gộp các tài khoản admin mặc định (`admin@example.com`, `admin@gmail.com`), đảm bảo có ít nhất một admin và cập nhật cờ `IsAdmin`.

## Lưu ý triển khai
- Mọi câu lệnh SQL chạy trong transaction để tránh trạng thái dở dang nếu lỗi.
- Khi thêm bảng/cột mới, cập nhật cả `EnsureDatabase()` lẫn thủ tục di trú.
- Các thao tác seed dùng mật khẩu mặc định `admin123`; sau khi triển khai thực tế nên yêu cầu đổi ngay.