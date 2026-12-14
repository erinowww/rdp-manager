using System.Text.Json;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Tests;

public class ConnectionStoreTests : IDisposable
{
    private readonly ConnectionStore _store = new();

    public ConnectionStoreTests() => Cleanup();

    public void Dispose() => Cleanup();

    private static void Cleanup()
    {
        AppPaths.Ensure();
        foreach (var f in Directory.EnumerateFiles(AppPaths.Root, "connections.json*")) File.Delete(f);
    }

    private static RdpConnection Sample(string name = "Test server") => new()
    {
        Name = name,
        Host = "rdp.example.test",
        Port = 3390,
        Username = @"EXAMPLE\user",
        SavePassword = true,
        IsFavorite = true,
        LastConnectedAt = new DateTime(2026, 1, 2, 3, 4, 5),
    };

    [Fact]
    public void Load_returns_empty_list_when_file_does_not_exist()
    {
        Assert.Empty(_store.Load());
    }

    [Fact]
    public void Save_then_Load_round_trips_persisted_fields()
    {
        var original = Sample();
        _store.Save(new[] { original });

        var loaded = Assert.Single(_store.Load());
        Assert.Equal(original.Id, loaded.Id);
        Assert.Equal(original.Name, loaded.Name);
        Assert.Equal(original.Host, loaded.Host);
        Assert.Equal(original.Port, loaded.Port);
        Assert.Equal(original.Username, loaded.Username);
        Assert.Equal(original.SavePassword, loaded.SavePassword);
        Assert.Equal(original.IsFavorite, loaded.IsFavorite);
        Assert.Equal(original.LastConnectedAt, loaded.LastConnectedAt);
    }

    [Fact]
    public void Saved_json_never_contains_passwords_or_runtime_state()
    {
        var c = Sample();
        c.IsConnected = true;
        c.IsShown = true;
        c.SlotNumber = 4;
        c.DisplayUser = "display";
        _store.Save(new[] { c });

        var json = File.ReadAllText(AppPaths.ConnectionsFile);
        using var doc = JsonDocument.Parse(json);
        var names = doc.RootElement[0].EnumerateObject().Select(p => p.Name).ToList();

        Assert.DoesNotContain(names, n => n.Contains("Password", StringComparison.OrdinalIgnoreCase) && n != "SavePassword");
        foreach (var runtimeOnly in new[] { "IsConnected", "IsShown", "SlotNumber", "DisplayUser", "Thumbnail", "Address", "LastConnectedText" })
            Assert.DoesNotContain(runtimeOnly, names);
    }

    [Fact]
    public void Second_save_keeps_previous_version_as_bak()
    {
        _store.Save(new[] { Sample("first") });
        _store.Save(new[] { Sample("second") });

        Assert.True(File.Exists(AppPaths.ConnectionsFile + ".bak"));
        Assert.Contains("first", File.ReadAllText(AppPaths.ConnectionsFile + ".bak"));
        Assert.Equal("second", Assert.Single(_store.Load()).Name);
        Assert.False(File.Exists(AppPaths.ConnectionsFile + ".tmp"));
    }

    [Fact]
    public void Corrupt_file_is_backed_up_and_not_overwritten()
    {
        AppPaths.Ensure();
        File.WriteAllText(AppPaths.ConnectionsFile, "{ this is not json");

        var result = _store.Load();

        Assert.Empty(result);
        Assert.Equal("{ this is not json", File.ReadAllText(AppPaths.ConnectionsFile));
        var backup = Assert.Single(Directory.GetFiles(AppPaths.Root, "connections.json.bozuk-*"));
        Assert.Equal("{ this is not json", File.ReadAllText(backup));
    }

    [Fact]
    public void Json_null_literal_loads_as_empty_list()
    {
        AppPaths.Ensure();
        File.WriteAllText(AppPaths.ConnectionsFile, "null");
        Assert.Empty(_store.Load());
    }

    [Fact]
    public void Missing_properties_fall_back_to_defaults_and_unknown_ones_are_ignored()
    {
        AppPaths.Ensure();
        File.WriteAllText(AppPaths.ConnectionsFile, """[ { "Name": "Old", "Host": "h.example.test", "SomeFutureField": 42 } ]""");

        var c = Assert.Single(_store.Load());
        Assert.Equal(3389, c.Port);
        Assert.True(c.FullScreen);
        Assert.False(c.SavePassword);
        Assert.Null(c.ProfileId);
        Assert.NotEqual(Guid.Empty, c.Id);
    }
}
