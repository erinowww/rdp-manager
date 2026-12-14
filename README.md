<p align="center">
  <img src="src/RdpManager/Assets/logo.png" width="112" alt="RDP Manager logo">
</p>

<h1 align="center">RDP Manager</h1>

<p align="center"><b>Multiple servers. One window.</b></p>

<p align="center">
A lightweight, portable, open-source Remote Desktop manager for Windows.<br>
Keep many RDP sessions open in one window and slide between them in full screen, without ever disconnecting.
</p>

<p align="center">
  <a href="https://github.com/erinowww/rdp-manager/releases/latest"><img src="https://img.shields.io/github/v/release/erinowww/rdp-manager?sort=semver&label=release" alt="Latest release"></a>
  <a href="https://github.com/erinowww/rdp-manager/releases"><img src="https://img.shields.io/github/downloads/erinowww/rdp-manager/total?label=downloads" alt="Downloads"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/build.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/build.yml/badge.svg?branch=main" alt="Build"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/test.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/test.yml/badge.svg?branch=main" alt="Tests"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/erinowww/rdp-manager" alt="MIT License"></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D4?logo=windows" alt="Windows 10 | 11 x64">
  <img src="https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet" alt=".NET 8">
</p>

<p align="center"><b>English</b> · <a href="README.tr.md">Türkçe</a></p>

![Tile view with session thumbnails](docs/screenshots/kare-gorunum.png)

> **Note:** the user interface is currently in Turkish. English UI is the first item on the [roadmap](ROADMAP.md). Screenshots show the Turkish UI.

<!--
## Demo

Add media here once it exists (see "Media wanted" in the maintainer notes):
  docs/media/switching.gif   10-15 s, full screen, 3 sessions, switching via the top bar, ~1280x720, < 8 MB
  Video: link a 60-90 s walkthrough (YouTube or a GitHub-hosted .mp4)

![Switching between full-screen sessions](docs/media/switching.gif)
-->

## Why

If you look after several Windows servers, you know the routine: one `mstsc` window per server, a cluttered taskbar, and passwords typed again and again. RDP Manager keeps all your saved connections in one place and opens them **inside one window**. Every session stays connected in the background, so switching to another server is instant and nothing on the remote side is interrupted.

## Features

### Sessions that stay connected

- **In-app sessions** using the Remote Desktop engine built into Windows (the same one `mstsc` uses). No extra client to install.
- **Many sessions at once.** Switching only hides the other sessions; they keep running and stay connected.
- **Animated full-screen switching.** In full screen, a slim bar at the top of the screen (shown on hover) lists your sessions as 1, 2, 3 ... Pick one and the current desktop slides away while the next one slides in, similar to switching desktops on macOS.
- **Open new connections from full screen** with the `+` button, take a screenshot, disconnect or leave full screen from the same bar.
- **Windows shortcuts go to the remote computer** (Alt+Tab, Win+R, ...) for connections set to open in full screen.
- **Automatic reconnect** if the network drops briefly.

### Organised connections

- **Tile view** with the last screenshot of each server, or a compact **list view**.
- **Search**, **favourites**, light and dark theme that follows Windows.
- **Credential profiles:** enter a user name and password once and reuse it on many servers.
- **Clipboard and printer redirection**; **screenshot of the remote desktop only** (saved to `Pictures\RDP Manager` and copied to the clipboard).
- **Open in a separate window** with `mstsc` when you need it.

### Built to stay out of the way

