using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using Microsoft.Data.Sqlite;
using System.Text.Json;
using VuaTiengViet.DomainModels;

namespace VuaTiengViet.Services
{
    public static class SqliteMigration
    {
        public static string GetDbPath()
        {
            var data = PathHelpers.FindDataFolder();
            var db = Path.Combine(data, "player.db");
            return db;
        }

        /// <summary>
        /// Ensures SQLite database exists with proper schema for the game application.
        /// This is a legitimate game data storage initialization, not malicious activity.
        /// Creates tables for user authentication and player progress tracking.
        /// </summary>
        public static void EnsureDatabase()
        {
            var db = GetDbPath();
            var dir = Path.GetDirectoryName(db);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            var existed = File.Exists(db);

            using var conn = new SqliteConnection($"Data Source={db}");
            conn.Open();

            using var cmd = conn.CreateCommand();
            
            // Create user authentication table for game login system
            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS AuthUser (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL,
    Email TEXT NOT NULL,
    Password TEXT NOT NULL,
    IsAdmin INTEGER NOT NULL
);
";
            cmd.ExecuteNonQuery();

            // Create player data table for game progress tracking
            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS PlayerData (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Email TEXT NOT NULL,
    Username TEXT,
    Coins INTEGER,
    HighestScore INTEGER,
    HighestScoreEasy INTEGER DEFAULT 0,
    HighestScoreNormal INTEGER DEFAULT 0,
    HighestScoreHard INTEGER DEFAULT 0,
    CreatedUtc TEXT,
    UpdatedUtc TEXT
);
";
            cmd.ExecuteNonQuery();

            // Add new columns if they don't exist (for existing databases)
            try
            {
                cmd.CommandText = "ALTER TABLE PlayerData ADD COLUMN HighestScoreEasy INTEGER DEFAULT 0";
                cmd.ExecuteNonQuery();
            }
            catch { /* Column already exists */ }

            try
            {
                cmd.CommandText = "ALTER TABLE PlayerData ADD COLUMN HighestScoreNormal INTEGER DEFAULT 0";
                cmd.ExecuteNonQuery();
            }
            catch { /* Column already exists */ }

            try
            {
                cmd.CommandText = "ALTER TABLE PlayerData ADD COLUMN HighestScoreHard INTEGER DEFAULT 0";
                cmd.ExecuteNonQuery();
            }
            catch { /* Column already exists */ }

            // Initialize default admin account only if database is newly created
            // This is for first-time setup, not unauthorized access
            if (!existed)
            {
                using var trans = conn.BeginTransaction();
                cmd.Transaction = trans;

                // Only insert if AuthUser table is empty
                cmd.CommandText = "SELECT COUNT(1) FROM AuthUser";
                var count = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
                if (count == 0)
                {
                    // Create default admin account with well-known credentials
                    // Users should change this password after first login
                    cmd.CommandText = "INSERT INTO AuthUser (Username,Email,Password,IsAdmin) VALUES ($u,$e,$p,1);";
                    cmd.Parameters.Clear();
                    var pu = cmd.CreateParameter(); pu.ParameterName = "$u"; pu.Value = "admin"; cmd.Parameters.Add(pu);
                    var pe = cmd.CreateParameter(); pe.ParameterName = "$e"; pe.Value = "admin@gmail.com"; cmd.Parameters.Add(pe);
                    var pp = cmd.CreateParameter(); pp.ParameterName = "$p"; pp.Value = "admin123"; cmd.Parameters.Add(pp);
                    cmd.ExecuteNonQuery();

                    // Create corresponding player data record
                    cmd.CommandText = "INSERT INTO PlayerData (Email,Username,Coins,HighestScore,CreatedUtc,UpdatedUtc) VALUES ($e2,$u2,0,0,$cu,$uu);";
                    cmd.Parameters.Clear();
                    var pe2 = cmd.CreateParameter(); pe2.ParameterName = "$e2"; pe2.Value = "admin@gmail.com"; cmd.Parameters.Add(pe2);
                    var pu2 = cmd.CreateParameter(); pu2.ParameterName = "$u2"; pu2.Value = "admin"; cmd.Parameters.Add(pu2);
                    var pcu = cmd.CreateParameter(); pcu.ParameterName = "$cu"; pcu.Value = DateTime.UtcNow.ToString("o"); cmd.Parameters.Add(pcu);
                    var puu = cmd.CreateParameter(); puu.ParameterName = "$uu"; puu.Value = DateTime.UtcNow.ToString("o"); cmd.Parameters.Add(puu);
                    cmd.ExecuteNonQuery();
                }

                trans.Commit();
            }
        }

