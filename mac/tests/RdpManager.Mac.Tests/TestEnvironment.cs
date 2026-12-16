using System.Runtime.CompilerServices;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace RdpManager.Mac.Tests;

// All tests run against a throw-away data folder (RDPMANAGER_DATA), set before any app type is touched.
internal static class TestEnvironment
{
    public static string DataRoot { get; } =
        Path.Combine(Path.GetTempPath(), "RdpManager.Mac.Tests", Guid.NewGuid().ToString("N"));

    [ModuleInitializer]
    internal static void Init()
    {
        Directory.CreateDirectory(DataRoot);
        Environment.SetEnvironmentVariable("RDPMANAGER_DATA", DataRoot);
    }

    public static string NewTempDir()
    {
        var dir = Path.Combine(DataRoot, "t-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    // mac/ folder of the repository (tests run from mac/tests/.../bin/<cfg>/net8.0).
    public static string MacRoot
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "RdpManager.Mac.sln"))) dir = dir.Parent;
            return dir?.FullName ?? throw new DirectoryNotFoundException("mac/ folder not found");
        }
    }
}
