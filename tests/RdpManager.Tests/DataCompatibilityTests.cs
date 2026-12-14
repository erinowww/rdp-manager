using System.Text.Json;
using System.Text.Json.Nodes;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Tests;

// Data written by 1.3.2 (or by a newer build with extra fields) must load, and saving it again must not
// drop anything this build does not know about. All files live in throw-away folders.
public class DataCompatibilityTests : IDisposable
{
    public DataCompatibilityTests() => Cleanup();
    public void Dispose() => Cleanup();

    private static void Cleanup()
    {
        AppPaths.Ensure();
        foreach (var f in Directory.EnumerateFiles(AppPaths.Root, "connections.json*")) File.Delete(f);
    }

    // Shape of connections.json as 1.3.2 wrote it (synthetic values).
    private const string Legacy132Connections = """
    [
      {
        "Id": "3f2504e0-4f89-11d3-9a0c-0305e82c3301",
        "Name": "File server",
        "Host": "fs01.example.test",
        "Port": 3389,
        "Username": "EXAMPLE\\alice",
        "SavePassword": true,
        "FullScreen": true,
        "IgnoreCertificateWarning": false,
        "ProfileId": null,
        "IsFavorite": true,
        "CreatedAt": "2026-01-02T03:04:05",
        "LastConnectedAt": "2026-03-04T05:06:07"
      }
    ]
    """;

    [Fact]
    public void Connections_file_from_1_3_2_loads()
    {
        File.WriteAllText(AppPaths.ConnectionsFile, Legacy132Connections);

        var c = Assert.Single(new ConnectionStore().Load());
        Assert.Equal(Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3301"), c.Id);
        Assert.Equal("fs01.example.test", c.Host);
        Assert.Equal(@"EXAMPLE\alice", c.Username);
        Assert.True(c.IsFavorite);
        Assert.Equal(new DateTime(2026, 3, 4, 5, 6, 7), c.LastConnectedAt);
    }

    [Fact]
    public void Connections_with_missing_fields_get_defaults()
    {
        File.WriteAllText(AppPaths.ConnectionsFile, """[ { "Name": "Minimal", "Host": "min.example.test" } ]""");

        var c = Assert.Single(new ConnectionStore().Load());
        Assert.Equal(3389, c.Port);
        Assert.True(c.FullScreen);
        Assert.False(c.SavePassword);
        Assert.Null(c.ProfileId);
        Assert.NotEqual(Guid.Empty, c.Id);
    }

    [Fact]
    public void Unknown_connection_fields_survive_load_and_save()
    {
        var json = Legacy132Connections.Replace("\"IsFavorite\": true,",
            "\"IsFavorite\": true, \"FolderId\": \"9b1deb4d-3b7d-4bad-9bdd-2b0d7b3dcb6d\", \"Color\": { \"R\": 10, \"G\": 20 }, \"Tags\": [\"a\", \"b\"],");
        File.WriteAllText(AppPaths.ConnectionsFile, json);

        var store = new ConnectionStore();
        store.Save(store.Load());

        var saved = JsonNode.Parse(File.ReadAllText(AppPaths.ConnectionsFile))!.AsArray()[0]!;
        Assert.Equal("9b1deb4d-3b7d-4bad-9bdd-2b0d7b3dcb6d", saved["FolderId"]!.GetValue<string>());
        Assert.Equal(20, saved["Color"]!["G"]!.GetValue<int>());
        Assert.Equal(2, saved["Tags"]!.AsArray().Count);
        Assert.Equal("fs01.example.test", saved["Host"]!.GetValue<string>());
    }

    [Fact]
    public void Unknown_profile_fields_survive_load_and_save()
    {
        var path = Path.Combine(TestEnvironment.NewTempDir(), "profiles.json");
        File.WriteAllText(path, """
        [ { "Id": "6fa459ea-ee8a-3ca4-894e-db77e160355e", "Name": "Ops", "Username": "EXAMPLE\\ops",
            "CredentialTarget": "RdpManager/Profil/6fa459ea-ee8a-3ca4-894e-db77e160355e",
            "Description": "from a newer build" } ]
        """);

        var loaded = ProfileStore.Load(path);
        var p = Assert.Single(loaded);
        Assert.Equal("Ops", p.Name);
        ProfileStore.Save(loaded, path);

        var saved = JsonNode.Parse(File.ReadAllText(path))!.AsArray()[0]!.AsObject();
        Assert.Equal("from a newer build", saved["Description"]!.GetValue<string>());
        // The computed credential target is written once, not duplicated through the extension data.
        Assert.Single(saved, kv => kv.Key == "CredentialTarget");
        Assert.Equal($"RdpManager/Profil/{p.Id}", saved["CredentialTarget"]!.GetValue<string>());
    }

    [Fact]
    public void Corrupt_profiles_file_gives_empty_list()
    {
        var path = Path.Combine(TestEnvironment.NewTempDir(), "profiles.json");
        File.WriteAllText(path, "[ { \"Name\": ");
        Assert.Empty(ProfileStore.Load(path));
    }

    [Fact]
    public void Unknown_settings_fields_survive_load_and_save()
    {
        var path = Path.Combine(TestEnvironment.NewTempDir(), "settings.json");
        File.WriteAllText(path, """
        { "ShowSplash": false, "Theme": 2, "SwipeSensitivity": 3, "Folders": { "Open": ["x"] } }
        """);

        var s = AppSettings.Load(path);
        Assert.False(s.ShowSplash);
        Assert.Equal(ThemeMode.Dark, s.Theme);
        s.TileView = false;
        s.Save(path);

        var saved = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        Assert.Equal(3, saved["SwipeSensitivity"]!.GetValue<int>());
        Assert.Equal("x", saved["Folders"]!["Open"]![0]!.GetValue<string>());
        Assert.False(saved["TileView"]!.GetValue<bool>());
    }

    [Fact]
    public void Settings_file_from_1_3_2_loads_with_new_defaults()
    {
        var path = Path.Combine(TestEnvironment.NewTempDir(), "settings.json");
        File.WriteAllText(path, """
        { "ShowSplash": true, "FullScreenByDefault": false, "ConfirmCloseWithOpenSessions": true,
          "Theme": 1, "TileView": true, "UpdateFolder": "", "RedirectPrinters": false }
        """);

        var s = AppSettings.Load(path);
        Assert.False(s.FullScreenByDefault);
        Assert.Equal(ThemeMode.Light, s.Theme);
        Assert.False(s.RedirectPrinters);
        Assert.Null(s.ExtensionData);
    }
}
