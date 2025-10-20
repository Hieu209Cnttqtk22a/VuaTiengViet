# Giải thích thuật toán (dễ hiểu) — VuaTiengViet

Tài liệu này trình bày các thuật toán chính được sử dụng trong project theo cách ngắn gọn, dễ hiểu, kèm ví dụ và lưu ý thực tế.

Ngày: 2025-10-05

---

## Tổng quan ngắn
Mục tiêu: mô tả ý tưởng chính, khi nào dùng, cách hoạt động bằng lời thường, và lưu ý/cải tiến có thể thực hiện.

---

## 1) Chọn & phân phối câu hỏi (Vòng 1)
- Ý tưởng chính: từ 3 "hồ" câu (dễ / trung bình / khó) ta cần lấy một bộ câu cho 1 ván theo tỉ lệ cố định, và đảm bảo không chọn trùng.
- Khi dùng: lúc bắt đầu ván Vòng 1 để tạo danh sách câu chơi.
- Cách hoạt động (thông thường): gộp các câu lại, rồi theo tỉ lệ (ví dụ 15 dễ, 5 trung bình, 0 khó) chọn ngẫu nhiên từng khối. Khi chọn, loại bỏ câu đã chọn để không lặp.
- Ví dụ: bạn có 3 túi kẹo (A, B, C). Muốn lấy tổng 20 viên: lấy 15 từ A, 5 từ B. Mỗi lần lấy thì bỏ viên đã lấy khỏi túi.
- Lưu ý: nếu kho lớn, đọc toàn bộ file JSON vào bộ nhớ có thể tốn. Có thể dùng streaming hoặc indexing để lấy mẫu mà không nạp hết.

---

## 2) Xáo trộn (Shuffle)
- Ý tưởng chính: đảo thứ tự phần tử để tạo ngẫu nhiên thực sự.
- Khi dùng: trộn danh sách câu, trộn đáp án...
- Cách hoạt động (đơn giản): dùng Fisher–Yates: duyệt dãy, với mỗi vị trí i chọn một vị trí j ngẫu nhiên trong phần còn lại và đổi chỗ.
- Pseudocode ngắn:
  - for i from 0 to n-1:
  -    j = random(i..n-1)
  -    swap(a[i], a[j])
- Lưu ý: tránh dùng OrderBy(x => rng.Next()) vì chậm hơn và không tối ưu.

---

## 3) Timer & vòng lặp game (~60 FPS)
- Ý tưởng chính: cập nhật thời gian đếm ngược và hiệu ứng mượt, nhưng không làm lag giao diện.
- Cách hoạt động: đặt bộ đếm chạy mỗi ~16ms (60 lần/giây). Mỗi lần chạy tính delta-time (thời gian thực giữa hai lần) và giảm thời gian còn lại tương ứng.
- Lưu ý: luôn dùng delta-time để tránh sai số khi tick bị chậm; giữ xử lý trong tick thật nhẹ.

---

## 4) 50:50 (loại 2 đáp án sai)
- Ý tưởng chính: khi người chơi dùng quyền 50:50, loại bỏ 2 đáp án sai trong 4 đáp án.
- Cách làm: liệt kê chỉ số đáp án sai, trộn, chọn 2 chỉ số đầu để disable.
- Độ phức tạp: O(1) vì optionsCount thường = 4.

---

## 5) AI assist (Vòng 2)
- Ý tưởng chính: giúp người chơi bằng cách tự động điền 1 ký tự đúng vào vị trí kế tiếp, đổi lại người chơi mất coins.
- Cách hoạt động: lấy ký tự cần cho ô tiếp theo, tìm ký tự tương ứng trong pool mà chưa dùng, đánh dấu là dùng và đặt vào ô trả lời.
- Lưu ý: hiện dùng chiến lược greedy (chọn ký tự phù hợp đầu tiên). Để nâng cao có thể dùng thống kê n-gram hoặc beam search.

---

