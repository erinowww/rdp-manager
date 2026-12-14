using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace RdpManager.Services;

public enum ThemeMode { System, Light, Dark }

// Açık/koyu tema: App.xaml'daki fırçaları değiştirir; DynamicResource sayesinde açık pencereler de anında güncellenir.
public static class ThemeService
{
    private static readonly Dictionary<string, (string Light, string Dark)> Palette = new()
    {
        ["AccentBrush"] = ("#005FB8", "#4CC2FF"),
        ["WindowBrush"] = ("#F3F3F3", "#202020"),
        ["LayerBrush"] = ("#F9F9F9", "#272727"),
        ["CardBrush"] = ("#FFFFFF", "#2D2D2D"),
        ["CardHoverBrush"] = ("#FAFAFA", "#323232"),
        ["StrokeBrush"] = ("#E5E5E5", "#3A3A3A"),
        ["StrongStrokeBrush"] = ("#8A8A8A", "#9E9E9E"),
        ["SubtleFillBrush"] = ("#0A000000", "#0FFFFFFF"),
        ["SubtlePressedBrush"] = ("#06000000", "#0AFFFFFF"),
        ["TextBrush"] = ("#1A1A1A", "#FFFFFF"),
        ["MutedBrush"] = ("#616161", "#C8C8C8"),
        ["DisabledBrush"] = ("#A0A0A0", "#787878"),
        ["ErrorBrush"] = ("#C42B1C", "#FF99A4"),
        ["OnAccentBrush"] = ("#FFFFFF", "#000000"),
        ["ControlStrokeBrush"] = ("#D6D6D6", "#3F3F3F"),
        ["ControlHoverBrush"] = ("#F6F6F6", "#353535"),
        ["ControlPressedBrush"] = ("#F0F0F0", "#2A2A2A"),
        ["InputHoverBrush"] = ("#FBFBFB", "#323232"),
        ["InputFocusBrush"] = ("#FFFFFF", "#1F1F1F"),
        ["ControlDisabledBrush"] = ("#F5F5F5", "#2A2A2A"),
        ["CheckBoxBrush"] = ("#F9F9F9", "#2A2A2A"),
        ["FlyoutBrush"] = ("#F9F9F9", "#2C2C2C"),
        ["FlyoutStrokeBrush"] = ("#E0E0E0", "#3F3F3F"),
        ["SelectedStrokeBrush"] = ("#C8C8C8", "#5A5A5A"),
        ["AccentSoftBrush"] = ("#E6F0FA", "#1A3A4F"),
        ["SuccessBrush"] = ("#0F7B0F", "#6CCB5F"),
        ["ErrorSoftBrush"] = ("#FDE7E9", "#442726"),
        ["FavoriteBrush"] = ("#C19400", "#FFC83D"),
    };

    public static bool IsDark { get; private set; }

    public static void Initialize()
    {
        Apply();
        // "Sistem" seçiliyken Windows teması değişirse uygulama da değişsin.
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category == UserPreferenceCategory.General && AppSettings.Current.Theme == ThemeMode.System)
                Application.Current.Dispatcher.BeginInvoke(Apply);
        };
    }

    public static void Apply()
    {
        IsDark = AppSettings.Current.Theme switch
        {
            ThemeMode.Dark => true,
            ThemeMode.Light => false,
            _ => SystemUsesDarkTheme()
        };

        var resources = Application.Current.Resources;
        foreach (var (key, colors) in Palette)
        {
            var color = (Color)ColorConverter.ConvertFromString(IsDark ? colors.Dark : colors.Light);
            // Görünümler bu fırçalara DynamicResource ile bağlı; yenisini koymak her yeri günceller.
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            resources[key] = brush;
        }

        foreach (Window w in Application.Current.Windows)
            Views.WindowTheme.Refresh(w);
    }

    private static bool SystemUsesDarkTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch
        {
            return false;
        }
    }
}
