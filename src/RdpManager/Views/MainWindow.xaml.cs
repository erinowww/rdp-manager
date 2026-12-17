using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Views;

public partial class MainWindow : Window
{
    private readonly ConnectionStore _store = new();
    private readonly List<RdpConnection> _all;
    private readonly ObservableCollection<RdpConnection> _visible = new();
    private readonly Dictionary<Guid, RdpSession> _sessions = new();
    private readonly ObservableCollection<RdpConnection> _open = new();
    private readonly System.Windows.Threading.DispatcherTimer _resizeTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };

    public MainWindow()
    {
        InitializeComponent();
        (AppSettings.Current.TileView ? TileViewToggle : ListViewToggle).IsChecked = true;
        WindowTheme.Apply(this);
        _all = _store.Load();
        ConnectionList.ItemsSource = _visible;
        OpenList.ItemsSource = _open;
        _open.CollectionChanged += (_, _) =>
        {
            OpenHeader.Visibility = _open.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            for (var i = 0; i < _open.Count; i++) _open[i].SlotNumber = i + 1;
        };
        _resizeTimer.Tick += ResizeTimer_Tick;
        Refresh();
        Logger.Info($"{_all.Count} kayıtlı bağlantı yüklendi.");
        Loaded += async (_, _) => await CheckForUpdateAsync(silent: true);
        Loc.LanguageChanged += OnLanguageChanged;
        Closed += (_, _) => Loc.LanguageChanged -= OnLanguageChanged;
    }

    // Dokunmatik yüzeyde üç parmakla yatay kaydırma: Mac'teki masaüstü geçişi gibi sonraki/önceki oturum.
    private TouchpadInput? _touchpad;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        _touchpad = TouchpadInput.TryRegister(hwnd);
        if (_touchpad is null) return;
        _touchpad.Swiped += SwipeSessions;
        System.Windows.Interop.HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // handled false kalır: WM_INPUT'u Windows da işlemeli.
        if (msg == TouchpadInput.WM_INPUT) _touchpad?.Handle(lParam);
        return IntPtr.Zero;
    }

    // +1: sonraki oturum (parmaklar sola), -1: önceki oturum (parmaklar sağa). Uçta durur, başa sarmaz.
    private void SwipeSessions(int direction)
    {
        if (!AppSettings.Current.TouchpadSwipe || _animating || CurrentSession is not { } current) return;
        var index = _open.IndexOf(current.Connection) + direction;
        if (index < 0 || index >= _open.Count) return;
        Logger.Perf($"swipe direction={(direction > 0 ? "next" : "previous")} sessions={_sessions.Count}");
        SwitchTo(_open[index]);
    }

    // XAML metinleri DynamicResource ile kendiliğinden değişir; koddan yazılanlar burada yenilenir.
    private void OnLanguageChanged()
    {
        foreach (var c in _all) c.RefreshTexts();
        StatusText.Text = Loc.T("Main.Status", _all.Count, AppPaths.Root);
        if (_pendingUpdate is { } info)
            UpdateTitle.Text = Loc.T("Main.UpdateReady", info.Version.ToString(3), UpdateService.CurrentVersion.ToString(3));
    }

    private void Refresh()
    {
        var q = SearchBox.Text.Trim();
        _visible.Clear();
        foreach (var c in _all
                     .Where(c => q.Length == 0
                                 || c.Name.Contains(q, StringComparison.CurrentCultureIgnoreCase)
                                 || c.Host.Contains(q, StringComparison.CurrentCultureIgnoreCase))
                     .OrderByDescending(c => c.IsFavorite)
                     .ThenByDescending(c => c.LastConnectedAt ?? DateTime.MinValue)
                     .ThenBy(c => c.Name))
        {
            c.DisplayUser = ProfileStore.Find(c.ProfileId)?.Name ?? c.Username;
            c.Thumbnail ??= ThumbnailStore.Load(c.Id);
            _visible.Add(c);
        }

        EmptyText.Visibility = _all.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        StatusText.Text = Loc.T("Main.Status", _all.Count, AppPaths.Root);
    }

    private void Persist()
    {
        _store.Save(_all);
        Refresh();
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new ConnectionDialog { Owner = this };
        if (dlg.ShowDialog() != true) return;

        _all.Add(dlg.Result);
        Persist();
        Logger.Info($"Bağlantı eklendi: {dlg.Result.Name} ({dlg.Result.Host}:{dlg.Result.Port})");
    }

    private void Edit(RdpConnection c)
    {
        var dlg = new ConnectionDialog(c) { Owner = this };
        if (dlg.ShowDialog() != true) return;
        Persist();
        Logger.Info($"Bağlantı güncellendi: {c.Name}");
    }

    private void Delete(RdpConnection c)
    {
        if (MessageBox.Show(Loc.T("Main.DeleteConfirm", c.Name), Loc.T("Common.Delete"),
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        if (_sessions.TryGetValue(c.Id, out var session)) session.Disconnect();
        ThumbnailStore.Delete(c.Id);
        if (c.SavePassword && !ConnectionStore.SharesSavedPassword(_all, c)) CredentialService.Delete(c.Host);
        _all.Remove(c);
        Persist();
        Logger.Info($"Bağlantı silindi: {c.Name}");
    }

    // Uygulama kendisi ağa bağlanmaz (ping/port kontrolü yok); bağlantıyı Windows'un RDP bileşeni kurar.
    private void Connect(RdpConnection c)
    {
        // Zaten bağlıysa aynı buton bağlantıyı keser.
        if (_sessions.TryGetValue(c.Id, out var running))
        {
            DisconnectSession(running);
            return;
        }

        var password = ProfileStore.PasswordFor(c);
        if (string.IsNullOrEmpty(password))
        {
            var prompt = new PasswordPrompt(c) { Owner = this };
            if (prompt.ShowDialog() != true) return;
            password = prompt.Password;
        }

        // Yeni oturumun penceresi eklenmeden önce öndeki oturumun son karesini al; eklendikten sonra
        // alınan görüntüde yeni (henüz boş) RDP penceresi görünebilir.
        KeepOutgoingSnapshot(c.Id);
        var session = new RdpSession(c);
        session.Ended += OnSessionEnded;
        session.LoggedIn += OnSessionLoggedIn;
        _sessions[c.Id] = session;
        _open.Add(c);
        c.IsConnected = true;
        SessionArea.Children.Insert(0, session.Host);
        Logger.Perf($"event=connect sessions={_sessions.Count}");
        ShowSession(c, keepOutgoing: false);
        if (c.FullScreen) EnterFullScreen();

        // Bileşen pencereye yerleşince boyutu belli olur; o zaman bağlan.
        Dispatcher.BeginInvoke(() =>
        {
            try
            {
                var (w, h) = SessionSizePx();
                session.Connect(w, h, password, RemoteScalePercent(), SystemScale());
                c.LastConnectedAt = DateTime.Now;
                _store.Save(_all);
            }
            catch (Exception ex)
            {
                Logger.Error($"Uzak Masaüstü başlatılamadı: {c.Name}", ex);
                MessageBox.Show(this, Loc.T("Main.LaunchFailed", ex.Message), Loc.T("Common.Error"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
                CloseSession(session);
            }
        }, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    // Oturum açılınca çözünürlüğü pencereye birebir uydur: ölçekleme olmaz, görüntü keskin kalır.
    private void OnSessionLoggedIn(RdpSession session)
    {
        Dispatcher.BeginInvoke(async () =>
        {
            await Task.Delay(1000); // oturum açılır açılmaz çözünürlük değişikliği reddedilebiliyor
            var (w, h) = SessionSizePx();
            if (w > 0 && h > 0 && _sessions.ContainsValue(session)) session.Resize(w, h, RemoteScalePercent(), SystemScale());

            // Kare görünüm için ilk önizleme: masaüstü yerleşsin diye biraz bekle, tek seferlik.
            await Task.Delay(5000);
            if (_sessions.ContainsValue(session) && _shownId == session.Connection.Id && !_animating
                && CaptureScreen(SessionArea) is { } snap)
                Remember(session, snap);
        });
    }

    private void OnSessionEnded(RdpSession session, string? error)
    {
        Dispatcher.BeginInvoke(() =>
        {
            CloseSession(session);
            if (error is not null)
                MessageBox.Show(this, error, session.Connection.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
        });
    }

    private void CloseSession(RdpSession session)
    {
        var c = session.Connection;
        if (!_sessions.Remove(c.Id)) return;
        var wasShown = _shownId == c.Id;
        SessionArea.Children.Remove(session.Host);
        _snapshots.Remove(c.Id);
        _open.Remove(c);
        c.IsConnected = false;
        c.IsShown = false;
        session.Dispose();
        Logger.Perf($"event=close sessions={_sessions.Count}");
        StatusText.Text = Loc.T("Main.SessionClosed", c.Name);
        if (!wasShown) return;

        // Tam ekranda başka oturum varsa ona geç; yoksa listeye dön.
        _shownId = null;
        if (_open.Count > 0) ShowSession(_open[0]);
        else
        {
            ExitFullScreen();
            ShowHome();
        }
    }

    // Animasyonsuz geçişte giden oturumun son karesini sakla; yoksa ona geri kaydırırken gösterilecek
    // görüntü olmaz ve kayma boş (siyah) bir alanla yapılır.
    private void KeepOutgoingSnapshot(Guid next)
    {
        if (!_animating && _shownId is { } previous && previous != next
            && SessionPanel.Visibility == Visibility.Visible && CurrentSession is { } outgoing
            && outgoing.Host.Visibility == Visibility.Visible && CaptureScreen(SessionArea) is { } last)
            _snapshots[previous] = last;
    }

    private void ShowSession(RdpConnection c, bool keepOutgoing = true)
    {
        if (!_sessions.TryGetValue(c.Id, out var session)) return;
        EndCover();
        if (keepOutgoing) KeepOutgoingSnapshot(c.Id);
        _shownId = c.Id;
        HomeNav.IsChecked = false;
        foreach (var s in _sessions.Values)
        {
            s.Connection.IsShown = s == session;
            // Hidden (Collapsed değil): gizli oturum boyutunu korur. Collapsed olunca RDP penceresi 0x0'a
            // küçülüyor, geri açılınca yeniden çizilip bir anlığına siyah görünüyordu.
            s.Host.Visibility = s == session ? Visibility.Visible : Visibility.Hidden;
        }
        SessionTitle.Text = c.Name;
        SessionAddress.Text = c.Address;
        ListPanel.Visibility = Visibility.Collapsed;
        SessionPanel.Visibility = Visibility.Visible;
        // Gizliyken pencere boyutu değişmiş olabilir; çözünürlüğü uydur (boyut aynıysa hiçbir şey yapılmaz).
        _resizeTimer.Stop();
        _resizeTimer.Start();
        if (IsActive || IsAppForeground())
            Dispatcher.BeginInvoke(() =>
            {
                if (_shownId != c.Id) return;
                if (!IsActive) Activate(); // ör. tam ekran çubuğu ya da kenar oku etkin kaldıysa
                session.FocusInput();
            }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private void ShowHome()
    {
        // Sonraki geçişte kaydırılacak görüntü hazır olsun.
        if (CurrentSession is { } current && CaptureScreen(SessionArea) is { } snap)
            _snapshots[current.Connection.Id] = snap; // yalnızca bellekte, geçiş animasyonu için
        _shownId = null;
        HomeNav.IsChecked = true;
        foreach (var s in _sessions.Values)
        {
            s.Connection.IsShown = false;
            s.Host.Visibility = Visibility.Hidden;
        }
        SessionPanel.Visibility = Visibility.Hidden;
        ListPanel.Visibility = Visibility.Visible;
        Refresh();
    }

    private Guid? _shownId;
    private bool _animating;
    private readonly Dictionary<Guid, BitmapSource> _snapshots = new();

    private RdpSession? CurrentSession =>
        _shownId is { } id && _sessions.TryGetValue(id, out var s) ? s : null;

    // Oturumlar arası geçiş: Mac'teki masaüstü kaydırma gibi eski ekran bir yana kayar, yenisi gelir.
    // RDP penceresi WPF ile canlandırılamadığı için kayma sırasında anlık görüntüleri kaydırırız.
    private async void SwitchTo(RdpConnection target)
    {
        var current = CurrentSession;
        if (current is null || current.Connection == target || _animating
            || SessionPanel.Visibility != Visibility.Visible || !_sessions.ContainsKey(target.Id))
        {
            ShowSession(target);
            return;
        }

        var width = SessionArea.ActualWidth;
        var from = CaptureScreen(SessionArea);
        if (from is null || width <= 0)
        {
            ShowSession(target);
            return;
        }
        _snapshots[current.Connection.Id] = from; // yalnızca bellekte, geçiş animasyonu için
        // Hedefin görüntüsü yoksa kare görünüm önizlemesi kullanılır; o da yoksa boş alan kaydırmak yerine
        // animasyonsuz geçilir (siyah kare görünmesin).
        var to = _snapshots.TryGetValue(target.Id, out var snap) ? snap : target.Thumbnail;
        if (to is null)
        {
            ShowSession(target);
            RepaintNow(target);
            return;
        }

        _animating = true;
        var switchTimer = System.Diagnostics.Stopwatch.StartNew();
        var dir = _open.IndexOf(target) > _open.IndexOf(current.Connection) ? 1 : -1;
        foreach (var img in new[] { SlideFrom, SlideTo })
        {
            img.Width = width;
            img.Height = SessionArea.ActualHeight;
        }
        SlideFrom.Source = from;
        SlideTo.Source = to;
        AnimationLayer.Visibility = Visibility.Visible;
        // Önce son kare ekrana çizilsin, sonra RDP penceresi gizlensin; yoksa arada boş (siyah) bir kare görünüyor.
        await Task.Delay(60);
        current.Host.Visibility = Visibility.Hidden;
        target.IsShown = true;
        current.Connection.IsShown = false;

        var duration = TimeSpan.FromMilliseconds(380);
        var ease = new CubicEase { EasingMode = EasingMode.EaseInOut };
        var outAnim = new DoubleAnimation(0, -dir * width, duration) { EasingFunction = ease };
        var inAnim = new DoubleAnimation(dir * width, 0, duration) { EasingFunction = ease };
        inAnim.Completed += async (_, _) =>
        {
            ShowSession(target);
            RepaintNow(target);
            // RDP penceresi ekrana gelip çizilene kadar son kareyi altta tut; aksi halde arada boş (siyah) bir kare görünüyor.
            await Task.Delay(250);
            AnimationLayer.Visibility = Visibility.Collapsed;
            SlideFrom.Source = SlideTo.Source = null;
            _animating = false;
            Logger.Perf($"switch_ms={switchTimer.ElapsedMilliseconds} sessions={_sessions.Count}");
        };
        ((TranslateTransform)SlideFrom.RenderTransform).BeginAnimation(TranslateTransform.XProperty, outAnim);
        ((TranslateTransform)SlideTo.RenderTransform).BeginAnimation(TranslateTransform.XProperty, inAnim);
    }

    // Gizliden görünür olan RDP penceresine hemen çizdir: bileşen kendi önbelleğinden çizer, bekleme süresi kısalır.
    private void RepaintNow(RdpConnection c)
    {
        if (!_sessions.TryGetValue(c.Id, out var session) || session.Host.Handle == IntPtr.Zero) return;
        const uint RDW_INVALIDATE = 0x1, RDW_UPDATENOW = 0x100, RDW_ALLCHILDREN = 0x80;
        RedrawWindow(session.Host.Handle, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE | RDW_UPDATENOW | RDW_ALLCHILDREN);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool RedrawWindow(IntPtr hwnd, IntPtr rect, IntPtr region, uint flags);

    // Yalnızca bu uygulamanın penceresindeki oturum alanının görüntüsünü alır.
    private static BitmapSource? CaptureScreen(FrameworkElement area, bool half = true)
    {
        try
        {
            var scale = PresentationSource.FromVisual(area)?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
            var origin = area.PointToScreen(new Point(0, 0));
            int w = (int)(area.ActualWidth * scale), h = (int)(area.ActualHeight * scale);
            if (w <= 0 || h <= 0) return null;
            using var full = new System.Drawing.Bitmap(w, h);
            using (var g = System.Drawing.Graphics.FromImage(full))
                g.CopyFromScreen((int)origin.X, (int)origin.Y, 0, 0, new System.Drawing.Size(w, h));
            // Yarım çözünürlükte sakla: oturum başına ~8 MB yerine ~2 MB; 0,4 sn'lik kaymada fark edilmez.
            using var bmp = half ? new System.Drawing.Bitmap(full, w / 2, h / 2) : new System.Drawing.Bitmap(full);
            var hBitmap = bmp.GetHbitmap();
            try
            {
                var src = Imaging.CreateBitmapSourceFromHBitmap(hBitmap, IntPtr.Zero, Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
                src.Freeze();
                return src;
            }
            finally
            {
                DeleteObject(hBitmap);
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Geçiş görüntüsü alınamadı: {ex.Message}");
            return null;
        }
    }

    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr handle);

    // --- Tam ekran: pencere çerçevesiz ve görev çubuğunun üstünde; menüler gizlenir. ---
    private bool _isFullScreen;
    private WindowState _savedState;
    private SessionBar? _bar;

    private void EnterFullScreen()
    {
        if (_isFullScreen) return;
        _isFullScreen = true;
        _savedState = WindowState;
        NavColumn.Width = new GridLength(0);
        SessionToolbar.Visibility = Visibility.Collapsed;
        ContentBorder.BorderThickness = new Thickness(0);
        ContentBorder.CornerRadius = new CornerRadius(0);
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        if (WindowState == WindowState.Maximized) WindowState = WindowState.Normal; // görev çubuğunu da kaplasın
        WindowState = WindowState.Maximized;

        _bar ??= CreateBar();
        Dispatcher.BeginInvoke(() =>
        {
            if (!_isFullScreen) return;
            var topLeft = PointToScreen(new Point(0, 0));
            var scale = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
            _bar.PlaceAt(new Rect(topLeft.X / scale, topLeft.Y / scale, ActualWidth, ActualHeight));
            _bar.Show();
            _bar.Peek();
            StartEdgeArrows();
        }, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private void ExitFullScreen()
    {
        if (!_isFullScreen) return;
        _isFullScreen = false;
        _bar?.Hide();
        StopEdgeArrows();
        WindowStyle = WindowStyle.SingleBorderWindow;
        ResizeMode = ResizeMode.CanResize;
        WindowState = _savedState;
        NavColumn.Width = new GridLength(220);
        SessionToolbar.Visibility = Visibility.Visible;
        ContentBorder.BorderThickness = new Thickness(1, 1, 0, 0);
        ContentBorder.CornerRadius = new CornerRadius(8, 0, 0, 0);
    }

    // --- Tam ekran kenar okları: fare sol/sağ kenarda kısa bir süre durunca o yönde açık oturum varsa
    // kenardan bir ok kayarak çıkar; tıklayınca o oturuma kayarak geçilir. Oturumlar açık kalır, hiçbiri
    // yeniden bağlanmaz. RDP bileşeni fare olaylarını WPF'e vermediği için imleç konumu kısa aralıkla okunur;
    // kenarda görünmez bir şerit yoktur, yani uzak masaüstüne giden tıklamalar engellenmez.
    private readonly System.Windows.Threading.DispatcherTimer _edgeTimer = new() { Interval = TimeSpan.FromMilliseconds(40) };
    private readonly EdgeHover _edge = new();
    private readonly System.Diagnostics.Stopwatch _edgeClock = System.Diagnostics.Stopwatch.StartNew();
    private EdgeArrow? _leftArrow, _rightArrow;
    private EdgeHint? _leftHint, _rightHint;

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct NativePoint { public int X, Y; }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCursorPos(out NativePoint point);

    // GetKeyState (GetAsyncKeyState değil): yalnızca bu uygulamanın kendi girdi durumunu okur. Uzak masaüstü
    // penceresi de bu iş parçacığında olduğu için fare tuşları burada görünür; klavyeye hiç bakılmaz.
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern short GetKeyState(int key);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

    // Öndeki pencere bu uygulamanın mı (ana pencere ya da ok/çubuk)? Oka basılırken ana pencere bir anlığına
    // etkin olmaktan çıkabiliyor; IsActive'e bakılırsa ok tam tıklanırken kayboluyordu.
    private static bool IsAppForeground()
    {
        var fg = GetForegroundWindow();
        if (fg == IntPtr.Zero) return false;
        GetWindowThreadProcessId(fg, out var pid);
        return pid == (uint)Environment.ProcessId;
    }

    private void StartEdgeArrows()
    {
        if (!AppSettings.Current.EdgeArrows) return;
        if (_leftArrow is null)
        {
            _leftArrow = new EdgeArrow(left: true) { Owner = this };
            _rightArrow = new EdgeArrow(left: false) { Owner = this };
            _leftHint = new EdgeHint(left: true) { Owner = this };
            _rightHint = new EdgeHint(left: false) { Owner = this };
            _leftArrow.TargetChosen += EdgeArrow_Chosen;
            _rightArrow.TargetChosen += EdgeArrow_Chosen;
            _edgeTimer.Tick += EdgeTimer_Tick;
        }
        _edge.Reset();
        _edgeTimer.Start();
    }

    private void StopEdgeArrows()
    {
        _edgeTimer.Stop();
        _edge.Dismiss();
        _rearmSide = EdgeSide.None;
        _leftArrow?.HideNow();
        _rightArrow?.HideNow();
        _leftHint?.HideHint();
        _rightHint?.HideHint();
    }

    // Tıklanan ok kayma sırasında gizlenir; fare hâlâ onun yerindeyse ve o yönde başka oturum varsa geçiş bitince
    // beklemeden yeniden çıkar, böylece art arda tıklayarak birkaç oturum ilerlenebilir.
    private EdgeSide _rearmSide;
    private System.Drawing.Rectangle _rearmRect;
    private bool _edgeSwitchPending; // tıklama ile kaymanın başlaması arasında ok yeniden çıkmasın

    private async void EdgeArrow_Chosen(EdgeArrow arrow, RdpConnection target)
    {
        if (_animating || !_isFullScreen || _leftArrow is null || _rightArrow is null) return;
        _rearmSide = arrow.IsLeft ? EdgeSide.Left : EdgeSide.Right;
        _rearmRect = arrow.ScreenBounds();
        _edge.Dismiss();
        _leftHint?.HideHint();
        _rightHint?.HideHint();
        _leftArrow.HideNow();
        _rightArrow.HideNow();
        Logger.Perf($"edge_arrow side={_rearmSide} rect={_rearmRect} sessions={_sessions.Count}");
        _edgeSwitchPending = true;
        try
        {
            // Ok ekran görüntülerinden dışlanmamışsa (tanıtım kaydı), kaymanın ilk karesine girmesin.
            if (!OverlayCapture.Excluded) await Task.Delay(50);
            SwitchTo(target);
        }
        finally
        {
            _edgeSwitchPending = false;
        }
    }

    private void EdgeTimer_Tick(object? sender, EventArgs e)
    {
        if (_leftArrow is null || _rightArrow is null) return;
        if (!_isFullScreen || !AppSettings.Current.EdgeArrows)
        {
            StopEdgeArrows();
            return;
        }
        var current = CurrentSession;
        var index = current is null ? -1 : _open.IndexOf(current.Connection);
        // Başka bir uygulamaya geçildiyse ya da kayma sürüyorsa yeni ok açılmaz.
        var usable = index >= 0 && !_animating && IsAppForeground() && SessionPanel.Visibility == Visibility.Visible;
        var canLeft = usable && index > 0;
        var canRight = usable && index < _open.Count - 1;

        var source = PresentationSource.FromVisual(this);
        if (source?.CompositionTarget is null || !GetCursorPos(out var p)) return;
        var scale = source.CompositionTarget.TransformToDevice;
        var origin = SessionArea.PointToScreen(new Point(0, 0));
        int left = (int)origin.X, top = (int)origin.Y;
        int right = left + (int)(SessionArea.ActualWidth * scale.M11), bottom = top + (int)(SessionArea.ActualHeight * scale.M22);
        // Pencere ekrandan taşıyorsa kenar, ekranın kenarıdır (fare oraya kadar gidebilir).
        var monitor = System.Windows.Forms.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(this).Handle).Bounds;
        left = Math.Max(left, monitor.Left);
        top = Math.Max(top, monitor.Top);
        right = Math.Min(right, monitor.Right);
        bottom = Math.Min(bottom, monitor.Bottom);
        if (right - left < 200 || bottom - top < 200) return;
        const int VK_LBUTTON = 0x01, VK_RBUTTON = 0x02, VK_MBUTTON = 0x04;
        var buttonDown = GetKeyState(VK_LBUTTON) < 0 || GetKeyState(VK_RBUTTON) < 0 || GetKeyState(VK_MBUTTON) < 0;
        var shownArrow = _edge.Shown == EdgeSide.Left ? _leftArrow : _edge.Shown == EdgeSide.Right ? _rightArrow : null;
        var overArrow = shownArrow?.ContainsScreenPoint(p.X, p.Y, (int)(24 * scale.M11)) == true;

        _edge.EdgeWidth = Math.Max(2, (int)Math.Round(3 * scale.M11)); // DPI ile değişir (ör. pencere başka ekrana taşındı)
        // Kenarın ötesinde (farenin yüksekliğinde) başka bir monitör varsa fare kenarda durmaz, o monitöre geçer:
        // o tarafta daha geniş bir bölge ve yarım daire ipucu kullanılır.
        _edge.WideWidth = (int)Math.Round(28 * scale.M11);
        _edge.WideLeft = left == monitor.Left && ScreenAt(monitor.Left - 1, p.Y);
        _edge.WideRight = right == monitor.Right && ScreenAt(monitor.Right, p.Y);
        bool changed;
        if (_rearmSide != EdgeSide.None)
        {
            if (_animating || _edgeSwitchPending) return;
            var side = _rearmSide;
            _rearmSide = EdgeSide.None;
            var rect = _rearmRect;
            rect.Inflate((int)(24 * scale.M11), (int)(24 * scale.M11));
            changed = rect.Contains(p.X, p.Y) && (side == EdgeSide.Left ? canLeft : canRight);
            if (changed) _edge.ShowNow(side, _rearmRect.Top + _rearmRect.Height / 2);
            Logger.Perf($"edge_rearm side={side} shown={changed} cursor={p.X},{p.Y} rect={rect} left={canLeft} right={canRight}");
        }
        else
        {
            changed = _edge.Update(left, top, right, bottom, p.X, p.Y, _edgeClock.ElapsedMilliseconds,
                canLeft, canRight, buttonDown, overArrow);
        }

        UpdateEdgeHints(left, top, right, bottom, scale);

        // Görünen okun hedefi (ör. bir geçişten sonra) güncel olsun.
        if (_edge.Shown == EdgeSide.Left) _leftArrow.SetTarget(_open[index - 1], index, _open.Count);
        else if (_edge.Shown == EdgeSide.Right) _rightArrow.SetTarget(_open[index + 1], index + 2, _open.Count);
        if (!changed) return;
        Logger.Perf($"edge_state shown={_edge.Shown} cursor={p.X},{p.Y} over={overArrow} left={canLeft} right={canRight} foreground={IsAppForeground()} animating={_animating}");

        if (_edge.Shown == EdgeSide.None)
        {
            _leftArrow.SlideOut();
            _rightArrow.SlideOut();
            return;
        }
        var arrow = _edge.Shown == EdgeSide.Left ? _leftArrow : _rightArrow;
        (_edge.Shown == EdgeSide.Left ? _rightArrow : _leftArrow).SlideOut();
        var screen = new Rect(left / scale.M11, top / scale.M22, (right - left) / scale.M11, (bottom - top) / scale.M22);
        arrow.SlideIn(screen, _edge.AnchorY / scale.M22);
    }

    private static bool ScreenAt(int x, int y) =>
        System.Windows.Forms.Screen.AllScreens.Any(s => s.Bounds.Contains(x, y));

    private void UpdateEdgeHints(int left, int top, int right, int bottom, Matrix scale)
    {
        if (_leftHint is null || _rightHint is null) return;
        var hint = _edge.Hint;
        if (hint == EdgeSide.None)
        {
            _leftHint.HideHint();
            _rightHint.HideHint();
            return;
        }
        var screen = new Rect(left / scale.M11, top / scale.M22, (right - left) / scale.M11, (bottom - top) / scale.M22);
        (hint == EdgeSide.Left ? _rightHint : _leftHint).HideHint();
        (hint == EdgeSide.Left ? _leftHint : _rightHint).ShowAt(screen, _edge.HintY / scale.M22);
    }

    private SessionBar CreateBar()
    {
        var bar = new SessionBar(_open) { Owner = this };
        bar.SessionSelected += SwitchTo;
        bar.ExitRequested += ExitFullScreen;
        bar.ScreenshotRequested += TakeScreenshot;
        bar.NewRequested += ShowNewSessionMenu;
        bar.DisplayRequested += ShowDisplayMenu;
        bar.DisconnectRequested += () =>
        {
            if (CurrentSession is { } s) DisconnectSession(s);
        };
        return bar;
    }

    private (int, int) SessionSizePx()
    {
        var scale = SystemScale();
        return ((int)(SessionArea.ActualWidth * scale), (int)(SessionArea.ActualHeight * scale));
    }

    private double SystemScale() => PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;

    private int RemoteScalePercent() => DisplayScale.Effective(SystemScale(), AppSettings.Current.RemoteScale);

    // Uzak Windows'ta yazı/simge boyutu: tüm açık oturumlara hemen uygulanır ve sonraki bağlantılar için saklanır.
    private void ShowDisplayMenu(FrameworkElement anchor)
    {
        var menu = new ContextMenu { PlacementTarget = anchor, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        var current = AppSettings.Current.RemoteScale;
        foreach (var choice in DisplayScale.Choices)
        {
            var value = choice;
            var item = new MenuItem
            {
                Header = value == 0
                    ? Loc.T("Main.ScaleAuto", DisplayScale.Effective(SystemScale(), 0))
                    : Loc.T(value < 100 ? "Main.ScaleZoomOut" : "Main.ScalePercent", value),
                Icon = value == current ? new TextBlock { Text = "\uE73E", FontFamily = (FontFamily)FindResource("IconFont") } : null,
            };
            item.Click += (_, _) => SetRemoteScale(value);
            menu.Items.Add(item);
        }
        if (_bar is { } bar && _isFullScreen)
        {
            bar.KeepOpen = true;
            menu.Closed += (_, _) =>
            {
                bar.KeepOpen = false;
                bar.ScheduleHide();
            };
        }
        menu.IsOpen = true;
    }

    private void SetRemoteScale(int value)
    {
        AppSettings.Current.RemoteScale = value;
        try { AppSettings.Current.Save(); }
        catch (Exception ex) { Logger.Warn($"Ölçek ayarı kaydedilemedi: {ex.Message}"); }
        var (w, h) = SessionSizePx();
        if (w <= 0 || h <= 0) return;
        var percent = RemoteScalePercent();
        foreach (var s in _sessions.Values)
        {
            if (s != CurrentSession) s.Resize(w, h, percent, SystemScale());
            else
            {
                // Menü kapanıp ekrandan silinsin, sonra son görüntü alınsın.
                var shown = s;
                _ = Dispatcher.InvokeAsync(async () =>
                {
                    await Task.Delay(200);
                    if (_sessions.ContainsValue(shown)) ResizeCovered(shown, w, h, percent);
                });
            }
        }
        Logger.Info($"Uzak ekran ölçeği: {(value == 0 ? "otomatik" : value + "%")} -> %{percent}");
    }

    private void Display_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement anchor) ShowDisplayMenu(anchor);
    }

    private void HomeNav_Checked(object sender, RoutedEventArgs e)
    {
        if (IsLoaded && _shownId is not null) ShowHome();
    }

    private void SessionNav_Checked(object sender, RoutedEventArgs e)
    {
        // Kayma sırasında IsShown değişince de tetiklenir; o zaman yeniden başlatma.
        if (_animating) return;
        if (sender is FrameworkElement { DataContext: RdpConnection c } && _shownId != c.Id) SwitchTo(c);
    }

    private void SessionNavClose_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: RdpConnection c } && _sessions.TryGetValue(c.Id, out var session))
            DisconnectSession(session);
    }

    private void SessionDisconnect_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentSession is { } s) DisconnectSession(s);
    }

    // Kesmeden önce, görünen oturumun son halini kare görünüm için sakla.
    private void DisconnectSession(RdpSession session)
    {
        if (_shownId == session.Connection.Id && !_animating && CaptureScreen(SessionArea) is { } snap)
            Remember(session, snap);
        session.Disconnect();
    }

    // Kare görünüm önizlemesi: yalnızca bağlanınca ve kapatırken diske (küçültülmüş) yazılır.
    private void Remember(RdpSession session, BitmapSource snap)
    {
        _snapshots[session.Connection.Id] = snap;
        if (ThumbnailStore.Save(session.Connection.Id, snap) is { } thumb)
            session.Connection.Thumbnail = thumb;
    }

    private void ViewToggle_Checked(object sender, RoutedEventArgs e)
    {
        var tiles = TileViewToggle.IsChecked == true;
        ConnectionList.ItemTemplate = (DataTemplate)FindResource(tiles ? "TileItemTemplate" : "ListItemTemplate");
        ConnectionList.ItemsPanel = (ItemsPanelTemplate)FindResource(tiles ? "TilePanelTemplate" : "ListPanelTemplate");
        if (!IsLoaded || AppSettings.Current.TileView == tiles) return;
        AppSettings.Current.TileView = tiles;
        try { AppSettings.Current.Save(); }
        catch (Exception ex) { Logger.Warn($"Görünüm ayarı kaydedilemedi: {ex.Message}"); }
    }

    private void FullScreen_Click(object sender, RoutedEventArgs e) => EnterFullScreen();

    private void Screenshot_Click(object sender, RoutedEventArgs e) => TakeScreenshot();

    // Tam ekrandayken başka bir bağlantı açmak için: kayıtlı (açık olmayan) bağlantıların menüsü.
    private void ShowNewSessionMenu(FrameworkElement anchor)
    {
        var menu = new ContextMenu { PlacementTarget = anchor, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        var candidates = _all.Where(c => !c.IsConnected)
            .OrderByDescending(c => c.IsFavorite)
            .ThenByDescending(c => c.LastConnectedAt ?? DateTime.MinValue)
            .ThenBy(c => c.Name);
        foreach (var c in candidates)
        {
            var item = new MenuItem
            {
                Header = c.Name,
                Icon = new TextBlock { Text = c.IsFavorite ? "" : "" }
            };
            item.Click += (_, _) => Connect(c);
            menu.Items.Add(item);
        }
        if (menu.Items.Count == 0)
            menu.Items.Add(new MenuItem { Header = Loc.T("Main.NoOtherConnections"), IsEnabled = false });
        menu.Items.Add(new Separator());
        var home = new MenuItem { Header = Loc.T("Main.BackToList"), Icon = new TextBlock { Text = "" } };
        home.Click += (_, _) =>
        {
            ExitFullScreen();
            ShowHome();
        };
        menu.Items.Add(home);

        if (_bar is { } bar)
        {
            bar.KeepOpen = true;
            menu.Closed += (_, _) =>
            {
                bar.KeepOpen = false;
                bar.ScheduleHide();
            };
        }
        menu.IsOpen = true;
    }

    // Yalnızca uzak masaüstünün görüntüsü (bu bilgisayarın masaüstü, menüler ve çubuk dahil değil):
    // tam çözünürlükte panoya kopyalanır ve Resimler\RDP Manager klasörüne PNG olarak kaydedilir.
    private void TakeScreenshot()
    {
        if (CurrentSession is not { } session || _animating) return;
        if (CaptureScreen(SessionArea, half: false) is not { } shot)
        {
            ShowToast(Loc.T("Main.ScreenshotFailed"));
            return;
        }
        try
        {
            var dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "RDP Manager");
            System.IO.Directory.CreateDirectory(dir);
            var safeName = string.Concat(session.Connection.Name.Split(System.IO.Path.GetInvalidFileNameChars()));
            var file = System.IO.Path.Combine(dir, $"{safeName} {DateTime.Now:yyyy-MM-dd HH.mm.ss}.png");
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(shot));
            using (var fs = System.IO.File.Create(file)) encoder.Save(fs);
            Clipboard.SetImage(shot);
            Logger.Info($"Ekran görüntüsü: {file}");
            ShowToast(Loc.T("Main.ScreenshotSaved"), Loc.T("Main.ScreenshotSavedShort"));
        }
        catch (Exception ex)
        {
            Logger.Error("Ekran görüntüsü kaydedilemedi", ex);
            ShowToast(Loc.T("Main.ScreenshotSaveFailed"));
        }
    }

    // shortText: tam ekrandaki dar çubuk için kısa hali (verilmezse aynı metin).
    private void ShowToast(string text, string? shortText = null)
    {
        if (_isFullScreen && _bar is not null)
        {
            _bar.ShowMessage(shortText ?? text);
            return;
        }
        ToastText.Text = text;
        var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        t.Tick += (_, _) => { t.Stop(); ToastText.Text = ""; };
        t.Start();
    }

    // Pencere boyutu değişince, kullanıcı sürüklemeyi bitirdikten kısa süre sonra çözünürlüğü uydur.
    private void SessionContent_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        _resizeTimer.Stop();
        _resizeTimer.Start();
    }

    private void ResizeTimer_Tick(object? sender, EventArgs e)
    {
        _resizeTimer.Stop();
        var (w, h) = SessionSizePx();
        if (w > 0 && h > 0 && CurrentSession is { } session) ResizeCovered(session, w, h, RemoteScalePercent());
    }

    // Uzak masaüstünün boyutu değişirken Windows ekranı baştan çizer: arada kısa bir siyah ya da yarım çizilmiş
    // kare görünüyordu (ör. %50'de tam ekrandan çıkınca). Bu sürede oturumun üstünde son görüntü gösterilir;
    // sunucu yeni boyutu uygulayıp ekranı yeniden çizince kaldırılır (en fazla 1,5 sn).
    private int _coverId;
    private ResizeCover? _cover;

    private async void ResizeCovered(RdpSession session, int w, int h, int percent)
    {
        var systemScale = SystemScale();
        if (_animating || _cover?.IsVisible == true || _shownId != session.Connection.Id
            || session.Host.Visibility != Visibility.Visible || SessionPanel.Visibility != Visibility.Visible
            || !IsVisible || WindowState == WindowState.Minimized || !session.NeedsResize(w, h, percent)
            || CaptureScreen(SessionArea, half: false) is not { } shot)
        {
            session.Resize(w, h, percent, systemScale);
            return;
        }

        var id = ++_coverId;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var applied = new TaskCompletionSource();
        void OnApplied(RdpSession s) => applied.TrySetResult();
        session.RemoteSizeApplied += OnApplied;
        try
        {
            var origin = SessionArea.PointToScreen(new Point(0, 0));
            var scale = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
            _cover ??= new ResizeCover { Owner = this };
            _cover.ShowOver(new Rect(origin.X / scale, origin.Y / scale, SessionArea.ActualWidth, SessionArea.ActualHeight), shot);
            await Task.Delay(80); // önce örtü ekrana gelsin
            if (id != _coverId) return;
            session.Resize(w, h, percent, systemScale);
            var got = await Task.WhenAny(applied.Task, Task.Delay(1500)) == applied.Task;
            if (id != _coverId) return;
            // Bileşen yeni boyutu bildirdikten sonra ekranı baştan çizmesi biraz sürüyor.
            if (got) await Task.Delay(450);
            Logger.Perf($"event=resize_cover ms={clock.ElapsedMilliseconds} applied={got}");
        }
        finally
        {
            session.RemoteSizeApplied -= OnApplied;
            if (id == _coverId) EndCover();
        }
    }

    private void EndCover()
    {
        _coverId++;
        if (_cover?.IsVisible == true) _cover.HideCover();
    }

    private void MstscMenu_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } c) return;
        try
        {
            using (RdpLauncher.Launch(c)) { } // yalnızca süreç tutamacını bırak; mstsc açık kalır
            c.LastConnectedAt = DateTime.Now;
            Persist();
        }
        catch (Exception ex)
        {
            Logger.Error($"mstsc başlatılamadı: {c.Name}", ex);
            MessageBox.Show(this, Loc.T("Main.LaunchFailed", ex.Message), Loc.T("Common.Error"),
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LogoButton_Click(object sender, RoutedEventArgs e)
    {
        VersionItem.Header = Loc.T("Main.Version", GetType().Assembly.GetName().Version?.ToString(3));
        AppMenu.PlacementTarget = LogoButton;
        AppMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        AppMenu.IsOpen = true;
    }

    private void ProfilesMenu_Click(object sender, RoutedEventArgs e)
    {
        new ProfilesWindow { Owner = this }.ShowDialog();
        Refresh();
    }

    private void Favorite_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: RdpConnection c }) return;
        c.IsFavorite = !c.IsFavorite;
        Persist();
    }

    private void SettingsMenu_Click(object sender, RoutedEventArgs e) =>
        new SettingsWindow { Owner = this }.ShowDialog();

    private void OpenDataFolder_Click(object sender, RoutedEventArgs e) => OpenFolder(AppPaths.Root);

    private void OpenLogsFolder_Click(object sender, RoutedEventArgs e) => OpenFolder(AppPaths.LogsDir);

    private static void OpenFolder(string path)
    {
        AppPaths.Ensure();
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = true
        });
    }

    // --- Güncelleme: yayınlanan yeni sürüm paylaşım klasöründe görünürse üstte bildirim çıkar. ---
    private UpdateInfo? _pendingUpdate;
    private bool _closingForUpdate;

    private async Task CheckForUpdateAsync(bool silent)
    {
        var info = await UpdateService.CheckAsync();
        if (info is not null)
        {
            _pendingUpdate = info;
            UpdateTitle.Text = Loc.T("Main.UpdateReady", info.Version.ToString(3), UpdateService.CurrentVersion.ToString(3));
            UpdateNotes.Text = info.Notes;
            UpdateNotes.Visibility = string.IsNullOrWhiteSpace(info.Notes) ? Visibility.Collapsed : Visibility.Visible;
            UpdateBar.Visibility = Visibility.Visible;
            HeaderGrid.Margin = new Thickness(0, 56, 0, 20);
            return;
        }
        if (silent) return;
        MessageBox.Show(this,
            UpdateService.Folder.Length == 0
                ? Loc.T("Main.UpdateNoFolder")
                : Loc.T("Main.UpToDate", UpdateService.CurrentVersion.ToString(3)),
            Loc.T("Main.UpdateTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void CheckUpdatesMenu_Click(object sender, RoutedEventArgs e) => await CheckForUpdateAsync(silent: false);

    private void UpdateLater_Click(object sender, RoutedEventArgs e)
    {
        UpdateBar.Visibility = Visibility.Collapsed;
        HeaderGrid.Margin = new Thickness(0, 0, 0, 20);
    }

    private async void UpdateButton_Click(object sender, RoutedEventArgs e)
    {
        if (_pendingUpdate is not { } info) return;
        if (_sessions.Count > 0 && MessageBox.Show(this,
                Loc.T("Main.UpdateConfirm", _sessions.Count),
                Loc.T("Main.UpdateTitle"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        UpdateButton.IsEnabled = false;
        UpdateButton.SetResourceReference(ContentProperty, "L.Main.UpdateApplying");
        try
        {
            await UpdateService.ApplyAsync(info);
            _closingForUpdate = true;
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            Logger.Error("Güncelleme uygulanamadı", ex);
            MessageBox.Show(this,
                Loc.T("Main.UpdateFailed", ex.Message),
                Loc.T("Main.UpdateTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
            UpdateButton.IsEnabled = true;
            UpdateButton.SetResourceReference(ContentProperty, "L.Main.UpdateApply");
        }
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_closingForUpdate && _sessions.Count > 0 && AppSettings.Current.ConfirmCloseWithOpenSessions
            && MessageBox.Show(this, Loc.T("Main.CloseConfirm", _sessions.Count),
                "RDP Manager", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            e.Cancel = true;
            return;
        }

        // Açık oturumlar yalnızca kesilir; sunucuda oturum açık kalır.
        foreach (var s in _sessions.Values.ToList()) DisconnectSession(s);
        _bar?.Close();
        base.OnClosing(e);
    }
    private RdpConnection? Selected => ConnectionList.SelectedItem as RdpConnection;

    private void ConnectButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: RdpConnection c }) Connect(c);
    }

    // "…" butonu: kartı seçip sağ tık menüsünü butonun altında açar.
    private void MoreButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: RdpConnection c } button) return;
        ConnectionList.SelectedItem = c;
        var menu = ConnectionList.ContextMenu!;
        menu.PlacementTarget = button;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        RoutedEventHandler? reset = null;
        reset = (_, _) =>
        {
            // Sağ tıkta yine fare konumunda açılsın.
            menu.ClearValue(ContextMenu.PlacementTargetProperty);
            menu.ClearValue(ContextMenu.PlacementProperty);
            menu.Closed -= reset;
        };
        menu.Closed += reset;
        menu.IsOpen = true;
    }

    private void ConnectionList_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (Selected is not { } c) return;
        if (c.IsConnected) ShowSession(c);
        else Connect(c);
    }

    private void ConnectMenu_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is { } c) Connect(c);
    }

    private void EditMenu_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is { } c) Edit(c);
    }

    private void DeleteMenu_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is { } c) Delete(c);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded) Refresh();
    }
}
