# AnalyticsService.cs

## Mục đích
- Chừa chỗ cho dịch vụ ghi nhận telemetry sự kiện của ứng dụng. Hiện tại file trống để tránh lỗi compile nhưng vẫn cho phép các viewmodel gọi `AnalyticsService.LogEvent`.

## Nơi được sử dụng
- `Views/Vong1.xaml.cs` và `Views/Vong2.xaml.cs` gọi `AnalyticsService.LogEvent("Vong*_GameStarted/Ended", …)` để đánh dấu trạng thái ván chơi.
- Có thể được mở rộng để đẩy dữ liệu lên hệ thống phân tích sau này.

## Lưu ý triển khai
- Khi cần chức năng thật, hãy thêm phương thức static (ví dụ `LogEvent`) và đảm bảo thread-safe.
- Nếu tích hợp dịch vụ ngoài (Application Insights, Google Analytics, v.v.), nhớ xử lý ngoại lệ để không làm gián đoạn trải nghiệm người chơi.