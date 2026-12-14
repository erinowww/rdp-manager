namespace RdpManager.Models;

// Birçok bağlantıda ortak kullanılan kullanıcı adı + şifre.
// Şifre burada değil, Windows Kimlik Yöneticisi'nde "RdpManager/Profil/<Id>" olarak tutulur.
public class CredentialProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Username { get; set; } = "";

    public string CredentialTarget => $"RdpManager/Profil/{Id}";

    public override string ToString() => Name;
}
