using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using VuaTiengViet.DomainModels; // nơi chứa PlayerData
using VuaTiengViet.Services;

namespace VuaTiengViet.ViewModels
{
    public class LeaderBoardViewModel
    {
        public ObservableCollection<PlayerData> LeaderBoardItems { get; }

        public int PlayerCount => LeaderBoardItems?.Count ?? 0;
        public int MaxScore => LeaderBoardItems?.Count > 0 ? LeaderBoardItems.Max(p => p.HighestScore) : 0;

        public LeaderBoardViewModel()
        {
            var items = LoadPlayerData();
            // CollectionViewSource in XAML will apply sorting; here keep insertion order
            LeaderBoardItems = new ObservableCollection<PlayerData>(items);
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
    }
}
