# ManageQuestions.xaml

## Mục đích
- Giao diện quản lý câu hỏi (vòng 1 và vòng 2): chọn file JSON, chỉnh sửa nội dung câu hỏi, đáp án, gợi ý trên `DataGrid`.

## Nơi được sử dụng
- `ManageQuestions.xaml.cs` gắn `ItemsSource` và xử lý logic đọc/ghi file.
- Được mở từ `AdminPanelWindow` khi admin muốn biên tập câu hỏi.

## Thành phần chính
- Top toolbar (`DockPanel.Dock="Top"`):
  - `ComboBox FileCombo`: danh sách file câu hỏi đọc từ thư mục `Data`.
  - Các nút chức năng: `BtnSave`, `BtnAdd`, `BtnCancelNew`, `BtnSelectAll`, `BtnDelete`.
- Thân: `DataGrid` đặt trong `Border` style `Card` hiển thị các cột:
  - Checkbox chọn.
  - Nội dung câu hỏi `QuestionText`.
  - 4 lựa chọn `Option1..4`.
  - `AnswerIndex` (ComboBox 0-3).
  - `AnswerText` và `Tips` (cho Vòng 2).
- Style highlight hàng có lỗi (`ToolTip` hiển thị `ErrorDetail`).

## Lưu ý triển khai
- `ItemsSource` binding tới `Rows` của window (được thiết lập trong code-behind).
- `AnswerIndexChoices` định nghĩa sẵn 0..3 cho combo đáp án.
- DataGrid `SelectionMode=Extended` cho phép chọn nhiều dòng để xóa.