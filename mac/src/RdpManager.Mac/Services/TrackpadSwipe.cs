using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.Threading;

namespace RdpManager.Services;

// Three-finger horizontal swipe on the Mac trackpad, read from the raw touches of the window's view.
// macOS only sends its own swipe event when "Swipe between pages" is set to three fingers; the raw
// touches arrive whatever that setting is. Only used on macOS.
internal static unsafe class TrackpadSwipe
{
    private const string ObjcPath = "/usr/lib/libobjc.A.dylib";
    [DllImport(ObjcPath)] private static extern IntPtr sel_registerName(string name);
    [DllImport(ObjcPath)] private static extern IntPtr object_getClass(IntPtr obj);
    [DllImport(ObjcPath)] private static extern IntPtr class_replaceMethod(IntPtr cls, IntPtr sel, IntPtr imp, string types);
    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr receiver, IntPtr selector);
    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern IntPtr SendNuintArg(IntPtr receiver, IntPtr selector, nuint value);
    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern IntPtr SendPhase(IntPtr receiver, IntPtr selector, nuint phase, IntPtr view);
    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern nuint SendNuint(IntPtr receiver, IntPtr selector);
    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern IntPtr SendIndex(IntPtr receiver, IntPtr selector, nuint index);
    [DllImport(ObjcPath, EntryPoint = "objc_msgSend")] private static extern Point2 SendPoint(IntPtr receiver, IntPtr selector);

    [StructLayout(LayoutKind.Sequential)]
    private struct Point2 { public double X, Y; }

    private const nuint NSTouchTypeMaskIndirect = 2;  // trackpad touches
    private const nuint NSTouchPhaseTouching = 1 | 2 | 4; // began, moved, stationary
    private const double Threshold = 0.10;              // share of the trackpad width

    // +1: next session (fingers moved left), -1: previous (fingers moved right). Raised on the UI thread.
    public static event Action<int>? Swiped;

    private static bool _installed;
    private static IntPtr _origBegan, _origMoved, _origEnded, _origCancelled;
    private static double? _startX;
    private static bool _fired;

    public static void Install(TopLevel top)
    {
        if (!OperatingSystem.IsMacOS() || _installed) return;
        try
        {
            if (top.TryGetPlatformHandle() is not IMacOSTopLevelPlatformHandle handle || handle.NSView == IntPtr.Zero)
            {
                Logger.Info("Touchpad: pencere görünümü bulunamadı, üç parmak hareketi kapalı.");
                return;
            }
            var view = handle.NSView;
            var cls = object_getClass(view);
            const string types = "v@:@";
            _origBegan = class_replaceMethod(cls, sel_registerName("touchesBeganWithEvent:"), (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, IntPtr, void>)&Began, types);
            _origMoved = class_replaceMethod(cls, sel_registerName("touchesMovedWithEvent:"), (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, IntPtr, void>)&Moved, types);
            _origEnded = class_replaceMethod(cls, sel_registerName("touchesEndedWithEvent:"), (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, IntPtr, void>)&Ended, types);
            _origCancelled = class_replaceMethod(cls, sel_registerName("touchesCancelledWithEvent:"), (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, IntPtr, void>)&Cancelled, types);
            SendNuintArg(view, sel_registerName("setAllowedTouchTypes:"), NSTouchTypeMaskIndirect);
            _installed = true;
            Logger.Info("Touchpad: üç parmak hareketi dinleniyor.");
        }
        catch (Exception ex)
        {
            Logger.Error("Touchpad hareketi kurulamadı", ex);
        }
    }

    private static void CallOriginal(IntPtr imp, IntPtr self, IntPtr cmd, IntPtr ev)
    {
        if (imp != IntPtr.Zero) ((delegate* unmanaged<IntPtr, IntPtr, IntPtr, void>)imp)(self, cmd, ev);
    }

    [UnmanagedCallersOnly] private static void Began(IntPtr self, IntPtr cmd, IntPtr ev) { Track(self, ev); CallOriginal(_origBegan, self, cmd, ev); }
    [UnmanagedCallersOnly] private static void Moved(IntPtr self, IntPtr cmd, IntPtr ev) { Track(self, ev); CallOriginal(_origMoved, self, cmd, ev); }
    [UnmanagedCallersOnly] private static void Ended(IntPtr self, IntPtr cmd, IntPtr ev) { Track(self, ev); CallOriginal(_origEnded, self, cmd, ev); }
    [UnmanagedCallersOnly] private static void Cancelled(IntPtr self, IntPtr cmd, IntPtr ev) { Reset(); CallOriginal(_origCancelled, self, cmd, ev); }

    private static void Reset()
    {
        _startX = null;
        _fired = false;
    }

    private static void Track(IntPtr view, IntPtr ev)
    {
        try
        {
            var touches = SendPhase(ev, sel_registerName("touchesMatchingPhase:inView:"), NSTouchPhaseTouching, view);
            var all = touches == IntPtr.Zero ? IntPtr.Zero : Send(touches, sel_registerName("allObjects"));
            var count = all == IntPtr.Zero ? 0 : (int)SendNuint(all, sel_registerName("count"));
            if (count != 3) { Reset(); return; }

            double x = 0;
            var position = sel_registerName("normalizedPosition");
            var at = sel_registerName("objectAtIndex:");
            for (nuint i = 0; i < 3; i++) x += SendPoint(SendIndex(all, at, i), position).X;
            x /= 3;

            if (_startX is not { } start) { _startX = x; return; }
            if (_fired || Math.Abs(x - start) < Threshold) return;
            _fired = true; // one switch per swipe; lift the fingers for the next one
            var step = x < start ? 1 : -1;
            Dispatcher.UIThread.Post(() => Swiped?.Invoke(step));
        }
        catch (Exception)
        {
            Reset();
        }
    }
}
