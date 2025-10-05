using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using VuaTiengViet.DomainModels;
using VuaTiengViet.Services;
using System.Windows.Data; // ở đầu file để dùng CollectionViewSource

namespace VuaTiengViet.Admin
{
    public partial class ManageUser : Window
    {
        private readonly string _authPath;
        private readonly string _playerPath;

        private readonly AuthStore _authStore;
        private readonly PlayerDataStore _playerStore;

        private readonly ObservableCollection<PlayerAdminRow> _rows = new();
    // Keep track of rows added during this session that are not yet saved
    private readonly HashSet<PlayerAdminRow> _newRows = new();

        private readonly StringComparison OrdIgnore = StringComparison.OrdinalIgnoreCase;
        private readonly string _currentEmail;

    // sorting removed - DataGrid can sort via headers

        public ManageUser()
        {
            InitializeComponent();

            // Lấy email đang đăng nhập để ngăn xóa/chọn chính mình
            _currentEmail = (Application.Current.Properties["PlayerProfile"] as PlayerData)?.Email ?? "";

            // Trỏ đúng file trong thư mục Data/
            var dataDir = PathHelpers.FindDataFolder();
            _authPath = Path.Combine(dataDir, "playerauth.json");
            _playerPath = Path.Combine(dataDir, "playerdata.json");

            _authStore = new AuthStore(_authPath);
            _playerStore = new PlayerDataStore(_playerPath);

            Grid.ItemsSource = _rows;

            // Nút
            BtnSave.Click += (_, __) => SaveAll();
            BtnAddUser.Click += (_, __) => AddNewUser();
            BtnCancelNew.Click += (_, __) => CancelNewRows();
            BtnDelete.Click += (_, __) => DeleteSelected();
            BtnSelectAll.Click += (_, __) => SelectAllRows();

            // Theo dõi collection để bật/tắt nút Xóa theo checkbox
            _rows.CollectionChanged += Rows_CollectionChanged;

            // Tự load khi mở
            Loaded += (_, __) => LoadData();
        }

        private void Rows_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
                foreach (var it in e.NewItems.OfType<PlayerAdminRow>())
                    it.PropertyChanged += Row_PropertyChanged;

            if (e.OldItems != null)
                foreach (var it in e.OldItems.OfType<PlayerAdminRow>())
                    it.PropertyChanged -= Row_PropertyChanged;

            RefreshDeleteEnabled();
        }

