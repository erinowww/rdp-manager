using System.IO;
using System.Text.Json;
using RdpManager.Models;

namespace RdpManager.Services;

// Kimlik bilgisi profillerini %APPDATA%\RdpManager\profiles.json içinde saklar (şifresiz).
public static class ProfileStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static string FilePath => Path.Combine(AppPaths.Root, "profiles.json");

    public static List<CredentialProfile> All { get; } = Load();

    public static CredentialProfile? Find(Guid? id) => id is { } g ? All.FirstOrDefault(p => p.Id == g) : null;

    // Bağlantı bir profile bağlıysa profilin kullanıcısı, değilse kendi kullanıcısı.
    public static string UsernameFor(RdpConnection c) => Find(c.ProfileId)?.Username ?? c.Username;

    // Kayıtlı şifre (profilden ya da bağlantının kendisinden); yoksa null.
    public static string? PasswordFor(RdpConnection c) =>
        Find(c.ProfileId) is { } p ? CredentialService.ReadTarget(p.CredentialTarget)
        : c.SavePassword ? CredentialService.Read(c.Host)
        : null;

    private static List<CredentialProfile> Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<List<CredentialProfile>>(File.ReadAllText(FilePath), JsonOptions) ?? new();
        }
        catch (Exception ex)
        {
            Logger.Error("profiles.json okunamadı", ex);
        }
        return new List<CredentialProfile>();
    }

    public static void Save()
    {
        AppPaths.Ensure();
        AtomicFile.WriteAllText(FilePath, JsonSerializer.Serialize(All, JsonOptions));
    }
}
