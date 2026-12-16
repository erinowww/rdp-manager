using Avalonia.Controls;
using Avalonia.Interactivity;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Views;

// Asks for the password (and the user name if none is saved) of a connection with no saved password.
public partial class PasswordPrompt : Window
{
    public string Username => (UserBox.Text ?? "").Trim();
    public string Password => PasswordBox.Text ?? "";

    public PasswordPrompt() : this(new RdpConnection()) { }

    public PasswordPrompt(RdpConnection c)
    {
        InitializeComponent();
        HeaderText.Text = MacText.T("Password.Header", c.Name);
        UserBox.Text = ProfileStore.UsernameFor(c);
        Opened += (_, _) => (UserBox.Text is { Length: > 0 } ? PasswordBox : UserBox).Focus();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close(false);

    private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);
}
