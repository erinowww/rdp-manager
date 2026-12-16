using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using RdpManager.Services;

namespace RdpManager.Views;

public partial class SettingsWindow : Window
{
    private readonly ThemeMode _originalTheme;
    private readonly string _originalLanguage = Loc.Current;

    // Dil listesi: önce "Sistem" (ayar değeri ""), sonra desteklenen diller kendi adlarıyla.
    private static readonly string[] LanguageCodes = new[] { "" }.Concat(Loc.Supported).ToArray();

    public SettingsWindow()
    {
        InitializeComponent();
        WindowTheme.Apply(this);
        var s = AppSettings.Current;
        _originalTheme = s.Theme;
        ThemeBox.SelectedIndex = (int)s.Theme;
        var systemItem = new ComboBoxItem();
        systemItem.SetResourceReference(ContentControl.ContentProperty, "L.Settings.LanguageSystem");
        LanguageBox.Items.Add(systemItem);
        foreach (var code in Loc.Supported)
            LanguageBox.Items.Add(new ComboBoxItem { Content = Loc.NativeNames.GetValueOrDefault(code, code) });
        LanguageBox.SelectedIndex = Math.Max(0, Array.IndexOf(LanguageCodes, s.Language ?? ""));
        SwipeCheck.IsChecked = s.TouchpadSwipe;
        EdgeArrowsCheck.IsChecked = s.EdgeArrows;
        FullScreenCheck.IsChecked = s.FullScreenByDefault;
        ConfirmCloseCheck.IsChecked = s.ConfirmCloseWithOpenSessions;
        SplashCheck.IsChecked = s.ShowSplash;
        PrintersCheck.IsChecked = s.RedirectPrinters;
        UpdateFolderBox.Text = UpdateService.Folder;
    }

    // Temayı seçer seçmez göster; İptal'de geri alınır.
    private void ThemeBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        AppSettings.Current.Theme = (ThemeMode)ThemeBox.SelectedIndex;
        ThemeService.Apply();
    }

    private string SelectedLanguageSetting => LanguageCodes[Math.Max(0, LanguageBox.SelectedIndex)];

    // Dil de seçilir seçilmez uygulanır; İptal'de geri alınır.
    private void LanguageBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        Loc.Use(Loc.ResolveLanguage(SelectedLanguageSetting, CultureInfo.CurrentUICulture));
    }

    protected override void OnClosed(EventArgs e)
    {
        if (DialogResult != true && Loc.Current != _originalLanguage)
            Loc.Use(_originalLanguage);
        if (DialogResult != true && AppSettings.Current.Theme != _originalTheme)
        {
            AppSettings.Current.Theme = _originalTheme;
            ThemeService.Apply();
        }
        base.OnClosed(e);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var s = AppSettings.Current;
        s.Theme = (ThemeMode)ThemeBox.SelectedIndex;
        s.Language = SelectedLanguageSetting;
        s.TouchpadSwipe = SwipeCheck.IsChecked == true;
        s.EdgeArrows = EdgeArrowsCheck.IsChecked == true;
        s.FullScreenByDefault = FullScreenCheck.IsChecked == true;
        s.ConfirmCloseWithOpenSessions = ConfirmCloseCheck.IsChecked == true;
        s.ShowSplash = SplashCheck.IsChecked == true;
        s.RedirectPrinters = PrintersCheck.IsChecked == true;
        s.UpdateFolder = UpdateFolderBox.Text.Trim();
        try
        {
            s.Save();
            Logger.Info("Ayarlar kaydedildi.");
            DialogResult = true;
        }
        catch (Exception ex)
        {
            Logger.Error("Ayarlar kaydedilemedi", ex);
            MessageBox.Show(this, Loc.T("Settings.SaveFailed", ex.Message), Loc.T("Settings.Title"),
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
