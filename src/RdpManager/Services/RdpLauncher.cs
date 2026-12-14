using System.Diagnostics;
using System.IO;
using System.Text;
using RdpManager.Models;

namespace RdpManager.Services;

public static class RdpLauncher
{
    public static string WriteRdpFile(RdpConnection c)
    {
        AppPaths.Ensure();
        var path = Path.Combine(AppPaths.RdpFilesDir, $"{c.Id}.rdp");

        var sb = new StringBuilder();
        sb.AppendLine($"full address:s:{SingleLine(c.Host)}:{c.Port}");
        var username = SingleLine(ProfileStore.UsernameFor(c));
        if (!string.IsNullOrWhiteSpace(username))
            sb.AppendLine($"username:s:{username}");

        // Ekran
        sb.AppendLine($"screen mode id:i:{(c.FullScreen ? 2 : 1)}");
        sb.AppendLine("use multimon:i:0");
        sb.AppendLine("smart sizing:i:1");
        sb.AppendLine("dynamic resolution:i:1");
        sb.AppendLine("session bpp:i:32");

        // Kesintiye karşı: ağ koparsa mstsc oturumu kendisi yeniden kurar.
        sb.AppendLine("autoreconnection enabled:i:1");
        sb.AppendLine("autoreconnect max retries:i:20");
        sb.AppendLine("networkautodetect:i:1");
        sb.AppendLine("bandwidthautodetect:i:1");
        sb.AppendLine("connection type:i:7");

        // Düşük tüketim, yüksek kalite (uygulama içi bağlantıyla aynı ayarlar)
        sb.AppendLine("bitmapcachepersistenable:i:1");
        sb.AppendLine("compression:i:1");
        sb.AppendLine("disable wallpaper:i:1");
        sb.AppendLine("disable full window drag:i:1");
        sb.AppendLine("disable menu anims:i:1");
        sb.AppendLine("allow font smoothing:i:1");
        sb.AppendLine("allow desktop composition:i:1");

        // Kimlik doğrulama (NLA / CredSSP)
        sb.AppendLine("enablecredsspsupport:i:1");
        sb.AppendLine($"authentication level:i:{(c.IgnoreCertificateWarning ? 0 : 2)}");
        sb.AppendLine($"prompt for credentials:i:{(c.SavePassword ? 0 : 1)}");
        sb.AppendLine("negotiate security layer:i:1");

        // Kullanım kolaylığı
        sb.AppendLine("redirectclipboard:i:1");
        sb.AppendLine($"redirectprinters:i:{(AppSettings.Current.RedirectPrinters ? 1 : 0)}");
        sb.AppendLine("audiomode:i:0");
        sb.AppendLine("displayconnectionbar:i:1");

        File.WriteAllText(path, sb.ToString(), Encoding.Unicode);
        return path;
    }

    // .rdp dosyası satır tabanlıdır: elle düzenlenmiş bir kayıttaki satır sonu, dosyaya başka bir ayar ekleyemesin.
    internal static string SingleLine(string value) =>
        string.Concat(value.Where(ch => !char.IsControl(ch)));

    public static Process Launch(RdpConnection c)
    {
        var rdpFile = WriteRdpFile(c);
        var mstsc = Path.Combine(Environment.SystemDirectory, "mstsc.exe");

        var process = Process.Start(new ProcessStartInfo
        {
            FileName = mstsc,
            Arguments = $"\"{rdpFile}\"",
            UseShellExecute = false
        }) ?? throw new InvalidOperationException("mstsc.exe başlatılamadı.");
        Logger.Info($"Bağlantı başlatıldı: {c.Name} ({c.Host}:{c.Port}, kullanıcı: {ProfileStore.UsernameFor(c)})");
        return process;
    }
}
