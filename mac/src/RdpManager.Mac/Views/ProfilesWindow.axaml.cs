using Avalonia.Controls;
using Avalonia.Interactivity;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Views;

public partial class ProfilesWindow : Window
{
    public ProfilesWindow()
    {
        InitializeComponent();
        Refresh();
    }

    private void Refresh()
    {
        ProfileList.ItemsSource = ProfileStore.All.OrderBy(p => p.Name).ToList();
        EmptyText.IsVisible = ProfileStore.All.Count == 0;
    }

    private async void Add_Click(object? sender, RoutedEventArgs e)
    {
        if (await new ProfileDialog().ShowDialog<bool>(this)) Refresh();
    }

    private async void Edit_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: CredentialProfile p } && await new ProfileDialog(p).ShowDialog<bool>(this))
            Refresh();
    }

    private async void Delete_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: CredentialProfile p }) return;
        if (!await Dialogs.ConfirmAsync(this, MacText.T("Profiles.DeleteTitle"), MacText.T("Profiles.DeleteConfirm", p.Name)))
            return;

        CredentialService.DeleteTarget(p.CredentialTarget);
        ProfileStore.All.Remove(p);
        ProfileStore.Save();
        Logger.Info($"Profil silindi: {p.Name}");
        Refresh();
    }
}
