# AssemblyInfo.cs

## Mục đích
- Khai báo metadata cho assembly WPF (tên, mô tả, bản quyền, phiên bản) và cấu hình tra cứu resource cho hệ thống theme của WPF.
- Đặt `ComVisible(false)` để tránh vô tình phơi bày các type nội bộ cho COM.

## Nơi được sử dụng
- Được biên dịch vào assembly `VuaTiengViet`. Thông tin hiển thị trong property của file `.exe` và ảnh hưởng tới cách `Application` tìm resource dictionary.
- Thuộc tính `ThemeInfo` được WPF đọc khi tìm resource theo theme hoặc generic.

## Thành phần chính
- `[assembly: AssemblyTitle]`, `[AssemblyProduct]`, …: mô tả trò chơi “Vua Tiếng Việt” là ứng dụng giáo dục.
- `[assembly: ComVisible(false)]`: bảo đảm các lớp không bị COM load tự động.
- `[assembly: AssemblyVersion]` & `[assembly: AssemblyFileVersion]`: đặt phiên bản 1.0.0.0 cho build hiện tại.
- `[assembly: ThemeInfo]`: hướng dẫn WPF rằng resource dictionary theo theme không có tệp riêng (`None`), toàn bộ nằm trong assembly (`SourceAssembly`).

## Lưu ý triển khai
- Khi nâng cấp phiên bản phát hành, hãy cập nhật đồng thời `AssemblyVersion` và `AssemblyFileVersion` để tránh nhầm lẫn.
- Nếu sau này tách resource theo theme, cần cập nhật lại `ThemeInfo` cho đúng vị trí file tài nguyên.