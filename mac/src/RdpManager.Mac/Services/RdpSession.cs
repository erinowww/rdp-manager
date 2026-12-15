using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using RdpManager.Models;

namespace RdpManager.Services;

// One built-in Remote Desktop session (FreeRDP through rdpbridge). The picture is kept in a
// WriteableBitmap that the session view shows; input and clipboard go back through the bridge.
// Native callbacks arrive on the session's own thread; everything the UI sees is posted to the UI thread.
public sealed unsafe class RdpSession : IDisposable
{
    public RdpConnection Connection { get; }

    public WriteableBitmap? Frame { get; private set; }
    public bool IsConnected { get; private set; }
    public bool IsEnded { get; private set; }

    public event Action? FrameChanged;                  // picture updated (UI thread)
    public event Action? FrameResized;                  // new bitmap (UI thread)
    public event Action? Connected;                     // UI thread
    public event Action<uint, string>? Ended;           // error (0 = closed normally), message; UI thread
    public event Action<string>? RemoteClipboardText;   // UI thread
    public event Action<string[], string?>? RemoteClipboardFiles; // UI thread: copied files (top level), error
    public Func<string, int, string, string, string, bool, Task<int>>? VerifyCertificate; // host, port, subject, issuer, fingerprint, changed

    private IntPtr _native;
    private GCHandle _self;
    private readonly object _frameLock = new();
    private int _paintQueued;

    public RdpSession(RdpConnection connection)
    {
        Connection = connection;
        _self = GCHandle.Alloc(this);
        var callbacks = new RdpBridge.Callbacks
        {
            Frame = &OnFrame,
            Connected = &OnConnected,
            Disconnected = &OnDisconnected,
            ClipboardText = &OnClipboardText,
            VerifyCertificate = &OnVerifyCertificate,
            Log = &OnLog,
            ClipboardFiles = &OnClipboardFiles,
        };
        _native = RdpBridge.rb_create(callbacks, GCHandle.ToIntPtr(_self));
        if (_native == IntPtr.Zero) throw new InvalidOperationException("RDP session could not be created.");
        // The bridge only makes the last folder level, so the parents must exist (~/Library/Caches/RdpManager).
        try { Directory.CreateDirectory(AppPaths.ClipboardDir); }
        catch (Exception ex) { Logger.Error("Pano klasörü oluşturulamadı", ex); }
        RdpBridge.rb_set_download_dir(_native, AppPaths.ClipboardDir);
    }

    // "DOMAIN\user" is split for the server; "user@domain" is sent as it is.
    internal static (string? User, string? Domain) SplitUser(string? username)
    {
        if (string.IsNullOrWhiteSpace(username)) return (null, null);
        var i = username.IndexOf('\\');
        return i > 0 ? (username[(i + 1)..], username[..i]) : (username, null);
    }

    public void Connect(string? username, string? password, int width, int height, bool redirectClipboard)
    {
        var (user, domain) = SplitUser(username);
        var flags = (Connection.IgnoreCertificateWarning ? RdpBridge.IgnoreCertificate : 0)
                    | (redirectClipboard ? RdpBridge.RedirectClipboard : 0);
        var rc = RdpBridge.rb_connect(_native, Connection.Host, Connection.Port, user, domain, password,
            Math.Max(640, width), Math.Max(480, height), flags);
        if (rc != 0) throw new InvalidOperationException($"RDP connection could not start (code {rc}).");
        Logger.Info($"Bağlanılıyor: {Connection.Name} ({Connection.Host}:{Connection.Port}, {width}x{height}, ölçek %{Scale})");
    }

    public void SendMouse(int flags, int x, int y) { if (_native != IntPtr.Zero) RdpBridge.rb_mouse(_native, flags, x, y); }
    public void SendKey(int scancode, bool down) { if (_native != IntPtr.Zero) RdpBridge.rb_key(_native, scancode, down ? 1 : 0); }
    public void SendUnicode(char ch, bool down) { if (_native != IntPtr.Zero) RdpBridge.rb_unicode(_native, ch, down ? 1 : 0); }
    public void SetLocalClipboardText(string? text) { if (_native != IntPtr.Zero) RdpBridge.rb_set_clipboard_text(_native, text); }

    // Files and folders copied on the Mac (top-level paths); folders are sent with their contents.
    public void SetLocalClipboardFiles(IReadOnlyList<string> paths)
    {
        if (_native != IntPtr.Zero) RdpBridge.rb_set_clipboard_files(_native, ClipboardFiles.Spec(paths));
    }
    public bool Resize(int width, int height) => _native != IntPtr.Zero && IsConnected && RdpBridge.rb_resize(_native, width, height) == 1;

    // Windows text/icon scale in percent; used at connect and sent with every later resize.
    public int Scale { get; private set; } = 100;

    public void SetScale(int percent)
    {
        Scale = Math.Clamp(percent, 100, 500);
        if (_native != IntPtr.Zero) RdpBridge.rb_set_scale(_native, Scale);
    }

