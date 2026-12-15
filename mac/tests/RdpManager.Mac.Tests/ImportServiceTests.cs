using System.Text.Json;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Mac.Tests;

public class ImportServiceTests
{
    private static string Write(string dir, string name, object value)
    {
        var path = Path.Combine(dir, name);
        File.WriteAllText(path, JsonSerializer.Serialize(value));
        return path;
    }

    [Fact]
    public void Imports_new_connections_and_profiles_and_skips_known_ids()
    {
        var dir = TestEnvironment.NewTempDir();
        var known = new RdpConnection { Name = "Known", Host = "a.example.test" };
        var fresh = new RdpConnection { Name = "Fresh", Host = "b.example.test", SavePassword = true };
        var noHost = new RdpConnection { Name = "Broken", Host = " " };
        var file = Write(dir, "connections.json", new[] { known, fresh, noHost });
        var profile = new CredentialProfile { Name = "Work", Username = @"EXAMPLE\u" };
        Write(dir, "profiles.json", new[] { profile });

        var into = new List<RdpConnection> { new() { Id = known.Id, Name = "Known", Host = "a.example.test" } };
        var profiles = new List<CredentialProfile>();
        var result = ImportService.Import(file, into, profiles);

        Assert.Equal(1, result.Connections);
        Assert.Equal(1, result.Profiles);
        Assert.Equal(2, result.Skipped);
        Assert.Equal(2, into.Count);
        var imported = into.Single(c => c.Id == fresh.Id);
        Assert.False(imported.SavePassword); // passwords stay on Windows
        Assert.Equal(profile.Id, Assert.Single(profiles).Id);
    }

    [Fact]
    public void Works_without_a_profiles_file()
    {
        var dir = TestEnvironment.NewTempDir();
        var file = Write(dir, "connections.json", new[] { new RdpConnection { Host = "c.example.test" } });
        var result = ImportService.Import(file, new List<RdpConnection>(), new List<CredentialProfile>());
        Assert.Equal(1, result.Connections);
        Assert.Equal(0, result.Profiles);
    }

    [Fact]
    public void Bad_json_throws_and_changes_nothing()
    {
        var dir = TestEnvironment.NewTempDir();
        var file = Path.Combine(dir, "connections.json");
        File.WriteAllText(file, "{ not json");
        var into = new List<RdpConnection>();
        Assert.ThrowsAny<JsonException>(() => ImportService.Import(file, into, new List<CredentialProfile>()));
        Assert.Empty(into);
    }
}
