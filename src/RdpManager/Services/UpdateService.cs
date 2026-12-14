using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace RdpManager.Services;

public record UpdateInfo(Version Version, string Notes, string ExePath);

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
                using var doc = JsonDocument.Parse(File.ReadAllText(json));
                var version = Version.Parse(doc.RootElement.GetProperty("Version").GetString() ?? "0.0");
                var notes = doc.RootElement.TryGetProperty("Notes", out var n) ? n.GetString() ?? "" : "";
                return version > CurrentVersion ? new UpdateInfo(version, notes, exe) : null;
            }
            catch (Exception ex)
            {
                Logger.Warn($"Güncelleme denetlenemedi ({folder}): {ex.Message}");
                return null;
            }
        });
    }

    // Çalışan exe silinemez ama yeniden adlandırılabilir: eskisini .old yap, yenisini yerine koy, yenisini başlat.
    public static async Task ApplyAsync(UpdateInfo info)
    {
        var current = CurrentExe;
        var incoming = current + ".new";
        var old = current + ".old";

        await Task.Run(() => File.Copy(info.ExePath, incoming, overwrite: true));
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
