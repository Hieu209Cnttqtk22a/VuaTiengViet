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

        public static void EnsureDatabase()
        {
            var db = GetDbPath();
            var dir = Path.GetDirectoryName(db);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            var existed = File.Exists(db);

            using var conn = new SqliteConnection($"Data Source={db}");
            conn.Open();

            using var cmd = conn.CreateCommand();
            // Auth users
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

            // Player data
            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS PlayerData (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Email TEXT NOT NULL,
    Username TEXT,
    Coins INTEGER,
    HighestScore INTEGER,
    CreatedUtc TEXT,
    UpdatedUtc TEXT
);
";
            cmd.ExecuteNonQuery();

            // If DB file did not exist before, seed a default admin account so first-run has admin
            if (!existed)
            {
                using var trans = conn.BeginTransaction();
                cmd.Transaction = trans;

                // Only insert if AuthUser table is empty
                cmd.CommandText = "SELECT COUNT(1) FROM AuthUser";
                var count = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
                if (count == 0)
                {
                    cmd.CommandText = "INSERT INTO AuthUser (Username,Email,Password,IsAdmin) VALUES ($u,$e,$p,1);";
                    cmd.Parameters.Clear();
                    var pu = cmd.CreateParameter(); pu.ParameterName = "$u"; pu.Value = "admin"; cmd.Parameters.Add(pu);
                    var pe = cmd.CreateParameter(); pe.ParameterName = "$e"; pe.Value = "admin@gmail.com"; cmd.Parameters.Add(pe);
                    var pp = cmd.CreateParameter(); pp.ParameterName = "$p"; pp.Value = "admin123"; cmd.Parameters.Add(pp);
                    cmd.ExecuteNonQuery();

                    // also create a PlayerData record for admin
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

        public static void MigrateFromJson()
        {
            EnsureDatabase();
            var db = GetDbPath();

            // load auth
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

            // insert auth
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

            // insert players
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

        // Normalize admin account: remove admin@example.com and ensure admin@gmail.com exists as admin
        public static void NormalizeAdminAccount()
        {
            EnsureDatabase();
            var db = GetDbPath();

            using var conn = new SqliteConnection($"Data Source={db}");
            conn.Open();

            using var trans = conn.BeginTransaction();
            using var cmd = conn.CreateCommand();
            cmd.Transaction = trans;

            // Check existence
            cmd.CommandText = "SELECT COUNT(1) FROM AuthUser WHERE LOWER(Email) = 'admin@gmail.com'";
            var hasGmail = Convert.ToInt32(cmd.ExecuteScalar() ?? 0) > 0;

            cmd.CommandText = "SELECT COUNT(1) FROM AuthUser WHERE LOWER(Email) = 'admin@example.com'";
            var hasExample = Convert.ToInt32(cmd.ExecuteScalar() ?? 0) > 0;

            if (hasExample && !hasGmail)
            {
                // Update example -> gmail
                cmd.CommandText = "UPDATE AuthUser SET Email = 'admin@gmail.com' WHERE LOWER(Email) = 'admin@example.com'";
                cmd.ExecuteNonQuery();
                hasGmail = true;
            }
            else if (hasExample && hasGmail)
            {
                // remove duplicate example account
                cmd.CommandText = "DELETE FROM AuthUser WHERE LOWER(Email) = 'admin@example.com'";
                cmd.ExecuteNonQuery();
            }

            // Ensure at least one admin exists; if none, create admin@gmail.com with default password
            cmd.CommandText = "SELECT COUNT(1) FROM AuthUser WHERE IsAdmin = 1";
            var adminCount = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
            if (adminCount == 0)
            {
                // if gmail exists (non-admin), promote it; otherwise insert new admin
                if (hasGmail)
                {
                    cmd.CommandText = "UPDATE AuthUser SET IsAdmin = 1 WHERE LOWER(Email) = 'admin@gmail.com'";
                    cmd.ExecuteNonQuery();
                }
                else
                {
                    cmd.CommandText = "INSERT INTO AuthUser (Username,Email,Password,IsAdmin) VALUES ('admin','admin@gmail.com','admin123',1)";
                    cmd.ExecuteNonQuery();
                }
            }

            trans.Commit();
        }
    }
}
