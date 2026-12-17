# Performance and stability

This document is about the **Windows app**. It describes how it uses memory and CPU, what was found in a code review, and a repeatable way to measure it. **No numbers in this file are invented.** Tables that have not been measured yet say so.

## Design choices that keep it light

| Area | What the code does | Where |
| ---- | ------------------ | ----- |
| RDP engine | Uses the RDP ActiveX control that ships with Windows (`mstscax.dll`). Nothing extra is installed or bundled. | `Services/RdpClientControl.cs` |
| Inactive sessions | Hidden with `Visibility.Hidden`, not destroyed and not `Collapsed`: the connection stays up and the control keeps its size, so switching back is instant and does not force a full remote redraw. | `MainWindow.ShowSession` |
| Resolution changes | Sent to the server only when the size really changed, and debounced by 500 ms while the window is being resized. | `RdpSession.Resize`, `_resizeTimer` |
| Switch animation | The RDP window cannot be animated by WPF, so two frozen bitmaps (old and new screen) slide for 380 ms, then the real session is shown and asked to repaint at once. Snapshots are kept at half resolution (about 2 MB per session at 1080p instead of about 8 MB). The outgoing session's last frame is also kept when a new connection is opened over it, so sliding back never shows an empty (black) area; when no picture of the target exists, the switch is instant instead of sliding an empty frame. | `MainWindow.SwitchTo`, `ShowSession`, `CaptureScreen` |
| Three-finger swipe | Raw Input from a Precision Touchpad, only while RDP Manager is the foreground window. No hook, no polling: Windows delivers touchpad reports as messages and the app reads them. | `Services/TouchpadInput.cs`, `SwipeRecognizer.cs` |
| Thumbnails | Written to disk only twice per session: 5 s after login and when disconnecting. No periodic capture. | `OnSessionLoggedIn`, `DisconnectSession` |
| Bandwidth and remote CPU | Persistent bitmap cache, compression, no wallpaper, no full-window drag, no menu animations. Font smoothing and desktop composition stay on for a sharp picture. | `RdpSession.Connect` |
| Single-file exe | Compression inside the single-file bundle is turned off on purpose: the exe is larger (~140 MB) but it does not need to be decompressed into memory at start. | `RdpManager.csproj` |
| Idle work | No timers run while idle except the full-screen bar's short hide timer. No polling, pinging or background scanning. | — |

## Code review findings

Reviewed for the 1.4.0 release (source as in this repository).

### Fixed in 1.4.0

- **Event handlers on closed sessions.** `RdpSession.Dispose` now detaches its handlers from the ActiveX control and clears its own events, so a disposed session cannot be called back and nothing keeps the window alive through it.
- **Process handle leak.** "Open in separate window (mstsc)" kept a `Process` object per launch until garbage collection; it is now released immediately (mstsc keeps running).
- **Settings and profiles could be truncated** if Windows crashed during a save. They are now written atomically, like `connections.json` already was.
- **Start-up crash path.** If `connections.json` was corrupt *and* its backup could not be written, the exception escaped and the app failed to start. It now logs and starts with an empty list without touching the corrupt file.

### Looked at, no change needed

- **Snapshots in memory** are removed when a session closes (`_snapshots.Remove`). With N open sessions, at most N half-resolution snapshots are kept.
- **GDI objects** from screen capture are released (`DeleteObject` on the HBITMAP, `using` on `System.Drawing` objects).
- **Theme listener** (`SystemEvents.UserPreferenceChanged`) is subscribed once for the app's lifetime; this is intended.
- **Disconnect flow:** `Disconnect()` sets a closing flag, the control raises `OnDisconnected`, and the session is removed and disposed on the UI thread.

### Known limitations (not changed, documented for follow-up)

- **Remote display scaling (1.4.0 only).** In 1.4.0 the remote scale factor is fixed at 100 %. On `main` this is replaced by the **Display** menu (`Services/DisplayScale.cs`): automatic scale from the local display, 100-300 %, or 75 % / 50 % zoom out.
- **Moving the window to a monitor with a different DPI** relies on the next `SizeChanged` event; there is no explicit `DpiChanged` handling. Needs manual testing (see [TESTING.md](TESTING.md)).
- **Thumbnails use `CopyFromScreen`.** If another window or a notification covers the session at the capture moment, it appears in the thumbnail.
- **Network drops after the 20 automatic reconnect attempts** end with disconnect code 2308 (socket closed), which is treated as a normal close, so no error dialog is shown. That is deliberate to avoid noise, but users may not notice why a session closed.
- **Number of sessions is not limited by the app.** The practical limit is memory and what the Microsoft RDP control handles; it has not been measured yet.

