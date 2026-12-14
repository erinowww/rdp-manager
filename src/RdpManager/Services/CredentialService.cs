using System.Runtime.InteropServices;
using System.Text;

namespace RdpManager.Services;

// Şifreleri Windows Kimlik Yöneticisi'ne "TERMSRV/<sunucu>" hedefiyle yazar.
// mstsc.exe bu kaydı otomatik okur; "cmdkey /generic:TERMSRV/<sunucu>" ile aynı sonucu verir,
// ama şifre komut satırında görünmez.
public static class CredentialService
{
    private const int CRED_TYPE_GENERIC = 1;
    private const int CRED_PERSIST_LOCAL_MACHINE = 2;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct CREDENTIAL
    {
        public int Flags;
        public int Type;
        public string TargetName;
        public string? Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public int CredentialBlobSize;
        public IntPtr CredentialBlob;
        public int Persist;
        public int AttributeCount;
        public IntPtr Attributes;
        public string? TargetAlias;
        public string UserName;
    }

    [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredWrite(ref CREDENTIAL credential, int flags);

    [DllImport("advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredDelete(string target, int type, int flags);

    [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredRead(string target, int type, int flags, out IntPtr credential);

    [DllImport("advapi32.dll")]
    private static extern void CredFree(IntPtr buffer);

    public static string TargetFor(string host) => $"TERMSRV/{host}";

    // Uygulama içi bağlantı için kayıtlı şifreyi okur; yoksa null.
    public static string? Read(string host) => ReadTarget(TargetFor(host));

    public static void Save(string host, string username, string password) =>
        SaveTarget(TargetFor(host), username, password);

    public static void Delete(string host) => DeleteTarget(TargetFor(host));

    // Kimlik bilgisi profilleri kendi hedef adlarıyla ("RdpManager/Profil/<Id>") aynı yolu kullanır.
    public static string? ReadTarget(string target)
    {
        if (!CredRead(target, CRED_TYPE_GENERIC, 0, out var ptr)) return null;
        try
        {
            var cred = Marshal.PtrToStructure<CREDENTIAL>(ptr);
            return cred.CredentialBlobSize > 0
                ? Marshal.PtrToStringUni(cred.CredentialBlob, cred.CredentialBlobSize / 2)
                : null;
        }
        finally
        {
            CredFree(ptr);
        }
    }

    public static void SaveTarget(string target, string username, string password)
    {
        var bytes = Encoding.Unicode.GetBytes(password);
        var blob = Marshal.AllocHGlobal(bytes.Length);
        try
        {
            Marshal.Copy(bytes, 0, blob, bytes.Length);
            var cred = new CREDENTIAL
            {
                Type = CRED_TYPE_GENERIC,
                TargetName = target,
                UserName = username,
                CredentialBlob = blob,
                CredentialBlobSize = bytes.Length,
                Persist = CRED_PERSIST_LOCAL_MACHINE,
                Comment = "RDP Manager tarafından kaydedildi"
            };
            if (!CredWrite(ref cred, 0))
                throw new InvalidOperationException(
                    $"Şifre Windows Kimlik Yöneticisi'ne yazılamadı (hata {Marshal.GetLastWin32Error()}).");
        }
        finally
        {
            // Şifre baytlarını bellekte bırakma.
            Marshal.Copy(new byte[bytes.Length], 0, blob, bytes.Length);
            Marshal.FreeHGlobal(blob);
            Array.Clear(bytes);
        }
    }

    public static void DeleteTarget(string target)
    {
        // Kayıt yoksa false döner; sorun değil.
        CredDelete(target, CRED_TYPE_GENERIC, 0);
    }
}
