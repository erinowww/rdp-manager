# Security Policy

RDP Manager stores connection details and starts Remote Desktop sessions, so security reports are taken seriously. This policy covers the Windows app (`src/`) and the macOS app (`mac/`).

## Supported versions

Security fixes go into the latest release of each app. There are no backports to older releases.

| App | Version | Supported |
| --- | --- | --- |
| Windows | Latest release (currently 1.4.0) | Yes |
| Windows | Older releases | No, please update |
| macOS | No public release yet | Fixes go into the source code on `main` and into the first release |

## Reporting a vulnerability

**Please do not open a public issue, pull request or discussion for security problems.**

Report privately through GitHub: **[Report a vulnerability](https://github.com/erinowww/rdp-manager/security/advisories/new)** (Security tab > Report a vulnerability).

If that form is not available to you, open a regular issue that only says you have a security report and asks for a private way to send it. Do not include any details in that issue.

Please include:

- the app (Windows or macOS), its version and the operating system version,
- what an attacker could do and under which conditions (for example "a malicious RDP server" or "a local user with write access to the update share"),
- steps to reproduce or a proof of concept, using synthetic data only,
- any suggested fix.

Do not include real server names, addresses, user names, passwords or unredacted logs.

### What to expect

This is a volunteer project with one maintainer. The maintainer aims to:

- acknowledge your report within **7 days**,
- share an assessment and a plan within **30 days**,
- publish a fix and a GitHub Security Advisory crediting you (unless you prefer to stay anonymous) once a fix is available.

These are goals, not guarantees. Please give a reasonable time to fix the issue before disclosing it publicly; the disclosure date will be coordinated with you.

## Scope

In scope:

- How the apps store and handle credentials, connection data, logs, thumbnails, clipboard files and settings
- Handling of data sent by a remote server (for example clipboard data on macOS)
- The network-folder update mechanism of the Windows app (`UpdateService`, `release.ps1`)
- The generated `.rdp` files and the options passed to the Microsoft RDP control (Windows)
- The bridge between the macOS app and FreeRDP (`mac/native/rdpbridge`) and how FreeRDP is configured
- The build and release workflows in this repository

Out of scope:

- Vulnerabilities in Windows, the Microsoft Remote Desktop client (`mstscax.dll`, `mstsc.exe`) or the RDP protocol itself. Please report those to the [Microsoft Security Response Center](https://msrc.microsoft.com/).
- Vulnerabilities in FreeRDP or OpenSSL themselves. Please report those to the [FreeRDP](https://github.com/FreeRDP/FreeRDP/security) and [OpenSSL](https://openssl-library.org/news/vulnerabilities/) projects; tell us too if the macOS app needs an update.
- Attacks that require an attacker who already controls the user's operating system account.

## Security design summary

What is stored where, and which network connections the apps make, is described in detail in [docs/PRIVACY.md](docs/PRIVACY.md). In short:

- **Passwords** are stored only in the operating system's credential store: Windows Credential Manager on Windows, the Keychain on macOS (readable only while the Mac is unlocked, not synced to iCloud). They are never written to the JSON files, `.rdp` files, logs or command lines. **Other connection details** (names, server addresses, user names, settings) are stored as plain JSON in the user's profile and are not encrypted by the app.
- **No administrator rights.** The Windows manifest requests `asInvoker`; the macOS app runs as a normal user.
- **No telemetry.** This does not mean the apps never use the network: they connect to the RDP servers you open, and the Windows app reads the update folder you configure. Neither app contacts an update server or any other internet address on its own.
- **Server certificates.** Windows: checked by the Microsoft RDP control (`AuthenticationLevel = 2`, warn on untrusted certificates); the warning can be turned off per connection, which allows a network attacker to impersonate that server without a warning. macOS: a certificate is remembered after you accept it, and a changed certificate is always shown before connecting; only TLS and NLA are allowed.
- **Windows updates** come only from the network folder you configure, are offered only for a strictly newer version and are never installed without the user clicking **Update**. Since 1.4.0 the app checks the exe against the SHA-256 in `version.json`. Anyone who can write to that folder can still publish a new exe **and** a matching `version.json`, so restrict write access to the people who publish releases.

## Release integrity

- GitHub Releases include a `SHA256SUMS.txt` file. A matching checksum shows the download was not corrupted or changed after the release was published. It does **not** prove who built the file.
- The Windows exe is **not code-signed**. Windows SmartScreen may warn about it.
- macOS builds are **ad-hoc signed** only. They are not signed with an Apple Developer ID and not notarized by Apple, so Gatekeeper asks before the first start. Ad-hoc signing only seals the app bundle's contents; it does not identify the publisher.

## Known limitations

- The project has not had an independent security audit.
- Connection metadata, logs and (on Windows) session thumbnails are stored unencrypted in the user's profile and are readable by anything running as that user.
- The macOS app links FreeRDP and OpenSSL statically. Security fixes in those libraries reach users only through a new app build.

## Hardening tips for organisations

- Publish Windows updates from a share where only release managers have write access.
- Keep certificate warnings on and deploy proper certificates to your RDP hosts.
- Sign the exe with your organisation's code-signing certificate if you redistribute it internally.
- Verify the SHA-256 checksum of every download against the release page.
