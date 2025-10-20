# Question.cs

## Mục đích
- Đại diện một câu hỏi trắc nghiệm dùng ở cả Vòng 1 (4 lựa chọn) và Vòng 2 (ô gợi ý/tips kèm đáp án chính xác).
- Được deserialize từ các file JSON `Data/vong*_question_*.json` và lưu trong các viewmodel vòng chơi.

## Nơi được sử dụng
- `ViewModels/Vong1ViewModel` chuẩn hóa danh sách câu hỏi và tính điểm.
- `ViewModels/Vong2ViewModel` đọc `Tips`, `Answer` để xây dựng trò ghép chữ.
- `SqliteMigration` cũng dùng để hợp nhất dữ liệu khi di trú.

## Thành phần chính
- `string? Q`: nội dung câu hỏi.
- `string[]? Options`: 4 đáp án (chỉ dùng ở Vòng 1).
- `int AnswerIndex`: chỉ số đáp án đúng; đánh dấu `[JsonIgnore(Condition = WhenWritingDefault)]` để không ghi ra JSON khi giá trị mặc định.
- `string? Tips`, `string? Answer`: dữ liệu phụ trợ cho Vòng 2.

## Lưu ý triển khai
- Khi thêm câu hỏi mới, đảm bảo `Options` luôn có đúng 4 phần tử và `AnswerIndex` hợp lệ 0..3.
- Với Vòng 2, cần cung cấp `Tips` (chuỗi ký tự/ô chữ) và `Answer` (đáp án không dấu phân cách) để viewmodel hoạt động chuẩn.