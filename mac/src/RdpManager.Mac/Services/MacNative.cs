using System.Runtime.InteropServices;
using System.Text;

namespace RdpManager.Services;

// Minimal CoreFoundation / Security.framework interop for the Keychain and the system language.
// Only used on macOS; every entry point checks OperatingSystem.IsMacOS() first.
internal static class MacNative
{
    private const string CoreFoundationPath = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const string SecurityPath = "/System/Library/Frameworks/Security.framework/Security";
    private const uint kCFStringEncodingUTF8 = 0x08000100;

    [DllImport(CoreFoundationPath)] public static extern void CFRelease(IntPtr cf);
    [DllImport(CoreFoundationPath)] private static extern IntPtr CFStringCreateWithCharacters(IntPtr alloc, [MarshalAs(UnmanagedType.LPWStr)] string chars, nint length);
    [DllImport(CoreFoundationPath)] private static extern nint CFStringGetLength(IntPtr str);
    [DllImport(CoreFoundationPath)] private static extern nint CFStringGetMaximumSizeForEncoding(nint length, uint encoding);
    [DllImport(CoreFoundationPath)] private static extern bool CFStringGetCString(IntPtr str, byte[] buffer, nint size, uint encoding);
    [DllImport(CoreFoundationPath)] private static extern IntPtr CFDataCreate(IntPtr alloc, byte[] bytes, nint length);
    [DllImport(CoreFoundationPath)] private static extern nint CFDataGetLength(IntPtr data);
    [DllImport(CoreFoundationPath)] private static extern IntPtr CFDataGetBytePtr(IntPtr data);
    [DllImport(CoreFoundationPath)] private static extern IntPtr CFDictionaryCreate(IntPtr alloc, IntPtr[] keys, IntPtr[] values, nint count, IntPtr keyCallBacks, IntPtr valueCallBacks);
    [DllImport(CoreFoundationPath)] private static extern IntPtr CFLocaleCopyPreferredLanguages();
    [DllImport(CoreFoundationPath)] private static extern nint CFArrayGetCount(IntPtr array);
    [DllImport(CoreFoundationPath)] private static extern IntPtr CFArrayGetValueAtIndex(IntPtr array, nint index);

    [DllImport(SecurityPath)] public static extern int SecItemAdd(IntPtr attributes, IntPtr result);
    [DllImport(SecurityPath)] public static extern int SecItemCopyMatching(IntPtr query, out IntPtr result);
    [DllImport(SecurityPath)] public static extern int SecItemUpdate(IntPtr query, IntPtr attributesToUpdate);
    [DllImport(SecurityPath)] public static extern int SecItemDelete(IntPtr query);

    public const int errSecSuccess = 0;
    public const int errSecItemNotFound = -25300;
    public const int errSecDuplicateItem = -25299;

    private static readonly Lazy<IntPtr> CoreFoundation = new(() => NativeLibrary.Load(CoreFoundationPath));
    private static readonly Lazy<IntPtr> Security = new(() => NativeLibrary.Load(SecurityPath));

    // Exported constants are global variables: the export is the variable's address, the value is the CF object.
    private static IntPtr Constant(IntPtr lib, string name) => Marshal.ReadIntPtr(NativeLibrary.GetExport(lib, name));
    public static IntPtr Sec(string name) => Constant(Security.Value, name);
    public static IntPtr CF(string name) => Constant(CoreFoundation.Value, name);

    // Callback structs are passed by address, so the export itself is what CFDictionaryCreate wants.
    private static IntPtr KeyCallBacks => NativeLibrary.GetExport(CoreFoundation.Value, "kCFTypeDictionaryKeyCallBacks");
    private static IntPtr ValueCallBacks => NativeLibrary.GetExport(CoreFoundation.Value, "kCFTypeDictionaryValueCallBacks");

    public static IntPtr CreateString(string value) => CFStringCreateWithCharacters(IntPtr.Zero, value, value.Length);

    public static IntPtr CreateData(byte[] bytes) => CFDataCreate(IntPtr.Zero, bytes, bytes.Length);

    public static byte[] ReadData(IntPtr data)
    {
        var length = (int)CFDataGetLength(data);
        var bytes = new byte[length];
        if (length > 0) Marshal.Copy(CFDataGetBytePtr(data), bytes, 0, length);
        return bytes;
    }

    public static string? ReadString(IntPtr str)
    {
        if (str == IntPtr.Zero) return null;
        var size = CFStringGetMaximumSizeForEncoding(CFStringGetLength(str), kCFStringEncodingUTF8) + 1;
        var buffer = new byte[size];
        if (!CFStringGetCString(str, buffer, size, kCFStringEncodingUTF8)) return null;
        var end = Array.IndexOf(buffer, (byte)0);
        return Encoding.UTF8.GetString(buffer, 0, end < 0 ? buffer.Length : end);
    }

    // Builds a CFDictionary; the dictionary retains its keys and values, so the caller releases only
    // the dictionary and the objects it created itself.
    public static IntPtr CreateDictionary(IReadOnlyList<(IntPtr Key, IntPtr Value)> pairs) =>
        CFDictionaryCreate(IntPtr.Zero,
            pairs.Select(p => p.Key).ToArray(), pairs.Select(p => p.Value).ToArray(), pairs.Count,
            KeyCallBacks, ValueCallBacks);

