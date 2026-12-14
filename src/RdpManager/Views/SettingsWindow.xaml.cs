using System.Windows;
using RdpManager.Services;

namespace RdpManager.Views;

public partial class SettingsWindow : Window
{
    private readonly ThemeMode _originalTheme;

    public SettingsWindow()
    {
        InitializeComponent();
        WindowTheme.Apply(this);
        var s = AppSettings.Current;
        _originalTheme = s.Theme;
        ThemeBox.SelectedIndex = (int)s.Theme;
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

    protected override void OnClosed(EventArgs e)
    {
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
            MessageBox.Show(this, $"Ayarlar kaydedilemedi:\n{ex.Message}", "Ayarlar",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