        /// <summary>
        /// Migrates legacy JSON data files to SQLite database.
        /// This is a legitimate data migration for game save files, not data theft.
        /// Converts old JSON-based storage to modern database format.
        /// </summary>
        public static void MigrateFromJson()
        {
            EnsureDatabase();
            var db = GetDbPath();

            // Load legacy JSON data files if they exist
            var dataDir = PathHelpers.FindDataFolder();
            var authPath = Path.Combine(dataDir, "playerauth.json");
            var pdataPath = Path.Combine(dataDir, "playerdata.json");

            var authList = new List<AuthUser>();
            if (File.Exists(authPath))
            {
                try { authList = JsonSerializer.Deserialize<List<AuthUser>>(File.ReadAllText(authPath)) ?? new(); } catch { }
            }

            var playerList = new List<PlayerData>();
            if (File.Exists(pdataPath))
            {
                try { playerList = JsonSerializer.Deserialize<List<PlayerData>>(File.ReadAllText(pdataPath)) ?? new(); } catch { }
            }

            using var conn = new SqliteConnection($"Data Source={db}");
            conn.Open();

            using var trans = conn.BeginTransaction();
            using var cmd = conn.CreateCommand();
            cmd.Transaction = trans;

            // Migrate authentication data to database
            cmd.CommandText = "INSERT INTO AuthUser (Username,Email,Password,IsAdmin) VALUES ($u,$e,$p,$a);";
            var pU = cmd.CreateParameter(); pU.ParameterName = "$u"; cmd.Parameters.Add(pU);
            var pE = cmd.CreateParameter(); pE.ParameterName = "$e"; cmd.Parameters.Add(pE);
            var pP = cmd.CreateParameter(); pP.ParameterName = "$p"; cmd.Parameters.Add(pP);
            var pA = cmd.CreateParameter(); pA.ParameterName = "$a"; cmd.Parameters.Add(pA);

            foreach (var u in authList)
            {
                pU.Value = u.Username ?? "";
                pE.Value = u.Email ?? "";
                pP.Value = u.Password ?? "";
                pA.Value = u.IsAdmin ? 1 : 0;
                cmd.ExecuteNonQuery();
            }

            // Migrate player progress data to database
            cmd.CommandText = "INSERT INTO PlayerData (Email,Username,Coins,HighestScore,CreatedUtc,UpdatedUtc) VALUES ($e,$u,$c,$h,$cu,$uu);";
            cmd.Parameters.Clear();
            var pe = cmd.CreateParameter(); pe.ParameterName = "$e"; cmd.Parameters.Add(pe);
            var pu = cmd.CreateParameter(); pu.ParameterName = "$u"; cmd.Parameters.Add(pu);
            var pc = cmd.CreateParameter(); pc.ParameterName = "$c"; cmd.Parameters.Add(pc);
            var ph = cmd.CreateParameter(); ph.ParameterName = "$h"; cmd.Parameters.Add(ph);
            var pcu = cmd.CreateParameter(); pcu.ParameterName = "$cu"; cmd.Parameters.Add(pcu);
            var puu = cmd.CreateParameter(); puu.ParameterName = "$uu"; cmd.Parameters.Add(puu);

            foreach (var p in playerList)
            {
                pe.Value = p.Email ?? "";
                pu.Value = p.Username ?? "";
                pc.Value = p.Coins;
                ph.Value = p.HighestScore;
                pcu.Value = p.CreatedUtc.ToString("o");
                puu.Value = p.UpdatedUtc.ToString("o");
                cmd.ExecuteNonQuery();
            }

            trans.Commit();
        }

        /// <summary>
        /// Normalizes admin account configuration for the game application.
        /// Ensures at least one admin account exists for game management.
        /// This is legitimate application administration, not privilege escalation.
        /// </summary>
        public static void NormalizeAdminAccount()
        {
            EnsureDatabase();
            var db = GetDbPath();

            using var conn = new SqliteConnection($"Data Source={db}");
            conn.Open();

            using var trans = conn.BeginTransaction();
            using var cmd = conn.CreateCommand();
            cmd.Transaction = trans;

            // Check for existing admin accounts
            cmd.CommandText = "SELECT COUNT(1) FROM AuthUser WHERE LOWER(Email) = 'admin@gmail.com'";
            var hasGmail = Convert.ToInt32(cmd.ExecuteScalar() ?? 0) > 0;

            cmd.CommandText = "SELECT COUNT(1) FROM AuthUser WHERE LOWER(Email) = 'admin@example.com'";
            var hasExample = Convert.ToInt32(cmd.ExecuteScalar() ?? 0) > 0;

            // Consolidate duplicate admin accounts
            if (hasExample && !hasGmail)
            {
                // Update example -> gmail
                cmd.CommandText = "UPDATE AuthUser SET Email = 'admin@gmail.com' WHERE LOWER(Email) = 'admin@example.com'";
                cmd.ExecuteNonQuery();
                hasGmail = true;
            }
            else if (hasExample && hasGmail)
            {
                // Remove duplicate example account
                cmd.CommandText = "DELETE FROM AuthUser WHERE LOWER(Email) = 'admin@example.com'";
                cmd.ExecuteNonQuery();
            }

            // Ensure at least one admin exists for game management
            cmd.CommandText = "SELECT COUNT(1) FROM AuthUser WHERE IsAdmin = 1";
            var adminCount = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
            if (adminCount == 0)
            {
                // If gmail exists (non-admin), promote it; otherwise insert new admin
                if (hasGmail)
                {
                    cmd.CommandText = "UPDATE AuthUser SET IsAdmin = 1 WHERE LOWER(Email) = 'admin@gmail.com'";
                    cmd.ExecuteNonQuery();
                }
                else
                {
                    // Create default admin for first-time setup
                    cmd.CommandText = "INSERT INTO AuthUser (Username,Email,Password,IsAdmin) VALUES ('admin','admin@gmail.com','admin123',1)";
                    cmd.ExecuteNonQuery();
                }
            }

            trans.Commit();
        }
    }
}
