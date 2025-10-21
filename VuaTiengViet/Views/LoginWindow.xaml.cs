using System.Windows;
using System.Windows.Media;
using VuaTiengViet.DomainModels;
using VuaTiengViet.ViewModels;
using VuaTiengViet.Services;

namespace VuaTiengViet.Views
{
    public partial class LoginWindow : Window
    {
        private readonly LoginViewModel _vm;
        private RecoveryPassword? _recoveryWindow;

        public LoginWindow()
        {
            VuaTiengViet.Services.DebugLog.Info("LoginWindow ctor");
            InitializeComponent();

            _vm = new LoginViewModel();
            DataContext = _vm;

            _vm.LoginSucceeded += OnLoginSucceeded;

            // Recovery password handling
            _vm.RecoveryRequested += () =>
            {
                // Ngăn mở nhiều recovery window
                if (_recoveryWindow != null && _recoveryWindow.IsLoaded)
                {
                    _recoveryWindow.Activate();
                    return;
                }

                this.Hide();
                _recoveryWindow = new RecoveryPassword();
                
                // Xử lý khi recovery window đóng
                _recoveryWindow.Closed += (s, e) =>
                {
                    _recoveryWindow = null;
                    this.Show();
                    this.Activate();
                    // Reset to Sign In tab
                    ShowSignInForm();
                };
                
                NavigationService.SafeShow(_recoveryWindow);
            };

            _vm.RegistrationSucceeded += msg =>
            {
                // Show custom success popup
                var popup = new SuccessPopup(msg) { Owner = this };
                NavigationService.SafeShowDialog(this, popup, centerOwner: true);
                
                // Reset register form
                _vm.ResetRegisterForm();
                // Switch to Sign In tab after successful registration
                ShowSignInForm();
            };
        }

        private void SignInTab_Click(object sender, RoutedEventArgs e)
        {
            ShowSignInForm();
        }

        private void SignUpTab_Click(object sender, RoutedEventArgs e)
        {
            ShowSignUpForm();
        }

        private void ShowSignInForm()
        {
            // Reset register form when switching to login
            if (_vm != null)
            {
                _vm.ResetRegisterForm();
            }
            
            // Update tab buttons
            SignInTab.Style = (Style)FindResource("ActiveTabButton");
            SignUpTab.Style = (Style)FindResource("TabButton");

            // Move tab indicator
            TabIndicator.SetValue(System.Windows.Controls.Grid.ColumnProperty, 0);

            // Show/hide forms
            SignInForm.Visibility = Visibility.Visible;
            SignUpForm.Visibility = Visibility.Collapsed;
        }

        private void ShowSignUpForm()
        {
            // Update tab buttons
            SignInTab.Style = (Style)FindResource("TabButton");
            SignUpTab.Style = (Style)FindResource("ActiveTabButton");

            // Move tab indicator
            TabIndicator.SetValue(System.Windows.Controls.Grid.ColumnProperty, 1);

            // Show/hide forms
            SignInForm.Visibility = Visibility.Collapsed;
            SignUpForm.Visibility = Visibility.Visible;
        }

        private void OnLoginSucceeded(AuthUser user, PlayerData pdata)
        {
            VuaTiengViet.Services.DebugLog.Info($"Login succeeded for {user?.Email}");
            if (user == null || pdata == null)
            {
                VuaTiengViet.Services.DebugLog.Error("LoginSucceeded received null user or pdata; aborting navigation.");
                MessageBox.Show(this, "Đăng nhập không hợp lệ. Vui lòng thử lại.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Application.Current.Properties["PlayerProfile"] = pdata;
            Application.Current.Properties["IsAdmin"] = user.IsAdmin;

            var menu = new UserMenuWindow(user, pdata) { Owner = this };

            Hide();
            VuaTiengViet.Services.DebugLog.Info("Showing UserMenuWindow");
            // Dùng NavigationService để gom try/catch + log, tránh crash giao diện
            if (!NavigationService.SafeShow(menu))
            {
                // Nếu mở menu thất bại, phục hồi UI đăng nhập
                Show();
                Activate();
                return;
            }

            menu.Closed += (_, __) =>
            {
                VuaTiengViet.Services.DebugLog.Info($"UserMenuWindow closed. WasLogout={menu.WasLogout}");
                if (menu.WasLogout)
                {
                    Application.Current.Properties["PlayerProfile"] = null;
                    Application.Current.Properties["IsAdmin"] = null;

                    _vm.Reset();
                    Show();
                    Activate();
                }
                else
                {
                    Application.Current.Shutdown();
                }
            };
        }
    }
}
