# Testing

RDP Manager has two kinds of tests: **automated unit tests** that run on every push and pull request, and a **manual checklist** for everything that needs a real Remote Desktop server, a touchpad or a person looking at the screen.

## Automated tests

```powershell
dotnet test
```

Project: `tests/RdpManager.Tests` (xUnit). The tests:

- use a temporary data folder through the `RDPMANAGER_DATA` environment variable, so they never touch your real connections,
- use synthetic values only (`*.example.test` hosts, fake user names),
- don't connect to any server, don't use the network and don't write to Windows Credential Manager.

| Area | What is covered | File |
| ---- | --------------- | ---- |
| Connection records | Save/load round trip, defaults for missing fields, unknown fields ignored, `.bak` on save, corrupt file backed up and left untouched, `null` file | `ConnectionStoreTests.cs` |
| JSON integrity / secrets | Saved JSON contains no password field and no runtime-only state | `ConnectionStoreTests.cs`, `ProfileStoreTests.cs` |
| Profiles | Credential target naming, lookup, profile user name wins, fallback when a profile was deleted | `ProfileStoreTests.cs` |
| Settings | Defaults, round trip, invalid and corrupt files fall back to defaults, unknown fields | `AppSettingsTests.cs` |
| Atomic writes | New file, replace with/without backup, stale temp file from a crash | `AtomicFileTests.cs` |
| `.rdp` file generation | Address and user, no password, certificate check level, line-break injection | `RdpLauncherTests.cs` |
| Version comparison and update logic | Only strictly newer versions, 3- vs 4-part versions, no downgrade, old `version.json` without hash, invalid files, SHA-256 check | `UpdateServiceTests.cs` |
| Session state | Property-change notifications, status text, address formatting | `RdpConnectionTests.cs` |
| Error handling | Disconnect reason classification, logging never throws, log retention, perf log off by default | `RdpSessionTests.cs`, `LoggerTests.cs` |

**Not covered by unit tests** (would need refactoring the main window or a UI test framework; see the [roadmap](../ROADMAP.md)):

- the session list and switching logic inside `MainWindow`,
- the RDP ActiveX control itself,
- touchpad gesture handling (RDP Manager does not have touchpad gesture code at this time).

## Manual test checklist

Use test servers or VMs and **synthetic accounts**. Never paste real host names or credentials into issues.

Record: app version, Windows version, monitors (resolution and scaling), input device, server OS.

### Connections and storage

- [ ] Add a connection with a saved password; restart the app; connect without a password prompt.
- [ ] Add a connection without a saved password; the password prompt appears; nothing is stored (`cmdkey /list` shows no new `TERMSRV/` entry).
- [ ] Create a credential profile, link two connections, connect to both.
- [ ] Edit a connection's host; the old `TERMSRV/<old host>` entry is removed.
- [ ] Delete a connection; its Credential Manager entry and thumbnail are removed.
- [ ] Copy an existing `%APPDATA%\RdpManager` folder from an older version; everything loads.

### Sessions and switching

- [ ] Open 1, 5 and 10 sessions. Switch between them from the sidebar and from the full-screen top bar. The previous session is still connected (type something, switch away and back).
- [ ] The slide animation goes left/right according to the session order and shows no black frame.
- [ ] Switching while a remote video or animation is playing stays smooth.
- [ ] Disconnect the session that is shown; the app switches to another open session, or returns to the list if none.
- [ ] Log off inside the remote session; the tab closes without an error dialog.
- [ ] Enter wrong credentials; a readable error is shown.

### Full screen

- [ ] Enter and leave full screen; the window returns to its previous size.
- [ ] The top bar appears on hover, hides after a moment, and stays while its menu is open.
- [ ] With 8+ sessions the bar's buttons stay visible and the tabs scroll with the mouse wheel.
- [ ] Windows shortcuts (Alt+Tab, Win+R) go to the remote computer in full screen.
- [ ] Screenshot button saves a PNG of the remote desktop only to `Pictures\RDP Manager` and copies it to the clipboard.

### Display and DPI

- [ ] 100 %, 125 %, 150 % and 200 % scaling: UI is sharp, the remote desktop fills the area.
- [ ] Move the window between monitors with different scaling; the remote resolution follows after the move.
- [ ] Change the resolution while sessions are open.
- [ ] Docking/undocking a laptop with sessions open.

### Network and reconnect

- [ ] Disable the network adapter for 20 seconds with a session open, then enable it; the session reconnects automatically.
- [ ] Keep the network down for several minutes; the session eventually closes and the app stays responsive.
- [ ] Sleep and resume the PC with sessions open.
- [ ] Untrusted server certificate: a warning appears unless "Don't ask about the server certificate" is set for that connection.

### Updates (network folder)

- [ ] No update folder set: nothing is checked, no error.
- [ ] Publish a newer version with `release.ps1`; the banner appears; "Update" replaces the exe and restarts; data is kept.
- [ ] Modify the exe in the share after publishing: the update is refused with a SHA-256 message.
- [ ] Old `version.json` without `Sha256`: update still works.
- [ ] Update folder not reachable: no error dialog on start; a warning in the log.

### Long-running and performance

Follow the scenarios in [PERFORMANCE.md](PERFORMANCE.md) (P1 to PLONG) and fill in the results table.

### Touchpad gestures

RDP Manager does not currently implement touchpad gestures. When gesture support is added, extend this section with: three-finger swipe left/right switches sessions, the animation follows the swipe, the gesture is not passed to the remote computer, and behaviour with Windows' own three-finger gesture settings.
