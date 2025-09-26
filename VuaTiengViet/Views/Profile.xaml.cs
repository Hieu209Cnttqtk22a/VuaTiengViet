using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using VuaTiengViet.ViewModels;
using VuaTiengViet.DomainModels;

namespace VuaTiengViet.Views
{
    public partial class Profile : Window
    {
        private ProfileViewModel? _vm;
        private bool _pwVisible = false;
        private TextBox? _pwPlainBox;

        public Profile()
        {
            InitializeComponent(); // for designer
        }

        public Profile(string currentEmail) : this()
        {
            _vm = new ProfileViewModel(currentEmail);
            DataContext = _vm;
        }

        public Profile(AuthUser user) : this(user?.Email ?? "") { }

        private void Back_Click(object sender, RoutedEventArgs e) => Close();

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (_vm == null) return;
            var pw = _pwVisible && _pwPlainBox != null ? _pwPlainBox.Text : pbNewPassword.Password; // đọc theo trạng thái hiển thị
            _vm.SavePassword(pw);
        }

        private void PwPasswordChanged(object sender, RoutedEventArgs e)
        {
            // toggle placeholder visibility for PasswordBox
            if (PwPlaceholder != null && !_pwVisible)
            {
                PwPlaceholder.Visibility = string.IsNullOrEmpty(pbNewPassword.Password)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        private void TogglePassword_Click(object sender, RoutedEventArgs e)
        {
            _pwVisible = !_pwVisible;

            // Find parent grid hosting the password input
            var parentGrid = pbNewPassword.Parent as Grid;
            if (parentGrid == null) return;

            if (_pwVisible)
            {
                // create overlay TextBox showing the password
                if (_pwPlainBox == null)
                {
                    _pwPlainBox = new TextBox
                    {
                        Margin = new Thickness(0),
                        VerticalAlignment = VerticalAlignment.Stretch,
                        HorizontalAlignment = HorizontalAlignment.Stretch
                    };
                }
                _pwPlainBox.Text = pbNewPassword.Password;

                // place TextBox in same column as PasswordBox
                Grid.SetColumn(_pwPlainBox, 0);

                if (!parentGrid.Children.Contains(_pwPlainBox))
                    parentGrid.Children.Add(_pwPlainBox);

                // hide placeholder while showing plain text
                if (PwPlaceholder != null)
                    PwPlaceholder.Visibility = Visibility.Collapsed;

                // update eye icon to slashed eye
                if (this.FindName("IconEye") is System.Windows.Shapes.Path eye)
                {
                    eye.Data = Geometry.Parse("M2,3 L22,21 M4,7 C6,4 9,2 12,2 C17,2 21,5 23,10 C22.2,12 21,13.5 19.5,14.8 M15,9 A4,4 0 0 0 9.2,9.2");
                }
            }
            else
            {
                // sync back to PasswordBox and remove overlay
                if (_pwPlainBox != null)
                {
                    pbNewPassword.Password = _pwPlainBox.Text;
                    parentGrid.Children.Remove(_pwPlainBox);
                }

                // restore eye icon
                if (this.FindName("IconEye") is System.Windows.Shapes.Path eye)
                {
                    eye.Data = Geometry.Parse("M1,10 C3,5 7,2 12,2 C17,2 21,5 23,10 C21,15 17,18 12,18 C7,18 3,15 1,10 Z M12,6 A4,4 0 1 0 12,14 A4,4 0 1 0 12,6 Z");
                }

                // update placeholder back depending on content
                if (PwPlaceholder != null)
                {
                    PwPlaceholder.Visibility = string.IsNullOrEmpty(pbNewPassword.Password)
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                }
            }
        }

    }
}
