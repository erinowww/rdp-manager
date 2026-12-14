using RdpManager.Services;

namespace RdpManager.Tests;

public class AppSettingsTests
{
    [Fact]
    public void Missing_file_gives_defaults()
    {
        var s = AppSettings.Load(Path.Combine(TestEnvironment.NewTempDir(), "settings.json"));
        Assert.True(s.ShowSplash);
        Assert.True(s.FullScreenByDefault);
        Assert.True(s.ConfirmCloseWithOpenSessions);
        Assert.True(s.TileView);
        Assert.True(s.RedirectPrinters);
        Assert.Equal(ThemeMode.System, s.Theme);
        Assert.Equal("", s.UpdateFolder);
    }

    [Fact]
    public void Save_then_Load_round_trips()
    {
        var path = Path.Combine(TestEnvironment.NewTempDir(), "settings.json");
        new AppSettings
        {
            ShowSplash = false,
            Theme = ThemeMode.Dark,
            TileView = false,
            UpdateFolder = @"\\fileserver.example.test\share\RDPManager",
            RedirectPrinters = false,
        }.Save(path);

        var s = AppSettings.Load(path);
        Assert.False(s.ShowSplash);
        Assert.Equal(ThemeMode.Dark, s.Theme);
        Assert.False(s.TileView);
        Assert.False(s.RedirectPrinters);
        Assert.Equal(@"\\fileserver.example.test\share\RDPManager", s.UpdateFolder);
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Theory]
    [InlineData("{ broken")]
    [InlineData("null")]
    [InlineData("""{ "Theme": "NotATheme" }""")]
    [InlineData("""{ "ShowSplash": "yes" }""")]
    public void Invalid_or_corrupt_settings_fall_back_to_defaults(string content)
    {
        var path = Path.Combine(TestEnvironment.NewTempDir(), "settings.json");
        File.WriteAllText(path, content);

        var s = AppSettings.Load(path);
        Assert.True(s.ShowSplash);
        Assert.Equal(ThemeMode.System, s.Theme);
    }

    [Fact]
    public void Unknown_fields_are_ignored()
    {
        var path = Path.Combine(TestEnvironment.NewTempDir(), "settings.json");
        File.WriteAllText(path, """{ "TileView": false, "FutureSetting": 1 }""");
        Assert.False(AppSettings.Load(path).TileView);
    }
}
