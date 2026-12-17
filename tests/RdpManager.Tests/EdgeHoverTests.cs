using RdpManager.Services;

namespace RdpManager.Tests;

// Synthetic cursor positions on a 1000 x 800 full-screen area starting at (0, 0).
public class EdgeHoverTests
{
    private const int W = 1000, H = 800;

    private static bool Step(EdgeHover e, int x, int y, long t, bool canLeft = true, bool canRight = true,
        bool button = false, bool overArrow = false) =>
        e.Update(0, 0, W, H, x, y, t, canLeft, canRight, button, overArrow);

    [Fact]
    public void Arrow_appears_after_resting_on_the_left_edge()
    {
        var e = new EdgeHover();
        Assert.False(Step(e, 1, 400, 0));
        Assert.False(Step(e, 1, 400, 100));
        Assert.True(Step(e, 1, 400, 230));
        Assert.Equal(EdgeSide.Left, e.Shown);
        Assert.Equal(400, e.AnchorY);
    }

    [Fact]
    public void Right_edge_shows_the_right_arrow()
    {
        var e = new EdgeHover();
        Step(e, W - 1, 300, 0);
        Step(e, W - 2, 300, 250);
        Assert.Equal(EdgeSide.Right, e.Shown);
    }

    [Fact]
    public void Passing_over_the_edge_quickly_does_nothing()
    {
        var e = new EdgeHover();
        Step(e, 1, 400, 0);
        Step(e, 40, 400, 100);
        Step(e, 1, 400, 200);
        Assert.Equal(EdgeSide.None, e.Shown);
    }

    [Fact]
    public void Held_mouse_button_does_not_show_the_arrow()
    {
        var e = new EdgeHover();
        Step(e, W - 1, 400, 0, button: true);
        Step(e, W - 1, 400, 500, button: true);
        Assert.Equal(EdgeSide.None, e.Shown);
    }

    [Fact]
    public void Top_and_bottom_bands_are_ignored()
    {
        var e = new EdgeHover();
        Step(e, 1, 20, 0);
        Step(e, 1, 20, 500);
        Step(e, 1, H - 20, 600);
        Step(e, 1, H - 20, 1100);
        Assert.Equal(EdgeSide.None, e.Shown);
    }

    [Fact]
    public void No_arrow_where_there_is_no_session_to_go_to()
    {
        var e = new EdgeHover();
        Step(e, 1, 400, 0, canLeft: false);
        Step(e, 1, 400, 500, canLeft: false);
        Assert.Equal(EdgeSide.None, e.Shown);
    }

    [Fact]
    public void Arrow_stays_while_the_cursor_is_over_it_and_hides_after_leaving()
    {
        var e = new EdgeHover();
        Step(e, 1, 400, 0);
        Step(e, 1, 400, 250);
        Assert.Equal(EdgeSide.Left, e.Shown);
        Step(e, 60, 400, 300, overArrow: true);
        Step(e, 60, 400, 2000, overArrow: true);
        Assert.Equal(EdgeSide.Left, e.Shown);
        Step(e, 500, 400, 2100);
        Assert.Equal(EdgeSide.Left, e.Shown); // short grace period
        Assert.True(Step(e, 500, 400, 2600));
        Assert.Equal(EdgeSide.None, e.Shown);
    }

    [Fact]
    public void Arrow_hides_when_its_side_has_no_more_sessions()
    {
        var e = new EdgeHover();
        Step(e, W - 1, 400, 0);
        Step(e, W - 1, 400, 250);
        Assert.Equal(EdgeSide.Right, e.Shown);
        Assert.True(Step(e, W - 1, 400, 300, canRight: false, overArrow: true));
        Assert.Equal(EdgeSide.None, e.Shown);
    }

    [Fact]
    public void Cursor_on_another_monitor_is_ignored()
    {
        var e = new EdgeHover();
        Step(e, -1, 400, 0);
        Step(e, -1, 400, 500);
        Step(e, W, 400, 600);
        Step(e, W, 400, 1100);
        Assert.Equal(EdgeSide.None, e.Shown);
    }

    [Fact]
    public void Dismiss_hides_at_once()
    {
        var e = new EdgeHover();
        Step(e, 1, 400, 0);
        Step(e, 1, 400, 250);
        e.Dismiss();
        Assert.Equal(EdgeSide.None, e.Shown);
    }

    [Fact]
    public void ShowNow_shows_without_waiting_and_then_follows_the_cursor()
    {
        var e = new EdgeHover();
        e.ShowNow(EdgeSide.Right, 420);
        Assert.Equal(EdgeSide.Right, e.Shown);
        Assert.Equal(420, e.AnchorY);
        Step(e, 500, 400, 0);
        Assert.True(Step(e, 500, 400, 500));
        Assert.Equal(EdgeSide.None, e.Shown);
    }

    [Fact]
    public void Next_to_another_monitor_a_wider_zone_first_shows_the_hint_then_the_arrow()
    {
        var e = new EdgeHover { WideRight = true };
        Step(e, W - 20, 400, 0); // 20 px from the edge: outside the 3 px strip, inside the 28 px zone
        Assert.Equal(EdgeSide.Right, e.Hint);
        Assert.Equal(400, e.HintY);
        Assert.Equal(EdgeSide.None, e.Shown);
        Step(e, W - 18, 420, 200);
        Assert.Equal(420, e.HintY); // the hint follows the cursor
        Assert.Equal(EdgeSide.None, e.Shown);
        Assert.True(Step(e, W - 18, 420, 330));
        Assert.Equal(EdgeSide.Right, e.Shown);
        Assert.Equal(EdgeSide.None, e.Hint);
    }

    [Fact]
    public void Without_a_neighbour_monitor_the_zone_stays_narrow()
    {
        var e = new EdgeHover { WideLeft = false };
        Step(e, 20, 400, 0);
        Step(e, 20, 400, 500);
        Assert.Equal(EdgeSide.None, e.Shown);
        Assert.Equal(EdgeSide.None, e.Hint);
    }

    [Fact]
    public void Crossing_to_the_other_monitor_drops_the_hint()
    {
        var e = new EdgeHover { WideLeft = true };
        Step(e, 10, 400, 0);
        Assert.Equal(EdgeSide.Left, e.Hint);
        Step(e, -5, 400, 60); // now on the monitor to the left
        Assert.Equal(EdgeSide.None, e.Hint);
        Step(e, 10, 400, 120);
        Step(e, 10, 400, 400); // dwell restarts after coming back
        Assert.Equal(EdgeSide.None, e.Shown);
        Step(e, 10, 400, 450);
        Assert.Equal(EdgeSide.Left, e.Shown);
    }

    [Fact]
    public void No_hint_while_a_button_is_held_or_where_there_is_no_session()
    {
        var e = new EdgeHover { WideLeft = true, WideRight = true };
        Step(e, 10, 400, 0, button: true);
        Assert.Equal(EdgeSide.None, e.Hint);
        Step(e, W - 10, 400, 50, canRight: false);
        Assert.Equal(EdgeSide.None, e.Hint);
    }
}
