# PlayerData.cs

## Mục đích
- Mô tả hồ sơ người chơi: thông tin hiển thị, điểm cao theo từng độ khó và thời điểm tạo/cập nhật.
- Giúp đồng bộ dữ liệu giữa `PlayerDataStore`, bảng SQLite `PlayerData` và bộ nhớ tạm trong `Application.Current.Properties`.

## Nơi được sử dụng
- `Services/PlayerDataStore` nạp/ghi `PlayerData` từ cơ sở dữ liệu.
- `ViewModels/UserMenuViewModel`, `ProfileViewModel`, `Vong1ViewModel`, `Vong2ViewModel` giữ tham chiếu để lấy coin/điểm cao.
- `Views/LoginWindow.xaml.cs` lưu `PlayerData` vào `Application.Current.Properties["PlayerProfile"]` sau khi đăng nhập.

## Thành phần chính
- Thuộc tính `Coins`, `HighestScore`, `HighestScoreEasy/Normal/Hard`: phục vụ bảng xếp hạng và tính thưởng.
- `CreatedUtc`/`UpdatedUtc`: được `PlayerDataStore.Upsert` cập nhật để theo dõi thay đổi.
- `[JsonIgnore] UserName`: alias cho `Username` giống `AuthUser` nhằm tương thích dữ liệu cũ.

## Lưu ý triển khai
- Khi cập nhật điểm cho từng độ khó trong `Vong1ViewModel`, nhớ cập nhật cả `UpdatedUtc` trước khi ghi đè.
- Nếu bổ sung chỉ số mới (ví dụ số trận thắng), cần đồng bộ schema trong `SqliteMigration.EnsureDatabase`.