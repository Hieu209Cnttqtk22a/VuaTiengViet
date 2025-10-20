# AuthShellViewModel.cs

## Mục đích
- ViewModel phiên bản đơn giản điều khiển giao diện đăng nhập/đăng ký dạng tab (dành cho shell cũ).
- Thực hiện xác thực với `AuthStore` và đồng bộ hồ sơ người chơi qua `PlayerDataStore`.

## Nơi được sử dụng
- Dùng trong UI cũ (không còn XAML trong repo chính, nhưng vẫn giữ để tham khảo). Có thể tái sử dụng cho màn hình dạng tab tương tự.

## Thuộc tính & Bindings
- `SelectedTabIndex`, `IsLoginTab`, `IsRegisterTab`: điều khiển tab đang hiển thị.
- Các trường login (`LoginEmail`, `LoginPassword`, `LoginStatus`) và register (`RegUserName`, `RegEmail`, `RegPassword`, `RegConfirmPassword`, `RegisterStatus`).

## Lệnh (ICommand)
- `SetTabCommand`: chuyển tab theo tham số.
- `LoginCommand`: chỉ enable khi email và mật khẩu không rỗng; gọi `DoLogin`.
- `RegisterCommand`: chỉ enable khi các trường đăng ký hợp lệ; gọi `DoRegister`.

## Luồng xử lý chính
- `DoLogin()`: kiểm tra định dạng email, gọi `_auth.AuthenticateByEmail`, lấy/khởi tạo `PlayerData` rồi bắn sự kiện `OnLoginSucceeded` và `OnPlayerLoaded`.
- `DoRegister()`: validate tên/email/mật khẩu, kiểm tra trùng `Username`/`Email`, tạo `AuthUser`, đồng bộ `PlayerData`, chuyển sang tab đăng nhập.

## Sự kiện expose cho view
- `OnLoginSucceeded(string username)`, `OnRegisterSucceeded(string username)`, `OnPlayerLoaded(PlayerData profile)` để code-behind điều hướng.

## Lưu ý triển khai
- Không có OTP hay xác minh nâng cao; nếu dùng trong UI hiện tại, cần đồng bộ logic với `LoginViewModel` (OTP, nhớ email, v.v.).