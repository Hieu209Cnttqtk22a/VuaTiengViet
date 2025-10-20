# TimeToColorBrushConverter.cs

## Mục đích
- Chuyển thời gian còn lại thành màu gradient đẹp (xanh → vàng → đỏ) cho thanh đếm thời gian, có hiệu ứng nhấn khi gần mốc.

## Nơi được sử dụng
- `Views/Vong1.xaml` và `Views/Vong2.xaml` binding màu nền của track thời gian.

## Thành phần chính
- `Convert`: nhận `remaining`, `total` và tùy chọn danh sách mốc thời gian. Tính tỷ lệ, thêm accent khi gần mốc, nội suy màu giữa các stop, tạo `LinearGradientBrush` đã freeze.
- `ConvertBack`: không hỗ trợ.
- Các hàm phụ `SafeToDouble`, `Clamp01`, `LerpPalette`, `Lerp`, `Mix` để nội suy màu mượt.

## Lưu ý triển khai
- Danh sách mốc (`milestones`) giúp màu nhạt chuyển sang đỏ nhẹ khi sắp hết thời gian, nên truyền cùng `TimerMarkers` từ viewmodel.
- Có thể điều chỉnh bảng màu bằng cách sửa mảng `stops`.