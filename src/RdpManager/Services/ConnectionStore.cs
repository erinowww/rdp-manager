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
            return JsonSerializer.Deserialize<List<RdpConnection>>(json, JsonOptions) ?? new List<RdpConnection>();
        }
        catch (Exception ex)
        {
            // Bozuk dosyayı kaybetmemek için yedeğini al.
            var backup = AppPaths.ConnectionsFile + $".bozuk-{DateTime.Now:yyyyMMddHHmmss}";
            File.Copy(AppPaths.ConnectionsFile, backup, overwrite: true);
            Logger.Error($"connections.json okunamadı, yedeği alındı: {backup}", ex);
            return new List<RdpConnection>();
        }
    }

    public void Save(IEnumerable<RdpConnection> connections)
    {
        AppPaths.Ensure();
        var json = JsonSerializer.Serialize(connections, JsonOptions);

        // Önce geçici dosyaya yaz, sonra değiştir: yazma sırasında kesinti olursa kayıtlar bozulmaz.
        var temp = AppPaths.ConnectionsFile + ".tmp";
        File.WriteAllText(temp, json);
        if (File.Exists(AppPaths.ConnectionsFile))
            File.Replace(temp, AppPaths.ConnectionsFile, AppPaths.ConnectionsFile + ".bak");
        else
            File.Move(temp, AppPaths.ConnectionsFile);
    }
}
