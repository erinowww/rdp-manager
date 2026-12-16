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
    public string Language { get; set; } = "";
    public bool TouchpadSwipe { get; set; } = true; // üç parmakla oturumlar arası geçiş // "" = Windows diline göre (Türkçe ise tr, değilse en)
    public int RemoteScale { get; set; } // uzak Windows'ta yazı/simge ölçeği (%); 0 = bu ekrana göre otomatik
    public bool EdgeArrows { get; set; } = true; // tam ekranda kenar okları ile oturumlar arası geçiş

    // Bilinmeyen ayarlar korunur: daha yeni bir sürümün ayarları bu sürümde kaydedince silinmez.
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static string FilePath => Path.Combine(AppPaths.Root, "settings.json");

    public static AppSettings Current { get; private set; } = Load(FilePath);

    internal static AppSettings Load(string path)
    {
        try
        {
            if (File.Exists(path))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions) ?? new();
        }
        catch (Exception ex)
        {
            Logger.Warn($"Ayarlar okunamadı, varsayılanlar kullanılıyor: {ex.Message}");
        }
        return new AppSettings();
    }

    public void Save() => Save(FilePath);

    internal void Save(string path)
    {
        AppPaths.Ensure();
        AtomicFile.WriteAllText(path, JsonSerializer.Serialize(this, JsonOptions));
    }
}
