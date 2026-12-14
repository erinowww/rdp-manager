using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RdpManager.Services;

// Kare görünümdeki önizlemeler: her bağlantının son ekran görüntüsü, küçültülmüş olarak
// %APPDATA%\RdpManager\thumbs\<Id>.jpg içinde (yalnızca bu kullanıcının klasöründe) tutulur.
public static class ThumbnailStore
{
    private const int Width = 480;
    private static string Dir => Path.Combine(AppPaths.Root, "thumbs");
    private static string PathFor(Guid id) => Path.Combine(Dir, $"{id}.jpg");

    public static ImageSource? Load(Guid id)
    {
        var file = PathFor(id);
        if (!File.Exists(file)) return null;
        try
        {
            var img = new BitmapImage();
            img.BeginInit();
            img.CacheOption = BitmapCacheOption.OnLoad; // dosyayı kilitleme
            img.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            img.UriSource = new Uri(file);
            img.EndInit();
            img.Freeze();
            return img;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Önizleme okunamadı: {ex.Message}");
            return null;
        }
    }

    public static ImageSource? Save(Guid id, BitmapSource source)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            var scale = Math.Min(1.0, (double)Width / source.PixelWidth);
            BitmapSource small = scale < 1.0 ? new TransformedBitmap(source, new ScaleTransform(scale, scale)) : source;
            var encoder = new JpegBitmapEncoder { QualityLevel = 85 };
            encoder.Frames.Add(BitmapFrame.Create(small));
            var temp = PathFor(id) + ".tmp";
            using (var fs = File.Create(temp)) encoder.Save(fs);
            File.Move(temp, PathFor(id), overwrite: true);
            return Load(id);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Önizleme kaydedilemedi: {ex.Message}");
            return null;
        }
    }

    public static void Delete(Guid id)
    {
        try { File.Delete(PathFor(id)); }
        catch { /* yoksa sorun değil */ }
    }
}
