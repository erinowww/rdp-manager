<p align="center">
  <img src="src/RdpManager/Assets/logo.png" width="88" alt="RDP Manager logo">
</p>

<h1 align="center">RDP Manager for macOS</h1>

<p align="center">
  Remote Desktop to Windows from your Mac, many sessions in one window. Apple silicon and Intel, macOS 12+.<br>
  <a href="README.md">Overview</a> &nbsp;·&nbsp; <a href="WINDOWS.md">Windows</a> &nbsp;·&nbsp; <b>macOS</b> &nbsp;|&nbsp; <b>🇬🇧 English</b> · <a href="MACOS.tr.md">🇹🇷 Türkçe</a>
</p>

<p align="center"><img src="docs/media/mac-demo-en.gif" width="820" alt="RDP Manager on macOS: library, groups, full screen and sliding between sessions (sample test servers)"></p>
<p align="center"><sub>Recorded from the source code on <code>main</code> with sample connections and made-up test servers.</sub></p>

> [!IMPORTANT]
> **There is no public macOS release yet.** The [GitHub Releases](https://github.com/erinowww/rdp-manager/releases) page currently contains only the Windows app. The macOS app (version 1.0.10 in the source code) can be [built from source](#building-from-source). CI builds it for Apple silicon and Intel on every relevant change, but those CI files are temporary build artifacts, not releases.

## Features

- Connects to Windows computers and servers **by itself**, with a built-in Remote Desktop engine
  ([FreeRDP](https://github.com/FreeRDP/FreeRDP)). No other app is needed.
- Sessions open **inside the RDP Manager window**. Keep several connected and switch between them from
  the sidebar.
- **Clipboard in both directions**, text and files (for example a spreadsheet or a whole folder). ⌘C / ⌘V
  work on the remote side too (Command acts as Ctrl there).
- **Full screen:** move the pointer to the top edge for a bar with every open session; swipe left or right
  with two fingers on the trackpad and the desktops slide. A short label shows which session you are on; at
  the first or last one the picture springs back instead of wrapping around.
- **Your own groups:** **+** next to *Groups* in the sidebar, then drag a connection onto a group or use its
  ⋯ menu. Grouped connections stay in *All connections*, unless you right-click the group and hide it there.
- The remote resolution follows the window size. Text and icons on the remote Windows are scaled to match
  the Mac screen (200 % on Retina); change it under **Display** in the session bar or in Settings. Lost
  connections reconnect by themselves.
- Saved connections in a library (tiles or list, favourites, recent, search) and credential profiles.
  Uses the **same JSON format** as the Windows app and can import its files: **⋯ > Import from the Windows app**.
- English and Turkish, light and dark appearance. No telemetry.

## Keyboard shortcuts and gestures

| Action | Shortcut |
| --- | --- |
| Full screen on / off | ⌃⌘F |
| Previous / next session | ⌃⌘← / ⌃⌘→ |
| Switch session in full screen | Two-finger horizontal swipe on the trackpad (with two or more open sessions) |
| Copy / paste on the remote computer | ⌘C / ⌘V (sent as Ctrl+C / Ctrl+V) |

The two-finger swipe has not yet been verified on a wide range of trackpads or with every macOS gesture setting.

## Requirements

- macOS 12 (Monterey) or later.
- Apple silicon (`osx-arm64`) or Intel (`osx-x64`).

## Install a build

These steps apply to a zip you built yourself or, once published, to a macOS release.

1. Unzip `RDPManager-<version>-osx-arm64.zip` (Apple silicon) or `RDPManager-<version>-osx-x64.zip` (Intel).
2. Move **RDP Manager.app** to *Applications*.
3. First launch: the app is **ad-hoc signed**, which is not the same as a Developer ID signature, and it is
   **not notarized** by Apple. macOS therefore stops the first double-click ("Apple could not verify...").
   If you trust the source of the zip, click **Done**, open *System Settings > Privacy & Security*, scroll
   down and click **Open Anyway** next to RDP Manager. You only do this once.

If macOS still refuses to open it, see [Troubleshooting](docs/TROUBLESHOOTING.md#macos-gatekeeper). Do not turn off Gatekeeper for the whole system.

## Security and privacy

- Passwords are stored only in the **macOS Keychain** (service **RDP Manager**), never in the app's files.
  Items are readable only while the Mac is unlocked and stay on this Mac (no iCloud Keychain sync).
- Server certificates are checked. A certificate you accept is remembered; a **changed** certificate is
  always shown to you before connecting. Only TLS and NLA are used; the old RDP security layer is off.
- The app's data folders are readable only by your macOS user.
- Files copied from a remote computer are kept in a local cache for up to one day.

What is stored where: [docs/PRIVACY.md](docs/PRIVACY.md). Reporting a vulnerability: [SECURITY.md](SECURITY.md).

## Data

| What | Where |
| --- | --- |
| Connections, profiles (without passwords), settings, groups | `~/Library/Application Support/RdpManager/` (`connections.json`, `profiles.json`, `settings.json`) |
| Logs (kept 30 days) | `~/Library/Application Support/RdpManager/logs/` |
| Files copied from the remote computer | `~/Library/Caches/RdpManager/Clipboard/` (removed after one day) |
| Accepted server certificates | FreeRDP's certificate store in `~/.config/freerdp/` |
| Passwords | Keychain, service **RDP Manager**, account `TERMSRV/<server>` or `RdpManager/Profil/<id>` |

Passwords saved by the Windows app stay in Windows Credential Manager; they are not imported. Save them again on the Mac if you want.

## Differences from the Windows app

| Windows app | macOS app |
| --- | --- |
| Remote Desktop ActiveX control built into Windows | Built-in FreeRDP engine |
| Three-finger swipe and edge arrows in full screen | Two-finger swipe, the top bar or ⌃⌘← / ⌃⌘→ |
| Screenshot thumbnails on the tiles, in-app screenshot | Not available. Tiles show a colour and the connection's initial. |
| Printer redirection | Not available |
| Clipboard redirection by the Windows RDP control | Text and file clipboard implemented in the app |
| Optional updates from a network folder, start-up logo | Not included |
| No groups | User-defined groups |

## Known limitations

- No public release, no Developer ID signature and no Apple notarization yet.
- No printer, drive or smart-card redirection. Remote audio is not documented or verified yet.
- One session cannot span several displays.

## Building from source

On a Mac with the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), the Xcode command line
tools and `brew install cmake ninja pkgconf` (OpenSSL is built from source by the script):

```sh
git clone https://github.com/erinowww/rdp-manager.git
cd rdp-manager
mac/native/build-native.sh osx-arm64   # RDP engine: FreeRDP (static) + bridge -> mac/native/out/
mac/build-app.sh osx-arm64             # -> mac/dist/RDPManager-<version>-osx-arm64.zip
dotnet test mac/RdpManager.Mac.sln
```

Use `osx-x64` for Intel Macs. The first engine build downloads and compiles FreeRDP and OpenSSL and takes several minutes.
Developer notes (layout, shared code, CI, testing without a Mac): [mac/README.md](mac/README.md).

The UI uses [Avalonia](https://avaloniaui.net/) (MIT) and the RDP engine is FreeRDP (Apache-2.0); see
[mac/THIRD-PARTY-NOTICES.md](mac/THIRD-PARTY-NOTICES.md).
