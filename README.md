<p align="center">
  <img src="src/RdpManager/Assets/logo.png" width="104" alt="RDP Manager logo">
</p>

<h1 align="center">RDP Manager</h1>

<p align="center">
  <b>Many Remote Desktop sessions. One window. No disconnects.</b><br>
  A lightweight, portable, open-source RDP manager for Windows 10 and 11.
</p>

<p align="center">
  <a href="https://github.com/erinowww/rdp-manager/releases/latest"><img src="https://img.shields.io/badge/Download-Latest%20Release-0078D4?style=for-the-badge&logo=windows&logoColor=white" alt="Download the latest release"></a>
</p>

<p align="center">
  <a href="https://github.com/erinowww/rdp-manager/releases/latest"><img src="https://img.shields.io/github/v/release/erinowww/rdp-manager?sort=semver&label=release" alt="Latest release"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/build.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/build.yml/badge.svg?branch=main" alt="Build"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/test.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/test.yml/badge.svg?branch=main" alt="Tests"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/erinowww/rdp-manager" alt="MIT License"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-0078D4" alt="Windows 10 | 11 x64">
  <img src="https://img.shields.io/badge/.NET-8-512BD4" alt=".NET 8">
</p>

<p align="center">
  <b>🇬🇧 English</b> &nbsp;|&nbsp; <a href="README.tr.md">🇹🇷 Türkçe</a>
</p>

<p align="center">
  <img src="docs/screenshots/kare-gorunum.png" width="820" alt="RDP Manager tile view with session thumbnails">
</p>

<p align="center"><img src="docs/media/switching.gif" width="820" alt="Sliding between three full-screen sessions with the edge arrows"></p>
<p align="center"><sub>Recorded with the real app on a disposable test machine; the servers and their dashboards are made up.</sub></p>

| | |
| --- | --- |
| **Lightweight** | Uses the Remote Desktop engine built into Windows. No extra client, no background polling. |
| **Portable** | One exe. No installation, no .NET install, no administrator rights. |
| **Multi-session** | Keep many servers connected at once; switching never disconnects anyone. |
| **Seamless full-screen switching** | Slide between full-screen sessions with the edge arrows, from the top bar or with a three-finger touchpad swipe. |
| **Secure** | Passwords only in Windows Credential Manager. Server certificates checked by default. |
| **No telemetry** | The app makes no internet connections of its own. |
| **English and Turkish** | Follows the Windows language; switch any time in Settings. |
| **Open source** | MIT licensed. |

## Why

If you look after several Windows servers, you know the routine: one `mstsc` window per server, a crowded taskbar and passwords typed again and again. RDP Manager keeps your saved connections in one place and opens them **inside one window**. Every session stays connected in the background, so switching to another server is instant and nothing on the remote side is interrupted.

## Features

**Sessions that stay connected**
- In-app sessions with the Windows Remote Desktop control (the same engine as `mstsc`).
- Several sessions open at once; inactive ones are only hidden.
- Full screen with an auto-hiding bar at the top: pick a session number and the desktop slides over, like switching desktops on a Mac.
- **Edge arrows** in full screen: rest the mouse on the left or right edge and an arrow slides in with the name of the session on that side; click it to slide there. Click again to keep going.
- **Three-finger swipe** on a Precision Touchpad: left for the next session, right for the previous one.
- Open another connection, take a remote-only screenshot, disconnect or leave full screen from the same bar.
- Windows shortcuts (Alt+Tab, Win+R ...) go to the remote computer while you work in a session, in full screen and in a window. Automatic reconnect after short network drops.

**Organised connections**
- Tile view with the last screenshot of each server, or a compact list view. Search and favourites.
- Credential profiles: enter a user name and password once, reuse it on many servers.
- Clipboard and printer redirection. Open in a separate `mstsc` window when needed.
- Light and dark theme that follows Windows. English and Turkish interface.

**Built to stay out of the way**
- Single portable exe, per-user data in `%APPDATA%\RdpManager`. Unknown fields in the data files are preserved, and the data is backed up automatically before an update.
- Optional team updates from a network folder, verified with SHA-256 before they are installed. Nothing updates without the user clicking **Update**. See [docs/UPDATES.md](docs/UPDATES.md).

## Screenshots

<table>
  <tr>
    <td align="center"><img src="docs/screenshots/kare-gorunum.png" width="400" alt="Tile view"><br><sub>Tile view</sub></td>
    <td align="center"><img src="docs/screenshots/liste-koyu.png" width="400" alt="List view, dark theme"><br><sub>List view, dark theme</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/screenshots/yeni-baglanti.png" width="240" alt="New connection dialog"><br><sub>New connection</sub></td>
    <td><sub>Screenshots show the Turkish interface with made-up test servers. English screenshots will be added with the next update of this page.</sub></td>
  </tr>
</table>

## macOS version

<p align="center"><img src="docs/media/mac-demo.gif" width="720" alt="RDP Manager for macOS: sample connections, groups and two-finger switching between full-screen sessions"></p>

