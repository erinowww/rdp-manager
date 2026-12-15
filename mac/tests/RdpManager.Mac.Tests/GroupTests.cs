using System.Text.Json;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Mac.Tests;

public class GroupTests
{
    [Fact]
    public void AddAndRemoveIgnoreCase()
    {
        var c = new RdpConnection { Name = "Sunucu 1", Host = "10.0.0.1" };
        GroupStore.AddTo(c, "Ortak klasör");
        GroupStore.AddTo(c, "ORTAK KLASÖR");
        Assert.Single(c.Groups!);
        Assert.True(c.InGroup("ortak klasör"));
        GroupStore.RemoveFrom(c, "Ortak klasör");
        Assert.Null(c.Groups);
        Assert.False(c.InGroup("Ortak klasör"));
    }

    [Fact]
    public void GroupsWrittenOnlyWhenSet()
    {
        var c = new RdpConnection { Name = "A", Host = "h" };
        Assert.DoesNotContain("Groups", JsonSerializer.Serialize(c));
        GroupStore.AddTo(c, "Test");
        var back = JsonSerializer.Deserialize<RdpConnection>(JsonSerializer.Serialize(c))!;
        Assert.True(back.InGroup("Test"));
    }

    [Fact]
    public void CleanTrimsName() => Assert.Equal("Ortak klasör", GroupStore.Clean("  Ortak\tklasör \n"));
}

public class HiddenGroupTests
{
    [Fact]
    public void HiddenWhenAnyGroupHidden()
    {
        var hidden = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase) { "Ortak" };
        var a = new RdpConnection { Name = "A", Host = "a", Groups = new() { "Diğer", "ortak" } };
        var b = new RdpConnection { Name = "B", Host = "b", Groups = new() { "Diğer" } };
        var c = new RdpConnection { Name = "C", Host = "c" };
        Assert.True(GroupStore.IsHidden(a, hidden));
        Assert.False(GroupStore.IsHidden(b, hidden));
        Assert.False(GroupStore.IsHidden(c, hidden));
    }
}
