# Privacy and local data

This page lists what RDP Manager stores, where, and which network connections it makes. It describes the source code on `main`; differences in the released Windows 1.4.0 are noted. How to report a security problem: [SECURITY.md](../SECURITY.md).

## Summary

- **No telemetry, analytics, crash upload or ads.** The apps do not contact the project, GitHub or any other internet service on their own.
- **Passwords** are kept only in the operating system's credential store.
- **Everything else** (connections, profiles without passwords, settings, logs, thumbnails, backups) is stored locally in your user profile, **unencrypted**. Anything that runs as your user account can read it.

## Network connections

| Connection | Windows | macOS |
| --- | --- | --- |
| RDP sessions you open | Yes, by the Microsoft RDP control | Yes, by the built-in FreeRDP engine |
| Update folder | Only the network or local folder you set in Settings; read when the app checks for an update | Not included |
| Internet services (telemetry, update servers, licence checks) | None | None |

The RDP connection itself can carry clipboard data (both apps) and printer data (Windows, if printer redirection is on) between your computer and the server you connected to.

## What is stored where

### Windows

Data folder: `%APPDATA%\RdpManager\` (override with the `RDPMANAGER_DATA` environment variable).

| Data | Location | Notes |
| --- | --- | --- |
| Connections | `connections.json` | Name, server, port, user name, options. No passwords. |
| Credential profiles | `profiles.json` | Name and user name. No passwords. |
| Settings | `settings.json` | Language, theme, update folder, swipe and display options. |
| Logs | `logs\app-YYYYMMDD.log` | Kept 30 days. Contain connection names, server addresses and user names, never passwords. |
| Session thumbnails | `thumbs\<id>.jpg` | A small screenshot taken a few seconds after login and when disconnecting. May show whatever was on the remote screen. Removed with the connection. |
| `.rdp` files | `rdp\<id>.rdp` | Written only for "Open in separate window (mstsc)". Contain server, port, user name and display options, no password. |
| Backups | `backups\` | Copies of the three JSON files made before an update is installed; five newest kept. |
| Screenshots | `Pictures\RDP Manager\` | Only when you take one; the image is also copied to the clipboard. |
| Passwords | Windows Credential Manager | `TERMSRV/<server>` for connections, `RdpManager/Profil/<id>` for profiles. Removed with the connection or profile. |

With `RDPMANAGER_PERFLOG=1` the app adds performance lines (switch times, session counts, swipe events) to the same log. Touchpad finger positions are used only in memory to recognise the swipe; they are never stored.

### macOS

Data folder: `~/Library/Application Support/RdpManager/` (override with `RDPMANAGER_DATA`). Folders are created with owner-only permissions (`700`).

| Data | Location | Notes |
| --- | --- | --- |
| Connections, profiles, settings, groups | `connections.json`, `profiles.json`, `settings.json` | Same format as Windows. No passwords. |
| Logs | `logs/` | Kept 30 days. Contain connection names, server addresses and user names, never passwords. Clipboard transfers are logged by size, not content. |
| Backups | `backups/` | Copies of the JSON files made before an import from the Windows app. |
| Files copied from the remote computer | `~/Library/Caches/RdpManager/Clipboard/` | Kept until macOS pastes them; batches older than one day are deleted. Size limit per transfer. |
| Accepted server certificates | `~/.config/freerdp/` | FreeRDP's certificate store, used to detect a changed certificate. |
| Passwords | Keychain, service **RDP Manager** | Account `TERMSRV/<server>` or `RdpManager/Profil/<id>`. Readable only while the Mac is unlocked, stored on this device only (no iCloud sync). |

The macOS app does not take session thumbnails or screenshots.

## Clipboard

- Clipboard sharing with the remote computer is part of the RDP session. Anything you copy on either side can reach the other side while a session is connected.
- **Windows:** handled by the Microsoft RDP control (clipboard redirection).
- **macOS:** text and files in both directions, implemented in the app. Files coming from the server are written to the cache folder above before they are pasted.

## Removing your data

1. Delete the connections and profiles in the app; this also removes their saved passwords.
2. Quit the app and delete the data folder (and on macOS the cache folder and, if you want, `~/.config/freerdp/`).
3. On Windows, delete `Pictures\RDP Manager\` if you took screenshots.

## Sharing diagnostic information safely

Logs and screenshots can reveal server names, addresses, user names and remote screen content. Before attaching anything to an issue:

- copy only the relevant log lines,
- replace server names, IP addresses, domains and user names with placeholders such as `server1.example.test` and `user1`,
- never share passwords, and crop or blur screenshots of remote desktops.
