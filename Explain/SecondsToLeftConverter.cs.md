# SecondsToLeftConverter.cs

## Mục đích
- IMultiValueConverter tính toán vị trí `Canvas.Left` của vạch mốc trên thanh thời gian dựa trên chiều rộng track, thời gian mốc và tổng thời gian.

## Nơi được sử dụng
- `Views/Vong1.xaml` và `Views/Vong2.xaml` để hiển thị các vạch 5s/10s/… trên thanh đếm ngược.

## Thành phần chính
- `Convert`: chuyển các giá trị sang double, tính `x = trackWidth * (mark / total)`, trừ nửa độ dày vạch để căn giữa.
- `ConvertBack`: không hỗ trợ.
- Hàm phụ `ToDouble` và `Clamp` đảm bảo an toàn khi dữ liệu chưa sẵn sàng.

## Lưu ý triển khai
- Có thể truyền `parameter` (độ dày vạch) từ XAML để căn chỉnh chính xác với template hiện tại.