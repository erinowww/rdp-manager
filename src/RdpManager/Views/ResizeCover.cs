using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RdpManager.Views;

// Uzak masaüstü boyut değiştirirken oturumun üstünde kısa süre son görüntüyü gösteren pencere.
// RDP bileşeni ayrı bir pencere (HWND) olduğu için WPF üzerine çizemez; bu yüzden ayrı, sahipli bir pencere.
// Etkinleşmez, fareyi geçirir (tıklamalar alttaki oturuma gider), görev çubuğunda görünmez.
public sealed class ResizeCover : Window
{
    private readonly Image _image = new() { Stretch = Stretch.Fill };

    public ResizeCover()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true; // katmanlı pencere: içerik çizilmeden ekrana gelmez (boş kare yok)
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        Content = _image;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        const int GWL_EXSTYLE = -20;
        const long WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
        var hwnd = new WindowInteropHelper(this).Handle;
        var style = (long)GetWindowLongPtr(hwnd, GWL_EXSTYLE);
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE));
    }

    // area: oturum alanının ekrandaki yeri (WPF birimi).
    public void ShowOver(Rect area, BitmapSource picture)
    {
        _image.Source = picture;
        Left = area.Left;
        Top = area.Top;
        Width = area.Width;
        Height = area.Height;
        if (!IsVisible) Show();
    }

    public void HideCover()
    {
        Hide();
        _image.Source = null;
    }
}
