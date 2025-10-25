using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Threading.Tasks;
using VuaTiengViet.Admin;
using VuaTiengViet.DomainModels;
using VuaTiengViet.Services;
using VuaTiengViet.ViewModels;
using VuaTiengViet.VongViews;

namespace VuaTiengViet.Views
{
    public partial class UserMenuWindow : Window
    {
        private readonly UserMenuViewModel _vm;
        public bool WasLogout { get; private set; } = false;
        private PlayerDataStore? _playerStore;
        private RecoveryPassword? _recoveryWindow;

        // Small helper to reduce repetitive casts from FindName
        private T? Find<T>(string name) where T : class => FindName(name) as T;

        public UserMenuWindow(AuthUser user, PlayerData pdata)
        {
            DebugLog.Info("UserMenuWindow ctor start");
            try
            {
                InitializeComponent();
                DebugLog.Info("InitializeComponent completed");
            }
            catch (Exception ex)
            {
                DebugLog.Error("InitializeComponent failed", ex);
                throw;
            }

            _vm = new UserMenuViewModel(user, pdata);
            DataContext = _vm;

            _vm.PlayRequested += OnPlayRequested;
            _vm.LogoutRequested += OnLogoutRequested;
            _vm.ExitRequested += OnExitRequested;
            _vm.AdminPanelRequested += OnAdminPanelRequested;
            _vm.LeaderBoardRequested += OnLeaderBoardRequested;
            _vm.DifficultyRequested += OnDifficultyRequested;

            // NEW
            _vm.ProfileRequested += OnProfileRequested;
            _vm.RecoveryRequested += OnRecoveryRequested;

            // Player store will be created lazily on a background thread so UI isn't blocked
            DebugLog.Info("PlayerDataStore will be initialized lazily (background)");
            Task.Run(() =>
            {
                try
                {
                    _playerStore = new PlayerDataStore();
                    DebugLog.Info("PlayerDataStore created (background)");
                }
                catch (Exception ex)
                {
                    DebugLog.Error("PlayerDataStore ctor failed (background)", ex);
                }
            });

            // Refresh when this window becomes active (e.g. returned from child)
            Activated += (_, __) => { DebugLog.Info("UserMenuWindow Activated"); RefreshPlayerFromStoreAsync(); PlayEntranceAnimation(); };

            // Also play the entrance animation whenever visibility changes to visible
            IsVisibleChanged += (_, __) => { if (IsVisible) { PlayEntranceAnimation(); } };

            DebugLog.Info("UserMenuWindow ctor end");
            // Quick access: Ctrl+3 to open Vòng 3 (for testing)
            PreviewKeyDown += (s, e) =>
            {
                try
                {
                    if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control && e.Key == Key.D3)
                    {
                        var v3vm = new Vong3ViewModel();
                        try { v3vm.SetPlayerProfile(pdata); } catch { }
                        var v3 = new VongViews.Vong3(v3vm) { Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner };
                        NavigationService.SafeShowDialog(this, v3, centerOwner: true);
                        e.Handled = true;
                    }
                }
                catch { }
            };
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // On load, just play entrance animation; logo image is not used in the redesigned dashboard
            PlayEntranceAnimation();
        }

        private void PlayEntranceAnimation()
        {
            try
            {
                // Reset initial state to ensure animation always runs
                if (Find<Button>("PlayButton") is { } playBtn) playBtn.Opacity = 0;
                if (Find<Button>("LeaderboardButton") is { } lbBtn) lbBtn.Opacity = 0;
                if (Find<Button>("ProfileButton") is { } profileBtn) profileBtn.Opacity = 0;
                if (Find<Button>("DifficultyButton") is { } diffBtn) diffBtn.Opacity = 0;

                // Stop any existing storyboard instance
                var sb = TryFindResource("DashboardEntrance") as Storyboard;
                if (sb != null)
                {
                    sb = sb.Clone();
                    // Ensure target references are valid
                    // storyboard uses element names already; begin on this window
                    // Begin the storyboard on the window so it can resolve named targets
                    sb.Begin(this, true);
                }
            }
            catch (Exception ex)
            {
                DebugLog.Error("PlayEntranceAnimation failed", ex);
            }
        }

