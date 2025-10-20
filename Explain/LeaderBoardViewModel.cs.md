# LeaderBoardViewModel.cs

## Mục đích
- Chuẩn bị dữ liệu hiển thị bảng xếp hạng: nạp danh sách `PlayerData`, lọc theo độ khó và chuyển thành `ObservableCollection` cho XAML.

## Nơi được sử dụng
- `Views/LeaderBoard.xaml` binding vào `LeaderBoardItems`, `SelectedDifficulty`, `PlayerCount`, `MaxScore`.

## Thành phần chính
- `LeaderBoardPlayerDisplay`: DTO đã xử lý sẵn (username, email, điểm hiển thị theo độ khó).
- `_allPlayers`: danh sách nguồn từ `PlayerDataStore` (fallback JSON nếu DB rỗng).
- `SelectedDifficulty`: giá trị "Tất cả"/"Dễ"/"Trung Bình"/"Khó"; thay đổi sẽ gọi `RefreshLeaderBoard()`.
- `LeaderBoardItems`: `ObservableCollection` để UI tự cập nhật.

## Luồng xử lý
- `LoadPlayerData()`:
  - Dùng `PlayerDataStore.LoadAll()` lấy dữ liệu.
  - Fallback đọc `Data/playerdata.json` khi database trống.
  - Loại bỏ tài khoản admin bằng cách nạp danh sách từ `AuthStore` và lọc.
- `RefreshLeaderBoard()`:
  - Tính điểm hiển thị theo độ khó (`GetScoreForDifficulty`).
  - Sắp xếp giảm dần theo điểm, sau đó theo tên.
  - Nạp vào `LeaderBoardItems`.

## Lưu ý triển khai
- Mỗi lần thay đổi dữ liệu gốc nên gọi lại `RefreshLeaderBoard()` hoặc tạo ViewModel mới.
- Nếu số lượng người chơi lớn, cân nhắc tối ưu (paging hoặc query trực tiếp bằng SQL ORDER BY LIMIT).