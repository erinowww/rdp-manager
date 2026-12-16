using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RdpManager.Services;

namespace RdpManager.Views;

// Small message and yes/no windows (Avalonia has no built-in message box).
public static class Dialogs
{
    public static Task<bool> ConfirmAsync(Window owner, string title, string text) =>
        ShowAsync(owner, title, text, MacText.T("Mac.Yes"), MacText.T("Mac.No"));

    public static async Task InfoAsync(Window owner, string title, string text) =>
        await ShowAsync(owner, title, text, MacText.T("Mac.Ok"), null);

    // Asks for a short text (e.g. a group name). Returns null when cancelled or left empty.
    public static async Task<string?> InputAsync(Window owner, string title, string label, string initial, string primary)
    {
        var window = new Window
        {
            Title = title,
            Width = 380,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        window.Bind(Window.BackgroundProperty, window.GetResourceObservable("WindowBrush"));
        var box = new TextBox { Text = initial, MaxLength = 60 };
        var ok = new Button { Content = primary, IsDefault = true, MinWidth = 90, HorizontalContentAlignment = HorizontalAlignment.Center };
        ok.Classes.Add("accent");
        ok.Click += (_, _) => window.Close(true);
        var cancel = new Button { Content = MacText.T("Common.Cancel"), IsCancel = true, MinWidth = 90, HorizontalContentAlignment = HorizontalAlignment.Center };
        cancel.Click += (_, _) => window.Close(false);
        window.Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 8,
            Children =
            {
                new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold },
                new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap },
                box,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8, Margin = new Thickness(0, 12, 0, 0), Children = { cancel, ok },
                },
            },
        };
        window.Opened += (_, _) => { box.Focus(); box.SelectAll(); };
        if (!await window.ShowDialog<bool>(owner)) return null;
        var text = (box.Text ?? "").Trim();
        return text.Length == 0 ? null : text;
    }

    // Returns true when the primary button was pressed.
    public static Task<bool> ShowAsync(Window owner, string title, string text, string primary, string? secondary)
    {
        var window = new Window
        {
            Title = title,
            Width = 420,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        window.Bind(Window.BackgroundProperty, window.GetResourceObservable("WindowBrush"));

        var ok = new Button { Content = primary, IsDefault = true, MinWidth = 90, HorizontalContentAlignment = HorizontalAlignment.Center };
        ok.Classes.Add("accent");
        ok.Click += (_, _) => window.Close(true);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 20, 0, 0),
        };
        if (secondary is not null)
        {
            var cancel = new Button { Content = secondary, IsCancel = true, MinWidth = 90, HorizontalContentAlignment = HorizontalAlignment.Center };
            cancel.Click += (_, _) => window.Close(false);
            buttons.Children.Add(cancel);
        }
        buttons.Children.Add(ok);

        window.Content = new StackPanel
        {
            Margin = new Thickness(24),
            Children =
            {
                new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 0, 0, 10) },
                new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
                buttons,
            },
        };
        return window.ShowDialog<bool>(owner);
    }
}
