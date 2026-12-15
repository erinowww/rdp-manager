using Avalonia;
using Avalonia.Headless;
using Avalonia.Threading;
using RdpManager.Models;
using RdpManager.Services;

// Clipboard test against a real Windows RDP server (this runner, loopback), using synthetic text.
Environment.SetEnvironmentVariable("RDPMANAGER_DATA", Path.Combine(Path.GetTempPath(), "wintest-data"));
AppBuilder.Configure<Avalonia.Application>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
Console.WriteLine("bridge: " + RdpBridge.Version());

void Pump(double seconds, Func<bool>? until = null)
{
    var end = DateTime.Now.AddSeconds(seconds);
    while (DateTime.Now < end && !(until?.Invoke() ?? false)) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
}

var c = new RdpConnection { Name = "win", Host = "127.0.0.1", Port = 3389 };
var s = new RdpSession(c);
bool connected = false, ended = false; string? remoteClip = null; int frames = 0;
s.Connected += () => connected = true;
s.Ended += (e, m) => { ended = true; Console.WriteLine($"ended 0x{e:X8} {m}"); };
s.FrameChanged += () => frames++;
s.RemoteClipboardText += t => { remoteClip = t; Console.WriteLine($"REMOTE CLIPBOARD: [{t}]"); };
s.VerifyCertificate = (h, p, sub, iss, fp, ch) => Task.FromResult(RdpBridge.CertAcceptOnce);

s.SetScale(int.Parse(args.Length > 0 ? args[0] : "100"));
s.Connect("rdptest", "Test-Pass-123!", 1280, 800, true);
Pump(40, () => ended || (connected && frames > 5));
Console.WriteLine($"connected={connected} ended={ended} frames={frames} size={s.Frame?.PixelSize}");
if (!connected) return 1;
Pump(45); // first logon: profile, explorer
s.Frame?.Save("shot-1-desktop.png");

void Key(int code) { s.SendKey(code, true); s.SendKey(code, false); }
void Ctrl(int code) { s.SendKey(0x1D, true); Key(code); s.SendKey(0x1D, false); }
void Type(string text) { foreach (var ch in text) { s.SendUnicode(ch, true); s.SendUnicode(ch, false); } }

// Mac -> Windows: offer text, open Notepad, paste.
const string macText = "MAC-TO-WIN ğüşİ line1\nline2";
s.SetLocalClipboardText(macText);
Pump(3);
s.SendKey(0x15B, true); Key(0x13); s.SendKey(0x15B, false); // Win+R
Pump(3);
Type("notepad");
Key(0x1C);
Pump(8);
Ctrl(0x2F); // Ctrl+V
Pump(4);
s.Frame?.Save("shot-2-pasted.png");

// Windows -> Mac: select all and copy what was pasted.
Ctrl(0x1E); // Ctrl+A
Pump(1);
Ctrl(0x2E); // Ctrl+C
Pump(10, () => remoteClip != null);
s.Frame?.Save("shot-3-copied.png");

var roundTrip = remoteClip?.Replace("\r\n", "\n");
Console.WriteLine($"RESULT mac->win->mac roundtrip ok={roundTrip == macText} got=[{roundTrip}]");

// ---- Files: Mac -> Windows (Explorer paste), then Windows -> Mac (Explorer copy).
var local = Path.Combine(Path.GetTempPath(), "wintest-files");
if (Directory.Exists(local)) Directory.Delete(local, true);
Directory.CreateDirectory(Path.Combine(local, "Klasör ğüş"));
var rnd = new Random(7);
var big = new byte[3 * 1024 * 1024 + 123]; rnd.NextBytes(big);
File.WriteAllBytes(Path.Combine(local, "rapor ğüş.xlsx"), big);
File.WriteAllText(Path.Combine(local, "Klasör ğüş", "not.txt"), "iç dosya\nikinci satır");
File.WriteAllBytes(Path.Combine(local, "bos.txt"), Array.Empty<byte>());
string[] remoteFiles = Array.Empty<string>(); string? remoteError = null; bool filesArrived = false;
s.RemoteClipboardFiles += (paths, error) => { remoteFiles = paths; remoteError = error; filesArrived = true; Console.WriteLine($"REMOTE FILES: {string.Join(" | ", paths)} error={error}"); };
s.SetLocalClipboardFiles(new[] { Path.Combine(local, "rapor ğüş.xlsx"), Path.Combine(local, "Klasör ğüş"), Path.Combine(local, "bos.txt") });
Pump(3);
s.SendKey(0x15B, true); Key(0x13); s.SendKey(0x15B, false); // Win+R
Pump(3);
Type(@"C:\cliptest");
Key(0x1C);
Pump(8);
s.Frame?.Save("shot-5-explorer.png");
Ctrl(0x2F); // Ctrl+V in Explorer
Pump(15);
s.Frame?.Save("shot-6-pasted-files.png");
static string Hash(string f) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(f)));
bool Same(string a, string b) => File.Exists(a) && File.Exists(b) && Hash(a) == Hash(b);
var macToWin = Same(Path.Combine(local, "rapor ğüş.xlsx"), @"C:\cliptest\rapor ğüş.xlsx")
    && Same(Path.Combine(local, "Klasör ğüş", "not.txt"), @"C:\cliptest\Klasör ğüş\not.txt")
    && File.Exists(@"C:\cliptest\bos.txt");
Console.WriteLine("server folder: " + string.Join(", ", Directory.Exists(@"C:\cliptest") ? Directory.EnumerateFileSystemEntries(@"C:\cliptest", "*", SearchOption.AllDirectories) : Array.Empty<string>()));
Console.WriteLine($"RESULT files mac->win ok={macToWin}");

Ctrl(0x1E); // Ctrl+A in Explorer
Pump(1);
Ctrl(0x2E); // Ctrl+C
Pump(40, () => filesArrived);
var batch = remoteFiles.Length > 0 ? Path.GetDirectoryName(remoteFiles[0])! : "";
var winToMac = filesArrived && remoteError is null
    && Same(Path.Combine(local, "rapor ğüş.xlsx"), Path.Combine(batch, "rapor ğüş.xlsx"))
    && Same(Path.Combine(local, "Klasör ğüş", "not.txt"), Path.Combine(batch, "Klasör ğüş", "not.txt"))
    && File.Exists(Path.Combine(batch, "bos.txt"));
Console.WriteLine($"RESULT files win->mac ok={winToMac} batch={batch}");

// Resize with scale to check the display channel on Windows.
var resized = s.Resize(1440, 900);
Pump(8);
Console.WriteLine($"resize sent={resized} size now={s.Frame?.PixelSize}");
s.Frame?.Save("shot-4-resized.png");
s.Disconnect();
Pump(5, () => ended);
s.Dispose();
return roundTrip == macText && macToWin && winToMac ? 0 : 2;
