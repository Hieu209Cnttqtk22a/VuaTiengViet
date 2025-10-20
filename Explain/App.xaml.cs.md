# App.xaml.cs

## Mục đích
- Ghi đè vòng đời khởi động của ứng dụng WPF để chuẩn bị cấu hình, cơ sở dữ liệu SQLite và thiết lập tùy chọn người dùng trước khi hiển thị UI.
- Lưu trữ cấu hình (`IConfiguration`) và giá trị khởi tạo (ví dụ `SelectedDifficulty`) vào `Application.Properties` cho các view/viewmodel khác dùng lại.

## Nơi được sử dụng
- Được WPF gọi trước khi `LoginWindow` hiển thị.
- `UserMenuWindow`, `Vong1`, `Vong2` đọc `Application.Current.Properties` (được thiết lập ở đây và trong các màn tiếp theo) để truy cập độ khó hoặc hồ sơ người chơi.
- Các service `SqliteMigration`, `UserPrefsStore`, `PathHelpers` được gọi trực tiếp trong `OnStartup`.

## Dòng chảy chính
1. **Nạp cấu hình JSON**: dựng `ConfigurationBuilder`, đọc `appsettings.json`, lưu `configuration` vào `Application.Properties["Configuration"]`.
2. **Di chuyển dữ liệu cũ**: nếu phát hiện file JSON (`playerauth.json`, `playerdata.json`) mà chưa có database SQLite (`player.db`), gọi `SqliteMigration.MigrateFromJson()`.
3. **Đảm bảo schema**: luôn gọi `SqliteMigration.EnsureDatabase()` và `NormalizeAdminAccount()` để tạo bảng và đảm bảo có tài khoản quản trị.
4. **Nạp tùy chọn người dùng**: dùng `UserPrefsStore.Load()` để lấy độ khó lưu trước đó và gắn vào `Application.Properties["SelectedDifficulty"]`.

## Hàm quan trọng
- `OnStartup(StartupEventArgs e)`: điểm vào duy nhất. Gọi `base.OnStartup(e)` trước, sau đó lần lượt thực hiện các bước chuẩn bị.

## Lưu ý triển khai
- Các khối `try/catch` bao quanh từng phần nhằm tránh làm ứng dụng sập nếu việc đọc/ghi file thất bại; có thể mở rộng bằng `DebugLog` để ghi log chi tiết hơn.
- Khi bổ sung cấu hình mới, nên thêm vào `appsettings.json` và sử dụng `configuration` đã có thay vì tự đọc file khác trong từng viewmodel.