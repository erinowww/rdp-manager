using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using RdpManager.Models;

namespace RdpManager.Views;

// Tam ekranda ekranın üst ortasında duran, fareyle açılan oturum geçiş çubuğu.
public partial class SessionBar : Window
{
    private readonly DispatcherTimer _hideTimer = new() { Interval = TimeSpan.FromMilliseconds(700) };

    public event Action<RdpConnection>? SessionSelected;
    public event Action? ExitRequested;
    public event Action? DisconnectRequested;
    public event Action? ScreenshotRequested;
    public event Action<FrameworkElement>? NewRequested;

    // Açılan menü kapanana kadar çubuk gizlenmesin.
    public bool KeepOpen { get; set; }

    public SessionBar(IEnumerable sessions)
    {
        InitializeComponent();
        Sessions.ItemsSource = sessions;
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            if (KeepOpen || Panel.IsMouseOver || Strip.IsMouseOver) return;
            Panel.Visibility = Visibility.Collapsed;
        };
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);

    // Geçiş animasyonu için alınan anlık görüntülere çubuğun kendisi girmesin.
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        const uint excludeFromCapture = 0x11;
        SetWindowDisplayAffinity(new System.Windows.Interop.WindowInteropHelper(this).Handle, excludeFromCapture);
    }

    // Ekranın (fiziksel değil, WPF birimiyle) üst ortasına yerleş.
    public void PlaceAt(Rect screen)
    {
        Width = screen.Width;
        Left = screen.Left;
        Top = screen.Top;
        Panel.MaxWidth = Math.Max(300, screen.Width - 40);
    }


    // Tam ekrana girerken çubuğu bir an gösterip nerede olduğunu hatırlat.
    public void Peek()
    {
        ShowPanel();
        _hideTimer.Interval = TimeSpan.FromSeconds(2);
        _hideTimer.Start();
    }

    private void ShowPanel()
    {
        _hideTimer.Stop();
        if (Panel.Visibility == Visibility.Visible) return;
        Panel.Visibility = Visibility.Visible;
        // Çok oturum varsa gösterilen sekme görünür alanda olsun.
        Dispatcher.BeginInvoke(() =>
        {
            foreach (var item in Sessions.Items)
                if (item is RdpConnection { IsShown: true } c
                    && Sessions.ItemContainerGenerator.ContainerFromItem(c) is FrameworkElement el)
                    el.BringIntoView();
        }, DispatcherPriority.Loaded);
        PanelShift.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty,
            new DoubleAnimation(-48, 0, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase() });
    }

    private void Bar_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e) => ShowPanel();

    public void ScheduleHide() => Bar_MouseLeave(this, null!);

    private void Bar_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _hideTimer.Interval = TimeSpan.FromMilliseconds(700);
        _hideTimer.Start();
    }

    private void Session_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: RdpConnection c }) SessionSelected?.Invoke(c);
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => ExitRequested?.Invoke();

    private void Screenshot_Click(object sender, RoutedEventArgs e) => ScreenshotRequested?.Invoke();

    private void New_Click(object sender, RoutedEventArgs e) => NewRequested?.Invoke(NewButton);

    // Sekmeler sığmadığında fare tekerleği yana kaydırır.
    private void SessionScroll_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        SessionScroll.ScrollToHorizontalOffset(SessionScroll.HorizontalOffset - e.Delta);
        e.Handled = true;
    }

    // Çubukta kısa bir bilgi göster (ör. "Ekran görüntüsü kaydedildi").
    public void ShowMessage(string text)
    {
        MessageText.Text = text;
        MessageText.Visibility = Visibility.Visible;
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        t.Tick += (_, _) => { t.Stop(); MessageText.Visibility = Visibility.Collapsed; };
        t.Start();
        Peek();
    }

    private void Disconnect_Click(object sender, RoutedEventArgs e) => DisconnectRequested?.Invoke();
}
