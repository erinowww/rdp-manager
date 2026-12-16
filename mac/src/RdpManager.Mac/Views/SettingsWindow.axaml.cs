using Avalonia.Controls;
using Avalonia.Interactivity;
using RdpManager.Services;

namespace RdpManager.Views;

// Settings that apply on the Mac. The Windows-only ones (in-app sessions, touchpad swipe, update folder,
// splash) are kept in settings.json untouched, so a file copied between the two apps keeps them.
public partial class SettingsWindow : Window
{
    private sealed record Choice<T>(T Value, string Text)
    {
        public override string ToString() => Text;
    }

    private readonly List<Choice<string>> _languages;
    private readonly List<Choice<ThemeMode>> _themes;
    private readonly List<Choice<int>> _scales;

    public SettingsWindow()
    {
        InitializeComponent();
        var s = AppSettings.Current;

        _languages = new() { new("", MacText.T("Settings.LanguageSystem")) };
        _languages.AddRange(Loc.Supported.Select(code => new Choice<string>(code, Loc.NativeNames[code])));
        LanguageBox.ItemsSource = _languages;
        LanguageBox.SelectedItem = _languages.FirstOrDefault(l => l.Value == s.Language) ?? _languages[0];

        _themes = new()
        {
            new(ThemeMode.System, MacText.T("Settings.ThemeSystem")),
            new(ThemeMode.Light, MacText.T("Settings.ThemeLight")),
            new(ThemeMode.Dark, MacText.T("Settings.ThemeDark")),
        };
        ThemeBox.ItemsSource = _themes;
        ThemeBox.SelectedItem = _themes.First(t => t.Value == s.Theme);

        _scales = RemoteScale.Choices.Select(v => new Choice<int>(v, RemoteScale.Label(v))).ToList();
        ScaleBox.ItemsSource = _scales;
        ScaleBox.SelectedItem = _scales.First(c => c.Value == RemoteScale.Setting);

        FullScreenCheck.IsChecked = s.FullScreenByDefault;
        PrintersCheck.IsChecked = s.RedirectPrinters;
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close(false);

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        var s = AppSettings.Current;
        s.Language = (LanguageBox.SelectedItem as Choice<string>)?.Value ?? "";
        s.Theme = (ThemeBox.SelectedItem as Choice<ThemeMode>)?.Value ?? ThemeMode.System;
        s.FullScreenByDefault = FullScreenCheck.IsChecked == true;
        s.RedirectPrinters = PrintersCheck.IsChecked == true;
        try
        {
            s.Save();
        }
        catch (Exception ex)
        {
            Logger.Error("Ayarlar kaydedilemedi", ex);
            ErrorText.Text = MacText.T("Settings.SaveFailed", ex.Message);
            ErrorText.IsVisible = true;
            return;
        }

        var scale = (ScaleBox.SelectedItem as Choice<int>)?.Value ?? 0;
        if (scale != RemoteScale.Setting) RemoteScale.Setting = scale;

        App.ApplyTheme();
        var language = Loc.ResolveLanguage(s.Language, App.SystemCulture());
        if (language != Loc.Current) MacText.Use(language);
        Close(true);
    }
}
