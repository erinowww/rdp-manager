using System.Windows.Forms.Integration;
using RdpManager.Models;

namespace RdpManager.Services;

// Uygulama içinde açılan tek bir Uzak Masaüstü oturumu.
public sealed class RdpSession : IDisposable
{
    // 1: bu bilgisayardan kesildi, 2: uzak tarafta oturum kapatıldı, 3: sunucu kesti — hata sayılmaz.
    private static readonly HashSet<int> NormalReasons = new() { 0, 1, 2, 3, 263, 2308 };

    internal static bool IsNormalDisconnect(int reason) => NormalReasons.Contains(reason);

    public RdpConnection Connection { get; }
    public WindowsFormsHost Host { get; }
    private readonly RdpClientControl _client = new() { Dock = System.Windows.Forms.DockStyle.Fill };
    private bool _closing;

    // Hata yoksa null; varsa okunabilir açıklama.
    public event Action<RdpSession, string?>? Ended;

    // Sunucu yeni masaüstü boyutunu uyguladı ve görüntü pencereye sığdırıldı.
    public event Action<RdpSession>? RemoteSizeApplied;

    // Oturum açıldı; çözünürlük ancak bundan sonra değiştirilebilir.
    public event Action<RdpSession>? LoggedIn;

    public RdpSession(RdpConnection connection)
    {
        Connection = connection;
        Host = new WindowsFormsHost { Child = _client };
        _client.Disconnected += OnDisconnected;
        _client.LoginComplete += OnLoginComplete;
        _client.RemoteDesktopSizeChanged += OnRemoteDesktopSizeChanged;
    }

    private void OnLoginComplete()
    {
        LoggedIn?.Invoke(this);
        RefitPicture();
        Later(3000, () => LogDisplay("oturum açıldı"));
    }

    // Sunucu yeni boyutu uyguladığı anda görüntüyü pencereye sığdır (beklemeden; kesik kare görünmesin).
    private void OnRemoteDesktopSizeChanged(int width, int height)
    {
        Logger.Perf($"event=remote_size w={width} h={height}");
        try
        {
            if (!_client.IsDisposed && _client.IsHandleCreated)
                _client.BeginInvoke(() =>
                {
                    ReassertSmartSizing();
                    RemoteSizeApplied?.Invoke(this);
                });
        }
        catch (InvalidOperationException) { }
    }

    // Uzak masaüstü oturum sırasında büyüyünce (%50 / %75 uzaklaştırma) bileşen görüntüyü pencereye yeniden
    // sığdırmıyor, 1:1 gösterip kesiyordu. SmartSizing'i kapatıp açmak sığdırmayı yeniler. Sunucu yeni boyutu
    // biraz geç uyguladığı için iki kez yapılır (gerçek Windows oturumunda denendi).
    private void RefitPicture()
    {
        Later(800, ReassertSmartSizing);
        Later(2500, ReassertSmartSizing);
    }

    private void ReassertSmartSizing()
    {
        try
        {
            dynamic adv = _client.Ocx.AdvancedSettings9;
            adv.SmartSizing = false;
            adv.SmartSizing = true;
        }
        catch (Exception ex)
        {
            Logger.Warn($"SmartSizing yeniden uygulanamadı: {ex.Message}");
        }
    }

    // Bir işi kısa süre sonra, bileşenin kendi iş parçacığında yap.
    private void Later(int ms, Action action) =>
        _ = Task.Delay(ms).ContinueWith(_ =>
        {
            try
            {
                if (!_client.IsDisposed && _client.IsHandleCreated) _client.BeginInvoke(action);
            }
            catch (InvalidOperationException) { } // pencere kapanmış
        });

    // Uzak masaüstünün boyutu ve küçültme ayarı (yalnızca sayılar; sorun ayıklamak için).
    internal void LogDisplay(string when)
    {
        try
        {
            dynamic ocx = _client.Ocx;
            bool smart = ocx.AdvancedSettings9.SmartSizing;
            Logger.Info($"Ekran [{when}]: uzak masaüstü {ocx.DesktopWidth}x{ocx.DesktopHeight}, "
                + $"pencere {_client.ClientSize.Width}x{_client.ClientSize.Height}, SmartSizing {smart}, ölçek %{_appliedScale}");
        }
        catch (Exception ex)
        {
            Logger.Warn($"Ekran bilgisi okunamadı: {ex.Message}");
        }
    }

