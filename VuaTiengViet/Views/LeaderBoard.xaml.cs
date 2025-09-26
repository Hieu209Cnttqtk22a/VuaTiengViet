using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using VuaTiengViet.ViewModels;

namespace VuaTiengViet.Views
{
    public partial class LeaderBoard : Window
    {
        public LeaderBoard()
        {
            try
            {
                InitializeComponent();
                DataContext = new LeaderBoardViewModel();
            }
            catch (Exception ex)
            {
                VuaTiengViet.Services.DebugLog.Error("LeaderBoard ctor failed", ex);
                throw;
            }
        }

        // Removed Loaded handler that resized and re-centered to avoid flicker.

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            // Trở về cửa sổ gọi (Owner) nếu có
            if (Owner != null)
            {
                Owner.Show();
                Close();
            }
            else
            {
                Close();
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                DataContext = new LeaderBoardViewModel();
            }
            catch (Exception ex)
            {
                VuaTiengViet.Services.DebugLog.Error("LeaderBoard refresh failed", ex);
            }
        }

        // # rank cho từng hàng
        private void RankCell_Loaded(object sender, RoutedEventArgs e)
        {
            var tb = (TextBlock)sender;
            var row = FindParent<DataGridRow>(tb);
            if (row != null)
            {
                int idx = row.GetIndex(); // 0-based
                // Only show numeric rank for positions >= 4 (index >= 3)
                if (idx >= 3)
                {
                    tb.Visibility = Visibility.Visible;
                    tb.Text = (idx + 1).ToString();
                }
                else
                {
                    // Hide numeric label for top 1-3
                    tb.Visibility = Visibility.Collapsed;
                }
            }
        }

        private void LeaderGrid_Loaded(object sender, RoutedEventArgs e) => RefreshRanks();
        private void LeaderGrid_LayoutUpdated(object? sender, EventArgs e) => RefreshRanks();

        private void RefreshRanks()
        {
            // Cập nhật số thứ tự theo vị trí hiển thị hiện tại
            for (int i = 0; i < LeaderGrid.Items.Count; i++)
            {
                var row = LeaderGrid.ItemContainerGenerator.ContainerFromIndex(i) as DataGridRow;
                if (row == null) continue; // có thể chưa được ảo hoá
                if (LeaderGrid.Columns.Count == 0) continue;

                // Find the RankText TextBlock inside the cell template
                var cell = LeaderGrid.Columns[0].GetCellContent(row);
                if (cell != null)
                {
                    var rankText = FindChild<TextBlock>(cell, "RankText");
                    if (rankText != null) rankText.Text = (i + 1).ToString();

                    // Update badge visuals based on index (0-based)
                    var badgeHost = FindChild<Grid>(cell, "BadgeHost");
                    var badge = FindChild<Ellipse>(cell, "Badge");
                    var badgeIcon = FindChild<TextBlock>(cell, "BadgeIcon");
                    if (badgeHost != null && badge != null && badgeIcon != null)
                    {
                            // Top 1: gold trophy, no number shown
                            if (i == 0)
                            {
                                badgeHost.Visibility = Visibility.Visible;
                                Grid.SetColumnSpan(badgeHost, 2);
                                badgeHost.Margin = new Thickness(0);
                                // Top 1: hide ellipse completely (no circle), show emoji only
                                badge.Visibility = Visibility.Collapsed;
                                badge.Fill = Brushes.Transparent;
                                badge.Stroke = Brushes.Transparent;
                                badgeIcon.Text = "🏆";
                                // Force gold color for glyph in case emoji renders monochrome in WPF
                                badgeIcon.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD700"));
                                if (rankText != null) rankText.Visibility = Visibility.Collapsed;
                            }
                            // Top 2: silver trophy, no number shown
                            else if (i == 1)
                            {
                                badgeHost.Visibility = Visibility.Visible;
                                Grid.SetColumnSpan(badgeHost, 2);
                                badgeHost.Margin = new Thickness(0);
                                // transparent background like requested
                                badge.Visibility = Visibility.Collapsed;
                                badge.Fill = Brushes.Transparent;
                                badge.Stroke = Brushes.Transparent;
                                badgeIcon.Text = "🏆";
                                badgeIcon.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C0C0C0"));
                                if (rankText != null) rankText.Visibility = Visibility.Collapsed;
                            }
                            // Top 3: bronze trophy, hide number as requested (no '3')
                            else if (i == 2)
                            {
                                badgeHost.Visibility = Visibility.Visible;
                                Grid.SetColumnSpan(badgeHost, 2);
                                badgeHost.Margin = new Thickness(0);
                                // transparent background like requested
                                badge.Visibility = Visibility.Collapsed;
                                badge.Fill = Brushes.Transparent;
                                badge.Stroke = Brushes.Transparent;
                                badgeIcon.Text = "🏆";
                                badgeIcon.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CD7F32"));
                                if (rankText != null)
                                {
                                    // hide numeric label for top3 to avoid showing a literal '3'
                                    rankText.Visibility = Visibility.Collapsed;
                                }
                            }
                            // Others: hide badge, show number only
                            else
                            {
                                Grid.SetColumnSpan(badgeHost, 1);
                                badgeHost.Margin = new Thickness(0,0,8,0);
                                badgeHost.Visibility = Visibility.Collapsed; // collapse host so number centers perfectly
                                badge.Fill = Brushes.Transparent;
                                badge.Stroke = Brushes.Transparent;
                                badgeIcon.Text = string.Empty;
                                if (rankText != null)
                                {
                                    rankText.Visibility = Visibility.Visible;
                                    rankText.HorizontalAlignment = HorizontalAlignment.Center;
                                    rankText.VerticalAlignment = VerticalAlignment.Center;
                                    rankText.Text = (i + 1).ToString();
                                }
                            }
                    }
                }
            }
        }

        private static T? FindChild<T>(DependencyObject parent, string childName) where T : DependencyObject
        {
            if (parent == null) return null;

            int childrenCount = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < childrenCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T t)
                {
                    if (child is FrameworkElement fe && fe.Name == childName)
                        return t;
                }

                var result = FindChild<T>(child, childName);
                if (result != null) return result;
            }
            return null;
        }

        private static T? FindParent<T>(DependencyObject child) where T : DependencyObject
        {
            DependencyObject? parent = child;
            while (parent != null)
            {
                parent = VisualTreeHelper.GetParent(parent);
                if (parent is T t) return t;
            }
            return null;
        }
    }
}
