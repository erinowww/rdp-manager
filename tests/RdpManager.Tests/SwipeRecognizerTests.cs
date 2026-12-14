using RdpManager.Services;

namespace RdpManager.Tests;

// Synthetic touchpad frames; width 1000 device units gives a threshold of 120.
public class SwipeRecognizerTests
{
    private static TouchContact[] Fingers(int dx, int dy = 0, bool down = true, int count = 3) =>
        Enumerable.Range(0, count).Select(i => new TouchContact(i, 300 + i * 100 + dx, 400 + dy, down)).ToArray();

    private static int? Swipe(SwipeRecognizer r, params int[] steps)
    {
        int? result = null;
        foreach (var dx in steps) result ??= r.OnFrame(Fingers(dx));
        return result;
    }

    [Fact]
    public void Threshold_scales_with_touchpad_width()
    {
        Assert.Equal(120, new SwipeRecognizer(1000).Threshold);
        Assert.Equal(1, new SwipeRecognizer(0).Threshold);
    }

    [Fact]
    public void Fingers_moving_left_go_to_the_next_session()
    {
        Assert.Equal(1, Swipe(new SwipeRecognizer(1000), 0, -40, -90, -130));
    }

    [Fact]
    public void Fingers_moving_right_go_to_the_previous_session()
    {
        Assert.Equal(-1, Swipe(new SwipeRecognizer(1000), 0, 60, 150));
    }

    [Fact]
    public void Short_movement_does_nothing()
    {
        Assert.Null(Swipe(new SwipeRecognizer(1000), 0, -50, -100));
    }

    [Fact]
    public void Mostly_vertical_movement_does_nothing()
    {
        var r = new SwipeRecognizer(1000);
        r.OnFrame(Fingers(0));
        Assert.Null(r.OnFrame(Fingers(-150, dy: 200)));
    }

    [Fact]
    public void Fires_once_per_gesture_until_all_fingers_lift()
    {
        var r = new SwipeRecognizer(1000);
        Assert.Equal(1, Swipe(r, 0, -150));
        Assert.Null(r.OnFrame(Fingers(-400)));
        Assert.Null(r.OnFrame(Fingers(-400, down: false)));   // lift
        Assert.Equal(1, Swipe(r, 0, -150));                    // next gesture
    }

    [Fact]
    public void Two_or_four_fingers_are_ignored()
    {
        var two = new SwipeRecognizer(1000);
        two.OnFrame(Fingers(0, count: 2));
        Assert.Null(two.OnFrame(Fingers(-300, count: 2)));

        var four = new SwipeRecognizer(1000);
        four.OnFrame(Fingers(0, count: 4));
        four.OnFrame(Fingers(-50, count: 4));
        // dropping from four to three fingers mid-gesture must not turn into a three-finger swipe
        four.OnFrame(Fingers(-60));
        Assert.Null(four.OnFrame(Fingers(-300)));
    }

    [Fact]
    public void Pinch_does_not_count_as_a_swipe()
    {
        var r = new SwipeRecognizer(1000);
        r.OnFrame(Fingers(0));
        var pinch = new[]
        {
            new TouchContact(0, 300 + 300, 400, true),   // moves right
            new TouchContact(1, 400 - 300, 400, true),   // moves left
            new TouchContact(2, 500 - 400, 400, true),   // moves left
        };
        Assert.Null(r.OnFrame(pinch));
    }

    [Fact]
    public void Movement_is_measured_from_when_the_third_finger_lands()
    {
        var r = new SwipeRecognizer(1000);
        r.OnFrame(Fingers(0, count: 2));
        r.OnFrame(Fingers(-200, count: 2));     // two fingers already travelled
        Assert.Null(r.OnFrame(Fingers(-200)));  // third finger lands: start point is here
        Assert.Null(r.OnFrame(Fingers(-250)));
        Assert.Equal(1, r.OnFrame(Fingers(-330)));
    }

    [Fact]
    public void Lifted_contacts_in_a_frame_are_not_counted()
    {
        var r = new SwipeRecognizer(1000);
        r.OnFrame(Fingers(0));
        var frame = Fingers(-150).Append(new TouchContact(9, 0, 0, Down: false)).ToArray();
        Assert.Equal(1, r.OnFrame(frame));
    }
}
