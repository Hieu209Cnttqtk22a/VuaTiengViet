using System.Windows;
using VuaTiengViet.DomainModels;
using VuaTiengViet.ViewModels;

namespace VuaTiengViet.Views
{
    public partial class LoginWindow : Window
    {
        private readonly LoginViewModel _vm;

        public LoginWindow()
        {
            VuaTiengViet.Services.DebugLog.Info("LoginWindow ctor");
            InitializeComponent();

            _vm = new LoginViewModel();
            DataContext = _vm;

            _vm.LoginSucceeded += OnLoginSucceeded;

            // Ẩn "card" login khi mở khôi phục mật khẩu
            _vm.RecoveryRequested += () =>
            {
                this.Hide(); // ẩn hẳn login UI
                try
                {
                    var dlg = new RecoveryPassword
                    {
                        Owner = this,
                        ShowInTaskbar = false,
                        WindowStartupLocation = WindowStartupLocation.CenterScreen
                    };

                    // Nếu người dùng bấm "Đăng nhập ngay" ở dialog → DialogResult = true
                    bool? back = dlg.ShowDialog();
                }
                finally
                {
                    this.Show();        // mở lại UI đăng nhập
                    this.Activate();
                    _vm.SelectedTabIndex = 0; // quay về tab "Đăng nhập"
                }
            };



            _vm.RegistrationSucceeded += msg =>
            {
                MessageBox.Show(this, msg, "Đăng ký", MessageBoxButton.OK, MessageBoxImage.Information);
                _vm.SelectedTabIndex = 0;
            };
        }

        private void OpenRegister_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            // Mở cửa sổ đăng ký riêng, dùng chung ViewModel để tái sử dụng logic OTP/đăng ký
            VuaTiengViet.Services.DebugLog.Info("OpenRegister_Click invoked");
            var reg = new RegisterWindow(_vm);
            // Để Register có icon trên taskbar khi Login bị ẩn: không gán Owner, hiển thị như top-level window
            reg.ShowInTaskbar = true;
            reg.WindowStartupLocation = WindowStartupLocation.CenterScreen;

            Hide();
            try
            {
                VuaTiengViet.Services.DebugLog.Info("Showing RegisterWindow (dialog)");
                reg.ShowDialog();
                VuaTiengViet.Services.DebugLog.Info("RegisterWindow closed");
            }
            catch (System.Exception ex)
            {
                VuaTiengViet.Services.DebugLog.Error("RegisterWindow.ShowDialog threw", ex);
                throw;
            }
            finally
            {
                Show();
                Activate();
                _vm.SelectedTabIndex = 0;
            }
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
            menu.Show();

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