        private void OnDifficultyRequested()
        {
            // Show custom difficulty popup overlay
            try
            {
                var overlay = Find<UIElement>("DifficultyPopupOverlay");
                if (overlay != null)
                {
                    overlay.Visibility = Visibility.Visible;
                    try
                    {
                        var sbShow = TryFindResource("DifficultyPopupShow") as Storyboard;
                        if (sbShow != null)
                        {
                            sbShow = sbShow.Clone();
                            sbShow.Begin(this, true);
                        }
                    }
                    catch { }
                    // Pre-select radio based on current selection
                    var vm = _vm;
                    var rbEasy = Find<RadioButton>("RbEasy");
                    var rbNormal = Find<RadioButton>("RbNormal");
                    var rbHard = Find<RadioButton>("RbHard");
                    if (vm != null)
                    {
                        string sel = vm.SelectedDifficulty ?? "Dễ";
                        if (rbEasy != null) rbEasy.IsChecked = sel == "Dễ";
                        if (rbNormal != null) rbNormal.IsChecked = sel == "Trung Bình";
                        if (rbHard != null) rbHard.IsChecked = sel == "Khó";
                    }
                    // wire buttons (safe to wire multiple times)
                    var btnOk = Find<Button>("BtnDifficultyOk");
                    var btnCancel = Find<Button>("BtnDifficultyCancel");
                    if (btnOk != null) { btnOk.Click -= DifficultyOk_Click; btnOk.Click += DifficultyOk_Click; }
                    if (btnCancel != null) { btnCancel.Click -= DifficultyCancel_Click; btnCancel.Click += DifficultyCancel_Click; }
                }
            }
            catch (Exception ex)
            {
                DebugLog.Error("OnDifficultyRequested failed", ex);
            }
        }

        private void DifficultyCancel_Click(object? sender, RoutedEventArgs e)
        {
            var overlay = Find<UIElement>("DifficultyPopupOverlay");
            if (overlay != null)
            {
                bool startedHide = false;
                try
                {
                    var sbHide = TryFindResource("DifficultyPopupHide") as Storyboard;
                    if (sbHide != null)
                    {
                        sbHide = sbHide.Clone();
                        sbHide.Completed += (_, __) => { try { overlay.Visibility = Visibility.Collapsed; } catch { } };
                        sbHide.Begin(this, true);
                        startedHide = true;
                    }
                }
                catch { }

                if (!startedHide)
                    overlay.Visibility = Visibility.Collapsed;
            }
        }

