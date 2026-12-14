# Changelog

All notable changes to this project are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.4.0] - not released yet

First release prepared for public distribution on GitHub.

### Added

- Update integrity check: `release.ps1` writes the SHA-256 of the published exe into `version.json`, and the app refuses to install an update whose hash does not match. Older `version.json` files without a hash keep working.
- Opt-in performance log: start with `RDPMANAGER_PERFLOG=1` to log how long each session switch takes. Off by default.
- `tools/Measure-RdpManager.ps1` to record memory, CPU, handle and GDI usage to CSV.
- Unit test project (`tests/RdpManager.Tests`) and GitHub Actions workflows for build, tests and releases (portable exe with `SHA256SUMS.txt`).
- English documentation, contribution guide, security policy, code of conduct, issue and pull request templates.

### Changed

- `settings.json` and `profiles.json` are now written atomically, like `connections.json`, so a crash during saving cannot leave a truncated file.
- `.rdp` files generated for "Open in separate window" strip control characters from the host and user name.
- The in-app session log line shows the effective user name when a credential profile is used.
- `release.ps1` stops with an error if it cannot read the exe version.
- Exe description is now in English.

### Fixed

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
[1.4.0]: https://github.com/erinowww/rdp-manager/compare/pre-oss-snapshot...v1.4.0
[1.3.2]: https://github.com/erinowww/rdp-manager/tree/pre-oss-snapshot
