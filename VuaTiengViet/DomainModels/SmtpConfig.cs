using System;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace VuaTiengViet.Services
{
    // SmtpConfig dùng RIÊNG trong namespace Services (tránh đụng DomainModels.SmtpConfig)
    public sealed class SmtpConfig
    {
        public string Host { get; init; } = "smtp.gmail.com";
        public int Port { get; init; } = 587;          // 587 (STARTTLS) hoặc 465 (SSL)
        public bool UseSsl { get; init; } = true;
        public string Username { get; set; } = "";        // <-- ĐIỀN App account
        public string Password { get; set; } = "";        // <-- ĐIỀN App Password (Gmail)
        public string FromEmail { get; set; } = "";       // <-- ĐIỀN email gửi (nên trùng Username với Gmail)
        public string FromDisplay { get; set; } = "VuaTiengViet Support";
    }

    public static class EmailOtpSender
    {
        private static SmtpConfig? _smtpConfig;

        private static SmtpConfig Smtp
        {
            get
            {
                if (_smtpConfig == null)
                {
                    var builder = new ConfigurationBuilder()
                        .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                        .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
                    var config = builder.Build();
                    _smtpConfig = config.GetSection("Smtp").Get<SmtpConfig>() ?? new SmtpConfig();
                }
                return _smtpConfig;
            }
        }

        public static bool IsConfigured(out string reason)
        {
            reason = "";
            if (string.IsNullOrWhiteSpace(Smtp.Host)) { reason = "Host rỗng."; return false; }
            if (Smtp.Port <= 0) { reason = "Port không hợp lệ."; return false; }
            if (string.IsNullOrWhiteSpace(Smtp.Username)) { reason = "Username rỗng."; return false; }
            if (string.IsNullOrWhiteSpace(Smtp.Password)) { reason = "Password rỗng."; return false; }
            if (string.IsNullOrWhiteSpace(Smtp.FromEmail)) { reason = "FromEmail rỗng."; return false; }
            if (!Regex.IsMatch(Smtp.FromEmail, @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase)) { reason = "FromEmail không hợp lệ."; return false; }

            // Gmail: thường yêu cầu FromEmail == Username và dùng App Password
            if (Smtp.Host.Contains("gmail", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.Equals(Smtp.FromEmail, Smtp.Username, StringComparison.OrdinalIgnoreCase))
                {
                    reason = "Gmail yêu cầu FromEmail phải trùng Username.";
                    return false;
                }
                if (Smtp.Password.Length < 16) // app password dài 16 ký tự
                {
                    reason = "Gmail cần App Password (16 ký tự).";
                    return false;
                }
            }
            return true;
        }

        public static async Task SendOtpAsync(string toEmail, string otp6)
        {
            if (!IsConfigured(out var why))
                throw new InvalidOperationException("SMTP chưa cấu hình: " + why);

            if (string.IsNullOrWhiteSpace(toEmail))
                throw new ArgumentException("toEmail rỗng.");
            if (!Regex.IsMatch(toEmail, @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase))
                throw new ArgumentException("toEmail không hợp lệ.");
            if (string.IsNullOrWhiteSpace(otp6))
                throw new ArgumentException("OTP rỗng.");

            string subject = "Mã xác minh tài khoản (OTP)";
            string html = BuildOtpHtml("VuaTiengViet", otp6);

            using var msg = new MailMessage
            {
                From = new MailAddress(Smtp.FromEmail, Smtp.FromDisplay),
                Subject = subject,
                Body = html,
                IsBodyHtml = true
            };
            msg.To.Add(new MailAddress(toEmail));

            using var cli = new SmtpClient(Smtp.Host, Smtp.Port)
            {
                // BẮT BUỘC: cấu hình đầy đủ để tránh lỗi "requires a secure connection"
                EnableSsl = Smtp.UseSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(Smtp.Username, Smtp.Password),
                Timeout = 20000
            };

            // .NET Framework: buộc TLS 1.2+ (TLS 1.3 nếu có)
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)12288;

            await cli.SendMailAsync(msg);
        }

        public static string Flatten(Exception ex)
        {
            var sb = new StringBuilder();
            for (var e = ex; e != null; e = e.InnerException)
            {
                if (sb.Length > 0) sb.Append(" -> ");
                sb.Append(e.Message);
            }
            return sb.ToString();
        }

        private static string BuildOtpHtml(string appName, string code)
        {
            string c = WebUtility.HtmlEncode(code);
            return $@"
<!DOCTYPE html>
<html lang=""vi""><head><meta charset=""utf-8""><title>OTP</title></head>
<body style=""margin:0;padding:24px;background:#f6f9fc;font-family:Segoe UI,Roboto,Arial,sans-serif;color:#111827"">
  <div style=""max-width:560px;margin:auto;background:#fff;border:1px solid #e5e7eb;border-radius:14px;padding:22px"">
    <h2 style=""margin:0 0 8px 0"">{appName} - Xác minh email</h2>
    <p>Mã xác minh (OTP) của bạn. Hiệu lực <b>5 phút</b>:</p>
    <div style=""display:inline-block;margin:12px 0;padding:10px 18px;border-radius:10px;background:#2563EB;color:#fff;
                font-size:22px;font-weight:700;letter-spacing:.18em;font-family:Consolas,Menlo,monospace"">{c}</div>
    <p>Nếu bạn không yêu cầu, hãy bỏ qua email này.</p>
  </div>
  <div style=""text-align:center;color:#94a3b8;margin-top:10px;font-size:12px"">© {DateTime.Now:yyyy} {appName}</div>
</body></html>";
        }
    }
}
