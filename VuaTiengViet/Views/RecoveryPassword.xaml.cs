using System.Text.Json;
using System.Text.Json.Nodes;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using VuaTiengViet.Services;
// using VuaTiengViet.DomainModels;   // Không cần trong file này

namespace VuaTiengViet.Views
{
    public partial class RecoveryPassword : Window
    {
        public RecoveryPassword()
        {
            InitializeComponent();
        }

        // =====================  SMTP CONFIG  =====================
        private static readonly SmtpConfig SmtpCfg = new SmtpConfig
        {
            Host = "smtp.gmail.com",
            Port = 587,
            UseSsl = true,
            Username = "svmc1122@gmail.com",     // <-- ĐỔI
            Password = "vrchbhohngzemahw",       // <-- ĐỔI (App Password)
            FromEmail = "svmc1122@gmail.com",    // <-- ĐỔI
            FromDisplay = "Support"
        };

        // =====================  UI HANDLER  =====================
        private async void OnSendClick(object sender, RoutedEventArgs e)
        {
            var email = EmailBox.Text?.Trim() ?? "";
            if (!IsValidEmail(email))
            {
                MessageBox.Show("Email không hợp lệ!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SendBtn.IsEnabled = false;
            Mouse.OverrideCursor = Cursors.Wait;

            try
            {
                // 0) Định vị file dữ liệu
                string dataFolder = PathHelpers.FindDataFolder();
                string authPath = System.IO.Path.Combine(dataFolder, "playerauth.json");

                if (!File.Exists(authPath))
                {
                    MessageBox.Show($"Không tìm thấy file dữ liệu:\n{authPath}",
                                    "Thiếu file dữ liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 1) Kiểm tra email đã đăng ký chưa
                if (!EmailExistsInAuth(authPath, email, out string _))
                {
                    MessageBox.Show($"Email {email} chưa được đăng ký trong hệ thống.",
                                    "Không tìm thấy email", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // 2) Tạo mật khẩu mới và gửi mail
                string newPassword = GenerateStrongPassword(12);
                await SendPasswordEmailAsync(email, newPassword);

                // 3) Cập nhật JSON sau khi gửi thành công
                int updated = UpdatePasswordInAuth(authPath, email, newPassword, out string _);

                if (updated > 0)
                {
                    MessageBox.Show(
                        $"Đã gửi mật khẩu mới tới {email}.",
                        "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(
                        $"Đã gửi mật khẩu mới tới {email}, nhưng KHÔNG cập nhật được trong file dữ liệu.\n" +
                        $"Vui lòng kiểm tra lại cấu trúc JSON.",
                        "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gửi mail thất bại: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SendBtn.IsEnabled = true;
                Mouse.OverrideCursor = null;
            }
        }

        // =====================  EMAIL TỒN TẠI?  =====================
        private static bool EmailExistsInAuth(string filePath, string email, out string hint)
        {
            hint = "";
            if (!File.Exists(filePath)) return false;

            try
            {
                string json = File.ReadAllText(filePath, Encoding.UTF8);
                JsonNode? root = JsonNode.Parse(json);
                if (root is null) return false;

                string targetEmail = email.Trim();
                string? matched = null;
                bool found = false;

                static bool HasPropCI(JsonObject obj, string name, out JsonNode? node)
                {
                    foreach (var kv in obj)
                        if (string.Equals(kv.Key, name, StringComparison.OrdinalIgnoreCase))
                        { node = kv.Value; return true; }
                    node = null; return false;
                }
                static bool TryGetString(JsonNode? n, out string? s)
                { try { s = n?.GetValue<string>(); return s != null; } catch { s = null; return false; } }

                if (root is JsonObject dictRoot)
                {
                    var keyMatch = dictRoot.FirstOrDefault(kv =>
                        kv.Key.Equals(targetEmail, StringComparison.OrdinalIgnoreCase));
                    if (!string.IsNullOrEmpty(keyMatch.Key)) { hint = "match at root key"; return true; }
                }

                void Walk(JsonNode? n)
                {
                    if (found || n is null) return;

                    if (n is JsonObject obj)
                    {
                        if (HasPropCI(obj, "email", out var e1) ||
                            HasPropCI(obj, "emailAddress", out e1) ||
                            HasPropCI(obj, "mail", out e1))
                        {
                            if (TryGetString(e1, out var ev) && ev != null &&
                                ev.Equals(targetEmail, StringComparison.OrdinalIgnoreCase))
                            { matched = "match at object.email"; found = true; return; }
                        }
                        foreach (var kv in obj) { Walk(kv.Value); if (found) return; }
                    }
                    else if (n is JsonArray arr)
                    {
                        foreach (var item in arr) { Walk(item); if (found) return; }
                    }
                }

                Walk(root);
                if (found) { hint = matched ?? ""; return true; }
                return false;
            }
            catch { hint = ""; return false; }
        }

        // =====================  JSON UPDATE  =====================
        private static int UpdatePasswordInAuth(string filePath, string email, string newPlainPassword, out string detail)
        {
            detail = "không tìm thấy email khớp";
            string json = File.ReadAllText(filePath, Encoding.UTF8);
            var root = JsonNode.Parse(json);
            if (root is null) return 0;

            string targetEmail = email.Trim();
            string sha256 = Sha256(newPlainPassword);
            int updatedCount = 0;
            var touched = new System.Collections.Generic.List<string>();

            static bool HasPropCI(JsonObject obj, string name, out JsonNode? node)
            {
                foreach (var kv in obj)
                    if (string.Equals(kv.Key, name, StringComparison.OrdinalIgnoreCase))
                    { node = kv.Value; return true; }
                node = null; return false;
            }
            static bool TryGetString(JsonNode? n, out string? s)
            { try { s = n?.GetValue<string>(); return s != null; } catch { s = null; return false; } }

            if (root is JsonObject dictRoot)
            {
                var keyMatch = dictRoot.FirstOrDefault(kv =>
                    kv.Key.Equals(targetEmail, StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrEmpty(keyMatch.Key) && keyMatch.Value is JsonObject userObjC)
                {
                    if (ApplyUpdate(userObjC, sha256, newPlainPassword, touched)) updatedCount++;
                }
            }

            void Walk(JsonNode? n)
            {
                if (n is JsonObject obj)
                {
                    if (HasPropCI(obj, "email", out var e1) || HasPropCI(obj, "emailAddress", out e1) || HasPropCI(obj, "mail", out e1))
                    {
                        if (TryGetString(e1, out var ev) && ev != null &&
                            ev.Equals(targetEmail, StringComparison.OrdinalIgnoreCase))
                        {
                            if (ApplyUpdate(obj, sha256, newPlainPassword, touched)) updatedCount++;
                        }
                    }
                    foreach (var kv in obj) Walk(kv.Value);
                }
                else if (n is JsonArray arr)
                {
                    foreach (var item in arr) Walk(item);
                }
            }
            Walk(root);

            if (updatedCount > 0)
            {
                var opt = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };
                string tmp = filePath + ".tmp";
                File.WriteAllText(tmp, root.ToJsonString(opt), Encoding.UTF8);
                File.Copy(tmp, filePath, overwrite: true);
                File.Delete(tmp);

                detail = string.Join(", ", touched.Distinct());
            }

            return updatedCount;

            static bool ApplyUpdate(JsonObject userObj, string sha256, string plain, System.Collections.Generic.List<string> touched)
            {
                bool changed = false;

                foreach (var key in new[] { "passwordHash", "PasswordHash", "hash", "Hash" })
                {
                    if (userObj.ContainsKey(key))
                    {
                        userObj[key] = sha256;
                        touched.Add($"{key}(SHA-256)");
                        changed = true;
                    }
                }
                foreach (var key in new[] { "password", "Password" })
                {
                    if (userObj.ContainsKey(key))
                    {
                        userObj[key] = plain;
                        touched.Add($"{key}(plain)");
                        changed = true;
                    }
                }
                return changed;
            }
        }

        // =====================  SMTP SENDER  =====================
        private static async Task SendPasswordEmailAsync(string toEmail, string newPassword)
        {
            const string appName = "VuaTiengViet";
            var bodyHtml = BuildHtmlEmail(appName, newPassword);

            using var msg = new MailMessage
            {
                From = new MailAddress(SmtpCfg.FromEmail, SmtpCfg.FromDisplay),
                Subject = "Khôi phục mật khẩu",
                Body = bodyHtml,
                IsBodyHtml = true
            };
            msg.To.Add(toEmail);

            using var client = new SmtpClient(SmtpCfg.Host, SmtpCfg.Port)
            {
                EnableSsl = SmtpCfg.UseSsl,
                Credentials = new NetworkCredential(SmtpCfg.Username, SmtpCfg.Password)
            };
            await client.SendMailAsync(msg);
        }

        // =====================  EMAIL TEMPLATE  =====================
        private static string BuildHtmlEmail(string password) => BuildHtmlEmail("Ứng dụng", password);

        private static string BuildHtmlEmail(string appName, string password)
        {
            var pwd = WebUtility.HtmlEncode(password);
            return $@"
<!DOCTYPE html>
<html lang=""vi"">
  <head>
    <meta charset=""utf-8"" />
    <meta name=""viewport"" content=""width=device-width, initial-scale=1"" />
    <title>Password Recovery</title>
  </head>
  <body style=""margin:0;padding:0;background:#f6f9fc;font-family:Segoe UI,Roboto,Arial,sans-serif;color:#111827;"">
    <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background:#f6f9fc;padding:24px 0;"">
      <tr>
        <td align=""center"">
          <table role=""presentation"" width=""600"" cellpadding=""0"" cellspacing=""0""
                 style=""width:600px;max-width:92%;background:#ffffff;border-radius:16px;border:1px solid #e5e7eb;box-shadow:0 6px 18px rgba(0,0,0,0.06);"">
            <tr>
              <td style=""padding:28px 28px 8px 28px;"">
                <div style=""font-size:13px;color:#6b7280"">{DateTime.Now:MMMM dd, yyyy HH:mm}</div>
                <h1 style=""margin:8px 0 0 0;font-size:24px;letter-spacing:.2px;"">Password Recovery</h1>
                <div style=""margin-top:4px;color:#6b7280"">{appName}</div>
              </td>
            </tr>

            <tr>
              <td style=""padding:0 28px 8px 28px;"">
                <p style=""margin:12px 0;line-height:1.6"">
                  Bạn (hoặc ai đó) vừa yêu cầu khôi phục mật khẩu cho tài khoản tại <b>{appName}</b>.
                  Dùng <b>mật khẩu tạm thời</b> bên dưới để đăng nhập, và hãy đổi lại ngay sau khi đăng nhập.
                </p>
              </td>
            </tr>

            <tr>
              <td align=""center"" style=""padding:12px 28px 0 28px;"">
                <div style=""display:inline-block;background:#0ea5e9;color:#ffffff;
                            font-size:24px;line-height:48px;padding:0 18px;border-radius:12px;
                            font-weight:700;letter-spacing:.08em;text-align:center;
                            -webkit-user-select:all;user-select:all;font-family:Consolas,Menlo,monospace""
                     aria-label=""Temporary Password"">{pwd}</div>
              </td>
            </tr>

            <tr>
              <td style=""padding:16px 28px 24px 28px;color:#6b7280;font-size:13px;line-height:1.5;border-top:1px solid #f1f5f9"">
                Nếu bạn không yêu cầu, hãy bỏ qua email này. Vì lý do bảo mật, đừng chuyển tiếp email này.
              </td>
            </tr>
          </table>

          <div style=""font-size:12px;color:#94a3b8;margin-top:14px"">
            © {DateTime.Now:yyyy} {appName}. All rights reserved.
          </div>
        </td>
      </tr>
    </table>
  </body>
</html>";
        }

        // =====================  HELPERS  =====================
        private static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            return Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
                                 RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        /// <summary>
        /// Tạo mật khẩu: đúng 1 ký tự đặc biệt, đúng 1 chữ IN HOA,
        /// các ký tự còn lại chỉ là chữ thường và/hoặc chữ số.
        /// Mặc định đảm bảo có ít nhất 1 chữ số để mạnh hơn.
        /// </summary>
        private static string GenerateStrongPassword(int length = 12)
        {
            if (length < 8) length = 8;

            const string lowers = "abcdefghijkmnopqrstuvwxyz";   // bỏ 'l' để tránh nhầm
            const string digits = "23456789";                    // bỏ '0','1' để tránh nhầm
            const string uppers = "ABCDEFGHJKLMNPQRSTUVWXYZ";    // bỏ 'I','O'
            const string symbols = "!@#$%^&*()-_=+[]{};:,.?";

            // 1 upper + 1 symbol (bắt buộc) + 1 digit (khuyến nghị để mạnh hơn)
            char[] pwd = new char[length];
            int pos = 0;

            pwd[pos++] = Rand(uppers);   // đúng 1 chữ hoa
            pwd[pos++] = Rand(symbols);  // đúng 1 ký tự đặc biệt
            pwd[pos++] = Rand(digits);   // tối thiểu 1 số

            // phần còn lại: CHỈ lower hoặc số
            string pool = lowers + digits;
            for (; pos < length; pos++)
                pwd[pos] = Rand(pool);

            Shuffle(pwd); // trộn vị trí

            return new string(pwd);

            static char Rand(string set)
            {
                int idx = RandomNumberGenerator.GetInt32(set.Length);
                return set[idx];
            }

            static void Shuffle(char[] a)
            {
                for (int i = a.Length - 1; i > 0; i--)
                {
                    int j = RandomNumberGenerator.GetInt32(i + 1);
                    (a[i], a[j]) = (a[j], a[i]);
                }
            }
        }

        private static string Sha256(string input)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (var b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        private void OnBackToLoginClick(object sender, RoutedEventArgs e)
        {
            try { this.DialogResult = true; }
            catch { this.Close(); }
        }
    }
}
