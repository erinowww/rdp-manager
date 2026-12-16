using System.Diagnostics;

namespace RdpManager.Services;

// Opens folders in Finder and links in the default app (macOS "open").
public static class MacLauncher
{
    public static void OpenInFinder(string path)
    {
        AppPaths.Ensure();
        Open(path);
    }

    public static void OpenUrl(string url) => Open(url);

    private static void Open(string target)
    {
        if (!OperatingSystem.IsMacOS()) return;
        var psi = new ProcessStartInfo("open") { UseShellExecute = false };
        psi.ArgumentList.Add(target);
        using var _ = Process.Start(psi);
    }
}
