# Roadmap

The current priority is **stability and dependable releases for both apps**, not a long list of new features. Items below are plans, not promises; their order may change based on feedback. Comment on or upvote the related issue if something matters to you.

What has already shipped is recorded in [CHANGELOG.md](CHANGELOG.md).

## Available in public releases

**Windows 1.4.0** ([release](https://github.com/erinowww/rdp-manager/releases/tag/v1.4.0)): in-app sessions with several connections open at once, animated switching without disconnecting, full screen with an auto-hiding session bar, three-finger touchpad swipe, tile and list views with thumbnails, search, favourites, credential profiles, passwords in Windows Credential Manager, light/dark theme, English and Turkish interface, clipboard and printer redirection, remote-only screenshots, automatic reconnect, network-folder updates with SHA-256 verification and a data backup before each update, preservation of unknown fields in the data files.

**macOS:** no public release yet.

## Implemented but unreleased

These are on `main` and will be part of the next release of each app.

| Item | Windows | macOS |
| --- | --- | --- |
| Edge arrows in full screen, including the multi-monitor hint | On `main` | — (uses two-finger swipe and ⌃⌘← / ⌃⌘→) |
| Remote display scaling that follows the local screen (**Display** menu) | On `main`, with 75 % / 50 % zoom out | On `main` (no zoom out) |
| Windows shortcuts sent to the remote computer in windowed sessions too | On `main` | — |
| Security fixes listed under *Unreleased* in the changelog | On `main` | On `main` |
| The macOS app (built-in FreeRDP engine, two-way text and file clipboard, groups, Keychain storage, import from the Windows app) | — | On `main`, version 1.0.10 |

## Planned

| Item | Platform | Notes |
| ---- | -------- | ----- |
| First public macOS release | macOS | No date yet. Zips for Apple silicon and Intel with SHA-256 checksums, released under its own tag (see [RELEASING.md](RELEASING.md)). |
| More interface languages | Both | The mechanism is in place (`Localization/<language>.json`); translations are welcome, see [CONTRIBUTING.md](CONTRIBUTING.md). |
| Option to turn off session thumbnails | Windows | Privacy: thumbnails are stored as JPEG files and may show remote screen content. |
| Folders for connections, with drag and drop | Windows | The macOS app already has user-defined groups. Sub-folders later. |
| Import `.rdp` files | Both | Read address, port, user name and display options. Never import passwords. |
| Export and import without passwords | Both | A JSON file with no secrets (automatic local backups already exist). |
| Keyboard shortcuts for the app | Windows | Next/previous session, new connection, leave full screen; must not collide with shortcuts passed to the remote computer. The macOS app has ⌃⌘F and ⌃⌘← / ⌃⌘→. |
| Separate passwords for connections to the same host | Windows, macOS | Passwords are keyed by host (`TERMSRV/<host>`), so two saved connections to the same host with different users share one stored password. |

## Under consideration

| Item | Platform | Notes |
| ---- | -------- | ----- |
| Swipe tuning | Both | Adjustable swipe distance and other finger counts, based on feedback from different touchpads. |
| Connection tags | Both | Filter and search by tag. |
| Code-signed Windows releases | Windows | Removes SmartScreen warnings; needs a certificate (for example from a free OSS signing program). |
| Developer ID signing and notarization | macOS | Removes the Gatekeeper "Open Anyway" step; needs an Apple Developer account. |
| WinGet / Homebrew packages | Windows / macOS | After signed releases are available. |
| Optional update check from GitHub Releases | Both | Opt-in only, off by default, verifies SHA-256. On Windows the network-folder update stays the default. |
| UI tests for session switching | Windows | Extract session state from the main window so it can be unit-tested. |
| Printer redirection and in-app screenshots | macOS | Parity with the Windows app. |

## Long-term ideas

- Sessions spanning several monitors, or different sessions on different monitors.
- Sub-folders.
- A plugin architecture, only if there is real demand and it keeps the principles below.

## Out of scope

- Telemetry, analytics or ads.
- Storing passwords anywhere other than the operating system's credential store (Windows Credential Manager, macOS Keychain).
- Requiring administrator rights. The Windows app stays a portable exe without an installer.
