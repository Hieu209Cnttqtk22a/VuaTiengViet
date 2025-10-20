# AuthUser.cs

## Mục đích
- Đại diện tài khoản người dùng phục vụ xác thực và phân quyền admin trong trò chơi.
- Cung cấp alias `UserName` để tương thích với các đoạn code cũ khi serialize JSON.

## Nơi được sử dụng
- `Services/AuthStore` đọc/ghi danh sách `AuthUser` vào SQLite.
- `ViewModels/LoginViewModel`, `AuthShellViewModel`, `UserMenuViewModel`, `ProfileViewModel` nhận đối tượng này để cập nhật trạng thái UI.
- `Views/UserMenuWindow.xaml.cs`, `LoginWindow.xaml.cs` truyền `AuthUser` sang các cửa sổ khác sau khi đăng nhập.

## Thành phần chính
- Thuộc tính `Username`, `Email`, `Password`, `IsAdmin`: dữ liệu nền cho xác thực và kiểm tra quyền.
- `[JsonIgnore] public string UserName`: ánh xạ tới `Username` giúp các file JSON cũ tiếp tục deserialize mà không đổi schema.

## Lưu ý triển khai
- Mọi validator nên chuẩn hóa chuỗi (trim, lowercase) trước khi gán để tránh sai khác khi kiểm tra trùng lặp.
- `Password` đang lưu dạng plain text; nếu muốn nâng cấp hãy cân nhắc hash/salt và cập nhật toàn bộ `AuthStore`.