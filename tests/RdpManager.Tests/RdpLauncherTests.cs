using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Tests;

public class RdpLauncherTests
{
    private static Dictionary<string, string> Parse(string path) =>
        File.ReadAllLines(path)
            .Where(l => l.Length > 0)
            .Select(l => l.Split(':', 3))
            .ToDictionary(p => p[0], p => p[2]);

    [Fact]
    public void Rdp_file_contains_address_user_and_reconnect_settings_but_no_password()
    {
        var c = new RdpConnection { Host = "srv.example.test", Port = 3390, Username = "alice", SavePassword = true };
        var path = RdpLauncher.WriteRdpFile(c);
        var text = File.ReadAllText(path);
        var s = Parse(path);

        Assert.Equal("srv.example.test:3390", s["full address"]);
        Assert.Equal("alice", s["username"]);
        Assert.Equal("1", s["autoreconnection enabled"]);
        Assert.Equal("0", s["prompt for credentials"]);
        Assert.DoesNotContain("password", text, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(false, "2")]
    [InlineData(true, "0")]
    public void Certificate_check_is_on_unless_explicitly_disabled(bool ignore, string expectedLevel)
    {
        var c = new RdpConnection { Host = "srv.example.test", IgnoreCertificateWarning = ignore };
        Assert.Equal(expectedLevel, Parse(RdpLauncher.WriteRdpFile(c))["authentication level"]);
    }

    [Fact]
    public void Line_breaks_in_stored_values_cannot_inject_extra_rdp_settings()
    {
        var c = new RdpConnection
        {
            Host = "srv.example.test\r\nauthentication level:i:0",
            Username = "bob\nredirectdrives:i:1",
        };
        var lines = File.ReadAllLines(RdpLauncher.WriteRdpFile(c));

        Assert.Single(lines, l => l.StartsWith("authentication level:"));
        Assert.DoesNotContain(lines, l => l.StartsWith("redirectdrives:"));
        Assert.Contains("authentication level:i:2", lines);
    }

    [Fact]
    public void Rdp_file_is_written_inside_the_app_data_folder()
    {
        var c = new RdpConnection { Host = "srv.example.test" };
        var path = RdpLauncher.WriteRdpFile(c);
        Assert.StartsWith(AppPaths.RdpFilesDir, path);
        Assert.Equal($"{c.Id}.rdp", Path.GetFileName(path));
    }
}
