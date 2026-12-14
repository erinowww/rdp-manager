using RdpManager.Services;

namespace RdpManager.Tests;

public class LoggerTests
{
    private static string TodayLog => Path.Combine(AppPaths.LogsDir, $"app-{DateTime.Now:yyyyMMdd}.log");

    [Fact]
    public void Messages_are_appended_with_level()
    {
        var marker = Guid.NewGuid().ToString("N");
        Logger.Info($"info {marker}");
        Logger.Warn($"warn {marker}");
        Logger.Error($"error {marker}", new InvalidOperationException("boom"));

        var text = File.ReadAllText(TodayLog);
        Assert.Contains($"[INFO ] info {marker}", text);
        Assert.Contains($"[WARN ] warn {marker}", text);
        Assert.Contains($"[ERROR] error {marker}", text);
        Assert.Contains("boom", text);
    }

    [Fact]
    public void Cleanup_removes_only_logs_older_than_30_days()
    {
        AppPaths.Ensure();
        var old = Path.Combine(AppPaths.LogsDir, "app-20000101.log");
        var recent = Path.Combine(AppPaths.LogsDir, "app-20000102.log");
        var other = Path.Combine(AppPaths.LogsDir, "keep-me.txt");
        foreach (var f in new[] { old, recent, other }) File.WriteAllText(f, "x");
        File.SetLastWriteTime(old, DateTime.Now.AddDays(-31));
        File.SetLastWriteTime(recent, DateTime.Now.AddDays(-29));
        File.SetLastWriteTime(other, DateTime.Now.AddDays(-100));

        Logger.CleanupOldLogs();

        Assert.False(File.Exists(old));
        Assert.True(File.Exists(recent));
        Assert.True(File.Exists(other));
    }
}

public class PerfLogTests
{
    [Fact]
    public void Perf_log_is_off_unless_explicitly_enabled()
    {
        // The test process does not set RDPMANAGER_PERFLOG, so nothing may be written.
        Assert.False(Logger.PerfEnabled);
        var marker = Guid.NewGuid().ToString("N");
        Logger.Perf(marker);
        var log = Path.Combine(AppPaths.LogsDir, $"app-{DateTime.Now:yyyyMMdd}.log");
        Assert.False(File.Exists(log) && File.ReadAllText(log).Contains(marker));
    }
}
