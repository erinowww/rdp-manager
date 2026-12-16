using System.Text;

namespace RdpManager.Services;

// Passwords live in the macOS Keychain (login keychain), as generic passwords with
// service "RDP Manager" and account = the same target name the Windows app uses
// ("TERMSRV/<server>" or "RdpManager/Profil/<id>"). They are never written to the app's files.
// Same public surface as the Windows CredentialService, so the shared ProfileStore works unchanged.
public static class CredentialService
{
    public const string Service = "RDP Manager";

    public static string TargetFor(string host) => $"TERMSRV/{host}";

    public static string? Read(string host) => ReadTarget(TargetFor(host));

    public static void Save(string host, string username, string password) =>
        SaveTarget(TargetFor(host), username, password);

    public static void Delete(string host) => DeleteTarget(TargetFor(host));

    public static string? ReadTarget(string target)
    {
        if (!OperatingSystem.IsMacOS()) return null;
        var owned = new List<IntPtr>();
        try
        {
            var query = Query(target, owned,
                (MacNative.Sec("kSecReturnData"), MacNative.CF("kCFBooleanTrue")),
                (MacNative.Sec("kSecMatchLimit"), MacNative.Sec("kSecMatchLimitOne")));
            var status = MacNative.SecItemCopyMatching(query, out var data);
            if (status == MacNative.errSecItemNotFound) return null;
            if (status != MacNative.errSecSuccess)
            {
                Logger.Warn($"Anahtar Zinciri okunamadı ({target}): OSStatus {status}");
                return null;
            }
            try
            {
                var bytes = MacNative.ReadData(data);
                var password = Encoding.UTF8.GetString(bytes);
                Array.Clear(bytes);
                return password.Length > 0 ? password : null;
            }
            finally
            {
                MacNative.CFRelease(data);
            }
        }
        finally
        {
            owned.ForEach(MacNative.CFRelease);
        }
    }

    public static void SaveTarget(string target, string username, string password)
    {
        if (!OperatingSystem.IsMacOS())
            throw new PlatformNotSupportedException("The Keychain is only available on macOS.");

        var bytes = Encoding.UTF8.GetBytes(password);
        var owned = new List<IntPtr>();
        try
        {
            var data = Own(owned, MacNative.CreateData(bytes));
            var label = Own(owned, MacNative.CreateString($"RDP Manager: {target}"));
            var comment = Own(owned, MacNative.CreateString(username));

            // Update first; add only if there is nothing to update.
            var query = Query(target, owned);
            // Only readable while this Mac is unlocked, and never synced to iCloud or restored to another Mac.
            var accessible = (MacNative.Sec("kSecAttrAccessible"), MacNative.Sec("kSecAttrAccessibleWhenUnlockedThisDeviceOnly"));
            var changes = Own(owned, MacNative.CreateDictionary(new[]
            {
                (MacNative.Sec("kSecValueData"), data),
                (MacNative.Sec("kSecAttrLabel"), label),
                (MacNative.Sec("kSecAttrComment"), comment),
                accessible,
            }));
            var status = MacNative.SecItemUpdate(query, changes);
            if (status == MacNative.errSecItemNotFound)
            {
                var add = Query(target, owned,
                    (MacNative.Sec("kSecValueData"), data),
                    (MacNative.Sec("kSecAttrLabel"), label),
                    (MacNative.Sec("kSecAttrComment"), comment),
                    accessible);
                status = MacNative.SecItemAdd(add, IntPtr.Zero);
            }
            if (status != MacNative.errSecSuccess)
                throw new InvalidOperationException(MacText.T("Error.CredentialWrite", status));
        }
        finally
        {
            owned.ForEach(MacNative.CFRelease);
            Array.Clear(bytes);
        }
    }

    public static void DeleteTarget(string target)
    {
        if (!OperatingSystem.IsMacOS()) return;
        var owned = new List<IntPtr>();
        try
        {
            // No item is fine.
            MacNative.SecItemDelete(Query(target, owned));
        }
        finally
        {
            owned.ForEach(MacNative.CFRelease);
        }
    }

    private static IntPtr Own(List<IntPtr> owned, IntPtr cf)
    {
        if (cf == IntPtr.Zero) throw new InvalidOperationException("CoreFoundation object could not be created.");
        owned.Add(cf);
        return cf;
    }

    // class = generic password, service = "RDP Manager", account = target, plus any extra pairs.
    private static IntPtr Query(string target, List<IntPtr> owned, params (IntPtr Key, IntPtr Value)[] extra)
    {
        var pairs = new List<(IntPtr, IntPtr)>
        {
            (MacNative.Sec("kSecClass"), MacNative.Sec("kSecClassGenericPassword")),
            (MacNative.Sec("kSecAttrService"), Own(owned, MacNative.CreateString(Service))),
            (MacNative.Sec("kSecAttrAccount"), Own(owned, MacNative.CreateString(target))),
        };
        pairs.AddRange(extra);
        return Own(owned, MacNative.CreateDictionary(pairs));
    }
}
