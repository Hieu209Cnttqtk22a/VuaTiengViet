# ManageQuestions.xaml.cs

## Mục đích
- Code-behind cho màn quản lý câu hỏi: tải danh sách file JSON, hiển thị/biên tập câu hỏi, xác thực và lưu lại.

## Nơi được sử dụng
- Khởi tạo từ `AdminPanelWindow` khi admin chọn "Quản lý câu hỏi".

## Thành phần chính
- `ObservableCollection<QuestionAdminRow> Rows`: nguồn dữ liệu cho DataGrid hiển thị và chỉnh sửa câu hỏi.
- `_questionFiles`: danh sách `QuestionFileEntry` tương ứng các file JSON (`vong1_questions_*.json`, `vong2_question_*.json`, `questions_*.json`).
- `_newRows`: `HashSet<QuestionAdminRow>` dùng đánh dấu các dòng mới thêm (chưa lưu) để tiện huỷ.
- `JsonSerializerOptions _serializerOptions`: cấu hình serialize JSON (CamelCase, indent) dùng cho ghi file.

## Luồng hoạt động
1. **Constructor**: khởi tạo `Rows`, `_newRows`, thiết lập `DataContext`, đăng ký event `Loaded`, handler cho ComboBox và Button, gọi `RefreshActionStates()` để cấu hình trạng thái nút.
2. **`PopulateFileCombo()`**: tìm tất cả file khớp pattern trong thư mục `Data`, tạo `QuestionFileEntry` (hiển thị tên thân thiện), bind vào `cmbQuestionFiles`.
3. **`ManageQuestions_Loaded`**: kiểm tra thư mục `Data`, hiển thị cảnh báo nếu thiếu; nếu có dữ liệu thì chọn file đầu tiên và tải nội dung.
4. **`LoadQuestionsFromSelectedFile()`**: đọc JSON của file đang chọn, deserialize thành `Question` domain model, chuyển sang `QuestionAdminRow`, cập nhật `Rows`, sort theo `Id` và reset `_newRows`.
5. **`BtnAdd_Click`**: tạo `QuestionAdminRow` trống (Id mặc định 0) và chèn đầu danh sách, đánh dấu trong `_newRows`, đặt DataGrid vào chế độ edit để người dùng nhập nhanh.
6. **`BtnCancelNew_Click`**: gỡ những phần tử nằm trong `_newRows` khỏi `Rows`, sau đó làm sạch `_newRows`.
7. **`BtnSelectAll_Click`**: khi nhấn giữ Shift để bật chế độ “chọn tất cả” hoặc “bỏ chọn tất cả”, lặp qua `Rows` và cập nhật `IsSelected`.
8. **`BtnDelete_Click`**: kiểm tra số lượng dòng đang chọn, hỏi xác nhận bằng `MessageBox`; nếu đồng ý thì xóa và làm mới trạng thái hành động.
9. **`BtnSave_Click`**: xác định file được chọn, fence try/catch; validate từng dòng (`QuestionAdminRow.Validate`), gom lỗi hiển thị trong MessageBox. Khi hợp lệ, chuyển từng dòng về `Question`, serialize với `_serializerOptions`, ghi file, làm mới `_newRows` và thông báo thành công.
10. **`RefreshActionStates()`**: enable/disable các nút thao tác dựa vào trạng thái `Rows`, `_newRows`, `cmbQuestionFiles`.

## Lớp phụ trợ
- `QuestionAdminRow`: DTO binding, có thuộc tính `IsSelected`, `HasError`, `ErrorDetail`; phương thức `Validate(bool isVong2)` và `ToQuestion(bool isVong2)`.
- `QuestionFileEntry`: (trong file) chứa đường dẫn và tên hiển thị.

## API chi tiết
- `IsVong2File(string path)`: helper xác định file thuộc vòng 2 thông qua mẫu tên file.
- `BuildExportPayload(bool isVong2)`: dựa trên `Rows` (đã sort) tạo `List<Question>` để serialize.
- `ShowError(string message, string? caption = null)`: wrapper hiển thị MessageBox.Warning.
- `ShowInfo(string message)`: wrapper hiển thị MessageBox.Info.

### `QuestionAdminRow`
- Thuộc tính: `Id`, `QuestionText`, `Option1..4`, `CorrectOption`, `AnswerText`, `Tips`, `Difficulty`, `IsSelected`, `HasError`, `ErrorDetail`.
- `Validate(bool isVong2)`:
	- Kiểm tra bắt buộc: câu hỏi, độ khó (easy/normal/hard), với vòng 1 yêu cầu 4 phương án và `CorrectOption` 1..4.
	- Với vòng 2: `AnswerText` và `Tips` không được rỗng; `CorrectOption` chuyển sang chỉ số tip.
	- Ghi chú lỗi vào `HasError`, `ErrorDetail` để UI highlight.
- `ToQuestion(bool isVong2)`: map lại sang `Question` domain model, trim whitespace, đưa Option và Answer phù hợp theo vòng.

## Lưu ý triển khai
- Validation phân biệt Vòng 1 và Vòng 2 (Vòng 2 yêu cầu `AnswerText`, `Tips`, không bắt buộc 4 lựa chọn).
- Các thao tác file nằm trong `try/catch` và thông báo bằng `MessageBox` để người dùng biết.
- Khi thêm định dạng file mới, cập nhật mảng `patterns` trong `PopulateFileCombo()`.
- `BuildExportPayload` đảm bảo Id tăng dần; có thể thêm logic auto-increment khi lưu nếu cần chuẩn hoá.

## Lưu ý triển khai
- Validation phân biệt Vòng 1 và Vòng 2 (Vòng 2 yêu cầu `AnswerText`, `Tips`, không bắt buộc 4 lựa chọn).
- Các thao tác file nằm trong `try/catch` và thông báo bằng `MessageBox` để người dùng biết.
- Khi thêm định dạng file mới, cập nhật mảng `patterns` trong `PopulateFileCombo()`.