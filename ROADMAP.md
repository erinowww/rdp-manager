# Roadmap

The current priority is **stability and a solid first public release**, not new features. Items below are plans, not promises; order may change based on feedback. Comment on or upvote the related issue if something matters to you.

Status legend: **Planned** (agreed direction), **Exploring** (needs design or feedback).

## Already available

These are in the app today and are not planned again: in-app sessions with several connections open at once, animated switching between sessions without disconnecting, full screen with an auto-hiding session bar, tile and list views with thumbnails, search, favourites, credential profiles, Windows Credential Manager storage, light/dark theme, clipboard and printer redirection, remote-only screenshots, automatic reconnect, network-folder updates with SHA-256 verification, Windows shortcuts passed to the remote computer in full screen.

## Short term (next releases)

| Item | Status | Notes |
| ---- | ------ | ----- |
| English user interface and a localization mechanism | Planned | The UI is Turkish only today. Move strings to resources, ship English and Turkish. |
| Option to turn off session thumbnails | Planned | Privacy: thumbnails are stored as JPEG files and may show remote screen content. |
| Remote display scaling follows local DPI | Planned | Today the remote scale factor is fixed at 100 %. |
| Folders for connections | Planned | Basic folders, including drag and drop into folders, exist in a development build and will be brought into this repository after review. Sub-folders later. |
| Drag and drop | Planned | Together with folders: move connections into and out of folders. |
| Import `.rdp` files | Planned | Read address, port, user name and display options. Never import passwords. |
| Backup and restore without passwords | Planned | Export connections and profiles to a JSON file that contains no secrets. |
| Keyboard shortcuts for the app | Planned | Switch to next/previous session, new connection, leave full screen. Must not collide with shortcuts passed to the remote computer. |
| Credentials shared by connections to the same host | Planned | Passwords are keyed by host (`TERMSRV/<host>`); two saved connections to the same host with different users overwrite each other's password. |

## Medium term

| Item | Status | Notes |
| ---- | ------ | ----- |
| Three-finger touchpad swipe to switch sessions | Exploring | macOS-style swipe on Windows precision touchpads, driving the existing slide animation. Needs a way to read the gesture without breaking input to the remote session. |
| Connection tags | Exploring | Filter and search by tag. |
| Code-signed releases | Exploring | Removes SmartScreen warnings; needs a certificate (e.g. via a free OSS signing program). |
| WinGet package | Planned | After signed releases are available. |
| Optional update check from GitHub Releases | Exploring | Opt-in only, off by default, verifies SHA-256. The network-folder update stays the default. |
| UI tests for session switching | Exploring | Extract session state from the main window so it can be unit-tested. |

## Long term

| Item | Status | Notes |
| ---- | ------ | ----- |
| Multi-monitor sessions | Exploring | Span a session across monitors, or put different sessions on different monitors. |
| Sub-folders | Exploring | After folders have been used for a while. |
| Plugin architecture | Exploring | Only if there is real demand; must not compromise the no-telemetry, no-admin, portable principles. |

## Will not do

- Telemetry, analytics or ads.
- Storing passwords anywhere other than Windows Credential Manager.
- Requiring administrator rights or an installer.