## How to measure

### Tools

- `tools/Measure-RdpManager.ps1` (in this repository, optional, independent of the app): samples private memory, working set, CPU %, handles, GDI/USER objects and threads of `RDPManager.exe`, reads the open-session count and switch times from the app's own log, and writes three files: `*-samples.csv`, `*-switches.csv` and a Markdown `*-summary.md` (average, min, max, first, last, change, memory trend per hour, switch median / 95th percentile / max). Values it cannot measure are left empty. Uses only built-in Windows APIs; works in Windows PowerShell 5.1 and PowerShell 7. A Turkish step-by-step guide is in [OLCUM-REHBERI.md](OLCUM-REHBERI.md).
- Perf log: start the app with `RDPMANAGER_PERFLOG=1` and it writes machine-readable lines to its local log, for example `[PERF ] switch_ms=612 sessions=5`, `[PERF ] event=connect sessions=6`, `[PERF ] swipe direction=next sessions=6`. The switch time runs from the start of the slide until the real session is visible again. It includes by design a 60 ms delay before the slide starts, the 380 ms animation and the 250 ms settle delay, so a smooth switch is logged as roughly 690 ms or more. It measures the whole visible transition, not how fast the RDP connection reacts. Without the variable nothing extra is written.
- Optional: Windows Performance Monitor or Task Manager's *Details* tab (add the *Memory (private working set)* and *GDI objects* columns).

```powershell
# Terminal 1: start RDP Manager with the perf log and a separate data folder
$env:RDPMANAGER_PERFLOG = "1"
$env:RDPMANAGER_DATA = "$env:TEMP\RdpManager-perf"
.\RDPManager.exe

# Terminal 2: same RDPMANAGER_DATA, then measure (scenario names below)
$env:RDPMANAGER_DATA = "$env:TEMP\RdpManager-perf"
powershell -ExecutionPolicy Bypass -File tools\Measure-RdpManager.ps1 -Scenario Sessions10 -Minutes 15 -OutputDir .\perf
```

### Test environment to record

Write these down with every result, otherwise numbers can't be compared:

- RDP Manager version, Windows version and build
- CPU, RAM, GPU
- Resolution and scaling of each monitor
- Remote servers: Windows version, same LAN / VPN / WAN
- Window mode (maximised window or full screen)

### Scenarios

Use test servers or VMs with synthetic accounts. Run each scenario for the stated time, then let the app idle.

`-Scenario` values: P0 = `Idle`, P1 = `Sessions1`, P5 = `Sessions5`, P10 = `Sessions10`, P20 = `Sessions20`, PMAX = `MaxTested -TargetSessions <n>`, PLONG = `LongRun`, PCHURN = `ConnectChurn`.

| ID | Sessions | Steps | Duration |
| -- | -------- | ----- | -------- |
| P0 | 0 | Start the app, stay on the connection list | 5 min |
| P1 | 1 | Open one session full screen, leave the remote desktop idle | 10 min |
| P5 | 5 | Open 5 sessions; switch through all of them 20 times (sidebar, full-screen bar or three-finger swipe); then idle | 10 min |
| P10 | 10 | As P5 with 10 sessions | 15 min |
| P20 | 20 | As P5 with 20 sessions | 15 min |
| PMAX | add one at a time | Keep opening sessions until a connection fails, the app becomes unresponsive, or switching takes more than 1 s. Record the last stable count. | — |
| PLONG | 5 | Leave 5 sessions open for 8 hours with normal use; sample every 60 s (`-IntervalSeconds 60 -Minutes 480`) | 8 h |
| PCHURN | 1 | Connect and disconnect the same server 50 times while measuring; compare memory, handles and GDI objects at start and end | 15 min |

**What to report per scenario:** average and maximum private memory, average idle CPU, CPU during switching, median and worst switch time from the PERF log lines, GDI/handle counts at start and end (a steady increase in PCHURN or PLONG suggests a leak).

### Results

| Scenario | Private memory (avg / max) | Idle CPU | Switch time (median / worst) | Notes |
| -------- | -------------------------- | -------- | ---------------------------- | ----- |
| P0 | not measured yet | | | |
| P1 | not measured yet | | | |
| P5 | not measured yet | | | |
| P10 | not measured yet | | | |
| P20 | not measured yet | | | |
| PMAX | not measured yet | | | |
| PLONG | not measured yet | | | |
| PCHURN | not measured yet | | | |

An earlier informal measurement by the maintainer on one development PC (version 1.3.x, 10 sessions) showed about 320 MB for the app's own process and about 0 % CPU while idle. It was not recorded with this procedure, so treat it as indicative only until the table above is filled in.
