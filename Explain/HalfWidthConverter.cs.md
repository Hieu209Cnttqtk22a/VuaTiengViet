# HalfWidthConverter.cs

## Mục đích
- Trả về một nửa giá trị chiều rộng nhận vào; dùng cho layout cân đối trong XAML.

## Nơi được sử dụng
- Dùng trong một số view để chia đôi kích thước phần tử (ví dụ panel chia cột).

## Thành phần chính
- `Convert`: nhận `value`, cố chuyển sang double và trả `Math.Max(0, w * 0.5)`.
- `ConvertBack`: chưa hỗ trợ.

## Lưu ý triển khai
- Nếu cần tỷ lệ khác, cân nhắc thêm `parameter` hoặc viết converter tổng quát hơn.