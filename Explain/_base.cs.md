# _base.cs

## Mục đích
- Cung cấp lớp cơ sở `ViewModelBase` implement `INotifyPropertyChanged` và `RelayCommand` hỗ trợ command pattern cho toàn bộ viewmodel.

## Nơi được sử dụng
- Tất cả viewmodel còn lại (`LoginViewModel`, `UserMenuViewModel`, `Vong1ViewModel`, …) kế thừa `ViewModelBase` hoặc dùng `RelayCommand`.
- XAML binding `Command` trong các view (Button, etc.) trỏ tới `RelayCommand` instances.

## Thành phần chính
- `ViewModelBase`:
  - `Set<T>(ref T field, T value, [CallerMemberName])`: cập nhật field và raise `PropertyChanged` khi giá trị thay đổi.
  - `Raise([CallerMemberName])`: raise thủ công.
- `RelayCommand`:
  - Lưu delegate thực thi và điều kiện `CanExecute`.
  - Đăng ký `CommandManager.RequerySuggested` để WPF tự cập nhật trạng thái enable/disable.
  - `RaiseCanExecuteChanged()` gọi `CommandManager.InvalidateRequerySuggested()`.

## Lưu ý triển khai
- `RelayCommand` nhận `object?` nên cần cast trong handler (ví dụ `RelayCommand(p => AddCharacter((CharSlot)p!))`).
- Nếu cần command async, có thể mở rộng thành `AsyncRelayCommand` hoặc dùng `Task.Run` trong handler như `LoginViewModel` đang làm.