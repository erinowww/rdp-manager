using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace RdpManager.Services;

// Sha256: release.ps1'in version.json'a yazdığı özet. Eski yayınlarda yoksa null (doğrulama atlanır).
public record UpdateInfo(Version Version, string Notes, string ExePath, string? Sha256 = null);

// Onaylı güncelleme: yeni sürüm yalnızca yöneticinin yayınladığı paylaşım klasöründen alınır
// (<klasör>\RDPManager.exe + version.json). İnternete çıkılmaz; klasör ayarlı değilse hiçbir şey yapılmaz.
public static class UpdateService
{
    // Yeni dağıtılan exe'lerin hazır gelmesi için varsayılan klasör (Ayarlar'dan değiştirilebilir).
    public const string DefaultFolder = "";

    public static Version CurrentVersion => typeof(UpdateService).Assembly.GetName().Version ?? new Version(0, 0);

    private static string CurrentExe => Environment.ProcessPath ?? throw new InvalidOperationException("Exe yolu bulunamadı.");

    public static string Folder =>
        string.IsNullOrWhiteSpace(AppSettings.Current.UpdateFolder) ? DefaultFolder : AppSettings.Current.UpdateFolder.Trim();

    // Paylaşımda daha yeni sürüm varsa bilgisini döner; yoksa ya da ulaşılamıyorsa null.
    public static async Task<UpdateInfo?> CheckAsync()
    {
        var folder = Folder;
        if (folder.Length == 0) return null;
        return await Task.Run(() =>
        {
            try
            {
                var json = Path.Combine(folder, "version.json");
                var exe = Path.Combine(folder, "RDPManager.exe");
                if (!File.Exists(json) || !File.Exists(exe)) return null;
                return Evaluate(File.ReadAllText(json), CurrentVersion, exe);
            }
            catch (Exception ex)
            {
                Logger.Warn($"Güncelleme denetlenemedi ({folder}): {ex.Message}");
                return null;
            }
        });
    }

    // version.json içeriğini değerlendirir: yayınlanan sürüm çalışandan yeniyse güncelleme bilgisini döner.
    // Geçersiz içerikte istisna fırlatır (çağıran yakalar ve günlüğe yazar).
    internal static UpdateInfo? Evaluate(string versionJson, Version current, string exePath)
    {
        using var doc = JsonDocument.Parse(versionJson);
        var root = doc.RootElement;
        var version = Version.Parse(root.GetProperty("Version").GetString() ?? "0.0");
        var notes = root.TryGetProperty("Notes", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() ?? "" : "";
        var sha = root.TryGetProperty("Sha256", out var h) && h.ValueKind == JsonValueKind.String ? h.GetString() : null;
        return version > current ? new UpdateInfo(version, notes, exePath, string.IsNullOrWhiteSpace(sha) ? null : sha.Trim()) : null;
    }

    internal static string ComputeSha256(string file)
    {
        using var stream = File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    // Kopyalanan exe, yayınlanırken yazılan özetle aynı mı? Özet yoksa (eski yayın) true.
    internal static bool MatchesSha256(string file, string? expected) =>
        expected is null || string.Equals(ComputeSha256(file), expected, StringComparison.OrdinalIgnoreCase);

    // Çalışan exe silinemez ama yeniden adlandırılabilir: eskisini .old yap, yenisini yerine koy, yenisini başlat.
    // Güncelleme öncesi veri yedeği. Yedek alınamazsa güncelleme durmaz, yalnızca log'a yazılır.
    internal static string? BackupBeforeUpdate(Version target)
    {
        try { return DataBackup.Create($"before-{target.ToString(3)}"); }
        catch (Exception ex) { Logger.Warn($"Güncelleme öncesi yedek alınamadı: {ex.Message}"); return null; }
    }

    public static async Task ApplyAsync(UpdateInfo info)
    {
        var current = CurrentExe;
        var incoming = current + ".new";
        var old = current + ".old";

        await Task.Run(() => File.Copy(info.ExePath, incoming, overwrite: true));
        // Bütünlük: paylaşımdaki exe yayınlandıktan sonra değiştiyse ya da yarım kopyalandıysa uygulama.
        if (!await Task.Run(() => MatchesSha256(incoming, info.Sha256)))
        {
            File.Delete(incoming);
            throw new InvalidOperationException(
                "Güncelleme dosyası doğrulanamadı (SHA-256 eşleşmiyor). Yayınlayan kişiye haber verin.");
        }
        // Yeni sürüm açılmadan önce kayıtların bir kopyası alınır; sorun olursa geri dönülebilir.
        BackupBeforeUpdate(info.Version);
        if (File.Exists(old)) File.Delete(old);
        File.Move(current, old);
        try
        {
            File.Move(incoming, current);
        }
        catch
        {
            File.Move(old, current); // geri al
            throw;
        }
        Logger.Info($"Güncellendi: {CurrentVersion.ToString(3)} -> {info.Version.ToString(3)}");
        Process.Start(new ProcessStartInfo { FileName = current, UseShellExecute = false });
    }

    // Önceki güncellemeden kalan eski exe'yi temizle.
    public static void CleanupOldVersion()
    {
        try
        {
            var old = CurrentExe + ".old";
            if (File.Exists(old)) File.Delete(old);
        }
        catch
        {
            // Eski sürüm hâlâ kapanıyorsa bir sonraki açılışta silinir.
        }
    }
}
