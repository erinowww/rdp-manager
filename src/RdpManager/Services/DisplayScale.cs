namespace RdpManager.Services;

// How large text and icons look on the remote Windows. The desktop is always sent at this screen's real
// pixel size (sharp); Windows on the other side is told to scale its text and icons by this percentage.
// Automatic (0) uses this computer's own display scale, so remote text is the same size as local text
// (e.g. 150 % on a laptop set to 150 %). Same idea as the Mac version's display menu.
// Below 100 % (zoom out) Windows cannot scale its text smaller, so a larger desktop is sent instead
// (e.g. twice the size at 50 %) and the picture is shrunk to fit: more fits on screen, text is smaller.
public static class DisplayScale
{
    public static readonly int[] Choices = { 0, 50, 75, 100, 125, 150, 175, 200, 250, 300 };

    // Percent to send, for a screen whose Windows scale is systemScale (1.0 = 100 %).
    public static int Effective(double systemScale, int setting)
    {
        if (setting > 0 && Choices.Contains(setting)) return setting;
        return Math.Clamp((int)Math.Round(systemScale * 100), 100, 500); // automatic never zooms out
    }

    // The remote Windows text scale: never below 100 %.
    public static int RemoteText(int percent) => Math.Max(100, percent);

    // Remote desktop size for a window of widthPx x heightPx. Below 100 % the desktop is larger than the window
    // and the picture is shrunk to fit (the RDP control's SmartSizing).
    public static (int Width, int Height) DesktopSize(int widthPx, int heightPx, int percent)
    {
        if (percent >= 100) return (widthPx, heightPx);
        double f = 100.0 / Math.Max(50, percent);
        var w = (int)Math.Round(widthPx * f);
        var h = (int)Math.Round(heightPx * f);
        if (w > 8192 || h > 8192)
        {
            var k = Math.Min(8192.0 / w, 8192.0 / h);
            (w, h) = ((int)(w * k), (int)(h * k));
        }
        return (w, h);
    }

    // The RDP "device scale" only accepts 100, 140 or 180.
    public static uint DeviceScale(int percent) => percent < 125 ? 100u : percent < 175 ? 140u : 180u;

    // Physical size in millimetres for a size in pixels at the given scale (the server uses it for DPI).
    public static uint Millimetres(int pixels, double systemScale) =>
        (uint)Math.Max(1, Math.Round(pixels * 25.4 / (96 * Math.Max(0.5, systemScale))));
}
