using System.Globalization;
using System.Text.RegularExpressions;
using RdpManager.Services;

namespace RdpManager.Tests;

public class LocalizationTests : IDisposable
{
    public void Dispose() => Loc.Use(Loc.Fallback);

    private static CultureInfo C(string name) => CultureInfo.GetCultureInfo(name);

    [Theory]
    [InlineData("", "tr-TR", "tr")]
    [InlineData("", "en-US", "en")]
    [InlineData("", "de-DE", "en")]
    [InlineData(null, "tr-TR", "tr")]
    [InlineData("tr", "en-US", "tr")]
    [InlineData("en", "tr-TR", "en")]
    [InlineData(" TR ", "en-GB", "tr")]
    [InlineData("xx", "tr-TR", "tr")] // unknown saved code: follow Windows
    [InlineData("xx", "fr-FR", "en")]
    public void ResolveLanguage_follows_setting_then_windows(string? setting, string ui, string expected)
    {
        Assert.Equal(expected, Loc.ResolveLanguage(setting, C(ui)));
    }

    [Fact]
    public void Every_supported_language_has_an_embedded_table()
    {
        foreach (var code in Loc.Supported)
            Assert.NotNull(Loc.LoadTable(code));
        Assert.Null(Loc.LoadTable("xx"));
    }

    [Fact]
    public void English_and_Turkish_tables_have_the_same_keys_and_no_empty_values()
    {
        var en = Loc.LoadTable("en")!;
        var tr = Loc.LoadTable("tr")!;
        Assert.Empty(en.Keys.Except(tr.Keys));
        Assert.Empty(tr.Keys.Except(en.Keys));
        Assert.DoesNotContain(en, kv => string.IsNullOrWhiteSpace(kv.Value));
        Assert.DoesNotContain(tr, kv => string.IsNullOrWhiteSpace(kv.Value));
    }

    [Fact]
    public void Translations_use_the_same_format_placeholders()
    {
        var placeholder = new Regex(@"\{(\d+)(:[^}]*)?\}");
        var en = Loc.LoadTable("en")!;
        var tr = Loc.LoadTable("tr")!;
        foreach (var (key, text) in en)
        {
            var a = placeholder.Matches(text).Select(m => m.Groups[1].Value).Distinct().Order();
            var b = placeholder.Matches(tr[key]).Select(m => m.Groups[1].Value).Distinct().Order();
            Assert.True(a.SequenceEqual(b), $"{key}: placeholders differ");
        }
    }

    [Fact]
    public void Missing_or_empty_translation_falls_back_to_English_then_to_the_key()
    {
        var baseTable = new Dictionary<string, string> { ["A"] = "Apple", ["B"] = "Banana" };
        var overlay = new Dictionary<string, string> { ["A"] = "Elma", ["B"] = "" };

        var merged = Loc.Merge(baseTable, overlay);

        Assert.Equal("Elma", merged["A"]);
        Assert.Equal("Banana", merged["B"]);
        Assert.False(merged.ContainsKey("C"));
        Assert.Equal("No.Such.Key", Loc.T("No.Such.Key"));
    }

    [Fact]
    public void Broken_language_file_is_ignored()
    {
        Assert.Null(Loc.Parse("{ \"A\": "));
        Assert.Equal("Apple", Loc.Merge(new Dictionary<string, string> { ["A"] = "Apple" }, Loc.Parse("not json"))["A"]);
    }

    [Fact]
    public void Use_switches_language_and_raises_event()
    {
        var raised = 0;
        void Handler() => raised++;
        Loc.LanguageChanged += Handler;
        try
        {
            Loc.Use("tr");
            Assert.Equal("tr", Loc.Current);
            Assert.Equal("Kaydet", Loc.T("Common.Save"));
            Loc.Use("en");
            Assert.Equal("Save", Loc.T("Common.Save"));
            Loc.Use("xx");
            Assert.Equal("en", Loc.Current);
            Assert.Equal(3, raised);
        }
        finally
        {
            Loc.LanguageChanged -= Handler;
        }
    }

    [Fact]
    public void Formatting_fills_arguments_and_survives_bad_arguments()
    {
        Loc.Use("en");
        Assert.Equal("Disconnected (code 3).", Loc.T("Session.Disconnected", 3));
        Assert.Equal("Disconnected (code {0}).", Loc.T("Session.Disconnected")); // no args: raw text
        Assert.Equal("{0}: connection closed.", Loc.T("Main.SessionClosed", Array.Empty<object>())); // too few args
    }

    [Fact]
    public void Language_preference_is_saved_in_settings()
    {
        var path = Path.Combine(TestEnvironment.NewTempDir(), "settings.json");
        Assert.Equal("", AppSettings.Load(path).Language); // default: follow Windows
        new AppSettings { Language = "en" }.Save(path);
        Assert.Equal("en", AppSettings.Load(path).Language);
    }

    // Source scans: every key used in XAML ({DynamicResource L.Key}) and code (Loc.T("Key")) must exist.
    private static string SourceRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "RdpManager.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "RdpManager");
    }

    [Fact]
    public void Every_key_used_in_the_app_exists_in_the_English_table()
    {
        var en = Loc.LoadTable("en")!;
        var used = new HashSet<string>();
        foreach (var file in Directory.EnumerateFiles(SourceRoot(), "*.*", SearchOption.AllDirectories)
                     .Where(f => (f.EndsWith(".xaml") || f.EndsWith(".cs"))
                                 && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")))
        {
            var text = File.ReadAllText(file);
            foreach (Match m in Regex.Matches(text, @"DynamicResource L\.([\w.]+)\}")) used.Add(m.Groups[1].Value);
            foreach (Match m in Regex.Matches(text, @"""L\.([\w.]+)""")) used.Add(m.Groups[1].Value);
            foreach (Match m in Regex.Matches(text, @"Loc\.T\(""([\w.]+)""")) used.Add(m.Groups[1].Value);
        }
        Assert.NotEmpty(used);
        Assert.DoesNotContain(used, k => !en.ContainsKey(k));
    }

    [Fact]
    public void Xaml_has_no_hard_coded_Turkish_text_left()
    {
        var turkish = new Regex(@"(Text|Content|ToolTip|Header|Title|Tag|Value)=""[^""{]*[çğıöşüÇĞİÖŞÜ][^""]*""");
        var offenders = Directory.EnumerateFiles(SourceRoot(), "*.xaml", SearchOption.AllDirectories)
            .Where(f => turkish.IsMatch(File.ReadAllText(f)))
            .Select(Path.GetFileName)
            .ToList();
        Assert.Empty(offenders);
    }
}
