# LoginViewModel.cs

## Mục đích
ViewModel chính quản lý authentication flow trong game VuaTiengViet. Xử lý:
- **Login/Authentication**: Đăng nhập bằng email/username và password
- **User Registration**: Đăng ký tài khoản mới với OTP verification
- **Email OTP**: Gửi và xác minh mã OTP qua email
- **Password Recovery**: Navigation đến recovery workflow
- **Remember Login**: Persistent user preferences
- **Tab Management**: Chuyển đổi giữa Login và Register tabs

## Namespace và Dependencies
```csharp
namespace VuaTiengViet.ViewModels
using VuaTiengViet.Services;      // AuthStore, PlayerDataStore, EmailOtpSender
using VuaTiengViet.DomainModels;  // AuthUser, PlayerData
using System.Windows.Threading;   // DispatcherTimer cho OTP countdown
```

## Architecture Pattern: MVVM

### INotifyPropertyChanged Implementation
```csharp
public event PropertyChangedEventHandler? PropertyChanged;
void Raise([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
void Requery() => CommandManager.InvalidateRequerySuggested();
```

**Đặc điểm:**
- Auto property name detection với `[CallerMemberName]`
- Centralized command requery cho dependent properties
- Thread-safe event raising

### Service Dependencies
```csharp
private readonly AuthStore _auth = new();
private readonly PlayerDataStore _players = new();
```

**Service Integration:**
- `AuthStore`: Authentication operations (login, register, validation)
- `PlayerDataStore`: Game profile management sau successful auth

## UI State Management

### 1. Tab System
```csharp
public int SelectedTabIndex { get; set; }    // 0=Login, 1=Register
public bool IsLoginTab => SelectedTabIndex == 0;
public bool IsRegisterTab => SelectedTabIndex == 1;

public ICommand SetTabCommand => new RelayCommand(o =>
{
    if (int.TryParse(o?.ToString(), out var idx)) SelectedTabIndex = idx;
    else if (o?.ToString() == "Login") SelectedTabIndex = 0;
    else if (o?.ToString() == "Register") SelectedTabIndex = 1;
});
```

**XAML Binding:**
```xml
<TabControl SelectedIndex="{Binding SelectedTabIndex}">
    <TabItem Header="Đăng nhập" Visibility="{Binding IsLoginTab, Converter={StaticResource BoolToVisibility}}"/>
    <TabItem Header="Đăng ký" Visibility="{Binding IsRegisterTab, Converter={StaticResource BoolToVisibility}}"/>
</TabControl>
```

### 2. Login State Properties
```csharp
public string LoginEmail { get; set; } = "";
public string LoginPassword { get; set; } = "";
public string LoginStatus { get; set; } = "";          // Status messages
public bool RememberLogin { get; set; } = false;        // Persistent setting
```

**Remember Login Integration:**
```csharp
private set { 
    _rememberLogin = value; 
    Raise(); 
    SavePrefs();  // Auto-save to playerprefs.json
}
```

### 3. Registration State Properties
```csharp
public string RegUserName { get; set; } = "";
public string RegEmail { get; set; } = "";
public string RegPassword { get; set; } = "";
public string RegConfirmPassword { get; set; } = "";
public string RegisterStatus { get; set; } = "";
public bool AcceptTerms { get; set; } = false;
```

**Email Change Behavior:**
```csharp
set
{
    if (_regEmail == value) return;
    _regEmail = value;

    // Reset OTP state khi đổi email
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
```

## OTP (One-Time Password) System

### OTP State Management
```csharp
public string OtpCodeInput { get; set; } = "";
public bool IsEmailVerified { get; private set; } = false;
public string OtpStatus { get; private set; } = "";
public string SendOtpButtonText { get; private set; } = "Gửi OTP";
public bool HasOtpSent { get; private set; } = false;

private int _resendSeconds = 0;
public bool CanSendOtp => _resendSeconds <= 0 && IsValidEmail(RegEmail);
```

### OTP Generation và Security
```csharp
private string? _otpSecret;
private DateTime _otpExpiresAtUtc;

private string GenerateOtpCode()
{
    using var rng = RandomNumberGenerator.Create();
    var bytes = new byte[4];
    rng.GetBytes(bytes);
    var code = (BitConverter.ToUInt32(bytes, 0) % 900000 + 100000).ToString();
    return code;  // 6-digit numeric code
}
```

