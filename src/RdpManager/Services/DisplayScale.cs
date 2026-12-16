namespace RdpManager.Services;

// How large text and icons look on the remote Windows. The desktop is always sent at this screen's real
// pixel size (sharp); Windows on the other side is told to scale its text and icons by this percentage.
// Automatic (0) uses this computer's own display scale, so remote text is the same size as local text
// (e.g. 150 % on a laptop set to 150 %). Same idea as the Mac version's display menu.
public static class DisplayScale
{
    public static readonly int[] Choices = { 0, 100, 125, 150, 175, 200, 250, 300 };

    // Percent to send, for a screen whose Windows scale is systemScale (1.0 = 100 %).
    public static int Effective(double systemScale, int setting)
    {
        var percent = Choices.Contains(setting) && setting > 0 ? setting : (int)Math.Round(systemScale * 100);
        return Math.Clamp(percent, 100, 500);
    }

    // The RDP "device scale" only accepts 100, 140 or 180.
    public static uint DeviceScale(int percent) => percent < 125 ? 100u : percent < 175 ? 140u : 180u;

    // Physical size in millimetres for a size in pixels at the given scale (the server uses it for DPI).
    public static uint Millimetres(int pixels, double systemScale) =>
        (uint)Math.Max(1, Math.Round(pixels * 25.4 / (96 * Math.Max(0.5, systemScale))));
}
