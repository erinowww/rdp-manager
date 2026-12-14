using System.IO;
using System.Runtime.CompilerServices;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace RdpManager.Tests;

// All tests run against a throw-away data folder. AppPaths reads RDPMANAGER_DATA once, so it must be
// set before any application type is touched; a module initializer runs before the first test.
internal static class TestEnvironment
{
    public static string DataRoot { get; } =
        Path.Combine(Path.GetTempPath(), "RdpManager.Tests", Guid.NewGuid().ToString("N"));

    [ModuleInitializer]
    internal static void Init()
    {
        Directory.CreateDirectory(DataRoot);
        Environment.SetEnvironmentVariable("RDPMANAGER_DATA", DataRoot);
    }

    // A fresh, empty sub-folder for tests that need their own files.
    public static string NewTempDir()
    {
        var dir = Path.Combine(DataRoot, "t-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }
}
