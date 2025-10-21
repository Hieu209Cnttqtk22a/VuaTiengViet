using System;
using System.Windows;

namespace VuaTiengViet.Services
{
    /// <summary>
    /// Nhóm hàm điều hướng an toàn, gom try/catch + log + thiết lập Owner/CenterOwner.
    /// Mục tiêu: giảm lặp code và hạn chế crash UI khi Show/ShowDialog lỗi.
    /// Không thay đổi mô hình MVVM hiện tại; chỉ là tiện ích nhẹ, dùng dần từng nơi.
    /// </summary>
    public static class NavigationService
    {
        /// <summary>
        /// Hiển thị cửa sổ con dạng modal (ShowDialog) với Owner/CenterOwner, tùy chọn khớp kích thước Owner.
        /// Trả về true nếu mở thành công, false nếu bắt lỗi (đã log và hiện thông báo thân thiện cho người dùng nếu có thể).
        /// </summary>
        public static bool SafeShowDialog(Window owner, Window child, bool centerOwner = true, bool matchOwnerSize = false)
        {
            try
            {
                if (owner != null)
                {
                    child.Owner = owner;
                    if (centerOwner)
                        child.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    if (matchOwnerSize)
                    {
                        // Dùng ActualWidth/Height để khớp kích thước hiển thị hiện tại
                        child.Width = owner.ActualWidth > 0 ? owner.ActualWidth : owner.Width;
                        child.Height = owner.ActualHeight > 0 ? owner.ActualHeight : owner.Height;
                    }
                }

                child.ShowDialog();
                return true;
            }
            catch (Exception ex)
            {
                try { DebugLog.Error($"SafeShowDialog: mở {child?.GetType().Name} thất bại", ex); } catch { }
                try { MessageBox.Show(owner ?? child, $"Không thể mở cửa sổ:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error); } catch { }
                return false;
            }
        }

        /// <summary>
        /// Hiển thị cửa sổ dạng non-modal (Show). Trả về true nếu thành công.
        /// </summary>
        public static bool SafeShow(Window child)
        {
            try
            {
                child.Show();
                return true;
            }
            catch (Exception ex)
            {
                try { DebugLog.Error($"SafeShow: mở {child?.GetType().Name} thất bại", ex); } catch { }
                try { MessageBox.Show(child, $"Không thể mở cửa sổ:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error); } catch { }
                return false;
            }
        }
    }
}
