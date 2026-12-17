# Compatibility (Windows app)

This page covers the Windows app. macOS requirements and limitations are on the [macOS page](../MACOS.md).

## Supported

| Component | Requirement |
| --------- | ----------- |
| Operating system | Windows 10 or Windows 11, 64-bit (x64). The manifest declares Windows 10/11 compatibility. |
| .NET | None to install: the release exe is self-contained (.NET 8 runtime inside). Building from source needs the .NET 8 SDK. |
| Remote Desktop client | The RDP ActiveX control built into Windows (`mstscax.dll`, "Microsoft RDP Client Control"). No separate install. |
| Permissions | Standard user. No administrator rights (`asInvoker`). |
| Remote servers | Anything that accepts standard RDP connections with Network Level Authentication (CredSSP), e.g. Windows Server and Windows Pro/Enterprise with Remote Desktop enabled. |

## Not supported or untested

| Item | Status |
| ---- | ------ |
| Windows on ARM64 | Not built. The x64 exe may run under emulation; untested. |
| Windows 7 / 8.1 | Not supported (.NET 8 does not support them). |
| Windows Server as the client OS | Expected to work (same RDP control), untested. |
| RD Gateway | The app has no gateway settings. Use "Open in separate window (mstsc)" and edit the generated `.rdp` file, or connect over VPN. |
| Spanning multiple monitors with one session | Not supported (`use multimon:i:0`). See the roadmap. |
| Three-finger swipe on touchpads that are not Precision Touchpads | Not supported: the swipe reads Precision Touchpad (HID digitizer) reports. Older touchpads with vendor drivers do not send them. |
| Three-finger swipe on real hardware | Implemented in 1.4.0 and covered by unit tests with synthetic touchpad data; not yet verified on a range of physical touchpads. Please report results. |
| Smart card / Windows Hello for the remote login | Untested. |
| macOS | The Windows app does not run on macOS. A separate macOS app exists: see [MACOS.md](../MACOS.md). |
| Linux | Not supported. The Windows project only compiles there. |

## Interface language

English and Turkish. On first start the app follows the Windows display language: Turkish Windows gets Turkish, any other language gets English. **Settings > Language** overrides this (System, English, Türkçe) and the choice is saved in `settings.json` as `Language` (`""` = System). Messages that come from Windows itself (for example RDP connection errors and the Yes/No buttons of message boxes) are in the Windows language.

## Three-finger swipe

- Needs a Windows Precision Touchpad (Settings shows "Your PC has a precision touchpad").
- Windows reacts to three-finger swipes itself (switch apps or desktops). Set Windows 11 **Settings > Bluetooth & devices > Touchpad > Three-finger gestures > Swipes** (Windows 10: **Settings > Devices > Touchpad**) to **Nothing** so that only RDP Manager reacts.
- The swipe is read only while RDP Manager is the active window. It can be turned off in **Settings**.

## Display scaling (DPI)

- The app is a WPF app and renders sharply at any scaling level.
- The remote session's resolution is matched to the size of the session area in physical pixels.
- **1.4.0:** the remote scale factor is fixed at 100 %, so text on the remote desktop can look small on high-DPI screens.
- **Next release (on `main`):** the **Display** menu sets the remote scale automatically from this computer's display scale or to 100-300 %, and adds 75 % / 50 % zoom out.

## Security software and SmartScreen

- The exe is not code-signed yet. Windows SmartScreen may show "Windows protected your PC" for a downloaded copy: choose **More info > Run anyway**, or unblock the file in its Properties. Verify the SHA-256 checksum from the release first.
- On first start, a few native .NET/WPF components are extracted to `%TEMP%\.net\RDPManager`. Some application-control policies block execution from `%TEMP%`; in that case set `DOTNET_BUNDLE_EXTRACT_BASE_DIR` to an allowed folder.

## Data compatibility

User data lives in `%APPDATA%\RdpManager` (`connections.json`, `profiles.json`, `settings.json`, `thumbs\`, `logs\`, `rdp\`, `backups\`).

- Newer versions read files written by older versions (tested with the 1.3.2 format); missing fields get defaults.
- **Unknown fields are kept.** Since 1.4.0, fields the running version does not know (for example from a newer or a development build) are written back unchanged when the file is saved.
- **Backups before updates.** Before a network-folder update replaces the exe, the three JSON files are copied to `backups\<time>-before-<version>\`; the five newest backups are kept. See [UPDATES.md](UPDATES.md#restoring-data-from-a-backup).
- A corrupt `connections.json` is copied aside (`connections.json.bozuk-<time>`) and left untouched; a corrupt `settings.json` or `profiles.json` falls back to defaults.
- Downgrading is not tested. Thanks to unknown-field preservation an older 1.4.x build does not drop newer fields, but older builds (1.3.2) do.

## Reporting compatibility results

If you tested a configuration that is listed as untested, please open an issue with the bug template (even if it works) so this page can be updated.
