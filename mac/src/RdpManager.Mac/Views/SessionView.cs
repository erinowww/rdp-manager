using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using RdpManager.Services;

namespace RdpManager.Views;

// Shows one remote desktop and sends keyboard and mouse to it. The picture is scaled to fit
// (keeping its shape); when the view changes size the server is asked for a matching resolution,
// so the picture is normally shown 1:1 and stays sharp.
public sealed class SessionView : Control
{
    private readonly RdpSession _session;
    private readonly DispatcherTimer _resizeTimer = new() { Interval = TimeSpan.FromMilliseconds(600) };
    private readonly HashSet<int> _pressed = new();
    private int _buttons;

    public RdpSession Session => _session;

    public SessionView(RdpSession session)
    {
        _session = session;
        Focusable = true;
        ClipToBounds = true;
        Cursor = new Cursor(StandardCursorType.Arrow);
        _session.FrameChanged += InvalidateVisual;
        _session.FrameResized += InvalidateVisual;
        _resizeTimer.Tick += (_, _) =>
        {
            _resizeTimer.Stop();
            var (w, h) = DesktopSize();
            if (_session.Frame is { } f && (f.PixelSize.Width != w || f.PixelSize.Height != h))
                _session.Resize(w, h);
        };
    }

    // Size of this view in device pixels: what the remote desktop should be.
    public (int Width, int Height) DesktopSize()
    {
        var scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;
        var w = (int)Math.Round(Bounds.Width * scale);
        var h = (int)Math.Round(Bounds.Height * scale);
        return (Math.Max(640, w), Math.Max(480, h));
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        _resizeTimer.Stop();
        _resizeTimer.Start();
    }

    private Rect PictureRect()
    {
        if (_session.Frame is not { } f) return default;
        var scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;
        var size = new Size(f.PixelSize.Width / scale, f.PixelSize.Height / scale);
        var fit = Math.Min(1.0, Math.Min(Bounds.Width / size.Width, Bounds.Height / size.Height));
        var shown = size * fit;
        return new Rect((Bounds.Width - shown.Width) / 2, (Bounds.Height - shown.Height) / 2, shown.Width, shown.Height);
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.Black, new Rect(Bounds.Size));
        if (_session.Frame is not { } frame) return;
        context.DrawImage(frame, new Rect(0, 0, frame.PixelSize.Width, frame.PixelSize.Height), PictureRect());
    }

    // ----- Mouse -----

    private (int X, int Y) ToRemote(Point p)
    {
        var r = PictureRect();
        if (_session.Frame is not { } f || r.Width <= 0) return (0, 0);
        var x = (p.X - r.X) / r.Width * f.PixelSize.Width;
        var y = (p.Y - r.Y) / r.Height * f.PixelSize.Height;
        return ((int)Math.Clamp(x, 0, f.PixelSize.Width - 1), (int)Math.Clamp(y, 0, f.PixelSize.Height - 1));
    }

    private static int ButtonFlag(PointerUpdateKind kind) => kind switch
    {
        PointerUpdateKind.LeftButtonPressed or PointerUpdateKind.LeftButtonReleased => RdpBridge.PtrButton1,
        PointerUpdateKind.RightButtonPressed or PointerUpdateKind.RightButtonReleased => RdpBridge.PtrButton2,
        PointerUpdateKind.MiddleButtonPressed or PointerUpdateKind.MiddleButtonReleased => RdpBridge.PtrButton3,
        _ => 0,
    };

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var (x, y) = ToRemote(e.GetPosition(this));
        _session.SendMouse(RdpBridge.PtrMove, x, y);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        var point = e.GetCurrentPoint(this);
        var flag = ButtonFlag(point.Properties.PointerUpdateKind);
        // Control-click is a right click on the Mac.
        if (flag == RdpBridge.PtrButton1 && e.KeyModifiers.HasFlag(KeyModifiers.Control)) flag = RdpBridge.PtrButton2;
        if (flag == 0) return;
        _buttons |= flag;
        var (x, y) = ToRemote(point.Position);
        _session.SendMouse(flag | RdpBridge.PtrDown, x, y);
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        var point = e.GetCurrentPoint(this);
        var flag = ButtonFlag(point.Properties.PointerUpdateKind);
        if (flag == RdpBridge.PtrButton1 && (_buttons & RdpBridge.PtrButton2) != 0 && (_buttons & RdpBridge.PtrButton1) == 0)
            flag = RdpBridge.PtrButton2;
        if (flag == 0) return;
        _buttons &= ~flag;
        var (x, y) = ToRemote(point.Position);
        _session.SendMouse(flag, x, y);
        e.Handled = true;
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        var (x, y) = ToRemote(e.GetPosition(this));
        SendWheel(e.Delta.Y, RdpBridge.PtrWheel, x, y);
        SendWheel(-e.Delta.X, RdpBridge.PtrHWheel, x, y);
        e.Handled = true;
    }

    private void SendWheel(double delta, int kind, int x, int y)
    {
        if (Math.Abs(delta) < 0.01) return;
        var amount = (int)Math.Clamp(Math.Round(delta * 120), -255, 255);
        if (amount == 0) amount = delta > 0 ? 1 : -1;
        // 9-bit two's complement rotation; negative values carry PTR_FLAGS_WHEEL_NEGATIVE (0x100).
        var flags = kind | (amount & 0x1FF);
        _session.SendMouse(flags, x, y);
    }

    // ----- Keyboard -----

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // ⌘⌃F leaves full screen, ⌘W disconnects: handled by the window.
        if (e.KeyModifiers == (KeyModifiers.Meta | KeyModifiers.Control) && e.Key == Key.F) return;
        if (Keymap.Scancode(e.PhysicalKey) is { } code)
        {
            _pressed.Add(code);
            _session.SendKey(code, true);
            e.Handled = true;
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (Keymap.Scancode(e.PhysicalKey) is { } code)
        {
            _pressed.Remove(code);
            _session.SendKey(code, false);
            e.Handled = true;
        }
    }

    // Keys are sent as scancodes above; keep text input from reaching other controls.
    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        e.Handled = true;
    }

    // Release everything still held when focus leaves, so no key stays stuck on the server.
    protected override void OnLostFocus(Avalonia.Interactivity.RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        foreach (var code in _pressed) _session.SendKey(code, false);
        _pressed.Clear();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _resizeTimer.Stop();
    }
}