**OTP Lifecycle:**
1. **Generation**: Cryptographically secure 6-digit code
2. **Storage**: Temporary in-memory storage (`_otpSecret`)
3. **Expiration**: 5-minute time window (`_otpExpiresAtUtc`)
4. **Verification**: Exact match + time validation
5. **Cleanup**: Auto-clear sau verification

### Send OTP Workflow
```csharp
public ICommand SendOtpCommand => new RelayCommand(async _ => await SendOtpAsync(), _ => CanSendOtp);

private async Task SendOtpAsync()
{
    try
    {
        // 1. Validate email format
        if (!IsValidEmail(RegEmail))
        {
            OtpStatus = "Email không hợp lệ";
            return;
        }

        // 2. Check SMTP configuration
        if (!EmailOtpSender.IsConfigured())
        {
            OtpStatus = "Hệ thống email chưa được cấu hình";
            return;
        }

        // 3. Generate OTP
        _otpSecret = GenerateOtpCode();
        _otpExpiresAtUtc = DateTime.UtcNow.AddMinutes(5);

        // 4. Send email (async)
        await EmailOtpSender.SendOtpAsync(RegEmail, _otpSecret);

        // 5. Start countdown timer
        HasOtpSent = true;
        OtpStatus = "OTP đã được gửi đến email của bạn";
        StartResendCountdown(30); // 30 seconds cooldown

    }
    catch (Exception ex)
    {
        OtpStatus = $"Lỗi gửi OTP: {ex.Message}";
        DebugLog.Error($"SendOTP failed: {ex}");
    }
}
```

### OTP Verification
```csharp
public ICommand VerifyOtpCommand => new RelayCommand(_ => VerifyOtp(), _ => !string.IsNullOrWhiteSpace(OtpCodeInput));

private void VerifyOtp()
{
    try
    {
        // 1. Format validation
        if (OtpCodeInput.Length != 6 || !OtpCodeInput.All(char.IsDigit))
        {
            OtpStatus = "OTP phải là 6 chữ số";
            return;
        }

        // 2. Expiration check
        if (DateTime.UtcNow > _otpExpiresAtUtc)
        {
            OtpStatus = "OTP đã hết hạn. Vui lòng gửi lại";
            return;
        }

        // 3. Code verification
        if (OtpCodeInput == _otpSecret)
        {
            IsEmailVerified = true;
            OtpStatus = "Email đã được xác minh thành công!";
            OtpCodeInput = "";
        }
        else
        {
            OtpStatus = "Mã OTP không đúng";
        }
    }
    catch (Exception ex)
    {
        OtpStatus = $"Lỗi xác minh OTP: {ex.Message}";
        DebugLog.Error($"VerifyOTP failed: {ex}");
    }
}
```

## Authentication Commands

### 1. Login Command
```csharp
public ICommand LoginCommand => new RelayCommand(async _ => await LoginAsync(), _ => CanLogin);
public bool CanLogin => !string.IsNullOrWhiteSpace(LoginEmail) && !string.IsNullOrWhiteSpace(LoginPassword);
```

**Login Workflow:**
```csharp
private async Task LoginAsync()
{
    try
    {
        LoginStatus = "Đang đăng nhập...";

        // 1. Background authentication
        var authUser = await Task.Run(() => _auth.AuthenticateByEmail(LoginEmail.Trim(), LoginPassword));
        
        if (authUser == null)
        {
            LoginStatus = "Email hoặc mật khẩu không đúng";
            return;
        }

        // 2. Load/create player profile
        var playerData = await Task.Run(() => _players.GetOrCreate(authUser.Email, authUser.Username));

        // 3. Save preferences
        if (RememberLogin)
        {
            SavePrefs();
        }

        // 4. Success notification
        LoginStatus = "Đăng nhập thành công!";
        OnLoginSucceeded?.Invoke(authUser, playerData);

    }
    catch (Exception ex)
    {
        LoginStatus = $"Lỗi đăng nhập: {ex.Message}";
        DebugLog.Error($"Login failed: {ex}");
    }
}
```

