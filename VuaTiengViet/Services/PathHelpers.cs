using System.IO;

namespace VuaTiengViet.Services
{
    public static class PathHelpers
    {
        public static string FindDataFolder()
        {
            var dir = new DirectoryInfo(System.AppContext.BaseDirectory);

            // 1) Scan upward looking for an existing Data folder (usual case when running from project)
            for (int i = 0; i < 8 && dir != null; i++)
            {
                var candidate = Path.Combine(dir.FullName, "Data");
                if (Directory.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }

            // 2) Try to locate project root (look for *.csproj) and use Data folder next to it
            dir = new DirectoryInfo(System.AppContext.BaseDirectory);
            for (int i = 0; i < 8 && dir != null; i++)
            {
                var csproj = dir.GetFiles("*.csproj");
                if (csproj.Length > 0)
                {
                    var dataAtProject = Path.Combine(dir.FullName, "Data");
                    if (!Directory.Exists(dataAtProject)) Directory.CreateDirectory(dataAtProject);
                    return dataAtProject;
                }
                dir = dir.Parent;
            }

            // 3) Fallback: create Data next to the executable (previous behavior)
            var fallback = Path.Combine(System.AppContext.BaseDirectory, "Data");
            Directory.CreateDirectory(fallback);
            return fallback;
        }
    }
}
