# Changelog

All notable changes to this project are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

Changes on `main` that are not in a public release yet. Windows entries will go into the next Windows release (after 1.4.0). The macOS app has not been released yet; its version in the source code is 1.0.10.

### Added
- **macOS:** RDP Manager for macOS in `mac/` (Avalonia UI, built-in FreeRDP engine, macOS 12+, Apple silicon and Intel). Sessions inside the app window, full screen with a session bar, two-finger swipe and ⌃⌘← / ⌃⌘→ between sessions, two-way text and file clipboard, user-defined groups, passwords in the macOS Keychain, certificate pinning on first use, import of the Windows app's data files. Built and smoke-tested by the new `mac.yml` workflow. See [MACOS.md](MACOS.md).
- **Windows:** full screen edge arrows. Rest the mouse on the left or right edge and an arrow slides in with the name and position of the open session on that side; click it to slide there without disconnecting anything. The arrow comes back after the slide, so several clicks walk through the sessions. Only the middle of each edge reacts, and not while a mouse button is held. Can be turned off in Settings.
- **Windows:** edge arrows with several monitors: where another monitor continues past the left or right edge, the cursor no longer has to stop on the last pixels. A wider zone shows a small half-circle at the edge, and resting there slides the arrow in.
- **Windows:** Display menu (session toolbar and full-screen bar): text and icon size on the remote Windows. Automatic follows this computer's display scale (for example 150 % on a laptop set to 150 %), or pick 100-300 %. 50 % and 75 % zoom out: a larger desktop is sent and shrunk to fit, so more fits on screen. Applies to open sessions at once and is remembered.
- **Windows:** `RDPMANAGER_CAPTURE_OVERLAYS=1` lets screen recordings include the full-screen bar and the edge arrows (they are left out of screenshots by default).
- **Documentation:** README split into an overview and one page per app: [WINDOWS.md](WINDOWS.md) and [MACOS.md](MACOS.md) (Turkish: `WINDOWS.tr.md`, `MACOS.tr.md`), with English and Turkish demos. New privacy, release, architecture, troubleshooting and FAQ documents; issue and pull request templates cover both platforms.

### Fixed
- **macOS, security:** a malicious server could get past the 2 GB limit on files copied from the remote computer (overflowing size total, or more data than announced) and fill the disk; it could also make the app reserve up to 4 GB of memory when reading files you copied, or put the clipboard cache folder on the pasteboard with a `..` name. All rejected now.
- **macOS, security:** imported connection files no longer turn on *Ignore certificate warning*.
- **Both:** `null` entries in `connections.json` or `profiles.json` no longer crash the app.
- **Both:** deleting a connection no longer deletes the saved password of another connection to the same computer.
- **Windows:** Turkish headings (for example *Bağlantılar* on the home page) were drawn in a different font from the English ones; headings now use Segoe UI in both languages.
- **Windows:** after switching sessions, the keyboard goes to the session that is shown.
- **Windows:** Windows shortcuts (Win, Win+R, Alt+Tab ...) go to the remote computer whenever you are working in a session. Before, they went to the remote computer only for connections set to open in full screen.

## [1.4.0] - 2026-12-14

First public release on GitHub. Windows only.

### 1.3.2 compared with 1.4.0

