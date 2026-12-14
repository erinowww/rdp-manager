using System.Runtime.InteropServices;

namespace RdpManager.Services;

// Reads a Windows Precision Touchpad through Raw Input (HID usage page 0x0D, usage 0x05) and turns complete
// report frames into SwipeRecognizer frames. Raw Input only reaches the registered window while it is the
// foreground window, so swipes made in other apps are never seen. Nothing here is sent anywhere or stored.
// Windows still runs its own three-finger gesture as well, unless it is set to "Nothing" in
// Settings > Bluetooth & devices > Touchpad > Three-finger gestures.
public sealed class TouchpadInput
{
    public const int WM_INPUT = 0x00FF;

    private const ushort PageDigitizer = 0x0D, UsageTouchpad = 0x05;
    private const ushort UsageTipSwitch = 0x42, UsageContactId = 0x51, UsageContactCount = 0x54;
    private const ushort PageGeneric = 0x01, UsageX = 0x30, UsageY = 0x31;
    private const uint RID_INPUT = 0x10000003, RIDI_PREPARSEDDATA = 0x20000005, RIM_TYPEHID = 2;
    private const int HIDP_STATUS_SUCCESS = 0x00110000;

    private readonly Dictionary<IntPtr, Device?> _devices = new();

    public event Action<int>? Swiped;

    // Returns null when the touchpad page cannot be registered (no Precision Touchpad support).
    public static TouchpadInput? TryRegister(IntPtr hwnd)
    {
        var rid = new RAWINPUTDEVICE { UsagePage = PageDigitizer, Usage = UsageTouchpad, Flags = 0, Target = hwnd };
        if (!RegisterRawInputDevices(new[] { rid }, 1, (uint)Marshal.SizeOf<RAWINPUTDEVICE>()))
        {
            Logger.Warn($"Dokunmatik yüzey kaydı yapılamadı (hata {Marshal.GetLastWin32Error()}).");
            return null;
        }
        return new TouchpadInput();
    }