        private void Row_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PlayerAdminRow.IsSelectedForDelete))
                RefreshDeleteEnabled();
        }

        private void RefreshDeleteEnabled()
        {
            BtnDelete.IsEnabled = _rows.Any(r => r.IsSelectedForDelete && r.CanDelete);
        }

        // ================= LOAD =================
        private void LoadData()
        {
            try
            {
                _rows.Clear();

                var users = _authStore.LoadAll();    // playerauth.json
                var players = _playerStore.LoadAll();  // playerdata.json

                var uByMail = users
                    .Where(u => !string.IsNullOrWhiteSpace(u.Email))
                    .GroupBy(u => u.Email.Trim(), StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                var pByMail = players
                    .Where(p => !string.IsNullOrWhiteSpace(p.Email))
                    .GroupBy(p => p.Email.Trim(), StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                var emails = uByMail.Keys.Union(pByMail.Keys, StringComparer.OrdinalIgnoreCase)
                                        .OrderBy(e => e, StringComparer.OrdinalIgnoreCase);

                foreach (var email in emails)
                {
                    uByMail.TryGetValue(email, out var u);
                    pByMail.TryGetValue(email, out var p);

                    _rows.Add(new PlayerAdminRow
                    {
                        Email = email,
                        Username = (u?.Username ?? p?.Username ?? "").Trim(),
                        Password = u?.Password ?? "",
                        IsAdmin = u?.IsAdmin ?? false,
                        Coins = p?.Coins ?? 0,
                        HighestScore = p?.HighestScore ?? 0,
                        HighestScoreEasy = p?.HighestScoreEasy ?? 0,
                        HighestScoreNormal = p?.HighestScoreNormal ?? 0,
                        HighestScoreHard = p?.HighestScoreHard ?? 0,

                        // Không cho tick/xóa tài khoản đang đăng nhập
                        CanDelete = !string.Equals(email, _currentEmail, OrdIgnore)
                    });
                }

                RefreshDeleteEnabled();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Không tải được dữ liệu:\n" + ex.Message,
                    "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ================= SAVE =================
        private void SaveAll()
        {
            try
            {
                // VALIDATION: ensure no empty emails and no duplicate emails in the grid
                // Reset flags
                foreach (var r in _rows) { r.IsDuplicate = false; r.IsInvalidEmail = false; }

                var emails = _rows.Select(r => (r.Email ?? string.Empty).Trim()).ToList();

                // Check for empty
                int idxEmpty = emails.FindIndex(e => string.IsNullOrWhiteSpace(e));
                if (idxEmpty >= 0)
                {
                    var row = _rows[idxEmpty];
                    row.IsInvalidEmail = true;
                    MessageBox.Show(this, "Vui lòng nhập Email cho người dùng (không được để trống).", "Lỗi dữ liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                    // focus vào ô Email của hàng lỗi
                    Grid.SelectedItem = row;
                    Grid.ScrollIntoView(row);
                    Grid.UpdateLayout();
                    Grid.CurrentCell = new System.Windows.Controls.DataGridCellInfo(row, Grid.Columns[1]);
                    Dispatcher.BeginInvoke(new Action(() => Grid.BeginEdit()));
                    return;
                }

                // Simple email format check (basic)
                bool IsValidEmailFormat(string s)
                {
                    try {
                        var at = s.IndexOf('@');
                        if (at <= 0 || at == s.Length - 1) return false;
                        if (s.Contains(' ')) return false;
                        var dot = s.LastIndexOf('.');
                        if (dot < at + 2) return false;
                        return true;
                    } catch { return false; }
                }

                for (int i = 0; i < emails.Count; i++)
                {
                    if (!IsValidEmailFormat(emails[i]))
                    {
                        var row = _rows[i];
                        row.IsInvalidEmail = true;
                        MessageBox.Show(this, $"Email không hợp lệ: '{emails[i]}'. Vui lòng sửa trước khi lưu.", "Lỗi dữ liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                        Grid.SelectedItem = row;
                        Grid.ScrollIntoView(row);
                        Grid.UpdateLayout();
                        Grid.CurrentCell = new System.Windows.Controls.DataGridCellInfo(row, Grid.Columns[1]);
                        Dispatcher.BeginInvoke(new Action(() => Grid.BeginEdit()));
                        return;
                    }
                }

                // Check duplicates (case-insensitive) and mark all duplicates
                var groups = emails
                    .Select((e, i) => new { Email = e.ToLowerInvariant(), Index = i })
                    .GroupBy(x => x.Email)
                    .Where(g => !string.IsNullOrWhiteSpace(g.Key) && g.Count() > 1)
                    .ToArray();
                if (groups.Length > 0)
                {
                    var dupEmails = string.Join(", ", groups.Select(g => g.Key));
                    // mark rows
                    foreach (var g in groups)
                        foreach (var it in g) _rows[it.Index].IsDuplicate = true;

                    MessageBox.Show(this, $"Phát hiện email trùng lặp trong danh sách: {dupEmails}. Vui lòng sửa trước khi lưu.", "Lỗi dữ liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                    // focus first duplicate row
                    var firstIdx = groups.First().First().Index;
                    var row = _rows[firstIdx];
                    Grid.SelectedItem = row;
                    Grid.ScrollIntoView(row);
                    Grid.UpdateLayout();
                    Grid.CurrentCell = new System.Windows.Controls.DataGridCellInfo(row, Grid.Columns[1]);
                    Dispatcher.BeginInvoke(new Action(() => Grid.BeginEdit()));
                    return;
                }

                var users = _authStore.LoadAll();
                var players = _playerStore.LoadAll();

                AuthUser? FindUser(string email) =>
                    users.FirstOrDefault(x => string.Equals(x.Email, email, OrdIgnore));
                PlayerData? FindPlayer(string email) =>
                    players.FirstOrDefault(x => string.Equals(x.Email, email, OrdIgnore));

                foreach (var r in _rows)
                {
                    var email = (r.Email ?? "").Trim();
                    if (string.IsNullOrWhiteSpace(email)) continue;

                    // Auth
                    var u = FindUser(email);
                    if (u == null) { u = new AuthUser { Email = email }; users.Add(u); }
                    u.Username = (r.Username ?? "").Trim();
                    u.Password = r.Password ?? "";
                    u.IsAdmin = r.IsAdmin;

                    // Player
                    var p = FindPlayer(email);
                    if (p == null)
                    {
                        p = new PlayerData { Email = email, CreatedUtc = DateTime.UtcNow };
                        players.Add(p);
                    }
                    p.Username = (r.Username ?? "").Trim();
                    p.Coins = r.Coins;
                    p.HighestScore = r.HighestScore;
                    p.HighestScoreEasy = r.HighestScoreEasy;
                    p.HighestScoreNormal = r.HighestScoreNormal;
                    p.HighestScoreHard = r.HighestScoreHard;
                    p.UpdatedUtc = DateTime.UtcNow;
                }

                _authStore.SaveAll(users);
                _playerStore.SaveAll(players);

                MessageBox.Show(this, "Lưu dữ liệu thành công",
                    "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Không lưu được dữ liệu:\n" + ex.Message,
                    "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ================= DELETE =================
        private void DeleteSelected()
        {
            var selected = _rows.Where(r => r.IsSelectedForDelete && r.CanDelete).ToList();
            if (selected.Count == 0) return;

            var confirm = MessageBox.Show(this,
                $"Xóa {selected.Count} người chơi đã chọn?)",
                "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                var users = _authStore.LoadAll();
                var players = _playerStore.LoadAll();

                foreach (var r in selected)
                {
                    users.RemoveAll(u => string.Equals(u.Email, r.Email, OrdIgnore));
                    players.RemoveAll(p => string.Equals(p.Email, r.Email, OrdIgnore));
                    _rows.Remove(r);
                }

                _authStore.SaveAll(users);
                _playerStore.SaveAll(players);

                RefreshDeleteEnabled();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Không xóa được:\n" + ex.Message,
                    "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ================= SELECT ALL =================
        private void SelectAllRows()
        {
            bool hasUnselected = _rows.Any(r => r.CanDelete && !r.IsSelectedForDelete);

            foreach (var r in _rows)
            {
                if (!r.CanDelete) continue;
                r.IsSelectedForDelete = hasUnselected;
            }
            RefreshDeleteEnabled();
        }

        // ================= HANDLER RADIO "USER" =================
        // Được gọi từ XAML: Click="OnUserRadioClick"
        private void OnUserRadioClick(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.DataContext is PlayerAdminRow row)
            {
                // Chọn "User" -> IsAdmin = false
                row.IsAdmin = false;
            }
        }
        // Add a new blank row and begin editing the Email cell
        private void AddNewUser()
        {
            var newRow = new PlayerAdminRow
            {
                Email = "",
                Username = "",
                Password = "",
                IsAdmin = false,
                Coins = 0,
                HighestScore = 0,
                HighestScoreEasy = 0,
                HighestScoreNormal = 0,
                HighestScoreHard = 0,
                CanDelete = true
            };

            _rows.Insert(0, newRow);
            _newRows.Add(newRow);

            // Select and begin edit on the new row (Email column)
            Grid.SelectedItem = newRow;
            Grid.ScrollIntoView(newRow);
            Grid.UpdateLayout();
            var firstCell = Grid.Columns.FirstOrDefault();
            if (firstCell != null)
            {
                Grid.CurrentCell = new System.Windows.Controls.DataGridCellInfo(newRow, Grid.Columns[1]);
                Grid.BeginEdit();
            }
        }

        private void CancelNewRows()
        {
            if (_newRows.Count == 0) return;
            foreach (var r in _newRows.ToList())
            {
                _rows.Remove(r);
            }
            _newRows.Clear();
        }
    }

    // ===== Row model cho DataGrid =====
    public class PlayerAdminRow : INotifyPropertyChanged
    {
        private bool _isSelectedForDelete;
        private bool _isDuplicate;
        private bool _isInvalidEmail;

        public string Email { get; set; } = "";
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public bool IsAdmin { get; set; }
        public int Coins { get; set; }
        public int HighestScore { get; set; }
        public int HighestScoreEasy { get; set; }
        public int HighestScoreNormal { get; set; }
        public int HighestScoreHard { get; set; }

        // checkbox chọn để xóa
        public bool IsSelectedForDelete
        {
            get => _isSelectedForDelete;
            set { _isSelectedForDelete = value; OnPropertyChanged(nameof(IsSelectedForDelete)); }
        }

        // Có cho phép xóa/đánh dấu (false với tài khoản đang đăng nhập)
        public bool CanDelete { get; set; } = true;

        // Validation flags for UI
        public bool IsDuplicate
        {
            get => _isDuplicate;
            set { _isDuplicate = value; OnPropertyChanged(nameof(IsDuplicate)); }
        }

        public bool IsInvalidEmail
        {
            get => _isInvalidEmail;
            set { _isInvalidEmail = value; OnPropertyChanged(nameof(IsInvalidEmail)); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string n) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }
}
