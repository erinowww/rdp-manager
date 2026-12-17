using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using RdpManager.Services;

namespace RdpManager.Views;

// Yanında başka bir monitör olan kenarda fare geniş kenar bölgesine girince görünen küçük yarım daire.
// Okun orada açılacağını gösterir; fare biraz bekleyince ok kayarak çıkar. Yalnızca görseldir:
// etkinleşmez ve fareyi geçirir (tıklamalar alttaki oturuma gider).
public sealed class EdgeHint : Window
{
    private const double HintWidth = 14, HintHeight = 44;
    private readonly bool _left;
    private bool _shown;

    public EdgeHint(bool left)
    {
        _left = left;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        Width = HintWidth;
        Height = HintHeight;
        var shape = new Border
        {
            CornerRadius = left ? new CornerRadius(0, 22, 22, 0) : new CornerRadius(22, 0, 0, 22),
            BorderThickness = left ? new Thickness(0, 1, 1, 1) : new Thickness(1, 1, 0, 1),
            Child = new TextBlock
            {
                Text = left ? "\u2039" : "\u203A",
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = left ? new Thickness(0, -2, 2, 0) : new Thickness(2, -2, 0, 0),
            },
        };
        shape.SetResourceReference(Border.BackgroundProperty, "FlyoutBrush");
        shape.SetResourceReference(Border.BorderBrushProperty, "FlyoutStrokeBrush");
        ((TextBlock)shape.Child).SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
        Content = shape;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        OverlayCapture.Apply(hwnd); // geçiş animasyonunun anlık görüntülerine girmesin
        const int GWL_EXSTYLE = -20;
        const long WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
        var style = (long)GetWindowLongPtr(hwnd, GWL_EXSTYLE);
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE));
    }

    // screen: tam ekran alanı (WPF birimi), centerY: yarım dairenin dikey ortası (fareyi izler).
    public void ShowAt(Rect screen, double centerY)
    {
        Left = _left ? screen.Left : screen.Right - HintWidth;
        Top = Math.Clamp(centerY - HintHeight / 2, screen.Top, Math.Max(screen.Top, screen.Bottom - HintHeight));
        if (_shown) return;
        _shown = true;
        BeginAnimation(OpacityProperty, null);
        Opacity = 0;
        Show();
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 0.92, TimeSpan.FromMilliseconds(120)));
    }

    public void HideHint()
    {
        if (!_shown) return;
        _shown = false;
        BeginAnimation(OpacityProperty, null);
        Hide();
    }
}