    public void Connect(int widthPx, int heightPx, string? password, int scalePercent = 100, double systemScale = 1.0)
    {
        var c = Connection;
        dynamic ocx = _client.Ocx;

        ocx.Server = c.Host;
        var user = ProfileStore.UsernameFor(c);
        var slash = user.IndexOf('\\');
        if (slash > 0)
        {
            ocx.Domain = user[..slash];
            user = user[(slash + 1)..];
        }
        ocx.UserName = user;
        var (desktopW, desktopH) = DisplayScale.DesktopSize(widthPx, heightPx, scalePercent);
        ocx.DesktopWidth = Math.Clamp(desktopW, 640, 8192);
        ocx.DesktopHeight = Math.Clamp(desktopH, 480, 8192);
        (_appliedWidth, _appliedHeight) = (widthPx, heightPx);
        // Olmazsa oturum açılınca UpdateSessionDisplaySettings ile yeniden denenir.
        _appliedScale = ApplyScaleBeforeConnect(DisplayScale.RemoteText(scalePercent)) ? scalePercent : 100;
        ocx.ColorDepth = 32;
        ocx.ConnectingText = Loc.T("Session.Connecting");
        ocx.FullScreenTitle = c.Name;

        dynamic adv = ocx.AdvancedSettings9;
        adv.RDPPort = c.Port;
        Try("EnableCredSspSupport", () => adv.EnableCredSspSupport = true);
        // Pano: metin, resim ve dosya kopyala-yapıştır iki yönde de çalışır.
        Try("RedirectClipboard", () => adv.RedirectClipboard = true);
        // Yazıcılar: bu bilgisayarın yazıcıları uzak oturumda görünür (Easy Print sürücüsüyle).
        if (AppSettings.Current.RedirectPrinters)
            Try("RedirectPrinters", () => adv.RedirectPrinters = true);
        // Win, Win+R, Alt+Tab, Win+Shift+S gibi kısayollar, uzak masaüstü odaktayken (içine tıklanmışken) uzak
        // bilgisayara gider; uygulamanın listesinde ya da başka bir pencerede iken bu bilgisayarda kalır.
        // (1: odaktayken hep uzak. 2: yalnızca bileşenin kendi tam ekranında; bizim tam ekranımız o olmadığı için
        // 2 hiç devreye girmiyor ve kısayollar bu bilgisayarda açılıyordu.)
        const int hookMode = 1;
        try { ocx.SecuredSettings3.KeyboardHookMode = hookMode; }
        catch { Try("KeyboardHookMode", () => ocx.SecuredSettings2.KeyboardHookMode = hookMode); }
        // Pencere boyutu çözünürlükten farklıysa ölçekle; normalde çözünürlük pencereye uydurulur (Resize).
        Try("SmartSizing", () => adv.SmartSizing = true);
        Try("EnableAutoReconnect", () => adv.EnableAutoReconnect = true);
        Try("MaxReconnectAttempts", () => adv.MaxReconnectAttempts = 20);
        // Düşük tüketim, yüksek görüntü kalitesi:
        // - ekran görüntüleri diske önbelleklenir (bileşendeki adı gerçekten "Peristence" yazılır), veri sıkıştırılır;
        // - duvar kağıdı, pencere sürükleme içeriği ve menü animasyonları gönderilmez (ağ ve işlemci tasarrufu);
        // - yazı yumuşatma (ClearType) ve masaüstü kompozisyonu açık kalır, yani görüntü keskin ve modern görünür.
        Try("BitmapPeristence", () => adv.BitmapPeristence = 1);
        Try("Compress", () => adv.Compress = 1);
        const int disableWallpaper = 0x1, disableFullWindowDrag = 0x2, disableMenuAnimations = 0x4,
            enableFontSmoothing = 0x80, enableDesktopComposition = 0x100;
        Try("PerformanceFlags", () => adv.PerformanceFlags = disableWallpaper | disableFullWindowDrag
            | disableMenuAnimations | enableFontSmoothing | enableDesktopComposition);
        // 0: sertifika uyarısı gösterme, 2: güvenilmeyen sertifikada sor (mstsc varsayılanı)
        Try("AuthenticationLevel", () => adv.AuthenticationLevel = c.IgnoreCertificateWarning ? 0 : 2);

        if (!string.IsNullOrEmpty(password))
            _client.SetPassword(password);

        ocx.Connect();
        Logger.Info($"Bağlantı başlatıldı (uygulama içi): {c.Name} ({c.Host}:{c.Port}, kullanıcı: {ProfileStore.UsernameFor(c)})");
    }

