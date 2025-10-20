# SmtpConfig.cs

## Mục đích
- Cấu hình dịch vụ SMTP gửi email OTP và triển khai tiện ích `EmailOtpSender` để gửi mã xác minh cho người dùng mới.
- Đảm bảo việc gửi email OTP được đóng gói thành hàm tái sử dụng, kèm kiểm tra cấu hình an toàn (đặc biệt cho Gmail).

## Nơi được sử dụng
- `ViewModels/LoginViewModel` gọi `EmailOtpSender.SendOtpAsync` trong flow đăng ký.
- Các test/send OTP khác có thể tận dụng cùng API.

## Thành phần chính
- `sealed class SmtpConfig`: chứa `Host`, `Port`, `UseSsl`, `Username`, `Password`, `FromEmail`, `FromDisplay`; mặc định trỏ tới Gmail.
- `static class EmailOtpSender`:
  - Thuộc tính `Smtp`: lazy-load cấu hình từ `appsettings.json`.
  - `IsConfigured(out string reason)`: kiểm tra giá trị bắt buộc (Gmail yêu cầu username == from email, mật khẩu 16 ký tự).
  - `SendOtpAsync(string toEmail, string otp6)`: gửi mail HTML OTP, ép TLS 1.2 trở lên.
  - `Flatten(Exception ex)`: nối chuỗi thông báo lỗi trong chuỗi inner exception.
  - `BuildOtpHtml(...)`: dựng nội dung email OTP.

## Lưu ý triển khai
- Cần cấu hình `appsettings.json` với section `Smtp` tương ứng để dịch vụ hoạt động; nếu không, `IsConfigured` sẽ trả false.
- Đối với Gmail, phải dùng App Password 16 ký tự và bật chế độ "FromEmail trùng Username".
- Vì mật khẩu lưu dưới dạng plain text trong cấu hình, nên cân nhắc bảo vệ file cấu hình khi phát hành.