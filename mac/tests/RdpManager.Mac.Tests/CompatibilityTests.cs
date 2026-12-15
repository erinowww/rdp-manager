using System.Text.Json;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Mac.Tests;

// connections.json must stay interchangeable with the Windows app.
public class CompatibilityTests : IDisposable
{
    public CompatibilityTests() => Cleanup();
    public void Dispose() => Cleanup();

    private static void Cleanup()
    {
        AppPaths.Ensure();
        foreach (var f in Directory.EnumerateFiles(AppPaths.Root, "connections.json*")) File.Delete(f);
    }

    // As the Windows app 1.4.0 writes it (synthetic data), plus a field from a newer version.
    private const string WindowsJson = """
    [
      {
        "Id": "0b0c3a52-6a8e-4c43-9d0e-1f2a3b4c5d6e",
        "Name": "Test server",
        "Host": "rdp.example.test",
        "Port": 3390,
        "Username": "EXAMPLE\\user",
        "SavePassword": true,
        "FullScreen": false,
        "IgnoreCertificateWarning": true,
        "ProfileId": null,
        "IsFavorite": true,
        "CreatedAt": "2026-01-02T03:04:05",
        "LastConnectedAt": "2026-02-03T04:05:06",
        "FolderId": "f-123"
      }
    ]
    """;

    [Fact]
    public void Reads_a_Windows_connections_file()
    {
        File.WriteAllText(AppPaths.ConnectionsFile, WindowsJson);
        var c = Assert.Single(new ConnectionStore().Load());
        Assert.Equal("Test server", c.Name);
        Assert.Equal("rdp.example.test", c.Host);
        Assert.Equal(3390, c.Port);
        Assert.Equal(@"EXAMPLE\user", c.Username);
        Assert.True(c.SavePassword);
        Assert.False(c.FullScreen);
        Assert.True(c.IgnoreCertificateWarning);
        Assert.True(c.IsFavorite);
        Assert.Equal(new DateTime(2026, 2, 3, 4, 5, 6), c.LastConnectedAt);
        Assert.Equal("rdp.example.test:3390", c.Address);
    }

    [Fact]
    public void Saving_keeps_unknown_fields_and_writes_only_known_ones()
    {
        File.WriteAllText(AppPaths.ConnectionsFile, WindowsJson);
        var store = new ConnectionStore();
        var list = store.Load();
        list[0].DisplayUser = "someone";
        store.Save(list);

        using var doc = JsonDocument.Parse(File.ReadAllText(AppPaths.ConnectionsFile));
        var obj = doc.RootElement[0];
        Assert.Equal("f-123", obj.GetProperty("FolderId").GetString());
        var names = obj.EnumerateObject().Select(p => p.Name).ToHashSet();
        // Display-only properties are never saved.
        foreach (var name in new[] { "DisplayUser", "HasUser", "Address", "Initial", "LastConnectedText", "FavoriteGlyph", "FavoriteTip", "PreviewBrush" })
            Assert.DoesNotContain(name, names);
    }

    [Fact]
    public void Saved_property_names_match_the_Windows_model()
    {
        var windows = new[] { "Id", "Name", "Host", "Port", "Username", "SavePassword", "FullScreen",
            "IgnoreCertificateWarning", "ProfileId", "IsFavorite", "CreatedAt", "LastConnectedAt" };
        var json = JsonSerializer.Serialize(new RdpConnection());
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(windows.OrderBy(n => n), doc.RootElement.EnumerateObject().Select(p => p.Name).OrderBy(n => n));
    }

    [Fact]
    public void Theme_values_match_the_Windows_enum()
    {
        Assert.Equal(0, (int)ThemeMode.System);
        Assert.Equal(1, (int)ThemeMode.Light);
        Assert.Equal(2, (int)ThemeMode.Dark);
    }
}