### 2. Register Command
```csharp
public ICommand RegisterCommand => new RelayCommand(async _ => await RegisterAsync(), _ => CanRegister);

public bool CanRegister =>
    IsEmailVerified &&                                    // OTP verified
    !string.IsNullOrWhiteSpace(RegUserName) &&           // Username provided
    !string.IsNullOrWhiteSpace(RegPassword) &&           // Password provided
    RegPassword.Length >= 8 &&                           // Password strength
    RegPassword == RegConfirmPassword &&                  // Password confirmation
    AcceptTerms;                                          // Terms accepted
```

**Registration Workflow:**
```csharp
private async Task RegisterAsync()
{
    try
    {
        DebugLog.Info($"Starting registration for user: {RegUserName}, email: {RegEmail}");
        RegisterStatus = "Đang đăng ký...";

        // 1. Validation check
        if (!CanRegister)
        {
            RegisterStatus = "Vui lòng hoàn thành tất cả thông tin bắt buộc";
            return;
        }

        // 2. Duplicate check (background)
        var duplicateCheck = await Task.Run(() => new
        {
            UsernameExists = _auth.UsernameExists(RegUserName),
            EmailExists = _auth.EmailExists(RegEmail)
        });

        if (duplicateCheck.UsernameExists)
        {
            RegisterStatus = "Tên người dùng đã tồn tại";
            return;
        }

        if (duplicateCheck.EmailExists)
        {
            RegisterStatus = "Email đã được đăng ký";
            return;
        }

        // 3. Create auth user
        var success = await Task.Run(() => _auth.TryAddUser(new AuthUser
        {
            Username = RegUserName.Trim(),
            Email = RegEmail.Trim(),
            Password = RegPassword,
            IsAdmin = false
        }, out var errorCode));

        if (!success)
        {
            RegisterStatus = $"Đăng ký thất bại: {errorCode}";
            return;
        }

        // 4. Create player profile
        await Task.Run(() => _players.GetOrCreate(RegEmail.Trim(), RegUserName.Trim()));

        // 5. Success flow
        RegisterStatus = "Đăng ký thành công!";
        
        // Switch to login tab với pre-filled email
        SelectedTabIndex = 0;
        LoginEmail = RegEmail;
        
        OnRegistrationSucceeded?.Invoke();
        ResetRegisterForm();

    }
    catch (Exception ex)
    {
        RegisterStatus = $"Lỗi đăng ký: {ex.Message}";
        DebugLog.Error($"Registration failed: {ex}");
    }
}
```

## Event System

### Custom Events
```csharp
public event Action<AuthUser, PlayerData>? OnLoginSucceeded;
public event Action? OnRegistrationSucceeded;
public event Action? OnRecoveryRequested;
```

**Usage trong LoginWindow.xaml.cs:**
```csharp
viewModel.OnLoginSucceeded += (authUser, playerData) =>
{
    Application.Current.Properties["CurrentUser"] = authUser;
    Application.Current.Properties["PlayerData"] = playerData;
    
    var userMenu = new UserMenuWindow();
    userMenu.Show();
    this.Close();
};
```

## Utility Methods

### 1. Email Validation
```csharp
private static bool IsValidEmail(string email)
{
    if (string.IsNullOrWhiteSpace(email)) return false;
    
    try
    {
        var regex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase);
        return regex.IsMatch(email);
    }
    catch
    {
        return false;
    }
}
```

### 2. Countdown Timer System
```csharp
private DispatcherTimer? _countdownTimer;

private void StartResendCountdown(int seconds)
{
    _resendSeconds = seconds;
    UpdateSendButtonText();

    _countdownTimer?.Stop();
    _countdownTimer = new DispatcherTimer
    {
        Interval = TimeSpan.FromSeconds(1)
    };
    
    _countdownTimer.Tick += (s, e) =>
    {
        _resendSeconds--;
        UpdateSendButtonText();
        
        if (_resendSeconds <= 0)
        {
            _countdownTimer.Stop();
            Raise(nameof(CanSendOtp));
            Requery();
        }
    };
    
    _countdownTimer.Start();
}

private void UpdateSendButtonText()
{
    SendOtpButtonText = _resendSeconds > 0 ? $"Gửi lại ({_resendSeconds}s)" : "Gửi OTP";
}
```

