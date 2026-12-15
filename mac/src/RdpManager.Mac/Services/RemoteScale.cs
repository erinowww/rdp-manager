using System.Text.Json;

namespace RdpManager.Services;

// How large things look on the remote Windows. The desktop is always sent at the Mac's real pixel
// size (sharp on Retina); Windows is told to scale its text and icons by this percentage. Auto
// matches the Mac screen (200% on Retina), so text is the same size as in Mac apps.
// Kept in settings.json as an extra field, so the Windows app ignores and preserves it.
public static class RemoteScale
{
    private const string Key = "MacRemoteScale";

    public static readonly int[] Choices = { 0, 100, 125, 150, 175, 200, 250, 300 };

    public static event Action? Changed;

    public static int Setting
    {
        get
        {
            var data = AppSettings.Current.ExtensionData;
            if (data is not null && data.TryGetValue(Key, out var value) && value.ValueKind == JsonValueKind.Number
                && value.TryGetInt32(out var percent) && Choices.Contains(percent))
                return percent;
            return 0;
        }
        set
        {
            var settings = AppSettings.Current;
            settings.ExtensionData ??= new Dictionary<string, JsonElement>();
            settings.ExtensionData[Key] = JsonSerializer.SerializeToElement(Choices.Contains(value) ? value : 0);
            try { settings.Save(); }
            catch (Exception ex) { Logger.Error("Ölçek ayarı kaydedilemedi", ex); }
            Changed?.Invoke();
        }
    }

    // Percent to send for a screen with the given backing scale (1.0 normal, 2.0 Retina).
    public static int Effective(double screenScaling, int setting)
    {
        var percent = setting > 0 ? setting : (int)Math.Round(screenScaling * 100);
        return Math.Clamp(percent, 100, 500);
    }

    public static string Label(int setting) =>
        setting == 0 ? MacText.T("Mac.ScaleAuto") : MacText.T("Mac.ScalePercent", setting);
}
