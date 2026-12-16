using Avalonia.Controls;
using Avalonia.Interactivity;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Views;

public partial class ProfileDialog : Window
{
    private readonly CredentialProfile? _existing;

    public ProfileDialog() : this(null) { }

    public ProfileDialog(CredentialProfile? existing)
    {
        InitializeComponent();
        _existing = existing;
        if (existing is not null)
        {
            Title = MacText.T("Profile.EditTitle");
            NameBox.Text = existing.Name;
            UserBox.Text = existing.Username;
            PasswordHint.Text = MacText.T("Common.PasswordSavedHint");
        }
        Opened += (_, _) => NameBox.Focus();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close(false);

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        var name = (NameBox.Text ?? "").Trim();
        var user = (UserBox.Text ?? "").Trim();
        var password = PasswordBox.Text ?? "";

        if (user.Length == 0) { ShowError(MacText.T("Profile.ErrUser")); return; }
        if (_existing is null && password.Length == 0) { ShowError(MacText.T("Profile.ErrPassword")); return; }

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
            Close(true);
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
        ErrorText.IsVisible = true;
    }
}
