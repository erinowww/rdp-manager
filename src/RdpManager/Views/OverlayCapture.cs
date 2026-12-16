using System.Runtime.InteropServices;

namespace RdpManager.Views;

// Tam ekrandaki yüzen pencereler (üst çubuk, kenar okları) ekran görüntülerine girmez: oturum geçişi için
// alınan anlık görüntüde görünmemeleri gerekir. Ekran kaydıyla uygulamayı tanıtırken görünsünler diye
// RDPMANAGER_CAPTURE_OVERLAYS=1 ortam değişkeni bu dışlamayı kapatır.
internal static class OverlayCapture
{
    public static bool Excluded { get; } = Environment.GetEnvironmentVariable("RDPMANAGER_CAPTURE_OVERLAYS") != "1";

    [DllImport("user32.dll")]
    private static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);

    public static void Apply(IntPtr hwnd)
    {
        const uint excludeFromCapture = 0x11;
        if (Excluded) SetWindowDisplayAffinity(hwnd, excludeFromCapture);
    }
}
