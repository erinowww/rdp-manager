using System.IO;

namespace RdpManager.Services;

// Günlük dosyaları: %APPDATA%\RdpManager\logs\app-yyyyMMdd.log
public static class Logger
{
    private static readonly object Sync = new();
    private const int KeepDays = 30;

    // 30 günden eski günlük dosyalarını siler; günlükler sınırsız büyümesin.
    public static void CleanupOldLogs()
    {
        try
        {
            AppPaths.Ensure();
            var cutoff = DateTime.Now.AddDays(-KeepDays);
            foreach (var file in Directory.EnumerateFiles(AppPaths.LogsDir, "app-*.log"))
                if (File.GetLastWriteTime(file) < cutoff) File.Delete(file);
        }
        catch
        {
            // Temizlik yapılamazsa sorun değil.
        }
    }

    public static void Info(string message) => Write("INFO ", message);

    // Ölçüm günlüğü (ör. oturum geçiş süresi): yalnızca RDPMANAGER_PERFLOG=1 iken yazılır, normalde diske hiçbir şey yazmaz.
    public static bool PerfEnabled { get; } = Environment.GetEnvironmentVariable("RDPMANAGER_PERFLOG") == "1";

    public static void Perf(string message)
    {
        if (PerfEnabled) Write("PERF ", message);
    }

    public static void Warn(string message) => Write("WARN ", message);

    public static void Error(string message, Exception? ex = null) =>
        Write("ERROR", ex is null ? message : $"{message}: {ex}");

    private static void Write(string level, string message)
    {
        try
        {
            AppPaths.Ensure();
            var file = Path.Combine(AppPaths.LogsDir, $"app-{DateTime.Now:yyyyMMdd}.log");
            lock (Sync)
            {
                File.AppendAllText(file, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Günlük yazılamazsa uygulama çalışmaya devam etmeli.
        }
    }
}
