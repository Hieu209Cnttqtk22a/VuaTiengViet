using System;
using System.IO;

namespace VuaTiengViet.Services
{
    internal static class DebugLog
    {
        private static readonly object _sync = new object();
        private static string LogPath
        {
            get
            {
                try
                {
                    var data = PathHelpers.FindDataFolder();
                    Directory.CreateDirectory(data);
                    return Path.Combine(data, "app.log");
                }
                catch
                {
                    return Path.Combine(AppContext.BaseDirectory ?? ".", "app.log");
                }
            }
        }

        public static void Info(string msg)
        {
            try
            {
                lock (_sync)
                {
                    File.AppendAllText(LogPath, $"[{DateTime.Now:O}] INFO: {msg}\r\n");
                }
            }
            catch { }
        }

        public static void Error(string msg, Exception? ex = null)
        {
            try
            {
                lock (_sync)
                {
                    File.AppendAllText(LogPath, $"[{DateTime.Now:O}] ERROR: {msg} {ex}\r\n");
                }
            }
            catch { }
        }
    }
}
