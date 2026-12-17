using System.IO;
using System.Text.Json;
using RdpManager.Models;

namespace RdpManager.Services;

// Bağlantıları %APPDATA%\RdpManager\connections.json içinde saklar.
// Şifreler burada DEĞİL, Windows Kimlik Yöneticisi'nde tutulur.
public class ConnectionStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public List<RdpConnection> Load()
    {
        AppPaths.Ensure();
        if (!File.Exists(AppPaths.ConnectionsFile))
            return new List<RdpConnection>();

        try
        {
            var json = File.ReadAllText(AppPaths.ConnectionsFile);
            return Sanitize(JsonSerializer.Deserialize<List<RdpConnection?>>(json, JsonOptions));
        }
        catch (Exception ex)
        {
            // Bozuk dosyayı kaybetmemek için yedeğini al.
            var backup = AppPaths.ConnectionsFile + $".bozuk-{DateTime.Now:yyyyMMddHHmmss}";
            try
            {
                File.Copy(AppPaths.ConnectionsFile, backup, overwrite: true);
                Logger.Error($"connections.json okunamadı, yedeği alındı: {backup}", ex);
            }
            catch (Exception copyEx)
            {
                // Yedek alınamasa da uygulama açılmalı; bozuk dosyaya dokunulmaz.
                Logger.Error($"connections.json okunamadı ve yedeği alınamadı: {copyEx.Message}", ex);
            }
            return new List<RdpConnection>();
        }
    }

    // Elle düzenlenmiş ya da içe aktarılan bir dosyadaki "null" kayıtlar ve alanlar arayüzü çökertmesin.
    internal static List<RdpConnection> Sanitize(IEnumerable<RdpConnection?>? connections)
    {
        var list = new List<RdpConnection>();
        foreach (var c in connections ?? Enumerable.Empty<RdpConnection?>())
        {
            if (c is null) continue;
            c.Name ??= "";
            c.Host ??= "";
            c.Username ??= "";
            list.Add(c);
        }
        return list;
    }

    // "TERMSRV/<sunucu>" kaydı aynı sunucuya giden tüm bağlantılarca paylaşılır: biri silinince
    // diğerinin kayıtlı şifresi de silinmesin.
    internal static bool SharesSavedPassword(IEnumerable<RdpConnection> all, RdpConnection c) =>
        all.Any(o => !ReferenceEquals(o, c) && o.SavePassword
                     && string.Equals(o.Host, c.Host, StringComparison.OrdinalIgnoreCase));

    public void Save(IEnumerable<RdpConnection> connections)
    {
        AppPaths.Ensure();
        var json = JsonSerializer.Serialize(connections, JsonOptions);

        // Önce geçici dosyaya yaz, sonra değiştir: yazma sırasında kesinti olursa kayıtlar bozulmaz.
        AtomicFile.WriteAllText(AppPaths.ConnectionsFile, json, keepBackup: true);
    }
}