## 6) Bảng xếp hạng (Leaderboard)
- Ý tưởng chính: sắp xếp người chơi theo điểm cao nhất.
- Khi dùng: hiển thị top player, tính rank.
- Cách hoạt động: lấy player data, loại trừ admin, sắp xếp giảm dần theo điểm.
- Lưu ý: với số người lớn nên dùng DB ORDER BY + LIMIT/OFFSET thay vì load toàn bộ vào memory.

---

## 7) Lưu & di cư dữ liệu (JSON -> SQLite)
- Ý tưởng chính: chuyển dữ liệu từ file JSON (legacy) sang SQLite để truy vấn/ghi nhanh hơn.
- Cách làm: đọc JSON (toàn bộ hoặc streaming), chèn từng bản ghi vào DB trong 1 transaction để nhanh và an toàn.
- Lưu ý: nếu JSON quá lớn, sử dụng streaming reader (System.Text.Json Utf8JsonReader) thay vì nạp toàn bộ.

---

## 8) OTP generation & gửi email
- Ý tưởng chính: tạo mã 6 chữ số ngẫu nhiên, gửi email để xác minh.
- Cách làm: dùng RandomNumberGenerator.GetInt32(0..1_000_000) -> format 6 chữ số; lưu tạm trong VM với TTL (ví dụ 5 phút); gửi bằng SMTP.
- Lưu ý: để mạnh mẽ hơn, lưu OTP (đã hash) vào DB với TTL và giới hạn số lần thử.

---

## 9) Lưu mật khẩu (bảo mật)
- Hiện tại: mật khẩu lưu plain-text (không an toàn).
- Cách khắc phục đơn giản: dùng hashing (bcrypt hoặc Argon2).
- Migrate-on-login (chiến lược an toàn): khi người dùng đăng nhập, nếu bản ghi chỉ có plain password và khớp, ta băm password rồi lưu PasswordHash và xoá/plain không dùng nữa.
- Pseudocode migrate-on-login:
  - if user.PasswordHash != null: verify bằng hash
  - else if user.Password == inputPw: user.PasswordHash = hash(inputPw); user.Password = null; Save(user); login thành công

---

## 10) Import/Export CSV (Admin)
- Ý tưởng: admin có thể import câu hỏi bằng CSV.
- Cách làm: dùng CsvHelper đọc hàng‑hàng, validate mỗi hàng, hiển thị preview lỗi, commit in batch vào JSON/DB.
- Lưu ý: xử lý streaming, không nạp toàn bộ file lớn vào memory.

---

## 11) Caching & debounce (tối ưu UX)
- Ý tưởng: gom nhiều small writes thành 1 lần, cache ảnh/câu hỏi để giảm I/O và tăng mượt.
- Ví dụ: ghi coins sau mỗi 5–10s hoặc khi ván kết thúc thay vì sau mỗi câu.

---

## 12) Concurrency & thread-safety
- Quy tắc: mọi thao tác UI chạy trên UI thread; I/O nặng chạy background.
- Ứng dụng hiện đã dùng Task.Run cho 1 số I/O; SaveAll dùng transaction DB (tốt). Cần tránh gọi store đồng thời từ nhiều thread.

---

## Tóm tắt nhanh
- Chọn câu: lấy mẫu không lặp từ các pool theo tỉ lệ.
- Shuffle: Fisher‑Yates (khuyến nghị).
- Timer: cập nhật theo delta-time.
- 50:50: chọn 2 đáp án sai ngẫu nhiên.
- AI: điền ký tự đúng còn lại theo cách greedy.
- Leaderboard: sort hoặc DB ORDER BY cho pagination.
- OTP: RNG bảo mật + TTL 5 phút.
- Password: migrate sang hash (ưu tiên thực hiện).

## Đóng/Mở UI — Thuật toán chi tiết

Phần này mô tả thuật toán chi tiết (flow, state, và best practices) cho việc mở/đóng các cửa sổ (Windows) trong ứng dụng WPF: Login, UserMenu, Vong1, Vong2, RecoveryPassword, Admin windows, v.v.

Mục tiêu: đảm bảo chuyển hướng nhất quán, tránh mở nhiều cửa sổ trùng lặp, truyền trạng thái người dùng an toàn, và xử lý đóng/đăng xuất đúng cách.

