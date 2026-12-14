using System.IO;

namespace RdpManager.Services;

public static class AppPaths
{
    // %APPDATA%\RdpManager (test için RDPMANAGER_DATA ortam değişkeniyle değiştirilebilir)
    public static string Root { get; } =
        Environment.GetEnvironmentVariable("RDPMANAGER_DATA") is { Length: > 0 } custom
            ? custom
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RdpManager");

    public static string ConnectionsFile => Path.Combine(Root, "connections.json");
    public static string RdpFilesDir => Path.Combine(Root, "rdp");
    public static string LogsDir => Path.Combine(Root, "logs");

    public static void Ensure()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(RdpFilesDir);
        Directory.CreateDirectory(LogsDir);
    }
}
