using System.IO;

namespace RdpManager.Services;

// Güncelleme öncesi otomatik yedek: connections.json, profiles.json ve settings.json
// %APPDATA%\RdpManager\backups\<zaman>-<neden>\ klasörüne kopyalanır. Şifreler bu dosyalarda olmadığı
// için yedekte de yoktur. En yeni birkaç yedek tutulur, eskileri silinir.
public static class DataBackup
{
    public const int Keep = 5;
    public static readonly string[] Files = { "connections.json", "profiles.json", "settings.json" };

    public static string BackupsDir => Path.Combine(AppPaths.Root, "backups");

    // Yedek klasörünün yolunu döner; yedeklenecek dosya yoksa null.
    public static string? Create(string reason)
    {
        var existing = Files.Select(f => Path.Combine(AppPaths.Root, f)).Where(File.Exists).ToList();
        if (existing.Count == 0) return null;

        var safeReason = string.Concat(reason.Where(ch => char.IsLetterOrDigit(ch) || ch is '.' or '-' or '_'));
        var dir = Path.Combine(BackupsDir, $"{DateTime.Now:yyyyMMdd-HHmmss-fff}-{safeReason}");
        Directory.CreateDirectory(dir);
        foreach (var file in existing)
            File.Copy(file, Path.Combine(dir, Path.GetFileName(file)), overwrite: true);
        Prune();
        Logger.Info($"Veri yedeği alındı: {dir}");
        return dir;
    }

    // Yedekteki dosyaları geri koyar (mevcut dosyalar önce ayrıca yedeklenir).
    public static void Restore(string backupDir)
    {
        if (!Directory.Exists(backupDir)) throw new DirectoryNotFoundException(backupDir);
        Create("before-restore");
        AppPaths.Ensure();
        foreach (var name in Files)
        {
            var source = Path.Combine(backupDir, name);
            if (File.Exists(source))
                AtomicFile.WriteAllText(Path.Combine(AppPaths.Root, name), File.ReadAllText(source));
        }
        Logger.Info($"Veri yedekten geri yüklendi: {backupDir}");
    }

    private static void Prune()
    {
        try
        {
            foreach (var old in Directory.GetDirectories(BackupsDir).OrderByDescending(d => d, StringComparer.Ordinal).Skip(Keep))
                Directory.Delete(old, recursive: true);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Eski yedekler silinemedi: {ex.Message}");
        }
    }
}
