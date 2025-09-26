using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Input;
using VuaTiengViet.DomainModels;
using VuaTiengViet.Services;

namespace VuaTiengViet.ViewModels
{
    public class ProfileViewModel : INotifyPropertyChanged
    {
        // ===== Bindings =====
        private PlayerData _player = new();
        public PlayerData Player { get => _player; private set { _player = value; Raise(); } }

        private int _rank;
        private bool _isAdmin;
        public int Rank { get => _rank; private set { if (_rank == value) return; _rank = value; Raise(); Raise(nameof(RankDisplay)); } }
        public bool IsAdmin { get => _isAdmin; private set { if (_isAdmin == value) return; _isAdmin = value; Raise(); Raise(nameof(RankDisplay)); } }
        public string RankDisplay => IsAdmin ? "N/A" : (Rank > 0 ? $"#{Rank}" : "-");

        public ICommand SaveProfileCommand { get; }
        public ICommand BackCommand { get; }

        // ===== Services =====
        private readonly AuthStore _authStore;
        private readonly PlayerDataStore _playerStore;

        public event PropertyChangedEventHandler? PropertyChanged;
        private void Raise([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

        public ProfileViewModel() : this(null) { }

        public ProfileViewModel(string? emailOverride)
        {
            SaveProfileCommand = new RelayCommand(p => SavePassword(p as string));
            BackCommand = new RelayCommand(_ => { /* handled in code-behind */ });

            // use sqlite-backed stores
            _authStore = new AuthStore();
            _playerStore = new PlayerDataStore();

            try
            {
                var email = !string.IsNullOrWhiteSpace(emailOverride) ? emailOverride : TryGetCurrentEmail();
                if (string.IsNullOrWhiteSpace(email))
                {
                    MessageBox.Show("Không xác định được tài khoản đang đăng nhập.", "Profile",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 1) tìm player by email in DB
                var pd = _playerStore.GetByEmail(email);

                // 2) nếu chưa thấy, tìm user in auth and try match username
                var au = _authStore.LoadAll().FirstOrDefault(a => string.Equals(a.Email?.Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase));
                if (pd == null && au != null && !string.IsNullOrWhiteSpace(au.Username))
                {
                    // try find by username in player table
                    var allPlayers = _playerStore.LoadAll();
                    pd = allPlayers.FirstOrDefault(p => string.Equals(p.Username?.Trim(), au.Username.Trim(), StringComparison.OrdinalIgnoreCase));
                }

                // 3) if still null, create lightweight PlayerData from auth
                Player = pd ?? new PlayerData { Email = email, Username = au?.Username ?? "" };

                // compute admin flag and rank
                IsAdmin = au?.IsAdmin ?? false;
                try
                {
                    var all = _playerStore.LoadAll();
                    var ordered = all.OrderByDescending(p => p.HighestScore).ThenBy(p => p.UpdatedUtc).ToList();
                    var idx = ordered.FindIndex(p => string.Equals(p.Email, Player.Email, StringComparison.OrdinalIgnoreCase));
                    Rank = idx >= 0 ? idx + 1 : 0;
                }
                catch { Rank = 0; }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải Profile: " + ex.Message, "Profile",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ===== Save password =====
        public void SavePassword(string? newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            {
                MessageBox.Show("Mật khẩu mới phải có ít nhất 6 ký tự.", "Đổi mật khẩu",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var email = Player?.Email ?? "";
                if (string.IsNullOrWhiteSpace(email))
                {
                    MessageBox.Show("Không xác định email người dùng.", "Đổi mật khẩu",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var users = _authStore.LoadAll();
                var rec = users.FirstOrDefault(a => string.Equals(a.Email?.Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase));
                if (rec == null)
                {
                    MessageBox.Show("Không tìm thấy tài khoản trong hệ thống.", "Đổi mật khẩu",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                rec.Password = newPassword;
                _authStore.SaveAll(users);

                MessageBox.Show("Đã cập nhật mật khẩu.", "Đổi mật khẩu",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi lưu mật khẩu: " + ex.Message, "Đổi mật khẩu",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string? TryGetCurrentEmail()
        {
            if (Application.Current?.Properties != null &&
                Application.Current.Properties.Contains("CurrentEmail"))
            {
                var v = Application.Current.Properties["CurrentEmail"] as string;
                if (!string.IsNullOrWhiteSpace(v)) return v;
            }

            // fallback to PlayerProfile stored after login
            var p = Application.Current?.Properties?["PlayerProfile"] as PlayerData;
            if (p != null && !string.IsNullOrWhiteSpace(p.Email)) return p.Email;

            return null;
        }
    }
}
