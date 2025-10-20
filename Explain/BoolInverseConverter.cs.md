# BoolInverseConverter.cs

## Mục đích
- Converter đơn giản đảo giá trị bool qua binding hai chiều; trả `Binding.DoNothing` nếu không convert được.

## Nơi được sử dụng
- `Views/LoginWindow.xaml` để khoá/mở các trường dựa trên trạng thái xác minh email.
- Các view khác có thể lấy từ resource chung trong `App.xaml`.

## Thành phần chính
- `Convert` & `ConvertBack`: nếu `value` là bool thì `!value`, ngược lại trả `Binding.DoNothing` để giữ nguyên.

## Lưu ý triển khai
- Vì converter trả `Binding.DoNothing`, binding không báo lỗi, thích hợp khi giá trị đầu vào không xác định.