using RdpManager.Services;

namespace RdpManager.Tests;

// Backups are made in the throw-away data folder set up by TestEnvironment.
public class DataBackupTests : IDisposable
{
    public DataBackupTests() => Cleanup();
    public void Dispose() => Cleanup();

    private static void Cleanup()
    {
        AppPaths.Ensure();
        if (Directory.Exists(DataBackup.BackupsDir)) Directory.Delete(DataBackup.BackupsDir, recursive: true);
        foreach (var name in DataBackup.Files)
        {
            var f = Path.Combine(AppPaths.Root, name);
            if (File.Exists(f)) File.Delete(f);
        }
    }

    private static string DataFile(string name) => Path.Combine(AppPaths.Root, name);

    [Fact]
    public void Create_returns_null_when_there_is_nothing_to_back_up()
    {
        Assert.Null(DataBackup.Create("test"));
    }

    [Fact]
    public void Create_copies_all_existing_data_files()
    {
        File.WriteAllText(DataFile("connections.json"), "[1]");
        File.WriteAllText(DataFile("settings.json"), "{}");

        var dir = DataBackup.Create("before-9.9.9");

        Assert.NotNull(dir);
        Assert.EndsWith("before-9.9.9", dir);
        Assert.Equal("[1]", File.ReadAllText(Path.Combine(dir!, "connections.json")));
        Assert.Equal("{}", File.ReadAllText(Path.Combine(dir!, "settings.json")));
        Assert.False(File.Exists(Path.Combine(dir!, "profiles.json")));
    }

    [Fact]
    public void Reason_is_sanitised_for_the_folder_name()
    {
        File.WriteAllText(DataFile("connections.json"), "[]");
        var dir = DataBackup.Create(@"..\..\evil:name*");
        Assert.NotNull(dir);
        Assert.Equal(Path.GetFullPath(DataBackup.BackupsDir), Path.GetFullPath(Path.GetDirectoryName(dir)!));
        Assert.EndsWith("....evilname", dir);
    }

    [Fact]
    public void Only_the_newest_backups_are_kept()
    {
        File.WriteAllText(DataFile("connections.json"), "[]");
        for (var i = 0; i < DataBackup.Keep + 3; i++)
        {
            DataBackup.Create($"n{i}");
            Thread.Sleep(5); // folder names carry milliseconds
        }

        var dirs = Directory.GetDirectories(DataBackup.BackupsDir);
        Assert.Equal(DataBackup.Keep, dirs.Length);
        Assert.Contains(dirs, d => d.EndsWith($"n{DataBackup.Keep + 2}"));
        Assert.DoesNotContain(dirs, d => d.EndsWith("n0"));
    }

    [Fact]
    public void Restore_puts_files_back_and_keeps_a_copy_of_the_current_state()
    {
        File.WriteAllText(DataFile("connections.json"), "[\"original\"]");
        var backup = DataBackup.Create("snapshot")!;
        Thread.Sleep(5);
        File.WriteAllText(DataFile("connections.json"), "[\"changed\"]");

        DataBackup.Restore(backup);

        Assert.Equal("[\"original\"]", File.ReadAllText(DataFile("connections.json")));
        var beforeRestore = Directory.GetDirectories(DataBackup.BackupsDir).Single(d => d.EndsWith("before-restore"));
        Assert.Equal("[\"changed\"]", File.ReadAllText(Path.Combine(beforeRestore, "connections.json")));
    }

    [Fact]
    public void Restore_of_missing_folder_throws_and_changes_nothing()
    {
        File.WriteAllText(DataFile("connections.json"), "[]");
        Assert.Throws<DirectoryNotFoundException>(() => DataBackup.Restore(Path.Combine(DataBackup.BackupsDir, "nope")));
        Assert.Equal("[]", File.ReadAllText(DataFile("connections.json")));
    }

    [Fact]
    public void Update_takes_a_backup_named_after_the_target_version()
    {
        File.WriteAllText(DataFile("settings.json"), "{ \"Theme\": 2 }");

        var dir = UpdateService.BackupBeforeUpdate(new Version(1, 5, 0, 0));

        Assert.NotNull(dir);
        Assert.EndsWith("before-1.5.0", dir);
        Assert.Equal("{ \"Theme\": 2 }", File.ReadAllText(Path.Combine(dir!, "settings.json")));
    }
}
