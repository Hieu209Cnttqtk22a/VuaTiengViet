# UserMenuViewModel.cs

## Mục đích
- Điều khiển dashboard sau đăng nhập (`UserMenuWindow.xaml`): hiển thị tên, coins, điểm cao, thứ hạng và phát sự kiện điều hướng (chơi game, leaderboard, profile, admin, …).

## Nơi được sử dụng
- `Views/UserMenuWindow.xaml`/`.cs` binding `PlayerName`, `IsAdmin`, `RankDisplay`, `SelectedDifficulty` và subscribe các sự kiện `PlayRequested`, `DifficultyRequested`, …

## Thuộc tính chính
- `User` (`AuthUser`), `Player` (`PlayerData`): nguồn dữ liệu chính.
- `PlayerName`, `HighestScore`, `Coins`, `Rank`, `HasRank`, `RankDisplay`.
- `IsAdmin`: bật/tắt các nút admin.
- `SelectedDifficulty`: lưu độ khó người chơi lựa chọn cho ván mới.

## Command & Event
- `PlayCommand` → `PlayRequested`
- `LeaderboardCommand` → `LeaderBoardRequested`
- `RecoveryAccountCommand` → `RecoveryRequested`
- `ProfileCommand` → `ProfileRequested`
- `DifficultyCommand` → `DifficultyRequested` (mở popup chọn độ khó)
- `AdminPanelCommand` → `AdminPanelRequested` (chỉ khi `IsAdmin` true)
- `LogoutCommand` → `LogoutRequested`
- `ExitCommand` → `ExitRequested`

## Logic nổi bật
- `SyncHeader()`: ưu tiên hiển thị username từ `AuthUser`, fallback `PlayerData` hoặc email.
- `SetRank(int rank)`: cập nhật thứ hạng hiển thị.
- `RefreshFrom(PlayerData newData)`: đồng bộ coins/điểm cao sau khi ván chơi kết thúc.
- `SetAdmin(bool)`: cập nhật quyền admin (kích hoạt lại command admin).

## Lưu ý triển khai
- Viewmodel không tự lưu `SelectedDifficulty`; `UserMenuWindow` chịu trách nhiệm gọi `UserPrefsStore.Save` khi người chơi chọn độ khó mới.
- Khi thêm chức năng mới (ví dụ Shop), tạo command/sự kiện tương ứng và wire trong code-behind.