# Security Policy

RDP Manager stores connection details and starts Remote Desktop sessions, so security reports are taken seriously.

## Supported versions

Only the latest release receives security fixes.

| Version | Supported |
| ------- | --------- |
| Latest release | Yes |
| Older releases | No, please update |

## Reporting a vulnerability

**Please do not open a public issue for security problems.**

Report privately through GitHub: **[Report a vulnerability](https://github.com/erinowww/rdp-manager/security/advisories/new)** (Security tab > Report a vulnerability).

Please include:

- the RDP Manager version and Windows version,
- what an attacker could do and under which conditions (for example "local user with write access to the update share"),
- steps to reproduce or a proof of concept, using synthetic data only,
- any suggested fix.

Do not include real server names, addresses, user names or passwords.

### What to expect

This is a volunteer-maintained project. The maintainer aims to:

- acknowledge your report within **7 days**,
- share an assessment and a plan within **30 days**,
- publish a fix and a GitHub Security Advisory crediting you (unless you prefer to stay anonymous) once a fix is available.

Please give us a reasonable time to fix the issue before disclosing it publicly. We will coordinate the disclosure date with you.

## Scope

In scope:

- How RDP Manager stores and handles credentials, connection data, logs, thumbnails and settings
- The network-folder update mechanism (`UpdateService`, `release.ps1`)
- The generated `.rdp` files and the options passed to the Microsoft RDP client control
- The release build and GitHub Actions workflows in this repository

Out of scope:

- Vulnerabilities in Windows, the Microsoft Remote Desktop client (`mstscax.dll`, `mstsc.exe`) or the RDP protocol itself. Please report those to the [Microsoft Security Response Center](https://msrc.microsoft.com/).
- Attacks that require an attacker who already controls the user's Windows account.

## Security design summary

- **Passwords** are stored only in Windows Credential Manager (`TERMSRV/<host>` for per-connection passwords, `RdpManager/Profil/<id>` for profiles), protected by Windows for the current user. They are never written to `connections.json`, `profiles.json`, `.rdp` files, logs or the command line. The in-app session passes the password to the RDP control through its non-scriptable interface.
- **No administrator rights.** The manifest requests `asInvoker`.
- **No telemetry and no internet access by the app itself.** The only connections are the RDP sessions the user opens and, if configured, reading `version.json` and `RDPManager.exe` from the update folder the user specified.
- **Server certificate checks** are on by default (`AuthenticationLevel = 2`, warn on untrusted certificates). They can be turned off per connection; doing so allows a network attacker to impersonate the server without a warning.
- **Updates** are only offered for a strictly newer version. Since 1.4.0, `release.ps1` writes the SHA-256 of the published exe into `version.json`, and the app refuses to install a copy that doesn't match. Anyone who can write to the update folder can still publish a new exe **and** a matching `version.json`, so restrict write access to that folder to the people who publish releases.
- **Updates are never automatic.** The app only checks the folder the user configured and installs nothing until the user clicks **Update**. It does not check GitHub or any other internet address.
- **Data backups** made before an update (`%APPDATA%\RdpManager\backups`, five newest kept) are plain copies of the JSON files: connection names, servers, user names and settings, no passwords.
- **Touchpad input** for the three-finger swipe is read through Raw Input only while RDP Manager is the foreground window. Only finger positions are used, in memory, to detect the gesture; nothing is logged or stored (with `RDPMANAGER_PERFLOG=1` only the fact that a swipe happened is logged).
- **Logs** (`%APPDATA%\RdpManager\logs`, kept 30 days) contain connection names, server addresses and user names, but no passwords.
- **Thumbnails** for the tile view are small JPEG screenshots of a session, taken once a few seconds after login and once when disconnecting, stored unencrypted in `%APPDATA%\RdpManager\thumbs`. They may show whatever was on the remote screen at that moment. See [docs/PERFORMANCE.md](docs/PERFORMANCE.md) and the [roadmap](ROADMAP.md) for the planned option to turn them off.

## Hardening tips for organisations

- Publish updates from a share where only release managers have write access.
- Keep "Don't ask about the server certificate" off; deploy proper certificates to your RDP hosts instead.
- Sign the exe with your organisation's code-signing certificate if you redistribute it internally.
