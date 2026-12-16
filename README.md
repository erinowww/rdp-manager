<p align="center">
  <img src="src/RdpManager/Assets/logo.png" width="104" alt="RDP Manager logo">
</p>

<h1 align="center">RDP Manager</h1>

<p align="center">
  <b>Many Remote Desktop sessions. One window. No disconnects.</b><br>
  A lightweight, open-source RDP manager for Windows and macOS.
</p>

<p align="center">
  <a href="https://github.com/erinowww/rdp-manager/releases/latest"><img src="https://img.shields.io/github/v/release/erinowww/rdp-manager?sort=semver&label=release" alt="Latest release"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/build.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/build.yml/badge.svg?branch=main" alt="Build"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/test.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/test.yml/badge.svg?branch=main" alt="Tests"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/erinowww/rdp-manager" alt="MIT License"></a>
</p>

<p align="center">
  <b>🇬🇧 English</b> &nbsp;|&nbsp; <a href="README.tr.md">🇹🇷 Türkçe</a>
</p>

## Choose your platform

<table>
  <tr>
    <th width="50%"><a href="WINDOWS.md">🪟 Windows</a></th>
    <th width="50%"><a href="MACOS.md">🍎 macOS</a></th>
  </tr>
  <tr>
    <td align="center"><a href="WINDOWS.md"><img src="docs/media/windows-demo.gif" width="400" alt="RDP Manager for Windows: full screen and edge arrows sliding between sessions"></a></td>
    <td align="center"><a href="MACOS.md"><img src="docs/media/mac-demo-en.gif" width="400" alt="RDP Manager for macOS: groups and two-finger switching between full-screen sessions"></a></td>
  </tr>
  <tr>
    <td>Windows 10 and 11, 64-bit. One portable exe that uses the Remote Desktop engine built into Windows. Edge arrows, top bar and three-finger swipe in full screen, Display menu with zoom out.<br><br><b><a href="WINDOWS.md">Windows page: features, download, quick start</a></b></td>
    <td>macOS 12+, Apple silicon and Intel. Its own built-in RDP engine (FreeRDP), two-finger swipe in full screen, text and file clipboard both ways, your own groups.<br><br><b><a href="MACOS.md">macOS page: features, download, install</a></b></td>
  </tr>
</table>

<p align="center"><a href="https://github.com/erinowww/rdp-manager/releases/latest"><img src="https://img.shields.io/badge/Download-Latest%20Release-0078D4?style=for-the-badge&logo=github&logoColor=white" alt="Download the latest release"></a></p>

<p align="center"><sub>Both demos were recorded with the real apps and made-up test servers.</sub></p>

## Why

If you look after several Windows servers, you know the routine: one `mstsc` window per server, a crowded taskbar and passwords typed again and again. RDP Manager keeps your saved connections in one place and opens them **inside one window**. Every session stays connected in the background, so switching to another server is instant and nothing on the remote side is interrupted.

## Both apps

| | |
| --- | --- |
| **Multi-session** | Keep many servers connected at once; switching never disconnects anyone. |
| **Seamless full-screen switching** | Slide between full-screen sessions without reconnecting. |
| **Secure** | Passwords only in Windows Credential Manager or the macOS Keychain, never in the app's files. Server certificates are checked. |
| **No telemetry** | The apps make no internet connections of their own. |
| **English and Turkish** | Change the language any time in Settings. |
| **Same data format** | The macOS app can import the Windows app's saved connections. |
| **Open source** | MIT licensed. |

Security policy and how to report a vulnerability: [SECURITY.md](SECURITY.md).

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
| [WINDOWS.md](WINDOWS.md) / [MACOS.md](MACOS.md) | Each app: features, download, install, building |

## Contributing

Bug reports, translations, ideas and pull requests are welcome. Please read [CONTRIBUTING.md](CONTRIBUTING.md) first. **Never include real server addresses, user names or passwords in issues or screenshots.**

[Report a bug](https://github.com/erinowww/rdp-manager/issues/new?template=bug_report.yml) · [Request a feature](https://github.com/erinowww/rdp-manager/issues/new?template=feature_request.yml) · [Report a performance problem](https://github.com/erinowww/rdp-manager/issues/new?template=performance_issue.yml)

This project follows the [Contributor Covenant](CODE_OF_CONDUCT.md).

## License

[MIT](LICENSE) © 2026 erinowww

RDP Manager uses the Remote Desktop ActiveX control that is part of Microsoft Windows. It is not affiliated with or endorsed by Microsoft.
