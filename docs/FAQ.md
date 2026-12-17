# Frequently asked questions

## Is RDP Manager free?

Yes. It is open source under the [MIT License](../LICENSE). There are no paid editions, ads or accounts.

## Which operating systems are supported?

- **Windows app:** Windows 10 and 11, x64. Public release: [1.4.0](https://github.com/erinowww/rdp-manager/releases/tag/v1.4.0).
- **macOS app:** macOS 12 or later, Apple silicon and Intel. No public release yet; it can be [built from source](../MACOS.md#building-from-source).

Both apps connect to computers that accept Remote Desktop (RDP) connections, usually Windows and Windows Server.

## Is installation required? Does it need administrator rights?

No to both on Windows: the app is a single portable exe that runs as a normal user. On macOS you move the app to *Applications*, which normally needs no administrator rights. The first start needs the Gatekeeper step described on the [macOS page](../MACOS.md#install-a-build), because the app is not notarized.

## Where are passwords stored?

Only in the operating system's credential store: Windows Credential Manager or the macOS Keychain. Connection names, server addresses and user names are stored in JSON files in your user profile; see [PRIVACY.md](PRIVACY.md).

## Does it collect telemetry?

No. There is no telemetry, analytics or crash upload. The apps connect only to the RDP servers you open and, on Windows, to the update folder you configure.

## Can I use it without an internet connection?

Yes. RDP Manager needs a network path to the servers you connect to (for example a local network or VPN), but no internet access.

## Can I manage several RDP sessions at once?

Yes. That is the main purpose of the app: several sessions stay connected in one window and you switch between them without reconnecting. The number of sessions is not limited by the app; the practical limit depends on memory and has not been measured yet.

## Can I move my connections between Windows and macOS?

Yes. Both apps use the same JSON format. On the Mac, use **⋯ > Import from the Windows app** and pick the Windows app's `connections.json` (from `%APPDATA%\RdpManager\`). Credential profiles are imported too. Passwords are not transferred; save them again on the Mac.

## Why does Windows or macOS warn me when I start the app?

The Windows exe is not code-signed and the macOS app is not notarized yet. Verify the SHA-256 checksum of the download first, then follow [Troubleshooting](TROUBLESHOOTING.md#installation).

## Why does the Windows demo show features I can't find?

The demos were recorded from the source code on `main`. Edge arrows and the **Display** menu will be in the next Windows release; see [CHANGELOG.md](../CHANGELOG.md#unreleased).

## How can I report an issue?

Use the [issue templates](https://github.com/erinowww/rdp-manager/issues/new/choose). Remove server names, addresses, user names and passwords first. Report security problems privately as described in [SECURITY.md](../SECURITY.md).

## How can I contribute?

Bug reports, translations, documentation and code are all welcome. Start with [CONTRIBUTING.md](../CONTRIBUTING.md).
