using System.Windows;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Views;

// Şifresi kayıtlı olmayan bağlantılar için tek seferlik şifre sorar; şifre hiçbir yere kaydedilmez.
public partial class PasswordPrompt : Window
{
    public string Password => PasswordBox.Password;

    public PasswordPrompt(RdpConnection c)
    {
        InitializeComponent();
        WindowTheme.Apply(this);
        HeaderText.Text = Loc.T("Password.Header", c.Name);
        var user = ProfileStore.UsernameFor(c);
        UserText.Text = string.IsNullOrWhiteSpace(user) ? c.Address : $"{user} · {c.Address}";
        Loaded += (_, _) => PasswordBox.Focus();
    }

    private void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
