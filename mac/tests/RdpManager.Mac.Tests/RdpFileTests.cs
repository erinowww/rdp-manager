using System.Text;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Mac.Tests;

// The .rdp file handed to Windows App comes from the shared writer.
public class RdpFileTests
{
    [Fact]
    public void Writes_the_rdp_file_into_the_Mac_data_folder()
    {
        var c = new RdpConnection { Host = "rdp.example.test", Port = 3390, Username = @"EXAMPLE\user", FullScreen = false };
        var path = RdpLauncher.WriteRdpFile(c);

        Assert.Equal(Path.Combine(AppPaths.RdpFilesDir, $"{c.Id}.rdp"), path);
        var text = File.ReadAllText(path, Encoding.Unicode);
        Assert.Contains("full address:s:rdp.example.test:3390", text);
        Assert.Contains(@"username:s:EXAMPLE\user", text);
        Assert.Contains("screen mode id:i:1", text);
        Assert.DoesNotContain("password", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Launch_outside_macOS_reports_it_instead_of_starting_anything()
    {
        if (OperatingSystem.IsMacOS()) return;
        Assert.Throws<PlatformNotSupportedException>(() => MacLauncher.Launch(new RdpConnection { Host = "x.example.test" }));
    }
}