### 3. State Management
```csharp
public void Reset()
{
    LoginEmail = "";
    LoginPassword = "";
    LoginStatus = "";
    RememberLogin = false;
    ResetRegisterForm();
}

public void ResetRegisterForm()
{
    RegUserName = "";
    RegEmail = "";
    RegPassword = "";
    RegConfirmPassword = "";
    RegisterStatus = "";
    AcceptTerms = false;
    
    // Reset OTP state
    IsEmailVerified = false;
    HasOtpSent = false;
    OtpCodeInput = "";
    OtpStatus = "";
    _otpSecret = null;
    _otpExpiresAtUtc = DateTime.MinValue;
    
    _countdownTimer?.Stop();
    _resendSeconds = 0;
    SendOtpButtonText = "Gửi OTP";
}
```

## Persistence Layer

### UserPrefs Integration
```csharp
private void SavePrefs()
{
    try
    {
        var store = new UserPrefsStore();
        var prefs = store.Load();
        
        prefs.RememberLogin = RememberLogin;
        if (RememberLogin)
        {
            prefs.SavedLoginEmail = LoginEmail;
        }
        else
        {
            prefs.SavedLoginEmail = "";
        }
        
        store.Save(prefs);
    }
    catch (Exception ex)
    {
        DebugLog.Error($"SavePrefs failed: {ex}");
    }
}

public void LoadPrefs()
{
    try
    {
        var store = new UserPrefsStore();
        var prefs = store.Load();
        
        RememberLogin = prefs.RememberLogin;
        if (RememberLogin && !string.IsNullOrWhiteSpace(prefs.SavedLoginEmail))
        {
            LoginEmail = prefs.SavedLoginEmail;
        }
    }
    catch (Exception ex)
    {
        DebugLog.Error($"LoadPrefs failed: {ex}");
    }
}
```

## Security Considerations

### 1. OTP Security
- **Cryptographically secure** random generation
- **Time-limited expiration** (5 minutes)
- **Single-use** validation (cleared after verification)
- **Rate limiting** với countdown timer

### 2. Password Handling
- **Minimum length** requirement (8 characters)
- **Confirmation matching** validation
- **Plain text storage** ⚠️ (future enhancement needed)

### 3. Input Validation
- **Email format** validation với regex
- **SQL injection protection** qua parameterized queries
- **XSS prevention** trong status messages

## Performance Optimizations

### 1. Async Operations
```csharp
// Background thread operations
var authUser = await Task.Run(() => _auth.AuthenticateByEmail(email, password));
var playerData = await Task.Run(() => _players.GetOrCreate(email, username));
```

### 2. Command Dependency Optimization
```csharp
// Efficient property change notifications
set { 
    _value = value; 
    Raise(); 
    Raise(nameof(CanRegister));  // Dependent property
    Requery();                   // Command state update
}
```

## Testing Scenarios

### Unit Test Cases
```csharp
[Test] public void CanLogin_ValidInputs_ReturnsTrue()
[Test] public void CanRegister_AllRequirementsMet_ReturnsTrue()
[Test] public void RegEmail_Changed_ResetsOtpState()
[Test] public void VerifyOtp_CorrectCode_SetsEmailVerified()
[Test] public void VerifyOtp_ExpiredCode_ShowsError()
[Test] public void LoginAsync_ValidCredentials_FiresSuccessEvent()
```

### Integration Tests
- OTP email delivery và verification flow
- Database integration với AuthStore/PlayerDataStore
- Error handling với network failures
- Concurrent user registration scenarios

## Future Enhancements

### 1. Security Improvements
```csharp
// Password hashing
public string HashPassword(string password) => BCrypt.Net.BCrypt.HashPassword(password);

// Two-factor authentication
public async Task<bool> SendSmsOtp(string phoneNumber)

// Account lockout sau multiple failed attempts
public class AccountLockoutManager
```

### 2. Enhanced Validation
```csharp
// Password strength meter
public enum PasswordStrength { Weak, Medium, Strong, VeryStrong }

// Real-time email validation
public async Task<bool> ValidateEmailDomain(string email)

// Username availability check while typing
public async Task<bool> CheckUsernameAvailability(string username)
```

### 3. UX Improvements
```csharp
// Social login integration
public async Task<AuthUser> LoginWithGoogle()
public async Task<AuthUser> LoginWithFacebook()

// Progressive registration
public class RegistrationWizard

// Auto-save draft registration data
public class DraftRegistrationManager
```