### Nguyên tắc chung
- Mọi thao tác UI phải chạy trên UI thread (Dispatcher). Nếu cần I/O/compute nặng làm trên background thread rồi chuyển kết quả về UI thread.
- Sử dụng `Owner` cho các cửa sổ con để quản lý lifecycle (ví dụ: `UserMenuWindow.Owner = LoginWindow`).
- Quyết định modal (ShowDialog) hay non-modal (Show):
  - Dùng `ShowDialog()` khi muốn chặn tương tác cửa sổ owner (ví dụ modal dialog xác nhận).
  - Dùng `Show()` cho main navigation (UserMenu, Vong1, Vong2) và quản lý bằng code-behind.
- Truyền dữ liệu qua `Application.Current.Properties` hoặc qua events/callbacks khi tạo window mới.
- Tránh giữ tham chiếu tĩnh lớn tới cửa sổ (giúp GC dọn cleanup sau Close()).

### Flow: Đăng nhập (Login) → Menu (UserMenu) → Vòng chơi

Mục tiêu: sau khi login thành công, ẩn `LoginWindow`, mở `UserMenuWindow` và truyền `AuthUser` + `PlayerData`.
### Flow: Đăng nhập → Menu → Chơi (ngắn gọn)

Mục tiêu: sau khi đăng nhập thành công, ẩn cửa sổ Login, mở User Menu và truyền thông tin người chơi.

Các bước đơn giản:
1) LoginViewModel báo thành công (ví dụ: event LoginSucceeded(user, playerData)).
2) LoginWindow nhận event:
   - Lưu tạm playerData (hoặc truyền vào constructor của UserMenu).
   - Tạo UserMenuWindow, gán Owner = LoginWindow.
   - Gọi loginWindow.Hide(); menu.Show();
3) Khi menu đóng: nếu người dùng logout → show lại LoginWindow; nếu không (ví dụ tắt app) → đóng ứng dụng.

Pseudocode ngắn:
```
on LoginSucceeded(user, pdata):
  menu = new UserMenuWindow(user, pdata)
  menu.Owner = loginWindow
  loginWindow.Hide()
  menu.Show()

on menu.Closed:
  if menu.WasLogout: loginWindow.Show() else Application.Current.Shutdown()
```

### Mở Vòng chơi từ Menu (ngắn gọn)

Pattern thường dùng:
- Menu ẩn (menu.Hide()), mở Vong1.Show() hoặc Vong2.Show().
- Khi vòng chơi đóng, nếu cần quay lại menu gọi menu.Show().

Pseudocode:
```
menu.Hide(); v1.Show();
on v1.Closed: menu.Show()
```

### Recovery (quên mật khẩu) — cách đơn giản

- Nếu Recovery đang mở: Activate() để đưa lên trước.
- Nếu chưa: mở Recovery (modal hoặc non-modal). Khi đóng, trả lại LoginWindow.Show().

Pseudocode:
```
if recoveryWindow exists: recoveryWindow.Activate()
else: login.Hide(); recovery.Show(); on recovery.Closed: login.Show()
```

### Nguyên tắc nhanh (Checklist)
- Luôn chạy UI hành động trên UI thread.
- Dùng Owner để nhóm cửa sổ liên quan.
- Dùng ShowDialog cho dialog cần chặn; Show cho navigation.
- Truyền dữ liệu bằng constructor hoặc event, tránh biến global khi có thể.
- Trước khi tạo window mới, kiểm tra xem đã có instance chưa để tránh duplicate.
- Khi đóng, unsubscribe event handlers và Dispose resource (timers, media).

### Helper nhỏ: OpenOrActivate<T>()

Ý tưởng: một hàm giúp mở hoặc kích hoạt window nếu đã có. Dễ dùng:

Pseudocode:
```
T OpenOrActivate<T>(Func<T> create) where T : Window {
  existing = Application.Current.Windows.OfType<T>().FirstOrDefault()
  if existing != null: existing.Activate(); return existing
  w = create()
  w.Show()
  return w
}
```

