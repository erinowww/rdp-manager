using RdpManager.Services;

namespace RdpManager.Mac.Tests;

public class KeychainTests
{
    [Fact]
    public void Outside_macOS_nothing_is_read_and_saving_is_refused()
    {
        if (OperatingSystem.IsMacOS()) return;
        Assert.Null(CredentialService.ReadTarget("RdpManager/Test"));
        Assert.Throws<PlatformNotSupportedException>(() => CredentialService.SaveTarget("RdpManager/Test", "u", "p"));
        CredentialService.DeleteTarget("RdpManager/Test"); // no-op, no throw
    }

    // Writes a throw-away item to the login keychain. Only on macOS and only when asked
    // (RDPMANAGER_KEYCHAIN_TEST=1), because a locked keychain would show a password prompt.
    [Fact]
    public void Save_read_update_delete_round_trip_on_macOS()
    {
        if (!OperatingSystem.IsMacOS() || Environment.GetEnvironmentVariable("RDPMANAGER_KEYCHAIN_TEST") != "1") return;

        var target = $"RdpManager/Test/{Guid.NewGuid():N}";
        try
        {
            Assert.Null(CredentialService.ReadTarget(target));
            CredentialService.SaveTarget(target, "user", "first-Şifre-1");
            Assert.Equal("first-Şifre-1", CredentialService.ReadTarget(target));
            CredentialService.SaveTarget(target, "user", "second-2");
            Assert.Equal("second-2", CredentialService.ReadTarget(target));
        }
        finally
        {
            CredentialService.DeleteTarget(target);
        }
        Assert.Null(CredentialService.ReadTarget(target));
    }

    [Fact]
    public void System_language_can_be_read_on_macOS()
    {
        if (!OperatingSystem.IsMacOS()) return;
        Assert.False(string.IsNullOrWhiteSpace(MacNative.PreferredLanguage()));
    }
}