- **Portable:** a single exe. No installer, no .NET to install, **no administrator rights**.
- **Low resource use:** inactive sessions are hidden, not redrawn; resolution changes are only sent when the size really changes; no background polling. See [Performance](#performance).
- **Secure by default:** passwords only in **Windows Credential Manager**, server certificate checks on, no telemetry. See [Security](#security).
- **Controlled updates** for teams: publish a new exe to a network folder; users get an "Update" banner and the exe replaces itself after a SHA-256 check.

## What's new in 1.4.0

1.4.0 is the first public release. The app's features, design and behaviour are the same as in 1.3.2; this release adds safety checks, fixes a few edge-case bugs and adds everything needed to develop the project in the open.

| Area | 1.3.2 (before) | 1.4.0 (now) |
| --- | --- | --- |
| Update integrity | The exe in the update folder was installed without checking it | `release.ps1` stores the exe's SHA-256 in `version.json`; the app refuses an update that doesn't match (older `version.json` files still work) |
| Saving settings and profiles | `settings.json` and `profiles.json` were overwritten in place; a crash while saving could leave a broken file | Written atomically, like `connections.json` |
| Corrupt `connections.json` | The app could fail to start if the file was corrupt and its backup couldn't be written | The app starts, logs the problem and leaves the corrupt file untouched |
| Closed sessions | Event handlers stayed attached to the RDP control | Detached when the session is disposed |
| "Open in separate window" | Kept a process handle per launch | Handle released immediately; mstsc keeps running |
| Generated `.rdp` files | A line break in a hand-edited host or user name could add extra settings | Control characters are removed |
| Publishing with `release.ps1` | Published even if the exe version couldn't be read | Stops with an error |
| Measuring performance | No built-in way | Opt-in switch timing log (`RDPMANAGER_PERFLOG=1`) and `tools/Measure-RdpManager.ps1` |
| Automated tests | None | 60 unit tests (storage, JSON integrity, `.rdp` generation, update logic, logging) |
| Builds and releases | Built by hand with `build.cmd` | GitHub Actions builds and tests every change; releases get the exe and `SHA256SUMS.txt` attached automatically |
| Documentation | Turkish README | English README, Turkish README, security policy, contribution guide, roadmap, changelog, performance/testing/compatibility docs, issue and PR templates |

Unchanged: the user interface, the slide animation, the full-screen bar, your data in `%APPDATA%\RdpManager` and the network-folder update flow. Full list: [CHANGELOG.md](CHANGELOG.md).

## Screenshots

| Tile view | List view (dark theme) | New connection |
| --- | --- | --- |
| ![Tile view](docs/screenshots/kare-gorunum.png) | ![List view in dark theme](docs/screenshots/liste-koyu.png) | ![New connection dialog](docs/screenshots/yeni-baglanti.png) |

## Installation

1. Download `RDPManager-<version>-win-x64.exe` from the [latest release](https://github.com/erinowww/rdp-manager/releases/latest).
2. Optional but recommended: verify the checksum against `SHA256SUMS.txt` from the same release:
   ```powershell
   Get-FileHash .\RDPManager-1.4.0-win-x64.exe -Algorithm SHA256
   ```
3. Put the exe in any folder you can write to (for example `Documents\RDP Manager`) and run it. Create a shortcut if you like.

Windows SmartScreen may warn about a downloaded, unsigned exe ("Windows protected your PC"). Choose **More info > Run anyway**, or tick **Unblock** in the file's Properties. Code signing is on the [roadmap](ROADMAP.md).

Your connections, profiles and settings are stored per Windows user in `%APPDATA%\RdpManager`, so replacing the exe with a newer version keeps everything.

## Requirements

- Windows 10 or 11, 64-bit
- Nothing else: the .NET runtime is inside the exe and the Remote Desktop client is part of Windows
- About 140 MB of disk space for the exe (compression is deliberately off; see [Performance](#performance))

Details and untested configurations: [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md).

## Usage

1. Click **+ New connection** (*Yeni bağlantı*), enter the server address, optionally a user name and password (stored in Credential Manager) or a credential profile.
2. Double-click a connection or press its connect button. It opens inside the window, in full screen if the connection is set to.
3. **Full screen:** move the mouse to the top edge to show the session bar. Click a session number to slide to it, `+` to open another saved connection, the camera to take a screenshot, or the exit button to return to the window.
4. **Windowed:** open sessions are listed in the sidebar; click one to switch.
5. **Disconnect** closes the connection but leaves your session on the server running, just like closing `mstsc`.

Settings (logo menu > *Ayarlar*): theme, open new connections in full screen, confirm before closing with open sessions, printer redirection, update folder.

### Updates for teams (optional)

```powershell
# 1. Build and test the new version locally
build.cmd
# 2. Publish it to a shared folder (writes RDPManager.exe and version.json with its SHA-256)
powershell -File release.ps1 -Folder \\fileserver\share\RDPManager -Notes "What's new"
```

Users set the same folder in Settings. When a newer version appears they see an **Update** banner; the exe is verified, replaced in place and restarted. If no folder is set, the app never checks.

## Security

- **Passwords** are never written to files, logs or the command line. They are kept only in Windows Credential Manager (`TERMSRV/<server>` or `RdpManager/Profil/<id>` for profiles) and are removed when you delete the connection or profile.
- **No admin rights** (`asInvoker`) and **no telemetry.** The app itself makes no internet connections; the only network access is the RDP sessions you open and, if configured, the update folder.
- **Server certificates** are checked by default. You can turn the warning off per connection for internal servers, which removes protection against impersonation.
- **Logs** in `%APPDATA%\RdpManager\logs` contain connection names, servers and user names (no passwords) and are deleted after 30 days.
- **Thumbnails** for the tile view are small screenshots taken after login and at disconnect, stored locally in `%APPDATA%\RdpManager\thumbs` and never sent anywhere. An option to turn them off is planned.

Found a vulnerability? Please report it privately, see [SECURITY.md](SECURITY.md).

## Performance

RDP Manager is designed to add as little as possible on top of the Windows RDP engine:

- inactive sessions are hidden (not destroyed and not resized), so switching back is instant without a full remote redraw;
- the switch animation slides two half-resolution snapshots for 380 ms instead of animating live sessions;
- thumbnails are written only twice per session; there are no timers, pings or scans while idle;
- bitmap caching and compression are on; wallpaper and window animations are not sent.

A repeatable measurement procedure for 1, 5, 10 and 20 sessions, long-running use and connect/disconnect churn is in [docs/PERFORMANCE.md](docs/PERFORMANCE.md). Measured results will be published there; numbers that haven't been measured with that procedure are not claimed here.

## Building from source

Requirements: Windows 10/11 and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/erinowww/rdp-manager.git
cd rdp-manager
build.cmd                                  # -> publish\RDPManager.exe (self-contained, single file)
dotnet run --project src/RdpManager        # run in Debug
dotnet test                                # unit tests
```

Set `RDPMANAGER_DATA` to a temporary folder to develop without touching your real connections.

Releases are built by [GitHub Actions](.github/workflows/release.yml): publishing a GitHub Release tagged `v<version>` builds the exe on Windows, runs the tests, and attaches the exe and `SHA256SUMS.txt`.

```
src/RdpManager/
  Models/      RdpConnection, CredentialProfile
  Services/    RdpSession + RdpClientControl (Windows RDP ActiveX), CredentialService,
               ConnectionStore, ProfileStore, AppSettings, UpdateService, ThemeService, Logger
  Views/       Main window, full-screen session bar, dialogs
tests/RdpManager.Tests/   xUnit tests
docs/                     Performance, testing, compatibility
tools/                    Measurement script
```

## Contributing

Bug reports, ideas and pull requests are welcome. Please read [CONTRIBUTING.md](CONTRIBUTING.md) and check the [roadmap](ROADMAP.md). When reporting issues, **never include real server addresses, user names or passwords**.

- [Report a bug](https://github.com/erinowww/rdp-manager/issues/new?template=bug_report.yml)
- [Request a feature](https://github.com/erinowww/rdp-manager/issues/new?template=feature_request.yml)
- [Report a performance problem](https://github.com/erinowww/rdp-manager/issues/new?template=performance_issue.yml)

This project follows the [Contributor Covenant](CODE_OF_CONDUCT.md).

## License

[MIT](LICENSE) © 2026 erinowww

RDP Manager uses the Remote Desktop ActiveX control that is part of Microsoft Windows. It is not affiliated with or endorsed by Microsoft.