    public void Handle(IntPtr lParam)
    {
        try
        {
            uint size = 0;
            var headerSize = (uint)Marshal.SizeOf<RAWINPUTHEADER>();
            GetRawInputData(lParam, RID_INPUT, IntPtr.Zero, ref size, headerSize);
            if (size == 0) return;
            var buffer = Marshal.AllocHGlobal((int)size);
            try
            {
                if (GetRawInputData(lParam, RID_INPUT, buffer, ref size, headerSize) != size) return;
                var header = Marshal.PtrToStructure<RAWINPUTHEADER>(buffer);
                if (header.Type != RIM_TYPEHID) return;
                var device = DeviceFor(header.Device);
                if (device is null) return;

                var hid = buffer + (int)headerSize;
                var reportSize = Marshal.ReadInt32(hid);
                var count = Marshal.ReadInt32(hid, 4);
                var report = new byte[reportSize];
                for (var i = 0; i < count; i++)
                {
                    Marshal.Copy(hid + 8 + i * reportSize, report, 0, reportSize);
                    if (device.Read(report) is { } frame && device.Recognizer.OnFrame(frame) is { } direction)
                        Swiped?.Invoke(direction);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Dokunmatik yüzey verisi okunamadı: {ex.Message}");
        }
    }

    private Device? DeviceFor(IntPtr handle)
    {
        if (_devices.TryGetValue(handle, out var known)) return known;
        Device? device = null;
        try { device = Device.Open(handle); }
        catch (Exception ex) { Logger.Warn($"Dokunmatik yüzey tanınamadı: {ex.Message}"); }
        _devices[handle] = device;
        return device;
    }

    // One touchpad: its HID layout (which link collection holds which finger) and its gesture state.
    private sealed class Device
    {
        private readonly byte[] _preparsed;
        private readonly ushort[] _fingerCollections;
        private readonly bool _hasContactId;
        private readonly List<TouchContact> _frame = new();
        private int _remaining;

        private Device(byte[] preparsed, ushort[] fingers, bool hasContactId, int width)
        {
            _preparsed = preparsed;
            _fingerCollections = fingers;
            _hasContactId = hasContactId;
            Recognizer = new SwipeRecognizer(width);
        }

        public SwipeRecognizer Recognizer { get; }

        public static Device? Open(IntPtr handle)
        {
            uint size = 0;
            GetRawInputDeviceInfo(handle, RIDI_PREPARSEDDATA, null, ref size);
            if (size == 0) return null;
            var preparsed = new byte[size];
            if ((int)GetRawInputDeviceInfo(handle, RIDI_PREPARSEDDATA, preparsed, ref size) <= 0) return null;

            if (HidP_GetCaps(preparsed, out var caps) != HIDP_STATUS_SUCCESS) return null;
            var length = caps.NumberInputValueCaps;
            var values = new HIDP_VALUE_CAPS[length];
            if (HidP_GetValueCaps(0, values, ref length, preparsed) != HIDP_STATUS_SUCCESS) return null;

            var fingers = new SortedSet<ushort>();
            var hasContactId = false;
            var width = 0;
            foreach (var v in values.Take(length))
            {
                if (v.UsagePage == PageGeneric && Covers(v, UsageX))
                {
                    fingers.Add(v.LinkCollection);
                    width = Math.Max(width, v.LogicalMax - v.LogicalMin);
                }
                if (v.UsagePage == PageDigitizer && Covers(v, UsageContactId)) hasContactId = true;
            }
            if (fingers.Count == 0 || width <= 0) return null;
            Logger.Info($"Dokunmatik yüzey bulundu: {fingers.Count} parmak alanı, genişlik {width}.");
            return new Device(preparsed, fingers.ToArray(), hasContactId, width);
        }

        // NotRange.Usage sits where Range.UsageMin is.
        private static bool Covers(HIDP_VALUE_CAPS v, ushort usage) =>
            v.IsRange != 0 ? usage >= v.UsageMin && usage <= v.UsageMax : v.UsageMin == usage;

        // Returns a complete frame once all of its contacts have arrived (some touchpads split a frame
        // over several reports; the first report carries the total contact count).
        public IReadOnlyList<TouchContact>? Read(byte[] report)
        {
            var len = (uint)report.Length;
            if (HidP_GetUsageValue(0, PageDigitizer, 0, UsageContactCount, out var total, _preparsed, report, len) == HIDP_STATUS_SUCCESS
                && total > 0)
            {
                _frame.Clear();
                _remaining = (int)total;
            }
            if (_remaining <= 0) return null;

            var usages = new ushort[16];
            for (var i = 0; i < _fingerCollections.Length && _remaining > 0; i++)
            {
                var link = _fingerCollections[i];
                if (HidP_GetUsageValue(0, PageGeneric, link, UsageX, out var x, _preparsed, report, len) != HIDP_STATUS_SUCCESS
                    || HidP_GetUsageValue(0, PageGeneric, link, UsageY, out var y, _preparsed, report, len) != HIDP_STATUS_SUCCESS)
                    continue;
                var id = (int)link;
                if (_hasContactId
                    && HidP_GetUsageValue(0, PageDigitizer, link, UsageContactId, out var cid, _preparsed, report, len) == HIDP_STATUS_SUCCESS)
                    id = (int)cid;
                uint count = (uint)usages.Length;
                var tip = HidP_GetUsages(0, PageDigitizer, link, usages, ref count, _preparsed, report, len) == HIDP_STATUS_SUCCESS
                          && usages.Take((int)count).Contains(UsageTipSwitch);
                _frame.Add(new TouchContact(id, (int)x, (int)y, tip));
                _remaining--;
            }
            return _remaining == 0 ? _frame.ToArray() : null;
        }
    }

    // --- Win32 / HID ---

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTDEVICE
    {
        public ushort UsagePage;
        public ushort Usage;
        public uint Flags;
        public IntPtr Target;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTHEADER
    {
        public uint Type;
        public uint Size;
        public IntPtr Device;
        public IntPtr WParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HIDP_CAPS
    {
        public ushort Usage, UsagePage, InputReportByteLength, OutputReportByteLength, FeatureReportByteLength;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
        public ushort NumberLinkCollectionNodes, NumberInputButtonCaps, NumberInputValueCaps, NumberInputDataIndices;
        public ushort NumberOutputButtonCaps, NumberOutputValueCaps, NumberOutputDataIndices;
        public ushort NumberFeatureButtonCaps, NumberFeatureValueCaps, NumberFeatureDataIndices;
    }

    // 72 bytes; the Range/NotRange union starts with UsageMin (Range) or Usage (NotRange) at the same offset.
    [StructLayout(LayoutKind.Sequential)]
    private struct HIDP_VALUE_CAPS
    {
        public ushort UsagePage;
        public byte ReportID, IsAlias;
        public ushort BitField, LinkCollection, LinkUsage, LinkUsagePage;
        public byte IsRange, IsStringRange, IsDesignatorRange, IsAbsolute, HasNull, Reserved;
        public ushort BitSize, ReportCount;
        public ushort Reserved2a, Reserved2b, Reserved2c, Reserved2d, Reserved2e;
        public uint UnitsExp, Units;
        public int LogicalMin, LogicalMax, PhysicalMin, PhysicalMax;
        public ushort UsageMin, UsageMax, StringMin, StringMax, DesignatorMin, DesignatorMax, DataIndexMin, DataIndexMax;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] devices, uint count, uint size);

    [DllImport("user32.dll")]
    private static extern uint GetRawInputData(IntPtr rawInput, uint command, IntPtr data, ref uint size, uint headerSize);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetRawInputDeviceInfo(IntPtr device, uint command, byte[]? data, ref uint size);

    [DllImport("hid.dll")]
    private static extern int HidP_GetCaps(byte[] preparsed, out HIDP_CAPS caps);

    [DllImport("hid.dll")]
    private static extern int HidP_GetValueCaps(int reportType, [Out] HIDP_VALUE_CAPS[] caps, ref ushort length, byte[] preparsed);

    [DllImport("hid.dll")]
    private static extern int HidP_GetUsageValue(int reportType, ushort usagePage, ushort linkCollection, ushort usage,
        out uint value, byte[] preparsed, byte[] report, uint reportLength);

    [DllImport("hid.dll")]
    private static extern int HidP_GetUsages(int reportType, ushort usagePage, ushort linkCollection,
        [Out] ushort[] usageList, ref uint usageLength, byte[] preparsed, byte[] report, uint reportLength);
}
