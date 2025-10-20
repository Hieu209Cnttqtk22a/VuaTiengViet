# PlayerStats.cs

## Mục đích
- Lớp lightweight lưu trữ thống kê tạm thời cho người chơi trong phiên (tên, coins, streak đúng).
- Được dùng khi không cần toàn bộ thông tin chi tiết từ `PlayerData`.

## Nơi được sử dụng
- Xuất hiện chủ yếu trong các viewmodel vòng chơi cũ; phiên bản hiện tại vẫn giữ để tương thích nhưng ít được tham chiếu.
- Có thể dùng trong các phần mở rộng như hiển thị tạm thời trên overlay.

## Thành phần chính
- `ResetForNewGame(bool resetCoins = false)`: đặt lại streak và (tùy chọn) coins, chuẩn bị cho ván mới.

## Lưu ý triển khai
- Nếu cần ghép với `PlayerData`, hãy đồng bộ `PlayerName`/`Coins` trước khi hiển thị để tránh sai khác số liệu.