using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using RdpManager.Services;

namespace RdpManager;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        Logger.Info($"Uygulama başlatıldı (macOS, sürüm {Version}).");
        Logger.CleanupOldLogs();
        ClipboardFiles.CleanOld();
        Logger.Info($"RDP motoru: {(RdpBridge.IsAvailable ? "FreeRDP " + RdpBridge.Version() : "bulunamadı")}");
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            Logger.Error("Beklenmeyen hata", e.Exception);
            e.Handled = true;
        };

        MacText.Changed += CopyStringsToResources;
        MacText.Use(Loc.ResolveLanguage(AppSettings.Current.Language, SystemCulture()));
        CopyStringsToResources();
        ApplyTheme();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new Views.MainWindow();
            desktop.Exit += (_, _) => Logger.Info("Uygulama kapatıldı.");
        }
        base.OnFrameworkInitializationCompleted();
    }

    public static string Version => typeof(App).Assembly.GetName().Version?.ToString(3) ?? "?";

    // macOS keeps the language in its own settings; apps started from Finder often have no LANG.
    public static CultureInfo SystemCulture()
    {
        try
        {
            if (MacNative.PreferredLanguage() is { Length: > 0 } tag)
                return CultureInfo.GetCultureInfo(tag);
        }
        catch (CultureNotFoundException)
        {
        }
        return CultureInfo.CurrentUICulture;
    }

    public static void ApplyTheme()
    {
        if (Current is null) return;
        Current.RequestedThemeVariant = AppSettings.Current.Theme switch
        {
            ThemeMode.Light => ThemeVariant.Light,
            ThemeMode.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
    }

    // XAML reads text through {DynamicResource L.<key>}, so replacing the entries updates open windows too.
    private void CopyStringsToResources()
    {
        foreach (var (key, text) in MacText.All())
            Resources["L." + key] = text;
    }
}
