using Avalonia.Controls;
using Avalonia.Interactivity;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Views;

public partial class ConnectionDialog : Window
{
    private readonly RdpConnection? _existing;

    public RdpConnection Result { get; private set; } = new();

    public ConnectionDialog() : this(null) { }

    public ConnectionDialog(RdpConnection? existing)
    {
        InitializeComponent();
        _existing = existing;
        FullScreenCheck.IsChecked = AppSettings.Current.FullScreenByDefault;
        // A new connection suggests the first profile; an existing one keeps its own choice.
        LoadProfiles(existing is not null ? existing.ProfileId : ProfileStore.All.FirstOrDefault()?.Id);

        if (existing is not null)
        {
            Title = MacText.T("Conn.EditTitle");
            NameBox.Text = existing.Name;
            HostBox.Text = existing.Host;
            PortBox.Text = existing.Port.ToString();
            UserBox.Text = existing.Username;
            SavePasswordCheck.IsChecked = existing.SavePassword;
            FullScreenCheck.IsChecked = existing.FullScreen;
            IgnoreCertCheck.IsChecked = existing.IgnoreCertificateWarning;
            if (existing.SavePassword)
                PasswordHint.Text = MacText.T("Common.PasswordSavedHint");
        }

        Opened += (_, _) => NameBox.Focus();
    }

    private static string NoProfile => MacText.T("Conn.NoProfile");

    private void LoadProfiles(Guid? selectId)
    {
        var items = new List<object> { NoProfile };
        items.AddRange(ProfileStore.All.OrderBy(p => p.Name));
        ProfileBox.ItemsSource = items;
        ProfileBox.SelectedItem = ProfileStore.Find(selectId) is { } sel ? sel : NoProfile;
    }

    private CredentialProfile? SelectedProfile => ProfileBox.SelectedItem as CredentialProfile;

    private void ProfileBox_SelectionChanged(object? sender, SelectionChangedEventArgs e) =>
        ManualCredPanel.IsVisible = SelectedProfile is null;

    private async void ManageProfiles_Click(object? sender, RoutedEventArgs e)
    {
        var current = SelectedProfile?.Id;
        var before = ProfileStore.All.Count;
        await new ProfilesWindow().ShowDialog(this);
        // Select a newly added profile.
        LoadProfiles(ProfileStore.All.Count > before ? ProfileStore.All[^1].Id : current);
    }

    private void SavePasswordCheck_Changed(object? sender, RoutedEventArgs e) =>
        PasswordBox.IsEnabled = SavePasswordCheck.IsChecked == true;

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.IsVisible = true;
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close(false);

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        var host = (HostBox.Text ?? "").Trim();
        var name = (NameBox.Text ?? "").Trim();
        var user = (UserBox.Text ?? "").Trim();
        var profile = SelectedProfile;
        var savePassword = profile is null && SavePasswordCheck.IsChecked == true;
        var password = PasswordBox.Text ?? "";

        if (host.Length == 0) { ShowError(MacText.T("Conn.ErrHostRequired")); return; }
        if (!int.TryParse((PortBox.Text ?? "").Trim(), out var port) || port is < 1 or > 65535)
        {
            ShowError(MacText.T("Conn.ErrPort"));
            return;
        }
        if (savePassword && user.Length == 0) { ShowError(MacText.T("Conn.ErrUserForPassword")); return; }

        var passwordAlreadyStored = _existing is { SavePassword: true } && _existing.Host == host && _existing.Username == user;
        if (savePassword && password.Length == 0 && !passwordAlreadyStored)
        {
            ShowError(MacText.T("Conn.ErrPasswordMissing"));
            return;
        }

        try
        {
            // Server changed or saving turned off: remove the old Keychain item.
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

        Close(true);
    }
}
