using System.Diagnostics;
using RdpManager.Models;

namespace RdpManager.Services;

// Opens a connection in Microsoft's "Windows App" (formerly "Microsoft Remote Desktop"; same bundle id).
// The .rdp file is written by the shared RdpLauncher, so both platforms use the same connection settings.
// The app itself makes no network connections; Windows App does the connecting.
public static class MacLauncher
{
    public const string WindowsAppBundleId = "com.microsoft.rdc.macos";
    public const string AppStoreUrl = "macappstore://apps.apple.com/app/id1295203466";

    public static readonly string[] ClientLocations =
    {
        "/Applications/Windows App.app",
        "/Applications/Microsoft Remote Desktop.app",
    };

    public static bool IsClientInstalled() =>
        ClientLocations.Any(Directory.Exists)
        || ClientLocations.Any(p => Directory.Exists(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), p.TrimStart('/'))));

    // Throws ClientMissingException when Windows App is not installed.
    public static void Launch(RdpConnection c)
    {
        var rdpFile = RdpLauncher.WriteRdpFile(c);
        if (!OperatingSystem.IsMacOS())
            throw new PlatformNotSupportedException("Opening connections needs macOS.");

        var exit = Run("open", "-b", WindowsAppBundleId, rdpFile);
        if (exit != 0)
        {
            Logger.Warn($"Windows App açılamadı (open çıkış kodu {exit})");
            throw new ClientMissingException();
        }
        Logger.Info($"Bağlantı başlatıldı: {c.Name} ({c.Host}:{c.Port}, kullanıcı: {ProfileStore.UsernameFor(c)})");
    }

    public static void OpenInFinder(string path)
    {
        AppPaths.Ensure();
        if (OperatingSystem.IsMacOS()) Run("open", path);
    }

    public static void OpenUrl(string url)
    {
        if (OperatingSystem.IsMacOS()) Run("open", url);
    }

    private static int Run(string file, params string[] args)
    {
        var psi = new ProcessStartInfo(file) { UseShellExecute = false, RedirectStandardError = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi) ?? throw new InvalidOperationException($"{file} could not be started.");
        p.StandardError.ReadToEnd();
        p.WaitForExit(15000);
        return p.HasExited ? p.ExitCode : 0;
    }
}

public sealed class ClientMissingException : Exception
{
    public ClientMissingException() : base(MacText.T("Mac.ClientMissing")) { }
}
