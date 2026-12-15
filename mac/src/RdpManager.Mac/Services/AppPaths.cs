namespace RdpManager.Services;

public static class AppPaths
{
    // ~/Library/Application Support/RdpManager (RDPMANAGER_DATA overrides it, as on Windows; tests use it).
    public static string Root { get; } =
        Environment.GetEnvironmentVariable("RDPMANAGER_DATA") is { Length: > 0 } custom
            ? custom
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Library", "Application Support", "RdpManager");

    public static string ConnectionsFile => Path.Combine(Root, "connections.json");
    public static string RdpFilesDir => Path.Combine(Root, "rdp");
    public static string LogsDir => Path.Combine(Root, "logs");

    // Files copied on a server land here before Finder pastes them (cleaned up after a day).
    public static string ClipboardDir =>
        Environment.GetEnvironmentVariable("RDPMANAGER_DATA") is { Length: > 0 }
            ? Path.Combine(Root, "clipboard")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Library", "Caches", "RdpManager", "Clipboard");

    public static void Ensure()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(RdpFilesDir);
        Directory.CreateDirectory(LogsDir);
    }
}
