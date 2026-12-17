<p align="center">
  <img src="src/RdpManager/Assets/logo.png" width="104" alt="RDP Manager logo">
</p>

<h1 align="center">RDP Manager</h1>

<p align="center">
  <b>Many Remote Desktop sessions. One window. No disconnects.</b><br>
  An open-source RDP connection manager for Windows and macOS.
</p>

<p align="center">
  <a href="https://github.com/erinowww/rdp-manager/releases"><img src="https://img.shields.io/github/v/release/erinowww/rdp-manager?sort=semver&label=release" alt="Latest release"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/build.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/build.yml/badge.svg?branch=main" alt="Windows build status"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/test.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/test.yml/badge.svg?branch=main" alt="Windows test status"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/mac.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/mac.yml/badge.svg?branch=main" alt="macOS build and test status"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/erinowww/rdp-manager" alt="MIT License"></a>
</p>

<p align="center">
  <b>🇬🇧 English</b> &nbsp;|&nbsp; <a href="README.tr.md">🇹🇷 Türkçe</a>
</p>

RDP Manager keeps your saved Remote Desktop connections in one place and opens them **inside one window**. Every session stays connected in the background, so you can switch between servers without reconnecting. It is meant for administrators, developers and support staff who work on several Windows computers or servers at the same time.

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
    <td>Windows 10 and 11, x64. A portable exe that uses the Remote Desktop engine built into Windows.<br><br><b>Download:</b> <a href="https://github.com/erinowww/rdp-manager/releases/tag/v1.4.0">version 1.4.0</a> (portable exe + SHA-256 checksum)<br><br><b><a href="WINDOWS.md">Windows page: features, download, quick start</a></b></td>
    <td>macOS 12 or later, Apple silicon and Intel. Its own built-in RDP engine (FreeRDP).<br><br><b>Download:</b> no public release yet. <a href="MACOS.md#building-from-source">Build from source</a>.<br><br><b><a href="MACOS.md">macOS page: features, status, building</a></b></td>
  </tr>
</table>

<p align="center"><sub>Both demos were recorded from the source code on <code>main</code>, with sample connections and made-up test servers. The Windows demo shows features that are not in the 1.4.0 download yet (see below).</sub></p>

## Released and in development

| | Windows | macOS |
| --- | --- | --- |
| Latest public release | [1.4.0](https://github.com/erinowww/rdp-manager/releases/tag/v1.4.0) (2026-12-14) | None yet |
| Version in the source code (`main`) | 1.4.0 plus unreleased changes | 1.0.10 |
| Not in a release yet | Edge arrows, **Display** menu (remote scaling and zoom out), security fixes. See [CHANGELOG.md](CHANGELOG.md#unreleased). | The whole app |

## Features

| | Windows | macOS |
| --- | :---: | :---: |
| Several sessions open at once, switching without disconnecting | ✓ | ✓ |
| Full screen with a session bar and sliding transitions | ✓ | ✓ |
| Touchpad gesture to switch sessions in full screen | Three fingers | Two fingers |
| Passwords only in the operating system's credential store | Windows Credential Manager | macOS Keychain |
| Credential profiles, favourites, search | ✓ | ✓ |
| Session thumbnails on the tiles | ✓ | — |
| Clipboard | Redirection by the Windows RDP control | Text and files, both directions |
| Printer redirection | ✓ | — |
| User-defined groups | — | ✓ |
| English and Turkish interface, light and dark theme | ✓ | ✓ |
| Optional team updates from a network folder | ✓ | — |

Neither app sends telemetry or contacts an update server on the internet. Details per platform are on the [Windows](WINDOWS.md) and [macOS](MACOS.md) pages.

## Security and privacy

- Passwords are stored only in Windows Credential Manager or the macOS Keychain, never in the app's JSON files or logs.
- Connection names, server addresses and user names are stored as plain JSON in your user profile. Logs and (on Windows) session thumbnails are also stored locally.
- No telemetry or analytics. The apps connect only to the servers you open and, on Windows, to the update folder you configure.
- Release files come with SHA-256 checksums. The Windows exe is not code-signed and the macOS app is not notarized yet.

What is stored where: [docs/PRIVACY.md](docs/PRIVACY.md). Reporting a vulnerability: [SECURITY.md](SECURITY.md).

## Documentation

| For users | For contributors |
| --- | --- |
| [Windows](WINDOWS.md) and [macOS](MACOS.md) pages | [CONTRIBUTING.md](CONTRIBUTING.md): setup, building, tests, pull requests |
| [FAQ](docs/FAQ.md) | [Architecture](docs/ARCHITECTURE.md) |
| [Troubleshooting](docs/TROUBLESHOOTING.md) | [Testing](docs/TESTING.md) and [performance measurement](docs/PERFORMANCE.md) |
| [Privacy](docs/PRIVACY.md) and [security policy](SECURITY.md) | [Releasing](RELEASING.md) |
| [Compatibility](docs/COMPATIBILITY.md) (Windows) | [Roadmap](ROADMAP.md) and [changelog](CHANGELOG.md) |
| [Network-folder updates](docs/UPDATES.md) (Windows) | [Maintainers](MAINTAINERS.md) |

## Contributing and support

Bug reports, translations, documentation fixes and pull requests are welcome. Please read [CONTRIBUTING.md](CONTRIBUTING.md) first. **Never include real server addresses, user names, passwords or unredacted screenshots and logs in issues.**

[Report a bug](https://github.com/erinowww/rdp-manager/issues/new?template=bug_report.yml) · [Request a feature](https://github.com/erinowww/rdp-manager/issues/new?template=feature_request.yml) · [Report a performance problem](https://github.com/erinowww/rdp-manager/issues/new?template=performance_issue.yml)

RDP Manager is maintained by one person in their spare time; see [MAINTAINERS.md](MAINTAINERS.md) for what to expect. This project follows the [Contributor Covenant](CODE_OF_CONDUCT.md).

## License

[MIT](LICENSE) © 2026 erinowww

The Windows app uses the Remote Desktop ActiveX control that is part of Microsoft Windows. The macOS app uses [FreeRDP](https://github.com/FreeRDP/FreeRDP) and [Avalonia](https://avaloniaui.net/); see [mac/THIRD-PARTY-NOTICES.md](mac/THIRD-PARTY-NOTICES.md). RDP Manager is not affiliated with or endorsed by Microsoft or Apple.
