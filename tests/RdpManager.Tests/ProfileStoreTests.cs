using System.Text.Json;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Tests;

public class ProfileStoreTests : IDisposable
{
    private readonly CredentialProfile _profile = new() { Name = "Ops", Username = @"EXAMPLE\ops" };

    public ProfileStoreTests() => ProfileStore.All.Add(_profile);

    public void Dispose() => ProfileStore.All.Remove(_profile);

    [Fact]
    public void Credential_target_is_namespaced_per_profile()
    {
        Assert.Equal($"RdpManager/Profil/{_profile.Id}", _profile.CredentialTarget);
    }

    [Fact]
    public void Find_returns_profile_by_id_and_null_for_unknown_or_missing()
    {
        Assert.Same(_profile, ProfileStore.Find(_profile.Id));
        Assert.Null(ProfileStore.Find(Guid.NewGuid()));
        Assert.Null(ProfileStore.Find(null));
    }

    [Fact]
    public void UsernameFor_prefers_linked_profile()
    {
        var linked = new RdpConnection { Username = "own", ProfileId = _profile.Id };
        var own = new RdpConnection { Username = "own" };
        var dangling = new RdpConnection { Username = "own", ProfileId = Guid.NewGuid() };

        Assert.Equal(@"EXAMPLE\ops", ProfileStore.UsernameFor(linked));
        Assert.Equal("own", ProfileStore.UsernameFor(own));
        Assert.Equal("own", ProfileStore.UsernameFor(dangling)); // deleted profile: fall back
    }

    [Fact]
    public void PasswordFor_does_not_touch_credential_manager_when_nothing_is_saved()
    {
        Assert.Null(ProfileStore.PasswordFor(new RdpConnection { Host = "h.example.test", SavePassword = false }));
    }

    [Fact]
    public void Saved_profiles_file_contains_no_password_field()
    {
        ProfileStore.Save();
        var json = File.ReadAllText(Path.Combine(AppPaths.Root, "profiles.json"));
        using var doc = JsonDocument.Parse(json);
        foreach (var p in doc.RootElement.EnumerateArray())
            Assert.DoesNotContain(p.EnumerateObject(), prop => prop.Name.Contains("Password", StringComparison.OrdinalIgnoreCase));
    }
}
