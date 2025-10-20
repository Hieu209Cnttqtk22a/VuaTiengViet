# DebugLog.cs

## Mục đích
- Ghi log hoạt động ứng dụng ra file trong thư mục `Data`. Có hai dạng: log dạng text (`app.log`) và log sự kiện dạng JSON (`app_events.log`).
- Giúp chẩn đoán sự cố mà không làm ứng dụng sập khi ghi log thất bại.

## Nơi được sử dụng
- Gần như mọi view và viewmodel gọi `DebugLog.Info/Error` để theo dõi luồng điều hướng, xử lý ngoại lệ.
- `App.xaml.cs` và các dịch vụ khác cũng có thể dùng để log sự kiện quan trọng.

## Thành phần chính
- `LogPath`: xác định đường dẫn file log (ưu tiên `Data/app.log`, fallback `AppContext.BaseDirectory`).
- `Info(string msg)`: ghi log mức INFO (thời gian ISO 8601).
- `Error(string msg, Exception? ex = null)`: ghi log mức ERROR kèm `Exception` nếu có.
- `LogEvent(string eventName, object? payload)`: serialize một object thành JSON (một dòng) vào `app_events.log`.

## Lưu ý triển khai
- Tất cả phương thức đều đặt trong `try/catch` để không chặn luồng chính; nếu muốn debug kỹ hơn có thể tạm throw.
- Log file có thể lớn dần theo thời gian; cân nhắc thêm cơ chế xoay vòng nếu phát hành chính thức.