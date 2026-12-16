using System.Globalization;
using System.Windows;
using System.Windows.Threading;
using RdpManager.Services;

namespace RdpManager;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (Environment.GetEnvironmentVariable("RDPMANAGER_FONTEXP") is { Length: > 0 } f)
            Resources["DisplayFont"] = new System.Windows.Media.FontFamily(f); // temporary font test
        DispatcherUnhandledException += OnUnhandledException;
        Logger.Info($"Uygulama başlatıldı (sürüm {typeof(App).Assembly.GetName().Version?.ToString(3)}).");
        Logger.CleanupOldLogs();
        UpdateService.CleanupOldVersion();
        ThemeService.Initialize();
        Loc.LanguageChanged += CopyStringsToResources;
        Loc.Use(Loc.ResolveLanguage(AppSettings.Current.Language, CultureInfo.CurrentUICulture));

        if (!AppSettings.Current.ShowSplash)
        {
            MainWindow = new Views.MainWindow();
            MainWindow.Show();
            return;
        }

        // 1 saniyelik saydam logo açılış ekranı, ardından ana pencere.
        var splash = new Views.SplashWindow();
        splash.Show();

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            var main = new Views.MainWindow();
            MainWindow = main;
            main.Show();
            splash.FadeOutAndClose();
        };
        timer.Start();
    }

    // XAML reads text through {DynamicResource L.<key>}, so replacing the entries updates open windows too.
    private void CopyStringsToResources()
    {
        foreach (var (key, text) in Loc.Strings)
            Resources["L." + key] = text;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Logger.Info("Uygulama kapatıldı.");
        base.OnExit(e);
    }

    private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Logger.Error("Beklenmeyen hata", e.Exception);
        MessageBox.Show(Loc.T("Common.UnexpectedError", e.Exception.Message),
            "RDP Manager", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
