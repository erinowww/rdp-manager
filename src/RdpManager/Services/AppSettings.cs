using System.IO;
using System.Text.Json;

namespace RdpManager.Services;

// Uygulama ayarları: %APPDATA%\RdpManager\settings.json
public class AppSettings
{
    public bool ShowSplash { get; set; } = true;
    public bool FullScreenByDefault { get; set; } = true;
    public bool ConfirmCloseWithOpenSessions { get; set; } = true;
    public ThemeMode Theme { get; set; } = ThemeMode.System;
    public bool TileView { get; set; } = true; // varsayılan: kare görünüm
    public string UpdateFolder { get; set; } = "";
    public bool RedirectPrinters { get; set; } = true;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static string FilePath => Path.Combine(AppPaths.Root, "settings.json");

    public static AppSettings Current { get; private set; } = Load();

    private static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions) ?? new();
        }
        catch (Exception ex)
        {
            Logger.Warn($"Ayarlar okunamadı, varsayılanlar kullanılıyor: {ex.Message}");
        }
        return new AppSettings();
    }

    public void Save()
    {
        AppPaths.Ensure();
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
    }
}
