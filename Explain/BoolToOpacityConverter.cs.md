# BoolToOpacityConverter.cs

## Mục đích
- Chuyển đổi bool sang opacity (`1.0` cho true, `0.5` cho false) dùng để làm mờ control khi bị vô hiệu hoá bằng binding.

## Nơi được sử dụng
- `Views/LoginWindow.xaml` (phần đăng ký) để giảm độ mờ của input khi người dùng chưa xác minh email.

## Thành phần chính
- `Convert`: trả `1.0` nếu `boolValue == true`, ngược lại `0.5`.
- `ConvertBack`: chưa hỗ trợ (ném `NotImplementedException`).

## Lưu ý triển khai
- Nếu cần opacity khác, truyền thêm `Parameter` hoặc mở rộng converter.