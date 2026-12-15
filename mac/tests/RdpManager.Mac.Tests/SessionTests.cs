using RdpManager.Services;
using Avalonia.Input;

namespace RdpManager.Mac.Tests;

public class SessionTests
{
    [Theory]
    [InlineData(@"EXAMPLE\user", "user", "EXAMPLE")]
    [InlineData("user@example.test", "user@example.test", null)]
    [InlineData("admin", "admin", null)]
    [InlineData("", null, null)]
    public void User_name_is_split_into_user_and_domain(string input, string? user, string? domain)
    {
        Assert.Equal((user, domain), RdpSession.SplitUser(input));
    }

    [Fact]
    public void Common_keys_map_to_RDP_scancodes()
    {
        Assert.Equal(0x1E, Keymap.Scancode(PhysicalKey.A));
        Assert.Equal(0x1C, Keymap.Scancode(PhysicalKey.Enter));
        Assert.Equal(0x148, Keymap.Scancode(PhysicalKey.ArrowUp)); // extended
        Assert.Equal(0x1D, Keymap.Scancode(PhysicalKey.MetaLeft)); // Command acts as Ctrl
        Assert.Null(Keymap.Scancode(PhysicalKey.None));
    }

    [Theory]
    [InlineData(0x00020014u, "Mac.ErrLogon")]
    [InlineData(0x00020005u, "Mac.ErrDns")]
    [InlineData(0x0002000Du, "Mac.ErrUnreachable")]
    [InlineData(0x00010001u, null)]
    public void Connection_errors_get_their_own_text(uint error, string? key)
    {
        Assert.Equal(key, RdpBridge.ErrorKey(error));
    }

    [Theory]
    [InlineData(2.0, 0, 200)]   // Retina, automatic
    [InlineData(1.0, 0, 100)]   // normal monitor, automatic
    [InlineData(2.0, 150, 150)] // chosen by the user
    [InlineData(1.0, 0.5, 100)]
    public void Remote_scale_follows_the_screen_unless_chosen(double screen, double setting, int expected)
    {
        Assert.Equal(expected, RemoteScale.Effective(screen, (int)setting));
    }

    [Fact]
    public void Command_and_letters_are_told_apart()
    {
        Assert.True(Keymap.IsModifier(PhysicalKey.MetaLeft));
        Assert.False(Keymap.IsModifier(PhysicalKey.V));
    }
}
