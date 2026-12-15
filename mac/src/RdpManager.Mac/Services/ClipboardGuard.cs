using Avalonia.Input.Platform;
using Avalonia.Threading;

namespace RdpManager.Services;

// Windows App on the Mac cannot read a password from the app (there is no Keychain hand-off and .rdp
// files can't carry one), so a saved password is put on the clipboard for a short time and removed
// again, unless something else has been copied in the meantime.
public static class ClipboardGuard
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(60);
    private static DispatcherTimer? _timer;

    public static async Task CopyTemporarilyAsync(IClipboard clipboard, string secret)
    {
        await clipboard.SetTextAsync(secret);
        _timer?.Stop();
        _timer = new DispatcherTimer { Interval = Lifetime };
        _timer.Tick += async (_, _) =>
        {
            _timer?.Stop();
            try
            {
                if (await clipboard.TryGetTextAsync() == secret) await clipboard.ClearAsync();
            }
            catch (Exception ex)
            {
                Logger.Warn($"Pano temizlenemedi: {ex.Message}");
            }
        };
        _timer.Start();
    }
}
