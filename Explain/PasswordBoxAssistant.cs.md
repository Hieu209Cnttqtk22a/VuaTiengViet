# PasswordBoxAssistant.cs

## Mục đích
- Hỗ trợ binding hai chiều giữa `PasswordBox.Password` và thuộc tính viewmodel (WPF mặc định không cho binding).

## Nơi được sử dụng
- `Views/LoginWindow.xaml` cho cả form đăng nhập và đăng ký (nhờ thuộc tính đính kèm `BindPassword` và `BoundPassword`).

## Thành phần chính
- Thuộc tính đính kèm `BoundPassword` (string) và `BindPassword` (bool).
- `OnBindPasswordChanged`: đăng ký hoặc gỡ sự kiện `PasswordChanged` khi bật/tắt binding.
- `OnBoundPasswordChanged`: cập nhật PasswordBox nếu giá trị ViewModel thay đổi.
- `HandlePasswordChanged`: ghi ngược giá trị PasswordBox vào dependency property.

## Lưu ý triển khai
- Cẩn thận vòng lặp vô hạn: code hiện tại kiểm tra `box.Password != newPass` trước khi gán.
- Bảo mật: mật khẩu vẫn tồn tại dạng plain text trong bộ nhớ; nếu cần an toàn cao hơn, sử dụng `SecureString` và xử lý riêng.