using RdpManager.Services;

namespace RdpManager.Tests;

// Only the pure disconnect classification is unit-tested; the ActiveX session itself needs a real
// RDP server and is covered by the manual checklist in docs/TESTING.md.
public class RdpSessionTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]    // local disconnect
    [InlineData(2)]    // remote logoff
    [InlineData(3)]    // server disconnected the session
    [InlineData(263)]
    [InlineData(2308)]
    public void Expected_disconnect_reasons_are_not_reported_as_errors(int reason)
    {
        Assert.True(RdpSession.IsNormalDisconnect(reason));
    }

    [Theory]
    [InlineData(260)]   // DNS lookup failed
    [InlineData(516)]   // socket connect failed
    [InlineData(2055)]  // logon failure
    [InlineData(-1)]
    public void Other_reasons_are_reported(int reason)
    {
        Assert.False(RdpSession.IsNormalDisconnect(reason));
    }
}
