using System;
using System.Configuration;
using System.Data;
using System.Windows;
using VuaTiengViet.Services;
using System.IO;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;

namespace VuaTiengViet
{
    /// <summary>
    /// Vua Tieng Viet - Vietnamese Word Game Application
    /// This is a legitimate educational game for learning Vietnamese language.
    /// All file operations are for game save data and user preferences only.
    /// </summary>
    public partial class App : Application
    {
        /// <summary>
        /// Application startup initialization.
        /// Sets up configuration, database, and user preferences for the game.
        /// </summary>
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Build configuration from appsettings.json
            var builder = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
            var configuration = builder.Build();
            this.Properties["Configuration"] = configuration;

            // Migrate legacy JSON save files to SQLite database if needed
            // This is a one-time conversion of user's game progress data
            var data = PathHelpers.FindDataFolder();
            var authJson = Path.Combine(data, "playerauth.json");
            var playerJson = Path.Combine(data, "playerdata.json");
            var db = Path.Combine(data, "player.db");

            if ((File.Exists(authJson) || File.Exists(playerJson)) && !File.Exists(db))
            {
                try
                {
                    // Convert old JSON-based game saves to database format
                    SqliteMigration.MigrateFromJson();
                }
                catch
                {
                    // ignore migration failures and continue
                }
            }

            // Ensure game database exists with proper schema
            try
            {
                SqliteMigration.EnsureDatabase();
                SqliteMigration.NormalizeAdminAccount();
            }
            catch
            {
                // ignore
            }

            // Load user preferences (difficulty settings, etc.)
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
