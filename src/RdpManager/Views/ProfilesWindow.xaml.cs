using System.Windows;
using System.Windows.Controls;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Views;

public partial class ProfilesWindow : Window
{
    public ProfilesWindow()
    {
        InitializeComponent();
        WindowTheme.Apply(this);
        Refresh();
    }

    private void Refresh()
    {
        ProfileList.ItemsSource = null;
        ProfileList.ItemsSource = ProfileStore.All.OrderBy(p => p.Name).ToList();
        EmptyText.Visibility = ProfileStore.All.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (new ProfileDialog { Owner = this }.ShowDialog() == true) Refresh();
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: CredentialProfile p } && new ProfileDialog(p) { Owner = this }.ShowDialog() == true)
            Refresh();
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: CredentialProfile p }) return;
        if (MessageBox.Show(this,
                Loc.T("Profiles.DeleteConfirm", p.Name),
                Loc.T("Profiles.DeleteTitle"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        CredentialService.DeleteTarget(p.CredentialTarget);
        ProfileStore.All.Remove(p);
        ProfileStore.Save();
        Logger.Info($"Profil silindi: {p.Name}");
        Refresh();
    }
}