| Area | 1.3.2 (before) | 1.4.0 (now) |
| --- | --- | --- |
| Interface language | Turkish only | English and Turkish; follows the Windows language (Turkish Windows: Turkish, otherwise English) and can be changed in Settings |
| Switching sessions | Sidebar and full-screen bar | Also a three-finger swipe on a Precision Touchpad (left: next, right: previous) |
| Black frames when switching | Sliding back to a session that was covered by a newly opened connection could slide an empty (black) frame | The outgoing session's last frame is kept; without any picture the switch is instant; the RDP window is asked to repaint as soon as it is shown |
| Data files from other versions | Fields the app did not know were dropped on the next save | Unknown fields in `connections.json`, `profiles.json` and `settings.json` are kept |
| Before an update | No copy of the data | `connections.json`, `profiles.json` and `settings.json` are backed up to `backups\` (five newest kept) |
| Update integrity | The exe in the update folder was installed without checking it | `release.ps1` stores the exe's SHA-256 in `version.json`; the app refuses an update that doesn't match (older `version.json` files still work) |
| Saving settings and profiles | `settings.json` and `profiles.json` were overwritten in place; a crash while saving could leave a broken file | Written atomically, like `connections.json` |
| Corrupt `connections.json` | The app could fail to start if the file was corrupt and its backup couldn't be written | The app starts, logs the problem and leaves the corrupt file untouched |
| Closed sessions | Event handlers stayed attached to the RDP control | Detached when the session is disposed |
| "Open in separate window" | Kept a process handle per launch | Handle released immediately; mstsc keeps running |
| Generated `.rdp` files | A line break in a hand-edited host or user name could add extra settings | Control characters are removed |
| Publishing with `release.ps1` | Published even if the exe version couldn't be read | Stops with an error |
| Measuring performance | No built-in way | Opt-in perf log (`RDPMANAGER_PERFLOG=1`) and `tools/Measure-RdpManager.ps1` with scenarios, CSV and Markdown reports |
| Automated tests | None | 109 unit tests (storage, JSON compatibility, backups, languages, swipe recognition, `.rdp` generation, update logic, versions, logging) |
| Builds and releases | Built by hand with `build.cmd` | GitHub Actions builds and tests every change; releases get the exe and `SHA256SUMS.txt` attached automatically |
| Documentation | Turkish README | English and Turkish README, security policy, contribution guide, roadmap, changelog, performance/testing/compatibility/update docs, issue and PR templates |

Unchanged: the look of the interface, the slide animation, the full-screen bar, your data in `%APPDATA%\RdpManager` and the network-folder update flow.

### Added

- English interface. All texts live in `src/RdpManager/Localization/<language>.json`; a missing translation falls back to English. Language option in Settings (System, English, Türkçe); the choice is saved in `settings.json`.
- Three-finger touchpad swipe between open sessions, read through Raw Input only while RDP Manager is the active window. Can be turned off in Settings.
- Unknown JSON fields are preserved in all three data files.
- Automatic backup of the data files before an update is installed (`%APPDATA%\RdpManager\backups`).
- Update integrity check: `release.ps1` writes the SHA-256 of the published exe into `version.json`, and the app refuses to install an update whose hash does not match. Older `version.json` files without a hash keep working.
- Opt-in perf log: start with `RDPMANAGER_PERFLOG=1` to log switch times, swipes and session counts. Off by default.
- `tools/Measure-RdpManager.ps1`: memory, CPU, handles, GDI/USER objects, threads and session count per sample; switch times from the perf log; scenarios (idle, 1/5/10/20 sessions, max tested, long run, connect/disconnect churn); CSV and Markdown output. Turkish guide in `docs/OLCUM-REHBERI.md`.
- Unit test project (`tests/RdpManager.Tests`) and GitHub Actions workflows for build, tests and releases (portable exe with `SHA256SUMS.txt`).
- English documentation, contribution guide, security policy, code of conduct, issue and pull request templates.

### Changed

- Session switching keeps a picture of every session it leaves and repaints the target right after showing it.
- `settings.json` and `profiles.json` are now written atomically, like `connections.json`, so a crash during saving cannot leave a truncated file.
- `.rdp` files generated for "Open in separate window" strip control characters from the host and user name.
- The in-app session log line shows the effective user name when a credential profile is used.
- `release.ps1` stops with an error if it cannot read the exe version.
- Exe description is now in English. GitHub Actions use current major versions of the official actions.

### Fixed

- Sliding back to a session that had been covered by a newly opened connection showed an empty (black) frame during the slide.
- The app could fail to start if `connections.json` was corrupt and its backup copy could not be written.
- Event handlers of closed RDP sessions were not detached from the ActiveX control.
- A process handle was kept for every "Open in separate window (mstsc)" launch.

## [1.3.2] - 2026-12-14

Initial import of the source code to GitHub. Earlier versions were developed privately; their history is not part of this repository.

Features in this version:

- In-app RDP sessions using the Windows RDP control; several sessions open at the same time.
- Full-screen mode with an auto-hiding session bar and animated sliding transitions between sessions, without disconnecting them.
- Tile view with last-session thumbnails and list view; search; favourites; light and dark theme following Windows.
- Credential profiles; passwords stored only in Windows Credential Manager.
- Clipboard and printer redirection; screenshot of the remote desktop only.
- Automatic reconnect; optional "Open in separate window (mstsc)".
- Approval-based updates from a network folder (`release.ps1`).
- Portable single-file exe, no administrator rights.

[Unreleased]: https://github.com/erinowww/rdp-manager/compare/v1.4.0...HEAD
[1.4.0]: https://github.com/erinowww/rdp-manager/compare/4bed34a...v1.4.0
[1.3.2]: https://github.com/erinowww/rdp-manager/tree/4bed34a