    // First language in System Settings > General > Language & Region (e.g. "tr-TR"); null if unknown.
    public static string? PreferredLanguage()
    {
        if (!OperatingSystem.IsMacOS()) return null;
        try
        {
            var array = CFLocaleCopyPreferredLanguages();
            if (array == IntPtr.Zero) return null;
            try
            {
                return CFArrayGetCount(array) > 0 ? ReadString(CFArrayGetValueAtIndex(array, 0)) : null;
            }
            finally
            {
                CFRelease(array);
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Sistem dili okunamadı: {ex.Message}");
            return null;
        }
    }

    // NSPasteboard.generalPasteboard.changeCount: tells whether the Mac clipboard changed without
    // reading it (reading can make macOS ask the user for permission). null when not on a Mac.
    private const string ObjcPath = "/usr/lib/libobjc.A.dylib";
    [DllImport(ObjcPath)] private static extern IntPtr objc_getClass(string name);
    [DllImport(ObjcPath)] private static extern IntPtr sel_registerName(string name);
    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern IntPtr SendIntPtr(IntPtr receiver, IntPtr selector);
    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern nint SendNint(IntPtr receiver, IntPtr selector);

    public static long? PasteboardChangeCount()
    {
        if (!OperatingSystem.IsMacOS()) return null;
        try
        {
            var board = SendIntPtr(objc_getClass("NSPasteboard"), sel_registerName("generalPasteboard"));
            return board == IntPtr.Zero ? null : SendNint(board, sel_registerName("changeCount"));
        }
        catch (Exception) { return null; }
    }

    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern IntPtr SendIntPtr1(IntPtr receiver, IntPtr selector, IntPtr a);
    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern IntPtr SendIntPtr2(IntPtr receiver, IntPtr selector, IntPtr a, IntPtr b);
    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern IntPtr SendArray(IntPtr receiver, IntPtr selector, IntPtr[] items, nuint count);
    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern IntPtr SendIndex(IntPtr receiver, IntPtr selector, nuint index);
    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern IntPtr SendBool(IntPtr receiver, IntPtr selector, byte value);
    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern nuint SendNuint(IntPtr receiver, IntPtr selector);
    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern byte SendReturnBool1(IntPtr receiver, IntPtr selector, IntPtr a);
    [DllImport("/usr/lib/libSystem.dylib")] private static extern IntPtr dlopen(string path, int mode);
    [DllImport("/usr/lib/libSystem.dylib")] private static extern IntPtr dlsym(IntPtr handle, string symbol);

    private static IntPtr Sel(string name) => sel_registerName(name);
    private static IntPtr Cls(string name) => objc_getClass(name);
    private static IntPtr GeneralPasteboard() => SendIntPtr(Cls("NSPasteboard"), Sel("generalPasteboard"));

    // File and folder paths copied in Finder, or an empty list.
    public static IReadOnlyList<string> PasteboardFiles()
    {
        var result = new List<string>();
        if (!OperatingSystem.IsMacOS()) return result;
        try
        {
            var appKit = dlopen("/System/Library/Frameworks/AppKit.framework/AppKit", 1);
            var keyPtr = dlsym(appKit, "NSPasteboardURLReadingFileURLsOnlyKey");
            if (keyPtr == IntPtr.Zero) return result;
            var key = Marshal.ReadIntPtr(keyPtr);
            var yes = SendBool(Cls("NSNumber"), Sel("numberWithBool:"), 1);
            var options = SendIntPtr2(Cls("NSDictionary"), Sel("dictionaryWithObject:forKey:"), yes, key);
            var classes = SendIntPtr1(Cls("NSArray"), Sel("arrayWithObject:"), Cls("NSURL"));
            var urls = SendIntPtr2(GeneralPasteboard(), Sel("readObjectsForClasses:options:"), classes, options);
            if (urls == IntPtr.Zero) return result;
            var count = SendNuint(urls, Sel("count"));
            for (nuint i = 0; i < count; i++)
            {
                var url = SendIndex(urls, Sel("objectAtIndex:"), i);
                var path = SendIntPtr(url, Sel("path"));
                var utf8 = SendIntPtr(path, Sel("UTF8String"));
                if (utf8 != IntPtr.Zero && Marshal.PtrToStringUTF8(utf8) is { Length: > 0 } p) result.Add(p);
            }
        }
        catch (Exception ex) { Logger.Warn($"Finder dosyaları okunamadı: {ex.Message}"); }
        return result;
    }

    // Puts files on the clipboard so Finder can paste them. Returns false if it could not.
    public static bool SetPasteboardFiles(IReadOnlyList<string> paths)
    {
        if (!OperatingSystem.IsMacOS() || paths.Count == 0) return false;
        try
        {
            var urls = new IntPtr[paths.Count];
            for (var i = 0; i < paths.Count; i++)
            {
                var str = CreateString(paths[i]);
                urls[i] = SendIntPtr1(Cls("NSURL"), Sel("fileURLWithPath:"), str);
                CFRelease(str);
            }
            var array = SendArray(Cls("NSArray"), Sel("arrayWithObjects:count:"), urls, (nuint)urls.Length);
            var board = GeneralPasteboard();
            SendNint(board, Sel("clearContents"));
            return SendReturnBool1(board, Sel("writeObjects:"), array) != 0;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Dosyalar panoya konamadı: {ex.Message}");
            return false;
        }
    }
}
