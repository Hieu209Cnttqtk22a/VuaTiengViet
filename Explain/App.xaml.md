# App.xaml

## Mục đích
- Định nghĩa `Application` WPF khởi chạy trò chơi và nạp tài nguyên toàn cục.
- Thiết lập `StartupUri` trỏ tới `Views/LoginWindow.xaml` để mở màn hình đăng nhập ngay khi ứng dụng chạy.
- Đăng ký hai converter toàn cục (`BoolInverseConverter`, `BoolToVisibilityInverseConverter`) để mọi view có thể dùng lại mà không phải khai báo lại.

## Nơi được sử dụng
- Tự động được WPF tải khi ứng dụng khởi động (`App.xaml.cs`).
- Các view như `LoginWindow.xaml`, `UserMenuWindow.xaml`, `Vong1.xaml`, `Vong2.xaml` tham chiếu tới hai converter toàn cục qua `StaticResource`.

## Thành phần chính
- `<Application.Resources>`: gom các converter thường dùng để chuyển đổi giá trị bool trong binding.
- `StartupUri="Views/LoginWindow.xaml"`: định tuyến người dùng đến màn hình đăng nhập. Ở `LoginWindow.xaml.cs` sẽ kết nối `LoginViewModel` và điều hướng sang menu chính.

## Lưu ý triển khai
- Nếu cần converter mới dùng chung, khai báo tại đây để tránh lặp lại trong từng view.
- Khi thay đổi `StartupUri`, đảm bảo code-behind tương ứng xử lý vòng đời ứng dụng đúng với các thuộc tính `Application.Current.Properties`.