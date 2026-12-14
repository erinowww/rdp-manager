using RdpManager.Services;

namespace RdpManager.Tests;

public class AppPathsTests
{
    [Fact]
    public void Root_honours_RDPMANAGER_DATA_override()
    {
        Assert.Equal(TestEnvironment.DataRoot, AppPaths.Root);
    }

    [Fact]
    public void Ensure_creates_data_logs_and_rdp_folders()
    {
        AppPaths.Ensure();
        Assert.True(Directory.Exists(AppPaths.Root));
        Assert.True(Directory.Exists(AppPaths.LogsDir));
        Assert.True(Directory.Exists(AppPaths.RdpFilesDir));
    }
}
