using System.Windows;

namespace VuaTiengViet.Views
{
    public partial class SuccessPopup : Window
    {
        public SuccessPopup(string message = "Đăng ký thành công!")
        {
            InitializeComponent();
            MessageText.Text = message;
            
            // Auto close after 3 seconds
            var timer = new System.Windows.Threading.DispatcherTimer();
            timer.Interval = System.TimeSpan.FromSeconds(3);
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                this.Close();
            };
            timer.Start();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}