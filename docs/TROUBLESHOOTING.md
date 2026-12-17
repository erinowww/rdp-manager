# Troubleshooting

Common problems with the Windows and macOS apps. If your problem is not here, [open a bug report](https://github.com/erinowww/rdp-manager/issues/new?template=bug_report.yml) and follow [Safe diagnostic information](#safe-diagnostic-information).

## Installation

### Windows SmartScreen

The Windows exe is not code-signed yet, so SmartScreen may show "Windows protected your PC" on the first start.

1. Make sure you downloaded the exe from the project's [GitHub Releases](https://github.com/erinowww/rdp-manager/releases) page.
2. Check its SHA-256 checksum against `SHA256SUMS.txt` from the same release:
   ```powershell
   (Get-FileHash .\RDPManager-1.4.0-win-x64.exe -Algorithm SHA256).Hash.ToLower()
   ```
3. Only if the values match, choose **More info > Run anyway**, or tick **Unblock** in the file's Properties.

Do not turn SmartScreen off. A matching checksum shows the file was not changed after it was published; it does not prove who built it.

### macOS Gatekeeper

There is no public macOS release yet; these steps apply to a build you made yourself or got from a source you trust.

The app is ad-hoc signed and not notarized, so macOS blocks the first start ("Apple could not verify ..."):

1. Click **Done**.
2. Open *System Settings > Privacy & Security*, scroll down and click **Open Anyway** next to RDP Manager. Confirm with your password or Touch ID.

If macOS says the app "is damaged" or still refuses to open it, the zip was probably extracted with a tool that kept the download quarantine flag on every file. Remove the flag from this one app only, then open it again:

```sh
xattr -dr com.apple.quarantine "/Applications/RDP Manager.app"
```

Do not disable Gatekeeper system-wide (`spctl --master-disable`).

### The Windows app does not start

- Windows 10 or 11 **x64** is required. Windows on Arm is not tested.
- Put the exe in a folder you can write to (for example your Documents folder), not in a protected folder.
- Check the log in `%APPDATA%\RdpManager\logs\`.

## Connection failures

| Symptom | Things to check |
| --- | --- |
| Cannot reach the server | Server name or address, port (default 3389), VPN, firewall. Try the same server with `mstsc` (Windows) to see whether the problem is network-related. |
| Session closes right after connecting | Remote Desktop must be enabled on the server and your account must be allowed to sign in remotely. |
| "Too many users" or similar | The server has no free session slot. Sign out an old session on the server. |
| Session drops after a network interruption | Both apps reconnect automatically after short drops. If the session is still closed afterwards, connect again. |

## Authentication problems

- **Wrong user name format:** use `DOMAIN\user` or `user@domain` for domain accounts.
- **Wrong saved password:** edit the connection or credential profile and save the password again.
- **Two connections to the same server:** they share one saved password, because it is stored per server (`TERMSRV/<server>`). Use a credential profile if you need different accounts.
- **macOS:** passwords saved in the Windows app are not imported. Enter them again on the Mac. Keychain items can only be read while the Mac is unlocked.
- **Network Level Authentication (NLA):** if the server requires NLA, the account must be valid on the server before the session starts.

## Certificate warnings

A certificate warning means the app cannot confirm that it is talking to the right server.

- **Windows:** the Microsoft RDP control shows the warning. The per-connection option to ignore certificate warnings should be used only for internal servers you trust; it allows a network attacker to impersonate that server without a warning.
- **macOS:** the app asks once for a new certificate and remembers your answer. If a **known server's certificate changes**, it asks again. Accept only if you know why it changed (for example a renewed certificate).

The better fix is a certificate on the RDP host that your computer trusts.

## Display scaling and resolution

- The remote resolution follows the window size in both apps.
- **Small text on a high-DPI screen (Windows 1.4.0):** the remote scale factor is fixed at 100 % in 1.4.0. The next release adds the **Display** menu (automatic scaling, 100-300 %, 75 % / 50 % zoom out). Until then you can change the scaling inside the remote Windows.
- **macOS:** the remote scale follows the Mac screen (200 % on Retina). Change it under **Display** in the session bar or in Settings.
- **Picture not sharp after moving the window to another monitor (Windows):** resize the window once; the resolution is updated on the next size change.

## Touchpad gestures

**Windows (three-finger swipe):**
- Requires a Precision Touchpad. Windows uses three-finger swipes itself, so set *Settings > Bluetooth & devices > Touchpad > Three-finger gestures > Swipes* to **Nothing** (Windows 10: *Settings > Devices > Touchpad*).
- Works only while RDP Manager is the active window, and can be turned off in Settings.

**macOS (two-finger swipe):**
- Works in full screen with at least two open sessions. Swipe mostly sideways; vertical scrolling still goes to the remote computer.
- If macOS switches spaces or pages instead, check *System Settings > Trackpad > More Gestures*: set *Swipe between full-screen applications* to four fingers.
- Alternative: ⌃⌘← / ⌃⌘→ or the bar at the top edge.

## Clipboard problems

- Clipboard sharing works only while a session is connected.
- **Windows:** clipboard redirection is handled by the Microsoft RDP control and can be restricted by server policy (for example on hardened servers). Check that clipboard redirection is allowed on the server.
- **macOS:** click into the session once after copying on the Mac; the app sends the Mac clipboard when the session becomes active and before ⌘V. Files copied from the server are placed in `~/Library/Caches/RdpManager/Clipboard/` and pasted from there; very large transfers are refused.

## Log file locations

| App | Logs | Kept |
| --- | --- | --- |
| Windows | `%APPDATA%\RdpManager\logs\app-YYYYMMDD.log` | 30 days |
| macOS | `~/Library/Application Support/RdpManager/logs/` | 30 days |

Logs contain connection names, server addresses and user names, never passwords.

## Safe diagnostic information

Before you share logs or screenshots in an issue:

1. Copy only the lines around the problem, not the whole file.
2. Replace server names, IP addresses, domain and user names with placeholders (`server1.example.test`, `user1`).
3. Never share passwords or credential profiles.
4. Crop or blur screenshots of remote desktops.
5. Include the app (Windows or macOS), its version, your operating system version and the steps to reproduce.

Security problems: do not open an issue, see [SECURITY.md](../SECURITY.md).
