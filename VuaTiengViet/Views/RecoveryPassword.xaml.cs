using System;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using VuaTiengViet.Services;
using VuaTiengViet.DomainModels;
using Microsoft.Extensions.Configuration;

namespace VuaTiengViet.Views
{
    public partial class RecoveryPassword : Window
    {
        public RecoveryPassword()
        {
            InitializeComponent();
        }

        // =====================  SMTP CONFIG  =====================
        // Load SMTP configuration from appsettings.json instead of hardcoding
        private static SmtpConfig GetSmtpConfig()
        {
            try
            {
                var builder = new ConfigurationBuilder()
                    .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
                var configuration = builder.Build();
                return configuration.GetSection("Smtp").Get<SmtpConfig>() ?? new SmtpConfig();
            }
            catch
            {
                return new SmtpConfig();
            }
        }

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
                // Sử dụng AuthStore thay vì JSON
                var authStore = new AuthStore();

                // 1) Kiểm tra email đã đăng ký chưa
                if (!authStore.EmailExists(email))
                {
                    MessageBox.Show($"Email {email} chưa được đăng ký trong hệ thống.",
                                    "Không tìm thấy email", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // 2) Tạo mật khẩu mới và gửi mail
                string newPassword = GenerateStrongPassword(12);
                await SendPasswordEmailAsync(email, newPassword);

                // 3) Cập nhật database sau khi gửi thành công
                bool updated = authStore.UpdatePassword(email, newPassword);

                if (updated)
                {
                    MessageBox.Show(
                        $"Đã gửi mật khẩu mới tới {email}.\nVui lòng kiểm tra email và đăng nhập bằng mật khẩu mới.",
                        "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // Đóng cửa sổ sau khi thành công
                    this.Close();
                }
                else
                {
                    MessageBox.Show(
                        $"Đã gửi mật khẩu mới tới {email}, nhưng không thể cập nhật trong cơ sở dữ liệu.\n" +
                        $"Vui lòng liên hệ quản trị viên.",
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

        // =====================  HELPERS REMOVED  =====================
        // Old JSON-based methods removed - now using AuthStore with SQLite database

        // =====================  SMTP SENDER  =====================
        private static async Task SendPasswordEmailAsync(string toEmail, string newPassword)
        {
            const string appName = "VuaTiengViet";
            var bodyHtml = BuildHtmlEmail(appName, newPassword);
            
            var smtpCfg = GetSmtpConfig();
            
            // Validate SMTP configuration
            if (string.IsNullOrEmpty(smtpCfg.Username) || string.IsNullOrEmpty(smtpCfg.Password))
            {
                throw new InvalidOperationException(
                    "SMTP chưa được cấu hình. Vui lòng cập nhật file appsettings.json với thông tin email hợp lệ.");
            }

            using var msg = new MailMessage
            {
                From = new MailAddress(smtpCfg.FromEmail, smtpCfg.FromDisplay),
                Subject = "Khôi phục mật khẩu - " + appName,
                Body = bodyHtml,
                IsBodyHtml = true
            };
            msg.To.Add(toEmail);

            using var client = new SmtpClient(smtpCfg.Host, smtpCfg.Port)
            {
                EnableSsl = smtpCfg.UseSsl,
                Credentials = new NetworkCredential(smtpCfg.Username, smtpCfg.Password),
                Timeout = 10000 // 10 second timeout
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
            this.Close();
        }
    }
}
