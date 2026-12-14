# Changelog

All notable changes to this project are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.4.0] - not released yet

First release prepared for public distribution on GitHub.

### 1.3.2 compared with 1.4.0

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
