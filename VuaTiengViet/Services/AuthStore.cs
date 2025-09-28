using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using VuaTiengViet.DomainModels;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace VuaTiengViet.Services
{
    public class AuthStore
    {
        public string FilePath { get; }
        private static readonly JsonSerializerOptions Opt = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip
        };
        private static readonly StringComparison OrdIgnore = StringComparison.OrdinalIgnoreCase;

        public AuthStore(string? customPath = null)
        {
            var dataDir = PathHelpers.FindDataFolder();
            FilePath = customPath ?? Path.Combine(dataDir, "playerauth.json");

            // Ensure sqlite DB exists and tables created
            SqliteMigration.EnsureDatabase();

            // Do NOT auto-seed any admin/user here to avoid unexpected accounts on first run.
            // Previous behavior created an admin@example.com account when the AuthUser table was empty.
            // Seeding should be done explicitly by a migration or an admin UI, not silently in constructor.
        }

        public List<AuthUser> LoadAll()
        {
            try
            {
                var db = SqliteMigration.GetDbPath();
                if (File.Exists(db))
                {
                    var list = new List<AuthUser>();
                    using var conn = new SqliteConnection($"Data Source={db}");
                    conn.Open();
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = "SELECT Username,Email,Password,IsAdmin FROM AuthUser";
                    using var rdr = cmd.ExecuteReader();
                    while (rdr.Read())
                    {
                        list.Add(new AuthUser
                        {
                            Username = rdr.IsDBNull(0) ? "" : rdr.GetString(0),
                            Email = rdr.IsDBNull(1) ? "" : rdr.GetString(1),
                            Password = rdr.IsDBNull(2) ? "" : rdr.GetString(2),
                            IsAdmin = rdr.IsDBNull(3) ? false : rdr.GetInt32(3) != 0
                        });
                    }
                    return list;
                }

                return new List<AuthUser>();
            }
            catch { return new List<AuthUser>(); }
        }

        public void SaveAll(List<AuthUser> users)
        {
            // Persist to sqlite only
            var db = SqliteMigration.GetDbPath();
            using var conn = new SqliteConnection($"Data Source={db}");
            conn.Open();
            using var trans = conn.BeginTransaction();
            using var cmd = conn.CreateCommand();
            cmd.Transaction = trans;
            cmd.CommandText = "DELETE FROM AuthUser";
            cmd.ExecuteNonQuery();
            cmd.CommandText = "INSERT INTO AuthUser (Username,Email,Password,IsAdmin) VALUES ($u,$e,$p,$a)";
            var pU = cmd.CreateParameter(); pU.ParameterName = "$u"; cmd.Parameters.Add(pU);
            var pE = cmd.CreateParameter(); pE.ParameterName = "$e"; cmd.Parameters.Add(pE);
            var pP = cmd.CreateParameter(); pP.ParameterName = "$p"; cmd.Parameters.Add(pP);
            var pA = cmd.CreateParameter(); pA.ParameterName = "$a"; cmd.Parameters.Add(pA);
            foreach (var u in users)
            {
                pU.Value = u.Username ?? "";
                pE.Value = u.Email ?? "";
                pP.Value = u.Password ?? "";
                pA.Value = u.IsAdmin ? 1 : 0;
                cmd.ExecuteNonQuery();
            }
            trans.Commit();
        }

        // ==== NEW: kiểm tra trùng ====
        public bool EmailExists(string email) =>
            LoadAll().Any(u => u.Email.Equals((email ?? "").Trim(), OrdIgnore));

        public bool UsernameExists(string username) =>
            LoadAll().Any(u => u.Username.Equals((username ?? "").Trim(), OrdIgnore));

        /// <summary>
        /// Thêm user, trả false nếu trùng. errorCode: "Email" | "Username" | "".
        /// </summary>
        public bool TryAddUser(AuthUser user, out string errorCode)
        {
            errorCode = "";
            var all = LoadAll();

            var mail = (user.Email ?? "").Trim();
            var name = (user.Username ?? "").Trim();

            if (all.Any(u => u.Email.Equals(mail, OrdIgnore)))
            {
                errorCode = "Email"; return false;
            }
            if (all.Any(u => u.Username.Equals(name, OrdIgnore)))
            {
                errorCode = "Username"; return false;
            }

            user.Email = mail;
            user.Username = name;

            all.Add(user);
            SaveAll(all);
            return true;
        }

        // Giữ cho tương thích cũ (không khuyến nghị gọi thẳng)
        public void AddUser(AuthUser u)
        {
            // Use TryAddUser to enforce duplicate checks; return value intentionally ignored for compatibility,
            // but callers should use TryAddUser/Register for correct handling.
            TryAddUser(u, out _);   // gọi cho tương thích cũ, bỏ qua kết quả
        }


        public AuthUser? AuthenticateByEmail(string email, string password, bool requireAdmin = false)
        {
            var all = LoadAll();
            return all.FirstOrDefault(u =>
                u.Email.Equals(email ?? "", OrdIgnore) &&
                u.Password == (password ?? "") &&
                (!requireAdmin || u.IsAdmin));
        }


        // --- Compat methods cho ViewModel ---

        // 1) Kiểm tra tồn tại
        public bool ExistsEmail(string email) => EmailExists(email);
        public bool ExistsUserName(string username) => UsernameExists(username);

        // 2) Đăng ký
        // Trả true nếu thành công; errorCode: "Email" | "Username" | ""
        public bool Register(string username, string email, string password, out string errorCode, bool isAdmin = false)
        {
            var user = new AuthUser
            {
                Username = username,
                Email = email,
                Password = password,
                IsAdmin = isAdmin
            };
            return TryAddUser(user, out errorCode);
        }

        // 3) Đăng nhập (hỗ trợ nhập Username **hoặc** Email)
        public AuthUser? TryLogin(string userOrEmail, string password, bool requireAdmin = false)
        {
            var key = (userOrEmail ?? "").Trim();
            var pass = password ?? "";

            return LoadAll().FirstOrDefault(u =>
                (u.Email.Equals(key, OrdIgnore) || u.Username.Equals(key, OrdIgnore)) &&
                u.Password == pass &&
                (!requireAdmin || u.IsAdmin));
        }

        // 4) Update Password
        public bool UpdatePassword(string email, string newPassword)
        {
            var all = LoadAll();
            var user = all.FirstOrDefault(u => u.Email.Equals(email ?? "", OrdIgnore));
            if (user == null) return false;

            user.Password = newPassword;
            SaveAll(all);
            return true;
        }

        // --- (tuỳ chọn) Bản Async: nếu ViewModel của bạn dùng await ---
        public Task<bool> ExistsEmailAsync(string email) => Task.FromResult(ExistsEmail(email));
        public Task<bool> ExistsUserNameAsync(string username) => Task.FromResult(ExistsUserName(username));
        public Task<AuthUser?> TryLoginAsync(string userOrEmail, string password, bool requireAdmin = false)
            => Task.FromResult(TryLogin(userOrEmail, password, requireAdmin));
        public Task<(bool Ok, string Error)> RegisterAsync(string username, string email, string password, bool isAdmin = false)
        {
            var ok = Register(username, email, password, out var err, isAdmin);
            return Task.FromResult((ok, err));
        }
        public Task<bool> UpdatePasswordAsync(string email, string newPassword) => Task.FromResult(UpdatePassword(email, newPassword));
    }
}
