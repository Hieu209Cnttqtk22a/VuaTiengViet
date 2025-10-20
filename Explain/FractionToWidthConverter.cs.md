# FractionToWidthConverter.cs

## Mục đích
- IMultiValueConverter tính chiều rộng phần trăm dựa trên `trackWidth`, `remaining`, `total` – dùng để vẽ thanh tiến trình thời gian trong Vòng 1, Vòng 2.

## Nơi được sử dụng
- `Views/Vong1.xaml` và `Views/Vong2.xaml` binding vào thanh thời gian.

## Thành phần chính
- `Convert(object[] values, ...)`: đọc ba giá trị (width, remainingSeconds, totalSeconds), clamp kết quả từ 0..trackWidth.
- `TryToDouble`: hàm phụ trợ chuyển đổi nhiều kiểu số/chuỗi sang double một cách an toàn.
- `ConvertBack`: không hỗ trợ.

## Lưu ý triển khai
- Khi binding, đảm bảo cung cấp đủ 3 giá trị và tránh `DependencyProperty.UnsetValue` để không nhận kết quả 0.