using System.Reflection;
using System.Runtime.InteropServices;

namespace RdpManager.Services;

// P/Invoke surface of the native rdpbridge library (mac/native/rdpbridge/rdpbridge.c), which wraps FreeRDP.
public static unsafe class RdpBridge
{
    private const string Lib = "rdpbridge";

    public const int IgnoreCertificate = 0x01;
    public const int RedirectClipboard = 0x02;

    public const int CertReject = 0, CertAccept = 1, CertAcceptOnce = 2;

    // Mouse flags (FreeRDP PTR_FLAGS_*).
    public const int PtrWheel = 0x0200, PtrWheelNegative = 0x0100, PtrHWheel = 0x0400, PtrMove = 0x0800,
        PtrDown = 0x8000, PtrButton1 = 0x1000, PtrButton2 = 0x2000, PtrButton3 = 0x4000;

    [StructLayout(LayoutKind.Sequential)]
    public struct Callbacks
    {
        public delegate* unmanaged[Cdecl]<IntPtr, byte*, int, int, int, int, int, int, int, void> Frame;
        public delegate* unmanaged[Cdecl]<IntPtr, int, int, void> Connected;
        public delegate* unmanaged[Cdecl]<IntPtr, uint, byte*, void> Disconnected;
        public delegate* unmanaged[Cdecl]<IntPtr, byte*, void> ClipboardText;
        public delegate* unmanaged[Cdecl]<IntPtr, byte*, int, byte*, byte*, byte*, int, int> VerifyCertificate;
        public delegate* unmanaged[Cdecl]<IntPtr, int, byte*, void> Log;
        public delegate* unmanaged[Cdecl]<IntPtr, byte*, byte*, void> ClipboardFiles;
    }

    static RdpBridge()
    {
        // The library sits next to the executable (Contents/MacOS in the app bundle).
        NativeLibrary.SetDllImportResolver(typeof(RdpBridge).Assembly, (name, assembly, path) =>
        {
            if (name != Lib) return IntPtr.Zero;
            var file = OperatingSystem.IsMacOS() ? "librdpbridge.dylib" : OperatingSystem.IsWindows() ? "rdpbridge.dll" : "librdpbridge.so";
            foreach (var dir in new[] { AppContext.BaseDirectory, Path.GetDirectoryName(Environment.ProcessPath) ?? "" })
            {
                var candidate = Path.Combine(dir, file);
                if (File.Exists(candidate)) return NativeLibrary.Load(candidate);
            }
            return IntPtr.Zero;
        });
    }

    public static bool IsAvailable
    {
        get
        {
            try { return Version() is { Length: > 0 }; }
            catch (DllNotFoundException) { return false; }
            catch (EntryPointNotFoundException) { return false; }
        }
    }

    public static string? Version() => Marshal.PtrToStringUTF8(rb_version());

    [DllImport(Lib)] private static extern IntPtr rb_version();
    [DllImport(Lib)] public static extern IntPtr rb_create(in Callbacks callbacks, IntPtr user);
    [DllImport(Lib)] public static extern int rb_connect(IntPtr session,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string host, int port,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? username,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? domain,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? password,
        int width, int height, int flags);
    [DllImport(Lib)] public static extern void rb_mouse(IntPtr session, int flags, int x, int y);
    [DllImport(Lib)] public static extern void rb_key(IntPtr session, int scancode, int down);
    [DllImport(Lib)] public static extern void rb_unicode(IntPtr session, int code, int down);
    [DllImport(Lib)] public static extern void rb_set_clipboard_text(IntPtr session, [MarshalAs(UnmanagedType.LPUTF8Str)] string? text);
    [DllImport(Lib)] public static extern int rb_resize(IntPtr session, int width, int height);
    [DllImport(Lib)] public static extern void rb_set_scale(IntPtr session, int percent);
    [DllImport(Lib)] public static extern void rb_set_clipboard_files(IntPtr session, [MarshalAs(UnmanagedType.LPUTF8Str)] string? spec);
    [DllImport(Lib)] public static extern void rb_set_download_dir(IntPtr session, [MarshalAs(UnmanagedType.LPUTF8Str)] string? dir);
    [DllImport(Lib)] public static extern void rb_disconnect(IntPtr session);
    [DllImport(Lib)] public static extern void rb_free(IntPtr session);

    // FreeRDP error codes (class CONNECT = 2) the app explains in its own words.
    public static string? ErrorKey(uint error) => (error >> 16) == 2 ? (error & 0xFFFF) switch
    {
        0x14 or 0x09 => "Mac.ErrLogon",
        0x0E => "Mac.ErrPasswordExpired",
        0x05 => "Mac.ErrDns",
        0x06 or 0x0D => "Mac.ErrUnreachable",
        0x08 => "Mac.ErrTls",
        _ => null,
    } : null;
}