A separate macOS app lives in [`mac/`](mac/README.md) (Apple silicon and Intel, macOS 12+). It has its own
built-in RDP engine (FreeRDP), so no other app is needed. Sessions open inside the window; in full screen you
switch between open connections with a two-finger swipe or the top bar. Text and file clipboard work both ways,
passwords stay in the macOS Keychain, and connections can be sorted into your own groups. The demo above uses
made-up sample servers. Details and install steps: [mac/README.md](mac/README.md).

## Download and install

1. Download `RDPManager-<version>-win-x64.exe` and `SHA256SUMS.txt` from the **[latest release](https://github.com/erinowww/rdp-manager/releases/latest)**.
2. Optional, recommended: check the file.
   ```powershell
   (Get-FileHash .\RDPManager-1.4.0-win-x64.exe -Algorithm SHA256).Hash.ToLower()
   # compare with the line in SHA256SUMS.txt
   ```
3. Put the exe in any folder you can write to and run it.

The exe is not code-signed yet, so Windows SmartScreen may say "Windows protected your PC". Choose **More info > Run anyway**, or tick **Unblock** in the file's Properties.

**Requirements:** Windows 10 or 11, 64-bit. Nothing else: the .NET runtime is inside the exe and the Remote Desktop client is part of Windows. About 140 MB of disk space. Details: [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md).

## Quick start

1. Click **New connection**, enter the server, and optionally a user name and password (stored in Windows Credential Manager) or a credential profile.
2. Double-click the connection. It opens inside the window, in full screen if the connection is set to.
3. In full screen, move the mouse to the top edge to show the session bar, rest it on the left or right edge for an arrow to the neighbouring session, or swipe left/right with three fingers on the touchpad.
4. **Disconnect** closes the connection but leaves your session on the server running, just like closing `mstsc`.

Settings (logo menu > **Settings**): language, theme, three-finger swipe, edge arrows, full screen for new connections, confirm before closing, printer redirection, update folder.

> **Three-finger swipe and Windows:** Windows uses three-finger swipes itself (switch apps). Set **Settings > Bluetooth & devices > Touchpad > Three-finger gestures > Swipes** to **Nothing** so only RDP Manager reacts. The swipe works only while RDP Manager is the active window.

## Security and privacy

- Passwords are never written to files, logs or command lines; they live only in Windows Credential Manager and are removed with the connection or profile.
- Runs as a normal user (`asInvoker`). No telemetry, no analytics, no automatic downloads.
- Server certificates are verified unless you turn the warning off for a specific internal server.
- Logs and tile thumbnails stay on your computer in `%APPDATA%\RdpManager`.

Details and how to report a vulnerability: [SECURITY.md](SECURITY.md).

## Performance

Inactive sessions are hidden rather than redrawn, resolution changes are sent only when the size really changes, the switch animation slides two half-resolution snapshots, and nothing runs in the background while idle. How it is measured, and the results once they are measured: [docs/PERFORMANCE.md](docs/PERFORMANCE.md). No performance numbers are claimed that have not been measured with that procedure.

## Documentation

| Document | Contents |
| --- | --- |
| [CHANGELOG.md](CHANGELOG.md) | What changed in each version, including 1.3.2 vs 1.4.0 |
| [ROADMAP.md](ROADMAP.md) | What is planned next |
| [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md) | Windows versions, data files, upgrades |
| [docs/PERFORMANCE.md](docs/PERFORMANCE.md) | Design choices and the measurement procedure ([Turkish guide](docs/OLCUM-REHBERI.md)) |
| [docs/TESTING.md](docs/TESTING.md) | Automated tests and the manual test plan |
| [docs/UPDATES.md](docs/UPDATES.md) | Team updates from a network folder |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Building from source, adding a language, pull requests |

## Building from source

Windows 10/11 and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0):

```powershell
git clone https://github.com/erinowww/rdp-manager.git
cd rdp-manager
dotnet test                               # unit tests
build.cmd                                 # -> publish\RDPManager.exe (self-contained, single file)
```

Set `RDPMANAGER_DATA` to a temporary folder to develop without touching your real connections. More in [CONTRIBUTING.md](CONTRIBUTING.md).

## Contributing

Bug reports, translations, ideas and pull requests are welcome. Please read [CONTRIBUTING.md](CONTRIBUTING.md) first. **Never include real server addresses, user names or passwords in issues or screenshots.**

[Report a bug](https://github.com/erinowww/rdp-manager/issues/new?template=bug_report.yml) · [Request a feature](https://github.com/erinowww/rdp-manager/issues/new?template=feature_request.yml) · [Report a performance problem](https://github.com/erinowww/rdp-manager/issues/new?template=performance_issue.yml)

This project follows the [Contributor Covenant](CODE_OF_CONDUCT.md).

## License

[MIT](LICENSE) © 2026 erinowww

RDP Manager uses the Remote Desktop ActiveX control that is part of Microsoft Windows. It is not affiliated with or endorsed by Microsoft.
