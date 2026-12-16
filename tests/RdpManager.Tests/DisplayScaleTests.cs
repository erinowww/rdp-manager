using RdpManager.Services;

namespace RdpManager.Tests;

public class DisplayScaleTests
{
    [Theory]
    [InlineData(1.0, 0, 100)]
    [InlineData(1.5, 0, 150)]
    [InlineData(1.25, 0, 125)]
    [InlineData(2.0, 0, 200)]
    [InlineData(1.5, 100, 100)]
    [InlineData(1.0, 175, 175)]
    [InlineData(1.0, 130, 100)] // not a menu choice: automatic
    [InlineData(0.9, 0, 100)]
    public void Effective_uses_this_screen_unless_a_choice_is_set(double system, int setting, int expected) =>
        Assert.Equal(expected, DisplayScale.Effective(system, setting));

    [Theory]
    [InlineData(100, 100u)]
    [InlineData(125, 140u)]
    [InlineData(150, 140u)]
    [InlineData(175, 180u)]
    [InlineData(300, 180u)]
    public void Device_scale_is_one_of_the_three_rdp_values(int percent, uint expected) =>
        Assert.Equal(expected, DisplayScale.DeviceScale(percent));

    [Fact]
    public void Millimetres_follow_the_screen_scale()
    {
        Assert.Equal(508u, DisplayScale.Millimetres(1920, 1.0));
        Assert.Equal(339u, DisplayScale.Millimetres(1920, 1.5));
    }
}
