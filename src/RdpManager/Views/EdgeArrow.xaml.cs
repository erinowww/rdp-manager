using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Views;

// Tam ekranda sol ya da sağ kenardan kayarak çıkan "önceki / sonraki oturum" oku.
// Etkinleştirmeyen (WS_EX_NOACTIVATE) ayrı bir penceredir: tıklamak klavye odağını uzak masaüstünden almaz.
public partial class EdgeArrow : Window
{
    public static readonly DependencyProperty PillCornersProperty =
        DependencyProperty.Register(nameof(PillCorners), typeof(CornerRadius), typeof(EdgeArrow));

    public static readonly DependencyProperty PillBorderProperty =
        DependencyProperty.Register(nameof(PillBorder), typeof(Thickness), typeof(EdgeArrow));

    public CornerRadius PillCorners
    {
        get => (CornerRadius)GetValue(PillCornersProperty);
        set => SetValue(PillCornersProperty, value);
    }

    public Thickness PillBorder
    {
        get => (Thickness)GetValue(PillBorderProperty);
        set => SetValue(PillBorderProperty, value);
    }

    public bool IsLeft { get; }
    public RdpConnection? Target { get; private set; }
    public event Action<EdgeArrow, RdpConnection>? TargetChosen;

    private bool _shown;

    public EdgeArrow(bool left)
    {
        IsLeft = left;
        InitializeComponent();
        // Kenara yapışık hap: ekran kenarı tarafı düz, iç tarafı yuvarlak.
        PillCorners = left ? new CornerRadius(0, 22, 22, 0) : new CornerRadius(22, 0, 0, 22);
        PillBorder = left ? new Thickness(0, 1, 1, 1) : new Thickness(1, 1, 0, 1);
        Root.Margin = left ? new Thickness(0, 12, 14, 12) : new Thickness(14, 12, 0, 12);
        Chevron.Text = left ? "" : "";
        DockPanel.SetDock(Chevron, left ? Dock.Left : Dock.Right);
        if (!left) Chevron.Margin = new Thickness(8, 0, 0, 0);
        ((FrameworkElement)NameText.Parent).Margin = left ? new Thickness(8, 0, 2, 0) : new Thickness(2, 0, 0, 0);
        SlotText.TextAlignment = NameText.TextAlignment = left ? TextAlignment.Left : TextAlignment.Right;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        // Geçiş animasyonu için alınan anlık görüntülere ok girmesin.
        OverlayCapture.Apply(hwnd);
        // Tıklayınca etkin pencere olmasın; odak (klavye) uzak masaüstünde kalsın.
        const int GWL_EXSTYLE = -20;
        const long WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOOLWINDOW = 0x80;
        var style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW));
    }

    // Hedef oturumu ve sırasını göster ("2 / 3").
    public void SetTarget(RdpConnection target, int position, int count)
    {
        Target = target;
        var slot = $"{position} / {count}";
        if (SlotText.Text != slot) SlotText.Text = slot;
        if (NameText.Text != target.Name) NameText.Text = target.Name;
    }

    // screen: tam ekran alanı (WPF birimi), anchorY: okun dikey ortası.
    public void SlideIn(Rect screen, double anchorY)
    {
        // Önceki animasyonların son değerleri (görünür, yerinde) bırakılırsa pencere açıldığı an bir kare tam
        // görünüp sonra kenara zıplayıp kayarak geliyordu. Önce görünmez ve kenarın dışında, doğru yerde hazırla.
        BeginAnimation(OpacityProperty, null);
        Shift.BeginAnimation(TranslateTransform.XProperty, null);
        ChevronShift.BeginAnimation(TranslateTransform.XProperty, null);
        Opacity = 0;
        Root.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = Root.DesiredSize;
        var w = ActualWidth > 0 ? Math.Max(ActualWidth, size.Width) : size.Width;
        var h = ActualHeight > 0 ? Math.Max(ActualHeight, size.Height) : size.Height;
        Shift.X = IsLeft ? -w : w;
        Left = IsLeft ? screen.Left : screen.Right - w;
        Top = Math.Clamp(anchorY - h / 2, screen.Top, Math.Max(screen.Top, screen.Bottom - h));
        if (!_shown)
        {
            _shown = true;
            Show();
        }
        UpdateLayout();
        // Ad uzunluğu değişince boyut değişir; gösterildikten sonra sağ kenara yeniden hizala.
        w = ActualWidth;
        h = ActualHeight;
        Left = IsLeft ? screen.Left : screen.Right - w;
        Top = Math.Clamp(anchorY - h / 2, screen.Top, Math.Max(screen.Top, screen.Bottom - h));
        Logger.Perf($"edge_slide_in left={IsLeft} at={Left:0},{Top:0} size={w:0}x{h:0} visible={IsVisible}");

        var duration = TimeSpan.FromMilliseconds(220);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        Shift.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(IsLeft ? -w : w, 0, duration) { EasingFunction = ease });
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
        // Ok bir kez gideceği yöne doğru "dürtülür": nereye götüreceği belli olsun.
        var nudge = new DoubleAnimationUsingKeyFrames { BeginTime = duration };
        nudge.KeyFrames.Add(new EasingDoubleKeyFrame(IsLeft ? -4 : 4, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(140)), new SineEase()));
        nudge.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(320)), new SineEase()));
        ChevronShift.BeginAnimation(TranslateTransform.XProperty, nudge);
    }

    public void SlideOut()
    {
        if (!_shown) return;
        _shown = false;
        var w = ActualWidth;
        var anim = new DoubleAnimation(0, IsLeft ? -w : w, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        anim.Completed += (_, _) =>
        {
            if (!_shown) Hide();
        };
        Shift.BeginAnimation(TranslateTransform.XProperty, anim);
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(160)));
    }

    // Animasyonsuz gizle (tam ekrandan çıkarken).
    public void HideNow()
    {
        _shown = false;
        Hide();
    }

    // Fare okun üstünde ya da çevresinde mi (fiziksel piksel, GetCursorPos ile aynı birim)?
    public bool ContainsScreenPoint(int x, int y, int marginPx)
    {
        var r = ScreenBounds();
        if (r.IsEmpty) return false;
        r.Inflate(marginPx, marginPx);
        return r.Contains(x, y);
    }

    // Okun ekrandaki yeri (fiziksel piksel); görünmüyorsa boş.
    public System.Drawing.Rectangle ScreenBounds()
    {
        var source = PresentationSource.FromVisual(this);
        if (!_shown || !IsVisible || source?.CompositionTarget is null) return System.Drawing.Rectangle.Empty;
        var topLeft = PointToScreen(new Point(0, 0));
        var scale = source.CompositionTarget.TransformToDevice;
        return new System.Drawing.Rectangle((int)topLeft.X, (int)topLeft.Y, (int)(ActualWidth * scale.M11), (int)(ActualHeight * scale.M22));
    }

    private void Arrow_Click(object sender, RoutedEventArgs e)
    {
        if (Target is { } t) TargetChosen?.Invoke(this, t);
    }
}
