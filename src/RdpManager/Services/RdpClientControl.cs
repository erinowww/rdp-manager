using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RdpManager.Services;

// Windows'un yerleşik Uzak Masaüstü bileşeni (mstscax.dll, "Microsoft RDP Client Control - version 10").
// mstsc.exe ve Microsoft'un Remote Desktop uygulaması da aynı motoru kullanır; ayrıca bir şey kurulmaz.
public class RdpClientControl : AxHost
{
    private ConnectionPointCookie? _cookie;
    private readonly EventSink _sink;

    public event Action? Connected;
    public event Action? LoginComplete;
    public event Action<int>? Disconnected;
    public event Action<int, int>? RemoteDesktopSizeChanged;

    public RdpClientControl() : base("8B918B82-7985-4C24-89DF-C33AD2BBFBCD")
    {
        _sink = new EventSink(this);
    }

    public dynamic Ocx => GetOcx() ?? throw new InvalidOperationException(Loc.T("Error.RdpControl"));

    // Şifre yalnızca betik dışı arayüzden verilebilir; dosyaya ya da komut satırına yazılmaz.
    public void SetPassword(string password) =>
        ((IMsTscNonScriptable)GetOcx()!).SetClearTextPassword(password);

    protected override void CreateSink()
    {
        try
        {
            _cookie = new ConnectionPointCookie(GetOcx()!, _sink, typeof(IMsTscAxEvents));
        }
        catch (Exception ex)
        {
            Logger.Error("RDP olayları bağlanamadı", ex);
        }
    }

    protected override void DetachSink()
    {
        _cookie?.Disconnect();
        _cookie = null;
    }

    [ClassInterface(ClassInterfaceType.None), ComVisible(true)]
    public class EventSink : IMsTscAxEvents
    {
        private readonly RdpClientControl _owner;
        public EventSink(RdpClientControl owner) => _owner = owner;

        public void OnConnecting() { }
        public void OnConnected() => _owner.Connected?.Invoke();
        public void OnLoginComplete() => _owner.LoginComplete?.Invoke();
        public void OnDisconnected(int discReason) => _owner.Disconnected?.Invoke(discReason);
        public void OnRemoteDesktopSizeChange(int width, int height) => _owner.RemoteDesktopSizeChanged?.Invoke(width, height);
    }
}

[ComImport, Guid("336D5562-EFA8-482E-8CB3-C5C0FC7A7DB6"), InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
public interface IMsTscAxEvents
{
    [DispId(1)] void OnConnecting();
    [DispId(2)] void OnConnected();
    [DispId(3)] void OnLoginComplete();
    [DispId(4)] void OnDisconnected(int discReason);
    [DispId(12)] void OnRemoteDesktopSizeChange(int width, int height);
}

[ComImport, Guid("C1E6743A-41C1-4A74-832A-0DD06C1C7A0E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMsTscNonScriptable
{
    void SetClearTextPassword([MarshalAs(UnmanagedType.BStr)] string password);
}

// Ek bağlantı ayarları (ör. uzak masaüstü ölçeği): "DesktopScaleFactor", "DeviceScaleFactor".
[ComImport, Guid("302D8188-0052-4807-806A-362B628F9AC5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMsRdpExtendedSettings
{
    void PutProperty([MarshalAs(UnmanagedType.BStr)] string name, [In, MarshalAs(UnmanagedType.Struct)] ref object value);
    void GetProperty([MarshalAs(UnmanagedType.BStr)] string name, [MarshalAs(UnmanagedType.Struct)] out object value);
}
