# SafeBitmapExtension.cs

## Mục đích
- Cung cấp `MarkupExtension` để load ảnh trong XAML một cách an toàn: nếu đường dẫn sai sẽ trả về `null` thay vì ném exception.

## Nơi được sử dụng
- Có thể được dùng trong các view XAML khi binding ảnh tùy chọn (hiện tại chưa xuất hiện trong repo, nhưng sẵn sàng cho UI tuỳ biến).

## Thành phần chính
- Thuộc tính `Uri`: đường dẫn tương đối hoặc tuyệt đối của ảnh.
- `ProvideValue(IServiceProvider serviceProvider)`: dựng `BitmapImage` với `CacheOption.OnLoad`, đóng băng đối tượng để tăng hiệu năng; bắt mọi lỗi và trả `null`.

## Lưu ý triển khai
- Khi cần load ảnh từ pack URI, đảm bảo truyền đúng định dạng (`pack://application:,,,/...`).
- Nếu muốn fallback ảnh mặc định khi lỗi, có thể mở rộng extension trả về `BitmapImage` khác thay vì `null`.