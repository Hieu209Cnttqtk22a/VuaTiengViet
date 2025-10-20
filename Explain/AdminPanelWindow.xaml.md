# AdminPanelWindow.xaml

## Mục đích
- Cửa sổ chính của khu vực quản trị: cho phép quản trị viên chọn xem danh sách người chơi hoặc quản lý câu hỏi.
- Định nghĩa phong cách UI (card, button) và animation khi panel xuất hiện.

## Nơi được sử dụng
- `AdminPanelWindow.xaml.cs` xử lý sự kiện click để mở `ManageUser` hoặc `ManageQuestions` dưới dạng dialog.
- `UserMenuWindow.xaml.cs` mở cửa sổ này khi người dùng có quyền admin.

## Thành phần chính
- Resource dictionary: brush `Surface`, `Accent`, style `Card`, `BtnPrimary`, `BtnGhost`, storyboard `PanelEntrance` để làm hiệu ứng fade-in/translate.
- Layout: `Border RootCard` chứa header, stack nút "Thông tin tất cả người chơi" và "Quản lý câu hỏi", footer gồm nút "Quay lại".

## Binding & tương tác
- Các Button sử dụng `Click` handler (`ManageUsers_Click`, `ManageQuestions_Click`, `BackButton_Click`).
- Trigger `FrameworkElement.Loaded` kích hoạt animation `PanelEntrance`.

## Lưu ý triển khai
- Cửa sổ đặt `WindowState="Maximized"` và `ResizeMode="NoResize"`; nếu muốn dạng modal kích thước gọn, chỉnh lại.
- Khi thêm chức năng admin mới, bổ sung button trong `StackPanel` và handler tương ứng.