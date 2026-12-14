using System.Security.Cryptography;
using RdpManager.Services;

namespace RdpManager.Tests;

public class UpdateServiceTests
{
    private static readonly Version Current = new(1, 4, 0, 0); // assembly versions have 4 parts

    [Theory]
    [InlineData("1.4.1", true)]
    [InlineData("1.5", true)]
    [InlineData("2.0.0.0", true)]
    [InlineData("1.4.0.1", true)]
    [InlineData("1.4.0", false)]   // "1.4.0" (3 parts) must not look newer than 1.4.0.0
    [InlineData("1.4.0.0", false)]
    [InlineData("1.3.2", false)]   // never offer a downgrade
    public void Only_strictly_newer_versions_are_offered(string published, bool offered)
    {
        var info = UpdateService.Evaluate($$"""{ "Version": "{{published}}" }""", Current, @"C:\share\RDPManager.exe");
        Assert.Equal(offered, info is not null);
    }

    [Fact]
    public void Notes_and_hash_are_read_when_present()
    {
        var info = UpdateService.Evaluate("""{ "Version": "1.5.0", "Notes": "Fixes", "Sha256": " ABC123 " }""", Current, "x.exe");
        Assert.NotNull(info);
        Assert.Equal("Fixes", info!.Notes);
        Assert.Equal("ABC123", info.Sha256);
        Assert.Equal(new Version(1, 5, 0), info.Version);
    }

    [Fact]
    public void Older_release_files_without_notes_or_hash_still_work()
    {
        var info = UpdateService.Evaluate("""{ "Version": "1.5.0", "Published": "2026-01-01 10:00" }""", Current, "x.exe");
        Assert.NotNull(info);
        Assert.Equal("", info!.Notes);
        Assert.Null(info.Sha256);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("""{ "Version": "one.two" }""")]
    public void Invalid_version_files_throw_so_the_caller_can_log_and_ignore_them(string json)
    {
        Assert.ThrowsAny<Exception>(() => UpdateService.Evaluate(json, Current, "x.exe"));
    }

    [Fact]
    public void Sha256_check_accepts_matching_hash_in_any_case_and_rejects_others()
    {
        var file = Path.Combine(TestEnvironment.NewTempDir(), "RDPManager.exe");
        File.WriteAllBytes(file, new byte[] { 1, 2, 3, 4 });
        var hash = Convert.ToHexString(SHA256.HashData(new byte[] { 1, 2, 3, 4 }));

        Assert.True(UpdateService.MatchesSha256(file, hash));
        Assert.True(UpdateService.MatchesSha256(file, hash.ToLowerInvariant()));
        Assert.True(UpdateService.MatchesSha256(file, null)); // older releases without a hash
        Assert.False(UpdateService.MatchesSha256(file, new string('0', 64)));
    }
}
