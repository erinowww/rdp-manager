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
    private bool _forceResize;
    private int _resizeChecks;
    private TopLevel? _topLevel;

    // Called before ⌘V is sent, so the Mac clipboard reaches the server first.
    public Func<Task>? BeforePaste { get; set; }

    public RdpSession Session => _session;

    // Two-finger horizontal swipe: when SwipeEnabled says yes (full screen), a mostly sideways swipe
    // switches sessions (+1 next, -1 previous) instead of scrolling the server sideways.
    public Func<bool>? SwipeEnabled { get; set; }
    public event Action<int>? SwipeRequested;

    // Raised after this view asked the server for a new size, so the other sessions can follow.
    public event Action<int, int>? ResizeSent;

    // Shared by all views: the momentum of one swipe keeps arriving on the session it switched to.
    private static double _swipeX, _swipeY;
    private static DateTime _lastWheel;
    private static bool _swipeDone;
    private static DateTime _swipeDoneAt;
    private static double _momentumMin = double.MaxValue;
    private const double SwipeThreshold = 3.0;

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
            // A hidden session keeps its size; it is resized when it is shown again.
            if (!IsEffectivelyVisible || Bounds.Width < 200 || Bounds.Height < 200) return;
            var (w, h) = DesktopSize();
            var wrong = _session.Frame is { } f && (f.PixelSize.Width != w || f.PixelSize.Height != h);
            if (_forceResize || wrong)
            {
                if (_session.Resize(w, h)) { _forceResize = false; ResizeSent?.Invoke(w, h); }
                // The server can drop a request (e.g. one sent while the full-screen animation was still
                // running): look again a little later and ask again, a few times.
                if (_resizeChecks++ < 6)
                {
                    _resizeTimer.Interval = TimeSpan.FromMilliseconds(1500);
                    _resizeTimer.Start();
                }
                else Logger.Info($"Sunucu {w}x{h} boyutuna geçmedi; görüntü pencereye sığdırılıyor.");
            }
        };
        RemoteScale.Changed += OnScaleSettingChanged;
    }

    private double ScreenScaling => TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;

    // Sets the Windows scale for the current screen; call before connecting.
    public void ApplyScale() => _session.SetScale(RemoteScale.Effective(ScreenScaling, RemoteScale.Setting));

    // The setting changed, or the window moved to a screen with another pixel density.
    private void RescaleLive()
    {
        var before = _session.Scale;
        ApplyScale();
        if (_session.Scale == before && !_forceResize) { RestartResize(); return; }
        Logger.Info($"Uzak ekran ölçeği: %{_session.Scale}");
        _forceResize = true;
        RestartResize();
    }

    private void OnScaleSettingChanged() => Dispatcher.UIThread.Post(RescaleLive);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is not null) _topLevel.ScalingChanged += OnScalingChanged;
    }

    private void OnScalingChanged(object? sender, EventArgs e) => RescaleLive();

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
        RestartResize();
    }

    private void RestartResize()
    {
        _resizeChecks = 0;
        _resizeTimer.Stop();
        _resizeTimer.Interval = TimeSpan.FromMilliseconds(600);
        _resizeTimer.Start();
    }

    // Shown again (switching sessions): its size may have changed while it was hidden.
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty && IsVisible) RestartResize();
    }

    private Rect PictureRect()
    {
        if (_session.Frame is not { } f) return default;
        var scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;
        var size = new Size(f.PixelSize.Width / scale, f.PixelSize.Height / scale);
        var fit = Math.Min(Bounds.Width / size.Width, Bounds.Height / size.Height);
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
        if (HandleSwipe(e)) { e.Handled = true; return; }
        var (x, y) = ToRemote(e.GetPosition(this));
        SendWheel(e.Delta.Y, RdpBridge.PtrWheel, x, y);
        SendWheel(-e.Delta.X, RdpBridge.PtrHWheel, x, y);
        e.Handled = true;
    }

    private bool HandleSwipe(PointerWheelEventArgs e)
    {
        var now = DateTime.UtcNow;
        var gap = (now - _lastWheel).TotalMilliseconds;
        _lastWheel = now;
        var size = Math.Abs(e.Delta.X) + Math.Abs(e.Delta.Y);
        if (!_swipeDone)
        {
            // Trackpad events come every ~16 ms while the fingers move: a pause starts a new gesture.
            if (gap > 120) { _swipeX = 0; _swipeY = 0; }
        }
        else
        {
            // After a switch the rest of that swipe (its momentum, fading out) is ignored. A new swipe
            // starts after a short pause, or when the deltas grow again while the momentum fades
            // (macOS can start the next swipe without a gap). So no click is needed in between.
            _momentumMin = Math.Min(_momentumMin, size);
            var since = (now - _swipeDoneAt).TotalMilliseconds;
            if (since > 250 && (gap > 120 || (size > 3 * _momentumMin && size > 0.3)))
            {
                _swipeDone = false;
                _swipeX = 0;
                _swipeY = 0;
            }
        }
        if (SwipeEnabled?.Invoke() != true) return false;
        _swipeX += e.Delta.X;
        _swipeY += Math.Abs(e.Delta.Y);
        if (_swipeDone) return true; // rest of a swipe that already switched (incl. momentum)
        if (Math.Abs(e.Delta.X) <= Math.Abs(e.Delta.Y)) return false; // vertical: scroll the server
        if (Math.Abs(_swipeX) >= SwipeThreshold && Math.Abs(_swipeX) > 2 * _swipeY)
        {
            _swipeDone = true;
            _swipeDoneAt = now;
            _momentumMin = double.MaxValue;
            // Natural scrolling: fingers to the left give a negative delta and bring the next session.
            var step = _swipeX < 0 ? 1 : -1;
            Logger.Info($"İki parmak kaydırma ({_swipeX:0.0}): {(step > 0 ? "sonraki" : "önceki")} oturum");
            SwipeRequested?.Invoke(step);
        }
        return true;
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
        if (e.KeyModifiers == (KeyModifiers.Meta | KeyModifiers.Control) && e.Key is Key.F or Key.Left or Key.Right) return;
        if (Keymap.Scancode(e.PhysicalKey) is not { } code) return;
        e.Handled = true;

        // With ⌘ held, macOS sends no key-up for the other key, so press and release it at once
        // (⌘C, ⌘V, ⌘X, ⌘A, ⌘Z... arrive on the server as Ctrl+key).
        if (e.KeyModifiers.HasFlag(KeyModifiers.Meta) && !Keymap.IsModifier(e.PhysicalKey))
        {
            if (e.PhysicalKey is PhysicalKey.C or PhysicalKey.V or PhysicalKey.X)
                Logger.Info($"⌘{e.PhysicalKey} uzak masaüstüne Ctrl+{e.PhysicalKey} olarak gönderildi.");
            if (e.PhysicalKey == PhysicalKey.V && BeforePaste is { } before) _ = PasteAsync(before, code);
            else Chord(code);
            return;
        }
        _pressed.Add(code);
        _session.SendKey(code, true);
    }

    private const int CtrlLeft = 0x1D;

    // Ctrl + key, whatever the Command key is doing by now.
    private void Chord(int code)
    {
        var ctrlHeld = _pressed.Contains(CtrlLeft) || _pressed.Contains(0x11D);
        if (!ctrlHeld) _session.SendKey(CtrlLeft, true);
        _session.SendKey(code, true);
        _session.SendKey(code, false);
        if (!ctrlHeld) _session.SendKey(CtrlLeft, false);
    }

    private async Task PasteAsync(Func<Task> before, int code)
    {
        try
        {
            await before();
            await Task.Delay(120); // let the server take the new clipboard announcement first
        }
        catch (Exception ex) { Logger.Error("Pano gönderilemedi", ex); }
        Chord(code);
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
        if (_topLevel is not null) _topLevel.ScalingChanged -= OnScalingChanged;
        _topLevel = null;
        RemoteScale.Changed -= OnScaleSettingChanged;
    }
}
