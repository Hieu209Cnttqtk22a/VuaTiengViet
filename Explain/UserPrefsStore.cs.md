# UserPrefsStore.cs

## Mục đích
- Lưu và khôi phục các tùy chọn người dùng nhẹ (email đăng nhập gần nhất, trạng thái "Remember me", độ khó đã chọn) dưới dạng JSON trong `playerprefs.json`.

## Nơi được sử dụng
- `LoginViewModel` đọc/ghi để tự động điền email và lưu lựa chọn "Remember me".
- `UserMenuViewModel`, `Vong1ViewModel`, `Vong2ViewModel`, `App.xaml.cs` đọc `SelectedDifficulty` để đồng bộ độ khó giữa các vòng chơi.

## Thành phần chính
- `class UserPrefs`: DTO chứa `LastEmail`, `RememberLogin`, `SelectedDifficulty`.
- `Load()`: đọc file JSON (nếu tồn tại), deserialize với `PropertyNameCaseInsensitive`, trả về đối tượng mới khi lỗi.
- `Save(UserPrefs prefs)`: serialize với `WriteIndented = true`, đảm bảo thư mục tồn tại trước khi ghi.

## Lưu ý triển khai
- Hàm `Save`/`Load` đều bắt mọi ngoại lệ để không ảnh hưởng trải nghiệm; nếu cần debug, có thể thêm log qua `DebugLog`.
- Độ khó mặc định là `"Dễ"`; khi thêm chế độ mới, cập nhật cả các viewmodel dùng giá trị này.