# PathHelpers.cs

## Mục đích
- Tìm hoặc tạo thư mục `Data` chứa database, JSON và file log bất kể ứng dụng chạy từ đâu (Visual Studio, publish, v.v.).

## Nơi được sử dụng
- `AuthStore`, `PlayerDataStore`, `SqliteMigration`, `DebugLog`, `UserPrefsStore`, `App.xaml.cs`.
- Bất kỳ dịch vụ nào cần truy cập dữ liệu bền vững.

## Thành phần chính
- `FindDataFolder()`:
  1. Duyệt lên tối đa 8 cấp thư mục để tìm sẵn thư mục `Data`.
  2. Nếu không thấy, tìm file `*.csproj` và tạo `Data` cùng cấp project.
  3. Cuối cùng fallback tạo `Data` cạnh file thực thi.

## Lưu ý triển khai
- Khi triển khai trên máy người dùng, thư mục `Data` sẽ nằm cùng thư mục exe nếu không tìm thấy project; cần đảm bảo quyền ghi.
- Nếu đổi cấu trúc dự án, điều chỉnh logic tìm kiếm cho phù hợp.