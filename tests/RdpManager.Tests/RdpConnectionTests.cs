using RdpManager.Services;
using System.ComponentModel;
using RdpManager.Models;

namespace RdpManager.Tests;

public class RdpConnectionTests
{
    [Theory]
    [InlineData(3389, "srv.example.test")]
    [InlineData(3390, "srv.example.test:3390")]
    public void Address_hides_default_port(int port, string expected)
    {
        var c = new RdpConnection { Host = "srv.example.test", Port = port };
        Assert.Equal(expected, c.Address);
    }

    [Fact]
    public void New_connection_has_safe_defaults()
    {
        var c = new RdpConnection();
        Assert.Equal(3389, c.Port);
        Assert.False(c.SavePassword);
        Assert.False(c.IgnoreCertificateWarning);
        Assert.False(c.IsConnected);
        Assert.NotEqual(Guid.Empty, c.Id);
    }

    [Theory]
    [InlineData("tr", "Henüz bağlanılmadı", "Son bağlantı: 04.03.2026 05:06", "Bağlı")]
    [InlineData("en", "Never connected", "Last connected: 2026-03-04 05:06", "Connected")]
    public void LastConnectedText_reflects_session_state(string language, string never, string last, string connected)
    {
        Loc.Use(language);
        try
        {
            var c = new RdpConnection();
            Assert.Equal(never, c.LastConnectedText);

            c.LastConnectedAt = new DateTime(2026, 3, 4, 5, 6, 0);
            Assert.Equal(last, c.LastConnectedText);

            c.IsConnected = true;
            Assert.Equal(connected, c.LastConnectedText);
        }
        finally
        {
            Loc.Use(Loc.Fallback);
        }
    }

    [Fact]
    public void Session_state_changes_raise_property_changed_once()
    {
        var c = new RdpConnection();
        var raised = new List<string?>();
        ((INotifyPropertyChanged)c).PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        c.IsConnected = true;
        c.IsConnected = true; // no change, no event
        c.IsShown = true;
        c.SlotNumber = 2;

        Assert.Equal(new[] { "IsConnected", "LastConnectedText", "IsShown", "SlotNumber" }, raised);
    }
}
