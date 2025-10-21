using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using VuaTiengViet.Services;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace VuaTiengViet.Admin
{
    /// <summary>
    /// Interaction logic for AdminPanelWindow.xaml
    /// </summary>
    public partial class AdminPanelWindow : Window
    {
        public AdminPanelWindow()
        {
            InitializeComponent();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            // KHÔNG gọi Application.Current.Shutdown();
            // KHÔNG đóng Owner.
            Close();
        }

        private void ManageUsers_Click(object sender, RoutedEventArgs e)
        {
            // Dùng NavigationService để gom try/catch + log, trung tâm theo Owner
            NavigationService.SafeShowDialog(this, new ManageUser(), centerOwner: true);
        }

        private void ManageQuestions_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.SafeShowDialog(this, new ManageQuestions(), centerOwner: true);
        }
    }
}
