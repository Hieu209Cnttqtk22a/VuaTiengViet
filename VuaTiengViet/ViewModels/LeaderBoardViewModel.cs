using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using VuaTiengViet.DomainModels; // nơi chứa PlayerData
using VuaTiengViet.Services;

namespace VuaTiengViet.ViewModels
{
    public class LeaderBoardPlayerDisplay
    {
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public int DisplayScore { get; set; }
        public int HighestScore { get; set; }
        public int HighestScoreEasy { get; set; }
        public int HighestScoreNormal { get; set; }
        public int HighestScoreHard { get; set; }
    }

    public class LeaderBoardViewModel : INotifyPropertyChanged
    {
        private string _selectedDifficulty = "Tất cả";
        private List<PlayerData> _allPlayers;

        public ObservableCollection<LeaderBoardPlayerDisplay> LeaderBoardItems { get; }

        public int PlayerCount => LeaderBoardItems?.Count ?? 0;
        public int MaxScore => LeaderBoardItems?.Count > 0 ? LeaderBoardItems.Max(p => p.DisplayScore) : 0;

        public string SelectedDifficulty
        {
            get => _selectedDifficulty;
            set
            {
                if (_selectedDifficulty != value)
                {
                    _selectedDifficulty = value;
                    OnPropertyChanged();
                    RefreshLeaderBoard();
                    OnPropertyChanged(nameof(MaxScore));
                    OnPropertyChanged(nameof(PlayerCount));
                }
            }
        }

        public LeaderBoardViewModel()
        {
            _allPlayers = LoadPlayerData().ToList();
            LeaderBoardItems = new ObservableCollection<LeaderBoardPlayerDisplay>();
            RefreshLeaderBoard();
        }

        private void RefreshLeaderBoard()
        {
            LeaderBoardItems.Clear();
            var sorted = _allPlayers
                .Select(p => new { Player = p, Score = GetScoreForDifficulty(p, _selectedDifficulty) })
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.Player.Username, StringComparer.OrdinalIgnoreCase)
                .Select(x => new LeaderBoardPlayerDisplay
                {
                    Username = x.Player.Username,
                    Email = x.Player.Email,
                    DisplayScore = x.Score,
                    HighestScore = x.Player.HighestScore,
                    HighestScoreEasy = x.Player.HighestScoreEasy,
                    HighestScoreNormal = x.Player.HighestScoreNormal,
                    HighestScoreHard = x.Player.HighestScoreHard
                })
                .ToList();

            foreach (var player in sorted)
            {
                LeaderBoardItems.Add(player);
            }
        }

        private int GetScoreForDifficulty(PlayerData player, string difficulty)
        {
            return difficulty switch
            {
                "Dễ" => player.HighestScoreEasy,
                "Trung Bình" => player.HighestScoreNormal,
                "Khó" => player.HighestScoreHard,
                _ => player.HighestScore // Tất cả
            };
        }

        private static IEnumerable<PlayerData> LoadPlayerData()
        {
            try
            {
                // Prefer the application's PlayerDataStore (uses sqlite DB)
                var store = new PlayerDataStore();
                var list = store.LoadAll() ?? new List<PlayerData>();

                // Bỏ các bản ghi rác không có email (thường sinh ra khi lỗi sync)
                list = list
                    .Where(p => p != null && !string.IsNullOrWhiteSpace(p.Email))
                    .ToList();

                // If DB empty, fallback to JSON file in Data/playerdata.json if present
                if (list.Count == 0)
                {
                    var jsonPath = FindJsonFallback("playerdata.json");
                    if (!string.IsNullOrEmpty(jsonPath) && File.Exists(jsonPath))
                    {
                        var opt = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                        try
                        {
                            var arr = JsonSerializer.Deserialize<List<PlayerData>>(File.ReadAllText(jsonPath), opt);
                            if (arr != null && arr.Count > 0) list = arr;
                        }
                        catch { }
                    }
                }

                // Exclude any accounts that are admins in the AuthStore (we only show players on the leaderboard)
                try
                {
                    var auth = new AuthStore();
                    var admins = auth.LoadAll()
                        .Where(u => u != null && u.IsAdmin)
                        .Select(u => (u.Email ?? "").Trim())
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);

                    return list
                        .Where(p => p != null && !string.IsNullOrWhiteSpace(p.Email))
                        .Select(p => { p.Username ??= ""; return p; })
                        .Where(p => !(p.Email ?? "").Trim().Equals("") ? !admins.Contains((p.Email ?? "").Trim()) : true)
                        .OrderByDescending(p => p.HighestScore)
                        .ThenBy(p => p.Username, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                }
                catch
                {
                    // If AuthStore fails for any reason, fall back to showing all non-null players
                    return list
                        .Where(p => p != null && !string.IsNullOrWhiteSpace(p.Email))
                        .Select(p => { p.Username ??= ""; return p; })
                        .OrderByDescending(p => p.HighestScore)
                        .ThenBy(p => p.Username, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                }
            }
            catch
            {
                return Enumerable.Empty<PlayerData>();
            }
        }

        private static string? FindJsonFallback(string filename)
        {
            string? dir = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < 6 && dir != null; i++)
            {
                var candidate = Path.Combine(dir, "Data", filename);
                if (File.Exists(candidate)) return candidate;
                dir = Directory.GetParent(dir)?.FullName;
            }
            return null;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
