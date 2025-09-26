using System;
using System.Text.RegularExpressions;
using System.Windows.Input;
using VuaTiengViet.DomainModels;
using VuaTiengViet.Services;

namespace VuaTiengViet.ViewModels
{
    public class AuthShellViewModel : ViewModelBase
    {
        private readonly AuthStore _auth = new();
        private readonly PlayerDataStore _players = new();

        // Tab
        private int _selectedTabIndex = 0;
        public int SelectedTabIndex { get => _selectedTabIndex; set { Set(ref _selectedTabIndex, value); Raise(nameof(IsLoginTab)); Raise(nameof(IsRegisterTab)); } }
        public bool IsLoginTab => SelectedTabIndex == 0;
        public bool IsRegisterTab => SelectedTabIndex == 1;

        // Login
        private string _loginEmail = "";
        public string LoginEmail { get => _loginEmail; set { Set(ref _loginEmail, value); CommandManager.InvalidateRequerySuggested(); } }

        private string _loginPassword = "";
        public string LoginPassword { get => _loginPassword; set { Set(ref _loginPassword, value); CommandManager.InvalidateRequerySuggested(); } }

        private string _loginStatus = "";
        public string LoginStatus { get => _loginStatus; set => Set(ref _loginStatus, value); }

        // Register
        private string _regUserName = "";
        public string RegUserName { get => _regUserName; set { Set(ref _regUserName, value); CommandManager.InvalidateRequerySuggested(); } }

        private string _regEmail = "";
        public string RegEmail { get => _regEmail; set { Set(ref _regEmail, value); CommandManager.InvalidateRequerySuggested(); } }

        private string _regPassword = "";
        public string RegPassword { get => _regPassword; set { Set(ref _regPassword, value); CommandManager.InvalidateRequerySuggested(); } }

        private string _regConfirmPassword = "";
        public string RegConfirmPassword { get => _regConfirmPassword; set { Set(ref _regConfirmPassword, value); CommandManager.InvalidateRequerySuggested(); } }

        private string _registerStatus = "";
        public string RegisterStatus { get => _registerStatus; set => Set(ref _registerStatus, value); }

        // Commands
        public ICommand SetTabCommand { get; }
        public ICommand LoginCommand { get; }
        public ICommand RegisterCommand { get; }

        // Events cho View
        public event Action<string>? OnLoginSucceeded;
        public event Action<string>? OnRegisterSucceeded;
        public event Action<PlayerData>? OnPlayerLoaded; // trả hồ sơ cho View/màn chơi

        public AuthShellViewModel()
        {
            SetTabCommand = new RelayCommand(p =>
            {
                if (int.TryParse(p?.ToString(), out var idx)) SelectedTabIndex = idx;
            });

            LoginCommand = new RelayCommand(_ => DoLogin(),
                _ => !string.IsNullOrWhiteSpace(LoginEmail) && !string.IsNullOrWhiteSpace(LoginPassword));

            RegisterCommand = new RelayCommand(_ => DoRegister(),
                _ => !string.IsNullOrWhiteSpace(RegUserName)
                  && !string.IsNullOrWhiteSpace(RegEmail)
                  && !string.IsNullOrWhiteSpace(RegPassword)
                  && !string.IsNullOrWhiteSpace(RegConfirmPassword));
        }

        private void DoLogin()
        {
            LoginStatus = "";
            if (!IsValidEmail(LoginEmail)) { LoginStatus = "Email không hợp lệ."; return; }

            var user = _auth.AuthenticateByEmail(LoginEmail, LoginPassword, requireAdmin: false);
            if (user == null) { LoginStatus = "Email hoặc mật khẩu không đúng."; return; }

            var profile = _players.GetOrCreate(user.Email, user.Username); // đồng bộ hồ sơ
            OnLoginSucceeded?.Invoke(user.Username);
            OnPlayerLoaded?.Invoke(profile);
        }

        private void DoRegister()
        {
            RegisterStatus = "";

            if (RegUserName.Trim().Length < 2) { RegisterStatus = "Tên hiển thị quá ngắn."; return; }
            if (!IsValidEmail(RegEmail)) { RegisterStatus = "Email không hợp lệ."; return; }
            if (RegPassword.Length < 8) { RegisterStatus = "Mật khẩu tối thiểu 8 ký tự."; return; }
            if (RegPassword != RegConfirmPassword) { RegisterStatus = "Mật khẩu nhập lại không khớp."; return; }

            // ==== NEW: chặn trùng username & email ====
            if (_auth.UsernameExists(RegUserName)) { RegisterStatus = "Tên tài khoản đã được sử dụng."; return; }
            if (_auth.EmailExists(RegEmail)) { RegisterStatus = "Email đã được đăng ký."; return; }

            var newUser = new AuthUser
            {
                Username = RegUserName.Trim(),
                Email = RegEmail.Trim(),
                Password = RegPassword,
                IsAdmin = false
            };

            if (!_auth.TryAddUser(newUser, out var err))
            {
                RegisterStatus = err == "Email" ? "Email đã được đăng ký."
                             : err == "Username" ? "Tên tài khoản đã được sử dụng."
                             : "Không thể tạo tài khoản.";
                return;
            }

            // Tạo hồ sơ người chơi tương ứng
            var profile = _players.GetOrCreate(newUser.Email, newUser.Username);

            OnRegisterSucceeded?.Invoke(newUser.Username);
            OnPlayerLoaded?.Invoke(profile);

            // UX: chuyển về tab Login và autofill email
            SelectedTabIndex = 0;
            LoginEmail = newUser.Email;
        }


        private static bool IsValidEmail(string email) =>
            Regex.IsMatch(email ?? "", @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase);
    }
}