    public void Disconnect()
    {
        if (_native != IntPtr.Zero) RdpBridge.rb_disconnect(_native);
    }

    public void Dispose()
    {
        var native = Interlocked.Exchange(ref _native, IntPtr.Zero);
        if (native != IntPtr.Zero)
        {
            // rb_free waits for the session thread, which may be posting to the UI: do it off the UI thread.
            Task.Run(() =>
            {
                RdpBridge.rb_free(native);
                Dispatcher.UIThread.Post(() => { if (_self.IsAllocated) _self.Free(); });
            });
        }
    }

    // Copies a changed rectangle of the remote screen into the bitmap the view shows.
    private void CopyFrame(byte* data, int stride, int width, int height, int x, int y, int w, int h)
    {
        var resized = false;
        lock (_frameLock)
        {
            if (Frame is null || Frame.PixelSize.Width != width || Frame.PixelSize.Height != height)
            {
                Frame = new WriteableBitmap(new PixelSize(width, height), new Vector(96, 96),
                    PixelFormat.Bgra8888, AlphaFormat.Opaque);
                x = 0; y = 0; w = width; h = height;
                resized = true;
            }
            x = Math.Clamp(x, 0, width); y = Math.Clamp(y, 0, height);
            w = Math.Clamp(w, 0, width - x); h = Math.Clamp(h, 0, height - y);
            using var fb = Frame.Lock();
            for (var row = y; row < y + h; row++)
            {
                var src = data + (long)row * stride + x * 4;
                var dst = (byte*)fb.Address + (long)row * fb.RowBytes + x * 4;
                Buffer.MemoryCopy(src, dst, (long)w * 4, (long)w * 4);
            }
        }

        if (resized)
            Dispatcher.UIThread.Post(() => FrameResized?.Invoke());
        // One pending repaint at a time; the bitmap already holds the newest picture.
        if (Interlocked.Exchange(ref _paintQueued, 1) == 0)
            Dispatcher.UIThread.Post(() =>
            {
                Interlocked.Exchange(ref _paintQueued, 0);
                FrameChanged?.Invoke();
            }, DispatcherPriority.Render);
    }

    private static RdpSession? From(IntPtr user) =>
        user == IntPtr.Zero ? null : GCHandle.FromIntPtr(user).Target as RdpSession;

    private static string Utf8(byte* s) => s == null ? "" : Marshal.PtrToStringUTF8((IntPtr)s) ?? "";

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void OnFrame(IntPtr user, byte* data, int stride, int width, int height, int x, int y, int w, int h)
    {
        try { From(user)?.CopyFrame(data, stride, width, height, x, y, w, h); }
        catch (Exception ex) { Logger.Error("Ekran güncellenemedi", ex); }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void OnConnected(IntPtr user, int width, int height)
    {
        var s = From(user);
        if (s is null) return;
        Dispatcher.UIThread.Post(() =>
        {
            s.IsConnected = true;
            Logger.Info($"Bağlandı: {s.Connection.Name} ({width}x{height})");
            s.Connected?.Invoke();
        });
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void OnDisconnected(IntPtr user, uint error, byte* message)
    {
        var s = From(user);
        if (s is null) return;
        var text = Utf8(message);
        Dispatcher.UIThread.Post(() =>
        {
            s.IsConnected = false;
            s.IsEnded = true;
            Logger.Info($"Oturum kapandı: {s.Connection.Name} (0x{error:X8} {text})");
            s.Ended?.Invoke(error, text);
        });
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void OnClipboardText(IntPtr user, byte* text)
    {
        var s = From(user);
        if (s is null) return;
        var value = Utf8(text);
        Dispatcher.UIThread.Post(() => s.RemoteClipboardText?.Invoke(value));
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void OnClipboardFiles(IntPtr user, byte* paths, byte* error)
    {
        var s = From(user);
        if (s is null) return;
        var list = Utf8(paths).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var err = error == null ? null : Utf8(error);
        if (err is not null) Logger.Info($"Sunucudan dosya kopyalanamadı: {err}");
        if (err == "replaced by a newer copy") return; // the newer copy follows; not an error for the user
        Dispatcher.UIThread.Post(() => s.RemoteClipboardFiles?.Invoke(list, err));
    }

    // Runs on the session thread, which waits for the answer; the dialog itself is on the UI thread.
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static int OnVerifyCertificate(IntPtr user, byte* host, int port, byte* subject, byte* issuer, byte* fingerprint, int changed)
    {
        var s = From(user);
        if (s?.VerifyCertificate is not { } ask) return RdpBridge.CertReject;
        try
        {
            var h = Utf8(host); var sub = Utf8(subject); var iss = Utf8(issuer); var fp = Utf8(fingerprint);
            return Dispatcher.UIThread.InvokeAsync<int>(() => ask(h, port, sub, iss, fp, changed != 0)).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            Logger.Error("Sertifika sorulamadı", ex);
            return RdpBridge.CertReject;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void OnLog(IntPtr user, int level, byte* message) => Logger.Info($"rdp: {Utf8(message)}");
}
