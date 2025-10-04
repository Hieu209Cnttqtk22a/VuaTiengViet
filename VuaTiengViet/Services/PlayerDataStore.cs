using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using VuaTiengViet.DomainModels;
using Microsoft.Data.Sqlite;

namespace VuaTiengViet.Services
{
    public class PlayerDataStore
    {
        public string FilePath { get; }
        private static readonly JsonSerializerOptions Opt = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip
        };

        public PlayerDataStore(string? customPath = null)
        {
            var dataDir = PathHelpers.FindDataFolder();
            FilePath = customPath ?? Path.Combine(dataDir, "playerdata.json");

            // Ensure DB and seed if empty
            SqliteMigration.EnsureDatabase();
            var db = SqliteMigration.GetDbPath();
            using var conn = new SqliteConnection($"Data Source={db}");
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(1) FROM PlayerData";
            var count = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
            if (count == 0)
            {
                // no-op: keep DB empty
            }
        }

        public List<PlayerData> LoadAll()
        {
            try
            {
                var db = SqliteMigration.GetDbPath();
                var outList = new List<PlayerData>();
                using var conn = new SqliteConnection($"Data Source={db}");
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT Email,Username,Coins,HighestScore,HighestScoreEasy,HighestScoreNormal,HighestScoreHard,CreatedUtc,UpdatedUtc FROM PlayerData";
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read())
                {
                    outList.Add(new PlayerData
                    {
                        Email = rdr.IsDBNull(0) ? "" : rdr.GetString(0),
                        Username = rdr.IsDBNull(1) ? "" : rdr.GetString(1),
                        Coins = rdr.IsDBNull(2) ? 0 : rdr.GetInt32(2),
                        HighestScore = rdr.IsDBNull(3) ? 0 : rdr.GetInt32(3),
                        HighestScoreEasy = rdr.IsDBNull(4) ? 0 : rdr.GetInt32(4),
                        HighestScoreNormal = rdr.IsDBNull(5) ? 0 : rdr.GetInt32(5),
                        HighestScoreHard = rdr.IsDBNull(6) ? 0 : rdr.GetInt32(6),
                        CreatedUtc = rdr.IsDBNull(7) ? DateTime.MinValue : DateTime.Parse(rdr.GetString(7)),
                        UpdatedUtc = rdr.IsDBNull(8) ? DateTime.MinValue : DateTime.Parse(rdr.GetString(8))
                    });
                }
                return outList;
            }
            catch { return new List<PlayerData>(); }
        }

        public void SaveAll(List<PlayerData> list)
        {
            var db = SqliteMigration.GetDbPath();
            using var conn = new SqliteConnection($"Data Source={db}");
            conn.Open();
            using var trans = conn.BeginTransaction();
            using var cmd = conn.CreateCommand();
            cmd.Transaction = trans;

            cmd.CommandText = "DELETE FROM PlayerData";
            cmd.ExecuteNonQuery();

            cmd.CommandText = "INSERT INTO PlayerData (Email,Username,Coins,HighestScore,HighestScoreEasy,HighestScoreNormal,HighestScoreHard,CreatedUtc,UpdatedUtc) VALUES ($e,$u,$c,$h,$he,$hn,$hh,$cu,$uu)";
            var pe = cmd.CreateParameter(); pe.ParameterName = "$e"; cmd.Parameters.Add(pe);
            var pu = cmd.CreateParameter(); pu.ParameterName = "$u"; cmd.Parameters.Add(pu);
            var pc = cmd.CreateParameter(); pc.ParameterName = "$c"; cmd.Parameters.Add(pc);
            var ph = cmd.CreateParameter(); ph.ParameterName = "$h"; cmd.Parameters.Add(ph);
            var phe = cmd.CreateParameter(); phe.ParameterName = "$he"; cmd.Parameters.Add(phe);
            var phn = cmd.CreateParameter(); phn.ParameterName = "$hn"; cmd.Parameters.Add(phn);
            var phh = cmd.CreateParameter(); phh.ParameterName = "$hh"; cmd.Parameters.Add(phh);
            var pcu = cmd.CreateParameter(); pcu.ParameterName = "$cu"; cmd.Parameters.Add(pcu);
            var puu = cmd.CreateParameter(); puu.ParameterName = "$uu"; cmd.Parameters.Add(puu);

            foreach (var p in list)
            {
                pe.Value = p.Email ?? "";
                pu.Value = p.Username ?? "";
                pc.Value = p.Coins;
                ph.Value = p.HighestScore;
                phe.Value = p.HighestScoreEasy;
                phn.Value = p.HighestScoreNormal;
                phh.Value = p.HighestScoreHard;
                pcu.Value = p.CreatedUtc.ToString("o");
                puu.Value = p.UpdatedUtc.ToString("o");
                cmd.ExecuteNonQuery();
            }
            trans.Commit();
        }

        public PlayerData? GetByEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return null;
            var all = LoadAll();
            return all.FirstOrDefault(p => string.Equals(p.Email, email, StringComparison.OrdinalIgnoreCase));
        }

        public PlayerData GetOrCreate(string email, string username)
        {
            var all = LoadAll();
            var existing = all.FirstOrDefault(p => string.Equals(p.Email, email, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                // đồng bộ tên nếu thay đổi
                if (!string.IsNullOrWhiteSpace(username) && existing.Username != username)
                {
                    existing.Username = username.Trim();
                    existing.UpdatedUtc = DateTime.UtcNow;
                    SaveAll(all);
                }
                return existing;
            }

            var pd = new PlayerData
            {
                Email = (email ?? "").Trim(),
                Username = (username ?? "").Trim(),
                Coins = 0,
                HighestScore = 0,
                HighestScoreEasy = 0,
                HighestScoreNormal = 0,
                HighestScoreHard = 0,
                CreatedUtc = DateTime.UtcNow,
                UpdatedUtc = DateTime.UtcNow
            };

            // If username missing, try to fetch from AuthUser table
            if (string.IsNullOrWhiteSpace(pd.Username))
            {
                try
                {
                    var auth = new AuthStore();
                    var u = auth.LoadAll().FirstOrDefault(a => string.Equals(a.Email?.Trim(), pd.Email, StringComparison.OrdinalIgnoreCase));
                    if (u != null && !string.IsNullOrWhiteSpace(u.Username)) pd.Username = u.Username.Trim();
                }
                catch { }
            }

            all.Add(pd);
            SaveAll(all);
            return pd;
        }

        public void Upsert(PlayerData data)
        {
            var all = LoadAll();
            var idx = all.FindIndex(p => string.Equals(p.Email, data.Email, StringComparison.OrdinalIgnoreCase));
            data.UpdatedUtc = DateTime.UtcNow;
            if (idx >= 0) all[idx] = data; else all.Add(data);
            SaveAll(all);
        }
    }
}
