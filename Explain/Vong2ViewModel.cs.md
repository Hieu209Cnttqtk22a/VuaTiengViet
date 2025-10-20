# Vong2ViewModel.cs

## Mục đích
- Điều khiển vòng 2 kiểu sắp chữ: quản lý câu hỏi, timer, điểm, coin, cơ chế AI trợ giúp, skip và undo.

## Nơi được sử dụng
- `Views/Vong2.xaml`/`.cs` binding vào `Characters`, `AnswerSlots`, `ScoreText`, `TimerText`, `CanSkip`, `AiTooltip` và gọi các command (`AddCharacter`, `ConfirmCommand`, …).
- `Vong1.xaml.cs` mở `Vong2` sau khi người chơi vượt vòng 1.

## Dữ liệu & trạng thái
- `_playerStore`, `_player`: đồng bộ hồ sơ người chơi (coins, điểm cao).
- `_questions`: danh sách câu hỏi tải từ `Data/vong2_question_*.json` theo độ khó (loader trong file).
- `ObservableCollection<CharSlot>` (`Characters`): các ký tự xáo trộn từ `Tips`.
- `ObservableCollection<AnswerSlot>` (`AnswerSlots`): slot đáp án cần đặt đúng thứ tự.
- `DispatcherTimer _timer`: cập nhật `RemainingSeconds`, `TimerMarkers` là `[5,10,16,22]`.
- Cờ `CanSkip`, `Answered`, `_correctStreak`, `_aiUses`, `MaxAiUsesPerRound = 5`.

## Command
- `AddCharacterCommand`: đưa `CharSlot` chưa chọn vào `CurrentAnswerChars` và đánh dấu `IsTaken`.
- `RemoveCharacterCommand` / `RemoveLastCharacterCommand`: trả ký tự về danh sách ban đầu.
- `ConfirmCommand`: kiểm tra đáp án → gọi `ConfirmAnswer()` và xử lý kết quả.
- `UndoCommand`: gọi `UndoLast()` (trả ký tự cuối về danh sách).
- `SkipCommand`: bỏ qua câu hiện tại, reset ô chữ (admin/cost?).

## Thuật toán chính
- `StartGame()`: reset điểm, streak, số lần dùng AI, gọi `NextQuestion()`.
- `SetCarryScore(int baseScore)`: nhận điểm từ vòng 1 (khi nối tiếp).
- `NextQuestion()`: tăng `QuestionIndex`, load câu, reset timer và state; khi hết câu → `EndGame()`.
- `LoadQuestion()`: chọn câu theo `QuestionIndex`, tạo danh sách `CharSlot` từ `Tips`, dựng `AnswerSlots` theo độ dài `Answer`.
- `ConfirmAnswer()`: kiểm tra chuỗi người chơi dựng có khớp `Answer`; tính điểm dựa trên thời gian, streak (cộng coin sau streak), cập nhật high score; trả bool.
- `Skip()`: clear answer, đánh dấu `Answered = true`, ngăn AI và skip tiếp.
- `SkipToQuestion(int targetIndex)`: dành cho admin, nhảy tới câu bất kỳ.
- `UseAI()`: trợ giúp AI (tối đa 5 lần):
  - Trừ 30 coin (trừ admin).
  - Tự động điền ký tự đúng tiếp theo nếu tìm thấy.
  - Nếu đã điền >60% ký tự, tự động skip (không tính điểm).
  - Trả `AiUseResult` cho view xử lý popup.
- Timer: `TickTimer()` (trong file) giảm `RemainingSeconds`, hết giờ → tự động xử lý sai.
- `PauseTimer()`/`ResumeTimer()`: hỗ trợ overlay tạm dừng trong view.

## Sự kiện
- `OnGameEnded`: view hiển thị popup tổng kết, quay lại menu.
- `OnToast`: thông báo nhỏ (ví dụ không đủ coin, AI không thể gợi ý).

## Lưu ý triển khai
- `Characters` và `AnswerSlots` là `ObservableCollection` nên mọi thay đổi hiển thị ngay; cần thao tác trên UI thread.
- Khi thay đổi cấu trúc câu hỏi (ví dụ chia theo chủ đề), cập nhật hàm load trong file để đọc đúng JSON.
- `UseAI` có nhiều nhánh; đảm bảo view xử lý đầy đủ giá trị enum để tránh popup sai ý.