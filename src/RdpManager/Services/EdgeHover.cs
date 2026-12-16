namespace RdpManager.Services;

public enum EdgeSide { None, Left, Right }

// Decides when the full-screen edge arrow should be shown. Pure logic (no WPF), so it can be unit tested;
// MainWindow feeds it the cursor position a few times per second.
//
// - The arrow appears only after the cursor has rested against the left or right edge for DwellMs,
//   with no mouse button held, so throwing the mouse at the remote's scroll bar does not trigger it.
// - The top and bottom bands are left alone (full-screen bar at the top, remote Start button and taskbar at the bottom).
// - Once shown it stays while the cursor is at that edge or over the arrow, and hides HideDelayMs after it leaves.
// - A side with no session to go to never shows an arrow (no wrap-around).
// All coordinates are in the same unit (screen pixels).
public sealed class EdgeHover
{
    public int EdgeWidth { get; set; } = 3;
    public int DwellMs { get; init; } = 220;
    public int HideDelayMs { get; init; } = 450;
    public double BandFraction { get; init; } = 0.12; // top and bottom 12 % ignored

    public EdgeSide Shown { get; private set; }

    // Vertical centre of the arrow, fixed while it is shown (taken from the cursor when it appeared).
    public int AnchorY { get; private set; }

    private EdgeSide _pending;
    private long _pendingSince;
    private long _leftAt = -1;

    public void Reset()
    {
        Shown = _pending = EdgeSide.None;
        _leftAt = -1;
    }

    // Returns true when Shown changed.
    public bool Update(int left, int top, int right, int bottom, int x, int y, long nowMs,
        bool canLeft, bool canRight, bool buttonDown, bool overArrow)
    {
        var before = Shown;
        var height = bottom - top;
        var inside = x >= left && x < right && y >= top && y < bottom;
        var band = (int)(height * BandFraction);
        var inBand = y >= top + band && y < bottom - band;

        var atEdge = EdgeSide.None;
        if (inside && inBand)
        {
            if (x < left + EdgeWidth && canLeft) atEdge = EdgeSide.Left;
            else if (x >= right - EdgeWidth && canRight) atEdge = EdgeSide.Right;
        }

        if (Shown != EdgeSide.None)
        {
            var stillAllowed = Shown == EdgeSide.Left ? canLeft : canRight;
            if (!stillAllowed)
            {
                Shown = EdgeSide.None;
            }
            else if (overArrow || atEdge == Shown)
            {
                _leftAt = -1;
            }
            else
            {
                if (_leftAt < 0) _leftAt = nowMs;
                if (nowMs - _leftAt >= HideDelayMs) Shown = EdgeSide.None;
            }
            if (Shown == EdgeSide.None)
            {
                _pending = EdgeSide.None;
                _leftAt = -1;
            }
            return Shown != before;
        }

        if (atEdge == EdgeSide.None || buttonDown)
        {
            _pending = EdgeSide.None;
            return false;
        }
        if (_pending != atEdge)
        {
            _pending = atEdge;
            _pendingSince = nowMs;
            return false;
        }
        if (nowMs - _pendingSince < DwellMs) return false;

        Shown = atEdge;
        AnchorY = Math.Clamp(y, top + band, bottom - band);
        _pending = EdgeSide.None;
        _leftAt = -1;
        return true;
    }

    // Show at once, without waiting (the cursor is still on the arrow after a switch it started).
    public void ShowNow(EdgeSide side, int anchorY)
    {
        Shown = side;
        AnchorY = anchorY;
        _pending = EdgeSide.None;
        _leftAt = -1;
    }

    // Hide at once (arrow clicked, leaving full screen, setting switched off).
    public void Dismiss()
    {
        Shown = EdgeSide.None;
        _pending = EdgeSide.None;
        _leftAt = -1;
    }
}
