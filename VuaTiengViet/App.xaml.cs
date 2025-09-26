using System.Configuration;
using System.Data;
using System.Windows;
using VuaTiengViet.Services;
using System.IO;

namespace VuaTiengViet
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // If JSON data exists and DB not exists, migrate automatically
            var data = PathHelpers.FindDataFolder();
            var authJson = Path.Combine(data, "playerauth.json");
            var playerJson = Path.Combine(data, "playerdata.json");
            var db = Path.Combine(data, "player.db");

            if ((File.Exists(authJson) || File.Exists(playerJson)) && !File.Exists(db))
            {
                try
                {
                    SqliteMigration.MigrateFromJson();
                }
                catch
                {
                    // ignore migration failures and continue
                }
            }

            // Ensure DB/tables exist and normalize admin account if needed
            try
            {
                SqliteMigration.EnsureDatabase();
                SqliteMigration.NormalizeAdminAccount();
            }
            catch
            {
                // ignore
            }

            // Load user preferences (playerprefs.json) and set initial app properties
            try
            {
                var prefs = UserPrefsStore.Load();
                // Initialize selected difficulty for game views
                string selected = string.IsNullOrWhiteSpace(prefs.SelectedDifficulty) ? "Dễ" : prefs.SelectedDifficulty;
                this.Properties["SelectedDifficulty"] = selected;
            }
            catch
            {
                // ignore prefs load failures
            }
        }
    }

}
