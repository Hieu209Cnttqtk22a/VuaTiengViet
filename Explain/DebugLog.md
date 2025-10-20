# `DebugLog.cs`

## Mục đích tổng quát
- Cung cấp tiện ích ghi log cơ bản dạng tĩnh cho toàn bộ ứng dụng WPF.
- Đảm bảo nhiều luồng có thể ghi log đồng thời mà không gây xung đột ghi file.
- Đặt file log tại thư mục dữ liệu của ứng dụng (ưu tiên) hoặc thư mục chạy hiện tại khi cần.

## Thành phần chính

### Trường tĩnh `_sync`
- Kiểu `object`, được dùng làm khóa cho khối `lock`.
- Đảm bảo rằng chỉ một luồng được phép ghi vào file log tại một thời điểm, tránh tình trạng ghi chồng chéo gây hỏng dữ liệu.

### Thuộc tính chỉ đọc `LogPath`
- Tìm đường dẫn thư mục dữ liệu thông qua `PathHelpers.FindDataFolder()`.
- Nếu tìm thấy, đảm bảo thư mục tồn tại bằng `Directory.CreateDirectory(data)` rồi ghép với tên file `app.log`.
- Nếu xảy ra lỗi (ví dụ không truy cập được thư mục dữ liệu), sử dụng `AppContext.BaseDirectory` làm thư mục dự phòng, tiếp tục ghi vào `app.log`.
- Cả hai nhánh đều không ném ngoại lệ ra ngoài; việc xử lý nằm trong `try/catch` nội bộ.

### Phương thức `Info(string msg)`
- Ghi một dòng log cấp độ thông tin (INFO).
- Định dạng: `[<ISO 8601 timestamp>] INFO: <msg>` và xuống dòng bằng `\r\n`.
- Bao bọc trong `try/catch` rỗng để đảm bảo lỗi ghi log không ảnh hưởng tới luồng chính.
- Sử dụng `lock (_sync)` để đảm bảo an toàn luồng, và `File.AppendAllText` để thêm log vào file hiện hữu.

### Phương thức `Error(string msg, Exception? ex = null)`
- Ghi log cấp độ lỗi (ERROR) với thông điệp và thông tin ngoại lệ nếu có.
- Định dạng: `[<ISO 8601 timestamp>] ERROR: <msg> <ex>`—khi `ex` null, chuỗi "<ex>" trở thành `""`.
- Tương tự `Info`, sử dụng `lock` và bao bọc trong `try/catch` rỗng để bảo vệ luồng nghiệp vụ khỏi lỗi ghi log.

## Phụ thuộc & tương tác
- **`PathHelpers.FindDataFolder()`** (`Services/PathHelpers.cs`): xác định thư mục dữ liệu dùng chung cho các dịch vụ, giúp log nằm cùng nơi với database (`player.db`) và các file cấu hình.
- **`AppContext.BaseDirectory`**: fallback để đảm bảo luôn có nơi ghi log ngay cả khi không truy cập được thư mục dữ liệu.

## Nơi sử dụng trong dự án
Các lớp sau đây gọi `DebugLog` để ghi lại hoạt động hoặc lỗi. Mỗi đường dẫn được gói trong dấu backtick để tiện tra cứu:

- `Views/Vong1.xaml.cs`: log vòng đời khởi tạo cửa sổ Vòng 1, chuyển tiếp sang Vòng 2, xử lý lỗi trong các thao tác gameplay.
- `Views/Vong2.xaml.cs`: ghi lại quá trình quay về menu và các lỗi khi thao tác trong Vòng 2.
- `Views/UserMenuWindow.xaml.cs`: log hầu hết sự kiện trong menu người dùng (khởi tạo, lựa chọn chức năng, tải dữ liệu người chơi, mở vòng chơi, v.v.).
- `Views/LoginWindow.xaml.cs`: ghi log khi đăng nhập thành công/thất bại và khi chuyển hướng sang menu.
- `Views/LeaderBoard.xaml.cs`: log lỗi khi khởi tạo bảng xếp hạng.
- `ViewModels/LoginViewModel.cs`: ghi nhận quá trình đăng ký người dùng, các trường hợp chặn hoặc lỗi.

*(Không tìm thấy chỗ sử dụng khác ngoài các file trên tại thời điểm quét mã nguồn.)*

## Ghi chú & các trường hợp cần lưu ý
- Do khối `catch` để trống, lỗi ghi file sẽ bị bỏ qua; log có thể mất nhưng ứng dụng vẫn chạy. Với môi trường sản xuất nên cân nhắc ít nhất ghi log vào `Debug.WriteLine` hoặc hiển thị khi chạy debug.
- Hàm `Error` in kèm `ex.ToString()` theo mặc định của interpolation C#, cung cấp stack trace chi tiết khi có ngoại lệ.
- Khi `AppContext.BaseDirectory` trả về `null`, toán tử `?? "."` đảm bảo vẫn có đường dẫn hợp lệ (`"."`).
- Hai hàm log đều là API tĩnh, nên có thể sử dụng ở mọi nơi mà không cần khởi tạo đối tượng; phù hợp với mẫu "service tiện ích" trong ứng dụng nhỏ.
