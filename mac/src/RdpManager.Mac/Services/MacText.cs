using System.Reflection;

namespace RdpManager.Services;

// Interface text on the Mac: the shared tables (Loc, Localization/*.json of the Windows app) with the
// Mac's own entries (mac/.../Localization/*.json) on top. A Mac entry wins for the same key, so wording
// such as "Windows Credential Manager" becomes "Keychain" without touching the shared files.
public static class MacText
{
    public static IReadOnlyDictionary<string, string> Overrides { get; private set; } = BuildOverrides(Loc.Current);

    public static event Action? Changed;

    static MacText()
    {
        Loc.LanguageChanged += () =>
        {
            Overrides = BuildOverrides(Loc.Current);
            Changed?.Invoke();
        };
    }

    public static void Use(string language) => Loc.Use(language);

    public static string T(string key) => Overrides.TryGetValue(key, out var s) ? s : Loc.T(key);

    public static string T(string key, params object?[] args)
    {
        var format = T(key);
        try { return string.Format(Loc.Culture, format, args); }
        catch (FormatException) { return format; }
    }

    // Every key with its current text (shared + Mac), for the window resources.
    public static IEnumerable<KeyValuePair<string, string>> All()
    {
        foreach (var (k, v) in Loc.Strings)
            yield return new(k, Overrides.TryGetValue(k, out var o) ? o : v);
        foreach (var (k, v) in Overrides)
            if (!Loc.Strings.ContainsKey(k)) yield return new(k, v);
    }

    internal static Dictionary<string, string> BuildOverrides(string language) =>
        Loc.Merge(LoadTable(Loc.Fallback), language == Loc.Fallback ? null : LoadTable(language));

    internal static Dictionary<string, string>? LoadTable(string language)
    {
        using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream($"RdpManager.Mac.Localization.{language}.json");
        return stream is null ? null : Loc.Parse(new StreamReader(stream).ReadToEnd());
    }
}
