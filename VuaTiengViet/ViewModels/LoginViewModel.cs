using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Input;
using System.Windows.Threading;
using VuaTiengViet.DomainModels;
using VuaTiengViet.Services;

namespace VuaTiengViet.ViewModels
{
    public class LoginViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        void Raise([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
        void Requery() => CommandManager.InvalidateRequerySuggested();

        // ===== Stores (đọc/ghi file JSON) =====
        private readonly AuthStore _auth = new();
        private readonly PlayerDataStore _players = new();

        // ===== Tabs =====
        private int _selectedTabIndex;
        public int SelectedTabIndex { get => _selectedTabIndex; set { if (_selectedTabIndex == value) return; _selectedTabIndex = value; Raise(); Raise(nameof(IsLoginTab)); Raise(nameof(IsRegisterTab)); } }
        public bool IsLoginTab => SelectedTabIndex == 0;
        public bool IsRegisterTab => SelectedTabIndex == 1;

        // ===== Login =====
        private string _loginEmail = "";
        public string LoginEmail { get => _loginEmail; set { if (_loginEmail == value) return; _loginEmail = value; Raise(); } }

        private string _loginPassword = "";
        public string LoginPassword { get => _loginPassword; set { if (_loginPassword == value) return; _loginPassword = value; Raise(); } }

        private string _loginStatus = "";
        public string LoginStatus { get => _loginStatus; set { if (_loginStatus == value) return; _loginStatus = value; Raise(); } }

        // Remember login
        private bool _rememberLogin = false;
        public bool RememberLogin { get => _rememberLogin; set { if (_rememberLogin == value) return; _rememberLogin = value; Raise(); SavePrefs(); } }

        // ===== Register =====
        private string _regUserName = "";
        public string RegUserName { get => _regUserName; set { if (_regUserName == value) return; _regUserName = value; Raise(); Raise(nameof(CanRegister)); Requery(); } }

        private string _regEmail = "";
        public string RegEmail
        {
            get => _regEmail;
            set
            {
                if (_regEmail == value) return;
                _regEmail = value;

                // reset OTP khi đổi email
                IsEmailVerified = false;
                HasOtpSent = false;
                OtpCodeInput = "";
                OtpStatus = "";
                _otpSecret = null;
                _otpExpiresAtUtc = DateTime.MinValue;

                Raise();
                Raise(nameof(CanSendOtp));
                Raise(nameof(CanRegister));
                Requery();
            }
        }

        private string _regPassword = "";
        public string RegPassword { get => _regPassword; set { if (_regPassword == value) return; _regPassword = value; Raise(); Raise(nameof(CanRegister)); Requery(); } }

        private string _regConfirmPassword = "";
        public string RegConfirmPassword { get => _regConfirmPassword; set { if (_regConfirmPassword == value) return; _regConfirmPassword = value; Raise(); Raise(nameof(CanRegister)); Requery(); } }

        private string _registerStatus = "";
        public string RegisterStatus { get => _registerStatus; set { if (_registerStatus == value) return; _registerStatus = value; Raise(); } }

        private bool _acceptTerms;
        public bool AcceptTerms { get => _acceptTerms; set { if (_acceptTerms == value) return; _acceptTerms = value; Raise(); Raise(nameof(CanRegister)); Requery(); } }

        // ===== OTP =====
        private string _otpCodeInput = "";
        public string OtpCodeInput { get => _otpCodeInput; set { if (_otpCodeInput == value) return; _otpCodeInput = value; Raise(); Requery(); } }

        private bool _isEmailVerified;
        public bool IsEmailVerified { get => _isEmailVerified; private set { if (_isEmailVerified == value) return; _isEmailVerified = value; Raise(); Raise(nameof(CanRegister)); Requery(); } }

        private string _otpStatus = "";
        public string OtpStatus { get => _otpStatus; private set { if (_otpStatus == value) return; _otpStatus = value; Raise(); } }

        private string _sendOtpButtonText = "Gửi OTP";
        public string SendOtpButtonText { get => _sendOtpButtonText; private set { if (_sendOtpButtonText == value) return; _sendOtpButtonText = value; Raise(); } }

        private int _resendSeconds = 0;
        public bool CanSendOtp => _resendSeconds <= 0 && IsValidEmail(RegEmail);
        
        private bool _hasOtpSent = false;
        public bool HasOtpSent { get => _hasOtpSent; private set { if (_hasOtpSent == value) return; _hasOtpSent = value; Raise(); } }

        public bool CanRegister => IsEmailVerified
                                   && !string.IsNullOrWhiteSpace(RegUserName)
                                   && IsValidEmail(RegEmail)
                                   && !string.IsNullOrWhiteSpace(RegPassword)
                                   && RegPassword == RegConfirmPassword
                                   && RegPassword.Length >= 8
                                   && AcceptTerms;

        private readonly DispatcherTimer _resendTimer;
        private string? _otpSecret;
        private DateTime _otpExpiresAtUtc = DateTime.MinValue;

        // ===== Events =====
        public event Action<AuthUser, PlayerData>? LoginSucceeded;
        public event Action<string>? RegistrationSucceeded;
        public event Action? RecoveryRequested;

        // ===== Commands =====
        public ICommand SetTabCommand { get; }
        public ICommand LoginCommand { get; }
        public ICommand RegisterCommand { get; }
        public ICommand OpenRecoveryCommand { get; }
        public ICommand SendOtpCommand { get; }
        public ICommand VerifyOtpCommand { get; }

        public LoginViewModel()
        {
            // Load prefs
            var prefs = UserPrefsStore.Load();
            _rememberLogin = prefs.RememberLogin;
            _loginEmail = prefs.RememberLogin ? (prefs.LastEmail ?? "") : "";

            SelectedTabIndex = 0;

            _resendTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _resendTimer.Tick += (_, __) =>
            {
                if (_resendSeconds > 0)
                {
                    _resendSeconds--;
                    SendOtpButtonText = $"Gửi lại ({_resendSeconds}s)";
                }
                else
                {
                    _resendTimer.Stop();
                    SendOtpButtonText = "Gửi OTP";
                }
                Raise(nameof(CanSendOtp));
                Requery();
            };

            SetTabCommand = new RelayCommand(p =>
            {
                if (p is string s && int.TryParse(s, out var idx)) SelectedTabIndex = idx;
                else if (p is int i) SelectedTabIndex = i;
            });

            OpenRecoveryCommand = new RelayCommand(_ => RecoveryRequested?.Invoke());

            // ===== Login (THẬT) =====
            // Run authentication and profile I/O off the UI thread to avoid freezes.
            LoginCommand = new RelayCommand(async _ =>
            {
                LoginStatus = "";

                if (!IsValidEmail(LoginEmail))
                {
                    LoginStatus = "Email không hợp lệ.";
                    return;
                }

                try
                {
                    // Authenticate on background thread
                    var user = await System.Threading.Tasks.Task.Run(() => _auth.AuthenticateByEmail(LoginEmail, LoginPassword, requireAdmin: false));
                    if (user == null)
                    {
                        LoginStatus = "Email hoặc mật khẩu không đúng.";
                        return;
                    }

                    // Get or create profile on background thread
                    var profile = await System.Threading.Tasks.Task.Run(() => _players.GetOrCreate(user.Email, user.Username));

                    // Save prefs (small file write) - keep synchronous but safe inside try/catch
                    try
                    {
                        // Merge with existing prefs instead of overwriting
                        var existing = UserPrefsStore.Load() ?? new UserPrefs();
                        existing.RememberLogin = RememberLogin;
                        existing.LastEmail = RememberLogin ? (LoginEmail ?? "") : "";
                        // keep existing.SelectedDifficulty as is
                        UserPrefsStore.Save(existing);
                    }
                    catch { /* non-fatal */ }

                    // After awaits, we're back on the UI thread; safe to raise events that may touch UI
                    LoginSucceeded?.Invoke(user, profile);
                }
                catch (Exception ex)
                {
                    LoginStatus = "Đăng nhập thất bại: " + ex.Message;
                }
            },
            _ => !string.IsNullOrWhiteSpace(LoginEmail) && !string.IsNullOrWhiteSpace(LoginPassword));

            // ===== Register (có LƯU file) =====
            RegisterCommand = new RelayCommand(_ => DoRegister(), _ => CanRegister);

            // ===== OTP =====
            SendOtpCommand = new RelayCommand(async _ => await SendOtpAsync(), _ => CanSendOtp);
            VerifyOtpCommand = new RelayCommand(_ => VerifyOtp(), _ => !string.IsNullOrWhiteSpace(OtpCodeInput));
        }

        private void DoRegister()
        {
            RegisterStatus = "";
            VuaTiengViet.Services.DebugLog.Info($"DoRegister invoked: IsEmailVerified={IsEmailVerified}, User='{RegUserName}', Email='{RegEmail}', PwLen={RegPassword?.Length}.");

            if (!CanRegister)
            {
                RegisterStatus = "Vui lòng hoàn tất xác minh email và điền thông tin hợp lệ (mật khẩu ≥ 8 ký tự).";
                VuaTiengViet.Services.DebugLog.Info("DoRegister blocked: CanRegister=false");
                return;
            }

            if (_auth.UsernameExists(RegUserName.Trim()))
            {
                RegisterStatus = "Tên tài khoản đã được sử dụng.";
                VuaTiengViet.Services.DebugLog.Info("DoRegister failed: Username exists");
                return;
            }
            if (_auth.EmailExists(RegEmail.Trim()))
            {
                RegisterStatus = "Email đã được đăng ký.";
                VuaTiengViet.Services.DebugLog.Info("DoRegister failed: Email exists");
                return;
            }

            var newUser = new AuthUser
            {
                Username = RegUserName.Trim(),
                Email = RegEmail.Trim(),
                Password = RegPassword ?? string.Empty,
                IsAdmin = false
            };

            if (!_auth.TryAddUser(newUser, out var err))
            {
                RegisterStatus = err == "Email" ? "Email đã được đăng ký."
                             : err == "Username" ? "Tên tài khoản đã được sử dụng."
                             : "Không thể tạo tài khoản.";
                VuaTiengViet.Services.DebugLog.Info($"DoRegister failed at TryAddUser: err='{err}'");
                return;
            }

            // tạo/sync hồ sơ
            _ = _players.GetOrCreate(newUser.Email, newUser.Username);

            // UX: chuyển về Login, autofill email
            SelectedTabIndex = 0;
            LoginEmail = newUser.Email;

            VuaTiengViet.Services.DebugLog.Info($"DoRegister success: created '{newUser.Email}'");
            RegistrationSucceeded?.Invoke("Đăng ký thành công!");
        }

        public void Reset()
        {
            LoginEmail = ""; LoginPassword = ""; LoginStatus = "";
            RegUserName = ""; RegEmail = ""; RegPassword = ""; RegConfirmPassword = ""; RegisterStatus = "";
            OtpCodeInput = ""; OtpStatus = ""; IsEmailVerified = false;
            _otpSecret = null; _otpExpiresAtUtc = DateTime.MinValue;
            _resendSeconds = 0; SendOtpButtonText = "Gửi OTP"; _resendTimer.Stop();
            SelectedTabIndex = 0;

            // preserve difficulty; only clear login-related fields
            try
            {
                var existing = UserPrefsStore.Load() ?? new UserPrefs();
                existing.RememberLogin = false;
                existing.LastEmail = "";
                UserPrefsStore.Save(existing);
            }
            catch { }
        }

        public void ResetRegisterForm()
        {
            RegUserName = "";
            RegEmail = "";
            RegPassword = "";
            RegConfirmPassword = "";
            RegisterStatus = "";
            OtpCodeInput = "";
            OtpStatus = "";
            AcceptTerms = false;
            IsEmailVerified = false;
            HasOtpSent = false;
            _otpSecret = null;
            _otpExpiresAtUtc = DateTime.MinValue;
            _resendSeconds = 0;
            SendOtpButtonText = "Gửi OTP";
            _resendTimer.Stop();
        }

        // ===== OTP logic =====
        private async System.Threading.Tasks.Task SendOtpAsync()
        {
            if (!IsValidEmail(RegEmail))
            {
                OtpStatus = "Email không hợp lệ.";
                return;
            }

            if (!EmailOtpSender.IsConfigured(out var why))
            {
                OtpStatus = "Không thể gửi OTP \nCấu hình SMTP chưa đầy đủ (" + why + ").";
                return;
            }

            string code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            _otpSecret = code;
            _otpExpiresAtUtc = DateTime.UtcNow.AddMinutes(5);

            try
            {
                await EmailOtpSender.SendOtpAsync(RegEmail, code);
                OtpStatus = $"Đã gửi OTP tới {RegEmail}.\n (Hiệu lực 5 phút)";
                HasOtpSent = true;
                _resendSeconds = 60;
                SendOtpButtonText = $"Gửi lại ({_resendSeconds}s)";
                _resendTimer.Start();
            }
            catch (Exception ex)
            {
                OtpStatus = "Gửi OTP thất bại: " + EmailOtpSender.Flatten(ex);
                HasOtpSent = false;
            }
            finally
            {
                Raise(nameof(CanSendOtp));
                Requery();
            }
        }

        private void VerifyOtp()
        {
            if (string.IsNullOrWhiteSpace(_otpSecret))
            {
                IsEmailVerified = false;
                OtpStatus = "Bạn chưa gửi/nhận mã OTP.";
                return;
            }
            if (DateTime.UtcNow > _otpExpiresAtUtc)
            {
                IsEmailVerified = false;
                OtpStatus = "Mã OTP đã hết hạn. Vui lòng gửi lại.";
                return;
            }
            if (!Regex.IsMatch(OtpCodeInput ?? "", @"^\d{6}$"))
            {
                IsEmailVerified = false;
                OtpStatus = "Mã OTP phải gồm 6 chữ số.";
                return;
            }

            if (string.Equals((OtpCodeInput ?? string.Empty).Trim(), _otpSecret ?? string.Empty, StringComparison.Ordinal))
            {
                // THÀNH CÔNG: chỉ bật cờ, KHÔNG set OtpStatus trùng với label xanh
                IsEmailVerified = true;
                OtpStatus = ""; // để ẩn dòng trạng thái xám
            }
            else
            {
                IsEmailVerified = false;
                OtpStatus = "Mã OTP không đúng.";
            }
        }


        private static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            return Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private void SavePrefs()
        {
            try
            {
                // Merge-save to preserve other fields like SelectedDifficulty
                var existing = UserPrefsStore.Load() ?? new UserPrefs();
                if (RememberLogin)
                {
                    existing.RememberLogin = true;
                    existing.LastEmail = LoginEmail ?? "";
                }
                else
                {
                    existing.RememberLogin = false;
                    existing.LastEmail = "";
                }
                UserPrefsStore.Save(existing);
            }
            catch { }
        }
    }
}
