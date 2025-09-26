using System.Windows;
using VuaTiengViet.ViewModels;

namespace VuaTiengViet.Views
{
    public partial class RegisterWindow : Window
    {
        private readonly LoginViewModel _vm;
        public RegisterWindow(LoginViewModel vm)
        {
            InitializeComponent();
            _vm = vm; // dùng chung VM để tái sử dụng logic đăng ký/OTP
            DataContext = _vm;
            VuaTiengViet.Services.DebugLog.Info("RegisterWindow ctor (DataContext set)");
        }

        private void BackToLogin_Click(object sender, RoutedEventArgs e)
        {
            // Đóng Register để quay về Login (chủ sở hữu sẽ show lại)
            this.Close();
        }
    }
}
