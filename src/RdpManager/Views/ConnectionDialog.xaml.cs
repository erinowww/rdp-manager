using System.Windows;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Views;

public partial class ConnectionDialog : Window
{
    private readonly RdpConnection? _existing;

    public RdpConnection Result { get; private set; } = new();

    public ConnectionDialog(RdpConnection? existing = null)
    {
        InitializeComponent();
        WindowTheme.Apply(this);
        _existing = existing;
        FullScreenCheck.IsChecked = AppSettings.Current.FullScreenByDefault;
        // Yeni bağlantıda ilk profil önerilir; mevcut bağlantıda kendi seçimi korunur.
        LoadProfiles(existing is not null ? existing.ProfileId : ProfileStore.All.FirstOrDefault()?.Id);

        if (existing is not null)
        {
            Title = "Bağlantıyı düzenle";
            NameBox.Text = existing.Name;
            HostBox.Text = existing.Host;
            PortBox.Text = existing.Port.ToString();
            UserBox.Text = existing.Username;
            SavePasswordCheck.IsChecked = existing.SavePassword;
            FullScreenCheck.IsChecked = existing.FullScreen;
            IgnoreCertCheck.IsChecked = existing.IgnoreCertificateWarning;
            if (existing.SavePassword)
                PasswordHint.Text = "Şifre kayıtlı. Değiştirmek için yenisini yazın, aynı kalsın istiyorsanız boş bırakın.";
        }

        Loaded += (_, _) => NameBox.Focus();
    }

    private const string NoProfile = "Bu bağlantıya özel kullanıcı";

    private void LoadProfiles(Guid? selectId)
    {
        ProfileBox.Items.Clear();
        ProfileBox.Items.Add(NoProfile);
        foreach (var p in ProfileStore.All.OrderBy(p => p.Name)) ProfileBox.Items.Add(p);
        ProfileBox.SelectedItem = ProfileStore.Find(selectId) is { } sel ? sel : NoProfile;
    }

    private CredentialProfile? SelectedProfile => ProfileBox.SelectedItem as CredentialProfile;

    private void ProfileBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e) =>
        ManualCredPanel.Visibility = SelectedProfile is null ? Visibility.Visible : Visibility.Collapsed;

    private void ManageProfiles_Click(object sender, RoutedEventArgs e)
    {
        var current = SelectedProfile?.Id;
        var before = ProfileStore.All.Count;
        new ProfilesWindow { Owner = this }.ShowDialog();
        // Yeni profil eklendiyse onu seç.
        LoadProfiles(ProfileStore.All.Count > before ? ProfileStore.All[^1].Id : current);
    }

    private void SavePasswordCheck_Changed(object sender, RoutedEventArgs e) =>
        PasswordBox.IsEnabled = SavePasswordCheck.IsChecked == true;

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var host = HostBox.Text.Trim();
        var name = NameBox.Text.Trim();
        var user = UserBox.Text.Trim();
        var profile = SelectedProfile;
        var savePassword = profile is null && SavePasswordCheck.IsChecked == true;
        var password = PasswordBox.Password;

        if (host.Length == 0) { ShowError("Sunucu adresi gerekli."); return; }
        if (!int.TryParse(PortBox.Text.Trim(), out var port) || port is < 1 or > 65535)
        {
            ShowError("Port 1 ile 65535 arasında bir sayı olmalı.");
            return;
        }
        if (savePassword && user.Length == 0) { ShowError("Şifre saklamak için kullanıcı adı gerekli."); return; }

        var passwordAlreadyStored = _existing is { SavePassword: true } && _existing.Host == host && _existing.Username == user;
        if (savePassword && password.Length == 0 && !passwordAlreadyStored)
        {
            ShowError("Şifreyi girin ya da \"Şifreyi sakla\" seçeneğini kaldırın.");
            return;
        }

        try
        {
            // Sunucu değiştiyse ya da saklama kapatıldıysa eski kaydı temizle.
            if (_existing is { SavePassword: true } && (_existing.Host != host || !savePassword))
                CredentialService.Delete(_existing.Host);

            if (savePassword && password.Length > 0)
                CredentialService.Save(host, user, password);
        }
        catch (Exception ex)
        {
            Logger.Error("Şifre kaydedilemedi", ex);
            ShowError(ex.Message);
            return;
        }

        var target = _existing ?? new RdpConnection();
        target.Name = name.Length > 0 ? name : host;
        target.Host = host;
        target.Port = port;
        target.Username = user;
        target.SavePassword = savePassword;
        target.ProfileId = profile?.Id;
        target.FullScreen = FullScreenCheck.IsChecked == true;
        target.IgnoreCertificateWarning = IgnoreCertCheck.IsChecked == true;
        Result = target;

        DialogResult = true;
    }
}
