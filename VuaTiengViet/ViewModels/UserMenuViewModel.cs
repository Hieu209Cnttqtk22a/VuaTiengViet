using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using VuaTiengViet.DomainModels;

namespace VuaTiengViet.ViewModels
{
    public class UserMenuViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? n = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

        private AuthUser? _user;
        private PlayerData? _player;
        private string _playerName = "";
        private bool _isAdmin;
        private int _highestScore;
        private int _coins;
    private int _rank;

        // ===== Bindable =====
        public AuthUser? User
        {
            get => _user;
            set { if (_user == value) return; _user = value; OnPropertyChanged(); SyncHeader(); }
        }
        public PlayerData? Player
        {
            get => _player;
            set { if (_player == value) return; _player = value; OnPropertyChanged(); SyncHeader(); }
        }
        public string PlayerName
        {
            get => _playerName;
            set { if (_playerName == value) return; _playerName = value; OnPropertyChanged(); }
        }
        public bool IsAdmin
        {
            get => _isAdmin;
            set { if (_isAdmin == value) return; _isAdmin = value; OnPropertyChanged(); (AdminPanelCommand as RelayCommand)?.RaiseCanExecuteChanged(); OnPropertyChanged(nameof(RankDisplay)); }
        }
        public int HighestScore
        {
            get => _highestScore;
            private set { if (_highestScore == value) return; _highestScore = value; OnPropertyChanged(); }
        }
        public int Coins
        {
            get => _coins;
            private set { if (_coins == value) return; _coins = value; OnPropertyChanged(); }
        }

        public int Rank
        {
            get => _rank;
            private set { if (_rank == value) return; _rank = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasRank)); }
        }

        public bool HasRank => Rank > 0;

        // Display string for UI (e.g. "#1" or "N/A" for admin)
        public string RankDisplay
        {
            get
            {
                if (IsAdmin) return "N/A";
                return HasRank ? $"#{Rank}" : "-";
            }
        }

        // ===== Events =====
        public event Action? PlayRequested;
        public event Action? LogoutRequested;
        public event Action? ExitRequested;
        public event Action? AdminPanelRequested;
        public event Action? LeaderBoardRequested;
        public event Action? RecoveryRequested;
        public event Action? ProfileRequested;          // <— NEW
    public event Action? DifficultyRequested;       // <— NEW

        // ===== Commands =====
        public ICommand PlayCommand { get; }
        public ICommand LeaderboardCommand { get; }
        public ICommand ShopCommand { get; }
        public ICommand AdminPanelCommand { get; }
        public ICommand LogoutCommand { get; }
        public ICommand ExitCommand { get; }
        public ICommand RecoveryAccountCommand { get; }
        public ICommand ProfileCommand { get; }         // <— NEW
    public ICommand DifficultyCommand { get; }      // <— NEW

        // ===== ctor =====
        public UserMenuViewModel(AuthUser user, PlayerData pdata)
        {
            User = user;
            Player = pdata;
            IsAdmin = user?.IsAdmin ?? false;

            // Initialize last selected difficulty from persisted preferences
            try
            {
                var prefs = VuaTiengViet.Services.UserPrefsStore.Load();
                _selectedDifficulty = string.IsNullOrWhiteSpace(prefs.SelectedDifficulty) ? "Dễ" : prefs.SelectedDifficulty;
            }
            catch { /* ignore and keep default */ }

            PlayCommand = new RelayCommand(_ => PlayRequested?.Invoke());
            LeaderboardCommand = new RelayCommand(_ => LeaderBoardRequested?.Invoke());
            RecoveryAccountCommand = new RelayCommand(_ => RecoveryRequested?.Invoke());
            ProfileCommand = new RelayCommand(_ => ProfileRequested?.Invoke());     // <— NEW
            DifficultyCommand = new RelayCommand(_ => DifficultyRequested?.Invoke()); // <— NEW
            ShopCommand = new RelayCommand(_ => { /* open shop */ });

            AdminPanelCommand = new RelayCommand(_ => AdminPanelRequested?.Invoke(), _ => IsAdmin);
            LogoutCommand = new RelayCommand(_ => LogoutRequested?.Invoke());
            ExitCommand = new RelayCommand(_ => ExitRequested?.Invoke());
        }

        // ===== Helpers =====
        private void SyncHeader()
        {
            PlayerName = !string.IsNullOrWhiteSpace(User?.Username) ? User!.Username
                       : !string.IsNullOrWhiteSpace(Player?.Username) ? Player!.Username
                       : (User?.Email ?? "");
            HighestScore = Player?.HighestScore ?? 0;
            Coins = Player?.Coins ?? 0;
        }

        public void SetRank(int rank)
        {
            Rank = rank;
            OnPropertyChanged(nameof(RankDisplay));
        }

        public void RefreshFrom(PlayerData? newData)
        {
            if (newData is null) return;
            Player = newData;
        }

        public void SetAdmin(bool isAdmin) => IsAdmin = isAdmin;

        // Selected difficulty for new games. Default is "Dễ" (Easy).
        private string _selectedDifficulty = "Dễ";
        public string SelectedDifficulty
        {
            get => _selectedDifficulty;
            set { if (_selectedDifficulty == value) return; _selectedDifficulty = value; OnPropertyChanged(); }
        }
    }
}
