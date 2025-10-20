# Vong1Models.cs (Vong1ViewModel)

## Mục đích
- Điều khiển toàn bộ vòng 1 (trả lời trắc nghiệm 4 lựa chọn) của trò chơi: tải câu hỏi, quản lý thời gian, tính điểm, coin và trợ giúp (50:50, skip, pause).

## Nơi được sử dụng
- `Views/Vong1.xaml` và `Views/Vong1.xaml.cs` binding hầu hết thuộc tính (`PlayerText`, `RemainingSeconds`, `OptionStates`, `Can5050`, …) và gọi các lệnh (`Answer`, `FiftyFifty`, `Skip` …).
- `UserMenuWindow` tạo instance để mở màn chơi.

## Cấu trúc dữ liệu chính
- `_playerStore`, `_player`: truy cập `PlayerData` để cập nhật coins/điểm cao.
- Các pool câu hỏi: `_easyPool`, `_normalPool`, `_hardPool`, `_allQuestions` (hợp nhất tránh trùng).
- `TimerMarkers` (5,10,14,18 giây), `DispatcherTimer _timer` cập nhật 60 FPS.
- Trạng thái UI: `OptionStates[4]`, `CanNext`, `Can5050`, `CanSkip`, `OptionVisualState` enum.
- Khó khăn: `_selectedDifficulty` và phân bổ `_distEasy/_distNormal/_distHard/_distTotal`.

## Luồng khởi tạo
1. Gọi `LoadPlayerFromApp()` để lấy `PlayerProfile` và cờ admin từ `Application.Current.Properties`.
2. Lấy độ khó đã chọn (ưu tiên `Application.Properties`, sau đó `UserPrefsStore`).
3. Nạp bộ câu hỏi từ các file JSON `vong1_questions_*.json` qua `LoadQuestionsFromJson`.
4. Hợp nhất thành `_allQuestions` (tránh trùng `KeyFor`).
5. Gọi `SetDistributionFor` theo độ khó → `BuildQuestionListForDifficulty` để dựng danh sách `_questions`.
6. Khởi động timer (`DispatcherTimer` 16 ms) và `StartGame()`.

## Hàm quan trọng
- `StartGame(bool resample = false)`: reset điểm, streak, số lần dùng 50:50, optional resample câu hỏi (tránh câu đầu trùng ván trước).
- `NextQuestion()`: chuyển sang câu tiếp theo, reset trạng thái, khởi động timer.
- `Answer(int chosen)`: dừng timer, kiểm tra đáp án, tính điểm dựa trên `ComputeTimeBracketPoints(RemainingSeconds)` nhân hệ số độ khó; tăng coin sau mỗi 3 câu đúng, cập nhật điểm kỷ lục theo độ khó, set `OptionStates` để hiển thị đúng/sai, chuẩn bị cho popup.
- `FiftyFifty()`: trừ 30 coin (trừ admin), vô hiệu hoá 2 đáp án sai, giới hạn 5 lần/ván, dùng `_fiftyFiftyUses` và `OptionStates`.
- `Skip()`: đánh dấu câu đã trả lời, cho phép chuyển câu tiếp theo không tính điểm, reset khả năng 50:50.
- `PauseTimer()` / `ResumeTimer()`: tạm dừng và tiếp tục timer (View gọi khi hiển thị overlay).
- `ReplaceCurrentQuestion()`: tái chọn câu hỏi khác cùng độ khó để tránh lặp lại (dùng trong admin skip-to).
- `EndGame()`: dừng timer, cập nhật hồ sơ (`SavePlayer()`), raise `OnGameEnded` để view hiển thị popup kết thúc.
- `RaiseAll()`: thông báo các property phụ thuộc khi trạng thái thay đổi.

## Tính điểm & độ khó
- `SetDistributionFor(string difficulty)`: Easy: 20 câu (15 dễ, 5 trung bình); Normal: 25 (15 dễ, 8 trung bình, 2 khó); Hard: 30 (12-12-6).
- `DifficultyMultiplier`: Easy 1.0, Normal 1.2, Hard 1.5.
- `ComputeTimeBracketPoints(double remaining)`: (định nghĩa trong file) chia khung thời gian để tính điểm cơ bản.

## Quản lý câu hỏi
- `BuildQuestionListForDifficulty(string? avoidFirstKey)`: lấy số lượng câu theo từng khối, shuffle nội bộ, đảm bảo câu đầu khác ván trước.
- `SampleDistinct`/`TakeFromPoolsDistinct`: tránh trùng lặp dựa trên `KeyFor`.

## Sự kiện & thông báo
- `OnGameEnded`: view gọi khi hiển thị popup thắng/thua.
- `OnToast`: dùng cho thông báo nhỏ (ví dụ không đủ coin dùng 50:50).

## Lưu ý triển khai
- Tất cả thao tác với `_player` đều gọi `SavePlayer()` để cập nhật DB, do đó cần cẩn thận hiệu năng; nếu muốn tối ưu, gom các cập nhật một lần cuối ván.
- Khi thêm mức độ mới, cập nhật `SetDistributionFor`, multiplier và UI chọn độ khó.
- File khá lớn; nếu mở rộng thêm trợ giúp khác, cân nhắc tách thành service nhỏ (ví dụ ScoringService).