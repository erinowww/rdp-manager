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

    private static List<CredentialProfile> Load() => Load(FilePath);

    internal static List<CredentialProfile> Load(string path)
    {
        try
        {
            if (File.Exists(path))
                return Sanitize(JsonSerializer.Deserialize<List<CredentialProfile?>>(File.ReadAllText(path), JsonOptions));
        }
        catch (Exception ex)
        {
            Logger.Error("profiles.json okunamadı", ex);
        }
        return new List<CredentialProfile>();
    }

    // "null" kayıtlar ve alanlar (elle düzenlenmiş ya da içe aktarılan dosya) atlanır/boşaltılır.
    internal static List<CredentialProfile> Sanitize(IEnumerable<CredentialProfile?>? profiles)
    {
        var list = new List<CredentialProfile>();
        foreach (var p in profiles ?? Enumerable.Empty<CredentialProfile?>())
        {
            if (p is null) continue;
            p.Name ??= "";
            p.Username ??= "";
            list.Add(p);
        }
        return list;
    }

    public static void Save()
    {
        AppPaths.Ensure();
        Save(All, FilePath);
    }

    internal static void Save(IEnumerable<CredentialProfile> profiles, string path) =>
        AtomicFile.WriteAllText(path, JsonSerializer.Serialize(profiles, JsonOptions));
}
