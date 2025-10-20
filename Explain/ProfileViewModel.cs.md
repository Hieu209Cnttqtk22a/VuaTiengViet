# ProfileViewModel.cs

## Mục đích
- Điều khiển màn hình hồ sơ (`Profile.xaml`): hiển thị thông tin người chơi, tính hạng, cho phép đổi mật khẩu.

## Nơi được sử dụng
- `Views/Profile.xaml` binding vào `Player`, `RankDisplay`, `IsAdmin`, `SaveProfileCommand`.
- `Profile.xaml.cs` khởi tạo viewmodel và xử lý sự kiện `BackCommand` (điều hướng về menu).

## Thành phần chính
- Thuộc tính `Player`: đối tượng `PlayerData` hiện tại.
- `Rank`, `IsAdmin`, `RankDisplay`: hiển thị trên UI, rank tính dựa trên điểm cao.
- Lệnh `SaveProfileCommand` (đổi mật khẩu), `BackCommand` (đóng cửa sổ – xử lý trong code-behind).
- Dịch vụ `_authStore`, `_playerStore` để đồng bộ dữ liệu.

## Luồng khởi tạo
1. Xác định email thông qua `emailOverride` hoặc `Application.Current.Properties` (`CurrentEmail`, `PlayerProfile`).
2. Tìm `PlayerData` trong database (`GetByEmail`), nếu chưa có thì dựa trên username.
3. Nếu vẫn không có, tạo bản tối thiểu từ thông tin `AuthUser`.
4. Tính rank bằng cách load toàn bộ player, sắp xếp theo `HighestScore`.

## Đổi mật khẩu
- `SavePassword(string? newPassword)`:
  - Validate độ dài (≥6).
  - Tìm user trong `AuthStore.LoadAll()` theo email.
  - Gán mật khẩu mới, gọi `SaveAll`.
  - Hiển thị thông báo thành công hoặc lỗi bằng `MessageBox`.

## Lưu ý triển khai
- Các thao tác sử dụng `MessageBox` trực tiếp, nên giữ viewmodel chạy trên UI thread.
- Nếu cần thay đổi chuỗi hiển thị hạng, chỉnh `RankDisplay` hoặc chuyển sang converter.