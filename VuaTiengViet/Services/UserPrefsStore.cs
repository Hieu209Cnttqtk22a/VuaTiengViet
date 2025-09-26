using System;
using System.IO;
using System.Text.Json;

namespace VuaTiengViet.Services
{
    public class UserPrefs
    {
        public string LastEmail { get; set; } = "";
        public bool RememberLogin { get; set; } = false;
        // Remember last selected difficulty for Vòng 1 ("Dễ", "Trung Bình", "Khó")
        public string SelectedDifficulty { get; set; } = "Dễ";
    }

    public static class UserPrefsStore
    {
        private static string PrefsPath => Path.Combine(PathHelpers.FindDataFolder(), "playerprefs.json");

        public static UserPrefs Load()
        {
            try
            {
                var p = PrefsPath;
                if (!File.Exists(p)) return new UserPrefs();
                var json = File.ReadAllText(p);
                var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var prefs = JsonSerializer.Deserialize<UserPrefs>(json, opts) ?? new UserPrefs();
                return prefs;
            }
            catch
            {
                return new UserPrefs();
            }
        }

        public static void Save(UserPrefs prefs)
        {
            try
            {
                var p = PrefsPath;
                var dir = Path.GetDirectoryName(p);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var opts = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(p, JsonSerializer.Serialize(prefs, opts));
            }
            catch
            {
                // ignore failures
            }
        }
    }
}
