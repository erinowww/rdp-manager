using RdpManager.Services;

namespace RdpManager.Tests;

public class AtomicFileTests
{
    [Fact]
    public void Creates_new_file_without_leaving_temp_files()
    {
        var path = Path.Combine(TestEnvironment.NewTempDir(), "a.json");
        AtomicFile.WriteAllText(path, "one");
        Assert.Equal("one", File.ReadAllText(path));
        Assert.False(File.Exists(path + ".tmp"));
        Assert.False(File.Exists(path + ".bak"));
    }

    [Fact]
    public void Replaces_existing_file_and_optionally_keeps_backup()
    {
        var dir = TestEnvironment.NewTempDir();
        var noBak = Path.Combine(dir, "a.json");
        var withBak = Path.Combine(dir, "b.json");
        foreach (var p in new[] { noBak, withBak }) File.WriteAllText(p, "old");

        AtomicFile.WriteAllText(noBak, "new");
        AtomicFile.WriteAllText(withBak, "new", keepBackup: true);

        Assert.Equal("new", File.ReadAllText(noBak));
        Assert.False(File.Exists(noBak + ".bak"));
        Assert.Equal("new", File.ReadAllText(withBak));
        Assert.Equal("old", File.ReadAllText(withBak + ".bak"));
    }

    [Fact]
    public void Stale_temp_file_from_an_earlier_crash_does_not_block_saving()
    {
        var path = Path.Combine(TestEnvironment.NewTempDir(), "a.json");
        File.WriteAllText(path + ".tmp", "garbage from a crash");
        AtomicFile.WriteAllText(path, "good");
        Assert.Equal("good", File.ReadAllText(path));
    }
}
