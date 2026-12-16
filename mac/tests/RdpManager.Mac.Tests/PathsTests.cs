using RdpManager.Services;

namespace RdpManager.Mac.Tests;

public class PathsTests
{
    [Fact]
    public void Data_folder_follows_RDPMANAGER_DATA()
    {
        Assert.Equal(TestEnvironment.DataRoot, AppPaths.Root);
        Assert.Equal(Path.Combine(TestEnvironment.DataRoot, "connections.json"), AppPaths.ConnectionsFile);
    }

    [Fact]
    public void Ensure_creates_the_folders()
    {
        AppPaths.Ensure();
        Assert.True(Directory.Exists(AppPaths.RdpFilesDir));
        Assert.True(Directory.Exists(AppPaths.LogsDir));
    }
}

public class PrivateFolderTests
{
    [Fact]
    public void FolderIsOwnerOnly()
    {
        if (OperatingSystem.IsWindows()) return;
        var dir = Path.Combine(Path.GetTempPath(), "rdpm-private-" + Guid.NewGuid().ToString("N"));
        try
        {
            RdpManager.Services.AppPaths.Private(dir);
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(dir));
        }
        finally { Directory.Delete(dir); }
    }
}
