namespace RdpManager.Services;

// One finger on the touchpad in a single report frame (device units, as the touchpad reports them).
public readonly record struct TouchContact(int Id, int X, int Y, bool Down);

// Recognises a horizontal three-finger swipe from complete touchpad frames, like switching desktops on a Mac:
// fingers move left -> +1 (next session), fingers move right -> -1 (previous session).
// One swipe fires once; the fingers must all lift before the next one counts. Four or more fingers are ignored
// until every finger is lifted, so Windows' own four-finger gestures do not trigger it.
public sealed class SwipeRecognizer
{
    private readonly Dictionary<int, (int X, int Y)> _start = new();
    private bool _armed;
    private bool _done;

    public SwipeRecognizer(int logicalWidth, int fingers = 3, double fraction = 0.12)
    {
        Fingers = fingers;
        Threshold = Math.Max(1, (int)(Math.Abs(logicalWidth) * fraction));
    }

    public int Fingers { get; }

    // Average horizontal travel (device units) needed before the swipe fires.
    public int Threshold { get; }

    public int? OnFrame(IReadOnlyList<TouchContact> frame)
    {
        var down = frame.Where(c => c.Down).ToList();
        if (down.Count == 0)
        {
            _start.Clear();
            _armed = _done = false;
            return null;
        }
        if (down.Count != Fingers)
        {
            if (down.Count > Fingers) _done = true;
            _armed = false;
            _start.Clear();
            return null;
        }
        if (_done) return null;
        if (!_armed || down.Any(c => !_start.ContainsKey(c.Id)))
        {
            // Measure from the moment the third finger lands.
            _armed = true;
            _start.Clear();
            foreach (var c in down) _start[c.Id] = (c.X, c.Y);
            return null;
        }

        var dxs = down.Select(c => c.X - _start[c.Id].X).ToList();
        var dx = dxs.Average();
        var dy = down.Average(c => c.Y - _start[c.Id].Y);
        if (Math.Abs(dx) < Threshold || Math.Abs(dx) < 2 * Math.Abs(dy)) return null;
        // Every finger has to travel the same way (rules out pinch and rotate).
        if (dxs.Any(d => Math.Sign(d) != Math.Sign(dx) || Math.Abs(d) < Threshold / 3)) return null;

        _done = true;
        return dx < 0 ? 1 : -1;
    }
}
