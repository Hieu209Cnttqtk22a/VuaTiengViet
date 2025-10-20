# AdminPanelWindow.xaml.cs

## Mục đích
- Code-behind cho cửa sổ admin: xử lý nút quay lại và mở các dialog quản lý người chơi/câu hỏi.

## Nơi được sử dụng
- Được khởi tạo từ `UserMenuWindow` khi người dùng nhấn nút admin.
- Mở `ManageUser` và `ManageQuestions` (cùng thư mục `Admin`).

## Thành phần chính
- Constructor: chỉ gọi `InitializeComponent()`.
- `BackButton_Click`: đóng cửa sổ admin, không ảnh hưởng owner hoặc toàn ứng dụng.
- `ManageUsers_Click`: tạo `ManageUser`, gán `Owner = this`, đặt `WindowStartupLocation = CenterOwner`, `ShowDialog()`.
- `ManageQuestions_Click`: tương tự nhưng mở `ManageQuestions`.

## Lưu ý triển khai
- Các dialog được mở modal (`ShowDialog`) nên admin phải đóng xong mới quay lại panel.
- Nếu đổi tên lớp `ManageUser`/`ManageQuestions`, cập nhật handler cho phù hợp.