    // Uzak Windows'a yazı/simge ölçeğini bağlanmadan önce bildir (ilk açılışta doğru boyutta gelsin).
    private bool ApplyScaleBeforeConnect(int percent)
    {
        if (percent == 100) return true;
        try
        {
            if (_client.GetOcx() is not IMsRdpExtendedSettings ext) return false;
            object desktop = (uint)percent;
            object device = DisplayScale.DeviceScale(percent);
            ext.PutProperty("DesktopScaleFactor", ref desktop);
            ext.PutProperty("DeviceScaleFactor", ref device);
            return true;
        }
        catch (Exception ex)
        {
            Logger.Warn($"RDP ölçeği ayarlanamadı: {ex.Message}");
            return false;
        }
    }

    // Resize bu değerlerle gerçekten yeni bir boyut gönderecek mi (bağlı ve boyut/ölçek farklı)?
    public bool NeedsResize(int widthPx, int heightPx, int scalePercent)
    {
        if (widthPx == _appliedWidth && heightPx == _appliedHeight && scalePercent == _appliedScale) return false;
        try { return (int)_client.Ocx.Connected == 1; }
        catch { return false; }
    }

    // Pencere boyutu ya da ölçek değişince uzak masaüstünün çözünürlüğünü ve ölçeğini de uydur.
    public void Resize(int widthPx, int heightPx, int scalePercent = 100, double systemScale = 1.0)
    {
        // Aynı boyuta tekrar çözünürlük göndermek uzak ekranı baştan çizdirir (siyah yanıp sönme); atla.
        if (widthPx == _appliedWidth && heightPx == _appliedHeight && scalePercent == _appliedScale) return;
        try
        {
            if ((int)_client.Ocx.Connected != 1) return; // bağlanmadan önce çözünürlük değiştirilemez
        }
        catch
        {
            return;
        }
        try
        {
            var (desktopW, desktopH) = DisplayScale.DesktopSize(widthPx, heightPx, scalePercent);
            var text = DisplayScale.RemoteText(scalePercent);
            _client.Ocx.UpdateSessionDisplaySettings(
                (uint)Math.Clamp(desktopW, 640, 8192), (uint)Math.Clamp(desktopH, 480, 8192),
                DisplayScale.Millimetres(widthPx, systemScale), DisplayScale.Millimetres(heightPx, systemScale),
                0u, (uint)text, DisplayScale.DeviceScale(text));
            _appliedWidth = widthPx;
            _appliedHeight = heightPx;
            _appliedScale = scalePercent;
            RefitPicture();
            Later(3000, () => LogDisplay($"boyut {desktopW}x{desktopH} istendi"));
        }
        catch (Exception ex)
        {
            Logger.Warn($"RDP ayarı uygulanamadı (UpdateSessionDisplaySettings): {ex.Message}");
        }
    }

    private int _appliedWidth, _appliedHeight, _appliedScale = 100;

    // Sadece bağlantıyı keser; sunucudaki oturum kapanmaz (logoff değil).
    // Klavye bu oturuma gitsin: gizlenen oturumda odak kalırsa yazılanlar görünmeyen bağlantıya gider.
    public void FocusInput()
    {
        try
        {
            if (!_client.IsDisposed && _client.IsHandleCreated) _client.Focus();
        }
        catch (Exception ex)
        {
            Logger.Warn($"Oturuma odaklanılamadı: {ex.Message}");
        }
    }

    public void Disconnect()
    {
        _closing = true;
        try
        {
            if ((int)_client.Ocx.Connected != 0)
            {
                _client.Ocx.Disconnect();
                return; // OnDisconnected gelince kapanır
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Bağlantı kesilirken: {ex.Message}");
        }
        Ended?.Invoke(this, null);
    }

    private void OnDisconnected(int reason)
    {
        string? error = null;
        if (!_closing && !IsNormalDisconnect(reason))
        {
            try
            {
                error = (string)_client.Ocx.GetErrorDescription((uint)reason, (uint)_client.Ocx.ExtendedDisconnectReason);
            }
            catch
            {
                // açıklama alınamazsa kodu göster
            }
            if (string.IsNullOrWhiteSpace(error)) error = Loc.T("Session.Disconnected", reason);
            Logger.Warn($"{Connection.Name}: {error} (kod {reason})");
        }
        Logger.Info($"Bağlantı kapandı: {Connection.Name} (kod {reason})");
        Ended?.Invoke(this, error);
    }

    private static void Try(string name, Action set)
    {
        try { set(); }
        catch (Exception ex) { Logger.Warn($"RDP ayarı uygulanamadı ({name}): {ex.Message}"); }
    }

    public void Dispose()
    {
        _client.Disconnected -= OnDisconnected;
        _client.LoginComplete -= OnLoginComplete;
        Ended = null;
        LoggedIn = null;
        Host.Child = null;
        _client.Dispose();
        Host.Dispose();
    }
}