        private void DifficultyOk_Click(object? sender, RoutedEventArgs e)
        {
            try
            {
                var vm = _vm;
                if (vm != null)
                {
                    string selected = "Dễ";
                    var rbEasy = Find<RadioButton>("RbEasy");
                    var rbNormal = Find<RadioButton>("RbNormal");
                    var rbHard = Find<RadioButton>("RbHard");
                    if (rbEasy != null && rbEasy.IsChecked == true) selected = "Dễ";
                    else if (rbNormal != null && rbNormal.IsChecked == true) selected = "Trung Bình";
                    else if (rbHard != null && rbHard.IsChecked == true) selected = "Khó";

                    vm.SelectedDifficulty = selected;

                    // Lưu vào Application.Properties để Vong1ViewModel đọc được
                    try { Application.Current.Properties["SelectedDifficulty"] = selected; } catch { }
                    // cũng lưu CurrentEmail (nếu có) để nơi khác tiện dùng
                    try { Application.Current.Properties["CurrentEmail"] = _vm.User?.Email ?? _vm.Player?.Email ?? ""; } catch { }

                    // Persist to playerprefs.json
                    try
                    {
                        var prefs = UserPrefsStore.Load();
                        prefs.SelectedDifficulty = selected;
                        UserPrefsStore.Save(prefs);
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                DebugLog.Error("DifficultyOk_Click failed", ex);
            }
            finally
            {
                var overlay = Find<UIElement>("DifficultyPopupOverlay");
                if (overlay != null)
                {
                    bool startedHide = false;
                    try
                    {
                        var sbHide = TryFindResource("DifficultyPopupHide") as Storyboard;
                        if (sbHide != null)
                        {
                            sbHide = sbHide.Clone();
                            sbHide.Completed += (_, __) => { try { overlay.Visibility = Visibility.Collapsed; } catch { } };
                            sbHide.Begin(this, true);
                            startedHide = true;
                        }
                    }
                    catch { }

                    if (!startedHide)
                        overlay.Visibility = Visibility.Collapsed;
                }
            }
        }

        // ====== LeaderBoard ======
        private void OpenLeaderBoard_Click(object sender, RoutedEventArgs e)
            => OnLeaderBoardRequested();

        private void OnLeaderBoardRequested()
        {
            DebugLog.Info("Open LeaderBoard requested");
            Hide();
            // Dùng NavigationService gom try/catch + log, khớp kích thước với menu để giữ trải nghiệm cũ
            NavigationService.SafeShowDialog(this, new LeaderBoard(), centerOwner: true, matchOwnerSize: true);
            if (!WasLogout) { Show(); Activate(); RefreshPlayerFromStoreAsync(); }
        }

        private void OnPlayRequested()
        {
            DebugLog.Info("Play requested");
            Hide();
            DebugLog.Info("Creating Vong1 window...");
            var game = new Vong1 { Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            DebugLog.Info("Vong1 window created. Showing dialog via NavigationService...");
            if (!NavigationService.SafeShowDialog(this, game, centerOwner: true))
            {
                // Ensure the menu is visible again on failure
                try { Show(); Activate(); RefreshPlayerFromStoreAsync(); } catch { }
                return;
            }
            DebugLog.Info($"Vong1 closed. ReturnToMenu={game.ReturnToMenu}, LaunchedVong2={game.LaunchedVong2}");
            if (game.LaunchedVong2)
            {
                // Vong1 launched Vong2 successfully and closed itself. Keep the application running.
            }
            else if (game.ReturnToMenu)
            {
                Show(); Activate(); RefreshPlayerFromStoreAsync();
            }
            else
            {
                // Game closed without launching V2 and didn't request return-to-menu -> terminate app
                Application.Current.Shutdown();
            }
        }

        private void OnAdminPanelRequested()
        {
            DebugLog.Info("Admin panel requested");
            Hide();
            var admin = new AdminPanelWindow { Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            // Khớp kích thước với menu như các UI khác để tránh cảm giác full-screen
            NavigationService.SafeShowDialog(this, admin, centerOwner: true, matchOwnerSize: true);
            if (!WasLogout) { Show(); Activate(); RefreshPlayerFromStoreAsync(); }
        }

        // ====== Profile ======
        private void OnProfileRequested()
        {
            DebugLog.Info("Profile requested");
            Hide();

            // Truyền trực tiếp AuthUser đang đăng nhập; thêm bảo vệ null để tránh crash ngoài ý muốn
            if (_vm.User == null)
            {
                try { MessageBox.Show(this, "Không có thông tin người dùng để mở Hồ sơ.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information); } catch { }
                if (!WasLogout) { Show(); Activate(); }
                return;
            }
            var profile = new Profile(_vm.User)
            {
                Owner = this,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };

            // (Không bắt buộc) set session để nơi khác dùng
            Application.Current.Properties["CurrentEmail"] = _vm.User?.Email ?? _vm.Player?.Email ?? "";

            NavigationService.SafeShowDialog(this, profile, centerOwner: true);

            if (!WasLogout) { Show(); Activate(); RefreshPlayerFromStoreAsync(); }
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            // Hủy đăng ký event để giảm nguy cơ giữ tham chiếu nếu VM bị dùng lại ở nơi khác
            try
            {
                _vm.PlayRequested -= OnPlayRequested;
                _vm.LogoutRequested -= OnLogoutRequested;
                _vm.ExitRequested -= OnExitRequested;
                _vm.AdminPanelRequested -= OnAdminPanelRequested;
                _vm.LeaderBoardRequested -= OnLeaderBoardRequested;
                _vm.DifficultyRequested -= OnDifficultyRequested;
                _vm.ProfileRequested -= OnProfileRequested;
                _vm.RecoveryRequested -= OnRecoveryRequested;
            }
            catch { }
        }

        // ====== Recovery ======
        private void OnRecoveryRequested()
        {
            DebugLog.Info("Recovery requested");
            
            // Ngăn mở nhiều recovery window
            if (_recoveryWindow != null && _recoveryWindow.IsLoaded)
            {
                _recoveryWindow.Activate();
                return;
            }

            Hide();
            _recoveryWindow = new RecoveryPassword();
            
            // Xử lý khi recovery window đóng
            _recoveryWindow.Closed += (s, e) =>
            {
                _recoveryWindow = null;
                if (!WasLogout) 
                { 
                    Show(); 
                    Activate(); 
                    RefreshPlayerFromStoreAsync(); 
                }
            };
            
            NavigationService.SafeShow(_recoveryWindow);
        }

        private void OnLogoutRequested()
        {
            DebugLog.Info("Logout requested");
            WasLogout = true;
            Close();
        }

        private void OnExitRequested() => Application.Current.Shutdown();

        private async void RefreshPlayerFromStoreAsync()
        {
            try
            {
                DebugLog.Info("RefreshPlayerFromStoreAsync start");
                var email = _vm.User?.Email ?? _vm.Player?.Email;
                if (string.IsNullOrWhiteSpace(email)) return;

                // Ensure _playerStore is available; wait briefly if it's still being created
                var attempts = 0;
                while (_playerStore == null && attempts < 10)
                {
                    await Task.Delay(80);
                    attempts++;
                }
                if (_playerStore == null)
                {
                    DebugLog.Info("RefreshPlayerFromStoreAsync: player store not available");
                    return;
                }

                // Run DB access off UI thread
                var updated = await Task.Run(() => _playerStore!.GetByEmail(email));
                if (updated != null)
                {
                    // compute rank off-UI thread
                    var rankTask = Task.Run(() =>
                    {
                        try
                        {
                            var all = _playerStore!.LoadAll();
                            var ordered = all.OrderByDescending(p => p.HighestScore).ThenBy(p => p.UpdatedUtc).ToList();
                            var idx = ordered.FindIndex(p => string.Equals(p.Email, updated.Email, StringComparison.OrdinalIgnoreCase));
                            return idx >= 0 ? idx + 1 : 0;
                        }
                        catch (Exception ex)
                        {
                            DebugLog.Error("RefreshPlayerFromStoreAsync: rank compute failed (background)", ex);
                            return 0;
                        }
                    });

                    var rank = await rankTask;

                    // Marshal updates back to UI thread
                    Dispatcher.Invoke(() =>
                    {
                        _vm.RefreshFrom(updated);
                        Application.Current.Properties["PlayerProfile"] = updated;
                        _vm.SetRank(rank);
                    });

                    DebugLog.Info($"RefreshPlayerFromStoreAsync: computed rank={rank} for {email}");
                }
                DebugLog.Info("RefreshPlayerFromStoreAsync end");
            }
            catch (Exception ex)
            {
                DebugLog.Error("RefreshPlayerFromStoreAsync unexpected error", ex);
            }
        }
    }
}
