using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace RdpManager.Services;

// Interface text. Every string lives in Localization/<language>.json (embedded in the exe).
// English is the base table: a key missing from another language falls back to English, then to the key itself.
// Adding a language: copy en.json to <code>.json, translate it and add the code to Supported.
// XAML uses {DynamicResource L.<key>}; App.ApplyLanguage copies the table into the application resources.
public static class Loc
{
    public const string Fallback = "en";
    public static readonly IReadOnlyList<string> Supported = new[] { "en", "tr" };

    // Shown in the language picker in each language's own name.
    public static readonly IReadOnlyDictionary<string, string> NativeNames =
        new Dictionary<string, string> { ["en"] = "English", ["tr"] = "Türkçe" };

    public static string Current { get; private set; } = Fallback;
    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo(Fallback);
    public static IReadOnlyDictionary<string, string> Strings { get; private set; } = Build(Fallback);

    public static event Action? LanguageChanged;

    // setting: "" or null = follow Windows; otherwise a language code. Unsupported codes fall back to
    // the Windows language rule: Turkish Windows gets Turkish, everything else English.
    public static string ResolveLanguage(string? setting, CultureInfo uiCulture)
    {
        if (!string.IsNullOrWhiteSpace(setting))
        {
            var code = setting.Trim().ToLowerInvariant();
            if (Supported.Contains(code)) return code;
        }
        return uiCulture.TwoLetterISOLanguageName == "tr" ? "tr" : Fallback;
    }

    public static void Use(string language)
    {
        var code = Supported.Contains(language) ? language : Fallback;
        Strings = Build(code);
        Current = code;
        Culture = CultureInfo.GetCultureInfo(code);
        LanguageChanged?.Invoke();
    }

    public static string T(string key) => Strings.TryGetValue(key, out var s) ? s : key;

    public static string T(string key, params object?[] args)
    {
        var format = T(key);
        try { return string.Format(Culture, format, args); }
        catch (FormatException) { return format; }
    }

    internal static Dictionary<string, string> Build(string language) =>
        Merge(LoadTable(Fallback), language == Fallback ? null : LoadTable(language));

    // Base table plus the non-empty entries of the overlay.
    internal static Dictionary<string, string> Merge(IReadOnlyDictionary<string, string>? baseTable,
                                                     IReadOnlyDictionary<string, string>? overlay)
    {
        var table = new Dictionary<string, string>(StringComparer.Ordinal);
        if (baseTable is not null)
            foreach (var (k, v) in baseTable) table[k] = v;
        if (overlay is not null)
            foreach (var (k, v) in overlay)
                if (!string.IsNullOrEmpty(v)) table[k] = v;
        return table;
    }

    internal static Dictionary<string, string>? LoadTable(string language)
    {
        using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream($"RdpManager.Localization.{language}.json");
        if (stream is null) return null;
        return Parse(new StreamReader(stream).ReadToEnd());
    }

    internal static Dictionary<string, string>? Parse(string json)
    {
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(json); }
        catch (JsonException ex)
        {
            Logger.Error("Dil dosyası okunamadı", ex);
            return null;
        }
    }
}
