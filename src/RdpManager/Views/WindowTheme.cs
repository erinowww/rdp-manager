using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using RdpManager.Services;

namespace RdpManager.Views;

// Windows 11'de başlık çubuğunu pencere arka planıyla aynı renge boyar (açık/koyu temaya göre),
// böylece pencere tek parça görünür. Windows 10'da sessizce yok sayılır.
public static class WindowTheme
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public static void Apply(Window window)
    {
        window.SourceInitialized += (_, _) => Refresh(window);
    }

    public static void Refresh(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        var dark = ThemeService.IsDark ? 1 : 0;
        DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));
        if (window.Background is SolidColorBrush { Color: var c } && c.A == 255)
        {
            var bgr = c.R | (c.G << 8) | (c.B << 16);
            DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref bgr, sizeof(int));
        }
        var corner = DwmwcpRound;
        DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref corner, sizeof(int));
    }
}
