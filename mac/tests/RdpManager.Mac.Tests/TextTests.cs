using System.Text.RegularExpressions;
using RdpManager.Services;

namespace RdpManager.Mac.Tests;

public class TextTests
{
    [Fact]
    public void Mac_tables_have_the_same_keys_in_every_language()
    {
        var en = MacText.LoadTable("en")!;
        var tr = MacText.LoadTable("tr")!;
        Assert.Empty(en.Keys.Except(tr.Keys));
        Assert.Empty(tr.Keys.Except(en.Keys));
    }

    [Fact]
    public void Mac_text_wins_over_shared_text()
    {
        MacText.Use("en");
        Assert.Contains("Keychain", MacText.T("Conn.SavePassword"));
        Assert.Equal(Loc.T("Common.Save"), MacText.T("Common.Save"));
        MacText.Use("tr");
        Assert.Contains("Anahtar Zinciri", MacText.T("Conn.SavePassword"));
        Assert.Equal("Kaydet", MacText.T("Common.Save"));
        MacText.Use("en");
    }

    [Fact]
    public void No_Windows_only_wording_reaches_the_Mac_screens()
    {
        foreach (var lang in Loc.Supported)
        {
            MacText.Use(lang);
            foreach (var key in UsedKeys())
                Assert.DoesNotContain("Windows Credential Manager", MacText.T(key));
        }
        MacText.Use("en");
    }

    // Every L.<key> in the .axaml files and every MacText.T("key") in the code has text.
    [Fact]
    public void Every_key_used_by_the_Mac_app_exists()
    {
        foreach (var lang in Loc.Supported)
        {
            MacText.Use(lang);
            var all = MacText.All().ToDictionary(p => p.Key, p => p.Value);
            var missing = UsedKeys().Where(k => !all.ContainsKey(k)).ToList();
            Assert.True(missing.Count == 0, $"{lang}: missing {string.Join(", ", missing)}");
        }
        MacText.Use("en");
    }

    private static IEnumerable<string> UsedKeys()
    {
        var src = Path.Combine(TestEnvironment.MacRoot, "src", "RdpManager.Mac");
        var keys = new HashSet<string>();
        foreach (var file in Directory.EnumerateFiles(src, "*.axaml", SearchOption.AllDirectories))
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"L\.([A-Za-z]+\.[A-Za-z]+)"))
                keys.Add(m.Groups[1].Value);
        foreach (var file in Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories))
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"MacText\.T\(""([A-Za-z]+\.[A-Za-z]+)"""))
                keys.Add(m.Groups[1].Value);
        Assert.NotEmpty(keys);
        return keys;
    }
}
