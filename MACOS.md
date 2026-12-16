<p align="center">
  <img src="src/RdpManager/Assets/logo.png" width="88" alt="RDP Manager logo">
</p>

<h1 align="center">RDP Manager for macOS</h1>

<p align="center">
  Remote Desktop to Windows from your Mac, many sessions in one window. Apple silicon and Intel, macOS 12+.<br>
  <a href="README.md">Overview</a> &nbsp;·&nbsp; <a href="WINDOWS.md">Windows</a> &nbsp;·&nbsp; <b>macOS</b> &nbsp;|&nbsp; <b>🇬🇧 English</b> · <a href="MACOS.tr.md">🇹🇷 Türkçe</a>
</p>

<p align="center">
  <a href="https://github.com/erinowww/rdp-manager/releases/latest"><img src="https://img.shields.io/badge/Download-macOS%20app-000000?style=for-the-badge&logo=apple&logoColor=white" alt="Download the latest macOS release"></a>
</p>

<p align="center"><img src="docs/media/mac-demo-en.gif" width="820" alt="RDP Manager on macOS: library, groups, full screen and sliding between sessions (sample test servers)"></p>
<p align="center"><sub>Recorded with sample connections and made-up test servers.</sub></p>

> **Status: 1.0.10.** Used daily on an Apple silicon Mac; built and tested for Apple silicon and Intel.
> Please report what you find in the issues.

## What it does

- Connects to Windows computers and servers **by itself**, with a built-in Remote Desktop engine
  ([FreeRDP](https://github.com/FreeRDP/FreeRDP)). No other app is needed.
- Sessions open **inside the RDP Manager window**. Keep several connected and switch between them from
  the sidebar; full screen with ⌃⌘F.
- **Clipboard in both directions**, text and files (e.g. an Excel file or a whole folder): copy on the Mac and
  paste on the server, or the other way round. ⌘C / ⌘V work on the remote side too (Command acts as Ctrl there).
- **Full screen like Windows App:** move the pointer to the top edge for a bar with every open session; swipe
  left or right with two fingers on the trackpad (or ⌃⌘← / ⌃⌘→) and the desktops slide. A short label shows
  which session you are on; at the first or last one the picture springs back instead of wrapping around.
- **Your own groups:** **+** next to *Groups* in the sidebar, drag a connection onto a group or use its ⋯ menu.
  Grouped connections stay in *All connections*, unless you right-click the group and hide it there.
- The remote resolution follows the window size, so the picture stays sharp. Text and icons on the remote
  Windows are scaled to match the Mac screen (200% on Retina); change it under **Display** in the session bar
  or in Settings. Lost connections reconnect by themselves.
- Passwords only in the **macOS Keychain**, never in the app's files; credential profiles as on Windows.
  Keychain items are readable only while the Mac is unlocked and never leave it (no iCloud sync).
  Server certificates are checked and remembered; a changed certificate is always shown to you before
  connecting. TLS/NLA only (the old RDP security layer is off). App data folders are readable by you only.
- Saved connections in a modern library (tiles or list, favorites, recent, search). Reads and writes
  the **same JSON files** as the Windows app and can import them: **⋯ > Import from the Windows app**.
- English and Turkish, light and dark appearance. No telemetry.

## Requirements

- macOS 12 (Monterey) or later, Apple silicon or Intel.

## Install

1. Download `RDPManager-<version>-osx-arm64.zip` (Apple silicon: M1/M2/M3/M4) or
   `RDPManager-<version>-osx-x64.zip` (Intel) and unzip it.
2. Move **RDP Manager.app** to *Applications*.
3. First launch: the app is ad-hoc signed but not notarized by Apple, so macOS stops the first
   double-click ("Apple could not verify..."). Click **Done**, then open *System Settings > Privacy &
   Security*, scroll down and click **Open Anyway** next to RDP Manager. On macOS 14 and earlier,
   right-click the app > **Open** > **Open** also works. You only do this once.

   If macOS still refuses, remove the download flag in Terminal and open it again:

   ```sh
   xattr -cr "/Applications/RDP Manager.app"
   ```

## Differences from the Windows app

| Windows app | macOS app |
| --- | --- |
| Three-finger swipe between sessions | Two-finger swipe in full screen, the top bar or ⌃⌘← / ⌃⌘→. |
| Screenshot thumbnails on the tiles, in-app screenshot | Not yet. Tiles show a color and the connection's initial. |
| Printer redirection, sound | Sound plays on the Mac. Printers are not redirected yet. |
| Update check from a shared folder, start-up logo | Not included. |

Passwords saved on Windows stay in Windows Credential Manager; after an import, save them again on the Mac if you want.

## Data

`~/Library/Application Support/RdpManager/` (`connections.json`, `profiles.json`, `settings.json`, `logs/`).
Keychain items: service **RDP Manager**, account `TERMSRV/<server>` or `RdpManager/Profil/<id>`.

## Building from source

On a Mac with the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), Xcode command line
tools and `brew install cmake ninja pkgconf` (OpenSSL is built from source by the script):

```sh
mac/native/build-native.sh osx-arm64   # RDP engine: FreeRDP (static) + bridge -> mac/native/out/
mac/build-app.sh osx-arm64             # -> mac/dist/RDPManager-<version>-osx-arm64.zip
dotnet test mac/RdpManager.Mac.sln
```

Use `osx-x64` for Intel Macs. `build-native.sh linux-x64` builds the same engine on Linux for development.

The UI uses [Avalonia](https://avaloniaui.net/) (MIT), the RDP engine is FreeRDP (Apache-2.0); see
[mac/THIRD-PARTY-NOTICES.md](mac/THIRD-PARTY-NOTICES.md). Platform-neutral code (storage, settings, profiles,
interface text) is compiled in from `src/RdpManager` as links,
so both apps keep the same file format. CI: `.github/workflows/mac.yml` (runs only for `mac/` and
those shared files).

---

Developer notes for this folder: [mac/README.md](mac/README.md).
