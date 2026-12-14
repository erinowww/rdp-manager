using System.Windows;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Views;

public partial class ProfileDialog : Window
{
    private readonly CredentialProfile? _existing;

    public ProfileDialog(CredentialProfile? existing = null)
    {
        InitializeComponent();
        WindowTheme.Apply(this);
        _existing = existing;
        if (existing is not null)
        {
            Title = "Profili düzenle";
            NameBox.Text = existing.Name;
            UserBox.Text = existing.Username;
            PasswordHint.Text = "Şifre kayıtlı. Değiştirmek için yenisini yazın, aynı kalsın istiyorsanız boş bırakın.";
        }
        Loaded += (_, _) => NameBox.Focus();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        var user = UserBox.Text.Trim();
        var password = PasswordBox.Password;

        if (user.Length == 0) { ShowError("Kullanıcı adı gerekli."); return; }
        if (_existing is null && password.Length == 0) { ShowError("Şifre gerekli."); return; }

        var profile = _existing ?? new CredentialProfile();
        profile.Name = name.Length > 0 ? name : user;
        profile.Username = user;
        try
        {
            if (password.Length > 0)
                CredentialService.SaveTarget(profile.CredentialTarget, user, password);
            if (_existing is null) ProfileStore.All.Add(profile);
            ProfileStore.Save();
            Logger.Info($"Profil kaydedildi: {profile.Name}");
            DialogResult = true;
        }
        catch (Exception ex)
        {
            Logger.Error("Profil kaydedilemedi", ex);
            ShowError(ex.Message);
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}
