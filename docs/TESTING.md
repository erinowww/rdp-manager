# Testing

RDP Manager has **automated unit tests** that run in CI, a **smoke test** of the macOS app in CI, and a **manual checklist** for everything that needs a real Remote Desktop server, a touchpad or a person looking at the screen.

## Overview

| Kind | Windows app | macOS app |
| --- | --- | --- |
| Unit tests | `tests/RdpManager.Tests`, run by `test.yml` on every push and pull request to `main` | `mac/tests/RdpManager.Mac.Tests`, run by `mac.yml` when `mac/` or shared files change |
| Integration tests against a real RDP server | None in CI | None in CI |
| Smoke test | None (the exe is built by `build.yml` but not started) | `mac.yml` starts the built app for about 10 seconds and checks the signature, that it stays running and that its log reports the FreeRDP engine |
| Manual tests | Checklist below; results are recorded in pull requests | Checklist below; results are recorded in pull requests |
| Real hardware | Not systematically recorded. The three-finger swipe has not been verified on a range of physical touchpads. | Not systematically recorded. The two-finger swipe has not been verified on a range of trackpads. |
| Performance benchmarks | Procedure and tool in [PERFORMANCE.md](PERFORMANCE.md); no published results yet | No procedure or results yet |

No code coverage is measured.

## Automated tests (Windows)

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
| Backward compatibility | 1.3.2-format files load, missing fields get defaults, unknown fields survive load and save in all three data files, corrupt profiles file | `DataCompatibilityTests.cs` |
| Backup and restore | Backup of existing files only, folder name sanitising, only the newest five kept, restore keeps a copy of the current state, backup taken before an update | `DataBackupTests.cs` |
| Languages | Language selection from setting and Windows culture, preference saved, English/Turkish key parity, same placeholders in both languages, fallback to English then to the key, broken language file, every key used in XAML and code exists, no hard-coded Turkish left in XAML | `LocalizationTests.cs`, `RdpConnectionTests.cs` |
| Three-finger swipe | Direction, threshold, vertical and short movements ignored, one action per gesture, 2 and 4 fingers ignored, pinch ignored, measurement starts when the third finger lands | `SwipeRecognizerTests.cs` |
| Version consistency | csproj version, `app.manifest`, assembly/file/product version, CHANGELOG section, release file names | `VersionConsistencyTests.cs` |

**Not covered by unit tests** (would need refactoring the main window or a UI test framework; see the [roadmap](../ROADMAP.md)):

- the session list and switching logic inside `MainWindow` (including the black-frame fix),
- the RDP ActiveX control itself,
- reading real touchpad reports (`TouchpadInput`, Raw Input and HID parsing); the gesture logic on top of it is covered by `SwipeRecognizerTests`,
- how the interface looks in each language (text length, wrapping).

Note for contributors on Linux or macOS: the project builds there, but tests that load WPF types (`ConnectionStoreTests` and the connection tests in `DataCompatibilityTests`) need Windows. The GitHub Actions test job runs everything on Windows.

## Automated tests (macOS)

```sh
dotnet test mac/RdpManager.Mac.sln
```

Project: `mac/tests/RdpManager.Mac.Tests` (xUnit, synthetic data, temporary data folder). Areas: data compatibility with the Windows format (`CompatibilityTests.cs`), groups (`GroupTests.cs`), import from the Windows app including the security fixes (`ImportServiceTests.cs`), Keychain storage (`KeychainTests.cs`), data paths and permissions (`PathsTests.cs`), session helpers (`SessionTests.cs`) and interface texts (`TextTests.cs`).

Keychain tests do their work only on macOS, and the Keychain round-trip test only when `RDPMANAGER_KEYCHAIN_TEST=1` is set (CI does this with a temporary keychain). On other systems these tests return early and are reported as passed.

Not covered: the FreeRDP bridge against a real server, drawing, keyboard and gesture handling in `SessionView`, and the clipboard channel.

## Manual test checklist (Windows)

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
- [ ] Open session A, then open session B (A is covered), then switch back to A: the slide shows A's last screen, not a black area.
- [ ] Switch quickly several times in a row (clicks and swipes): no freeze, each switch completes.
- [ ] Switching while a remote video or animation is playing stays smooth.
- [ ] Disconnect the session that is shown; the app switches to another open session, or returns to the list if none.
- [ ] Log off inside the remote session; the tab closes without an error dialog.
- [ ] Enter wrong credentials; a readable error is shown.

### Full screen

- [ ] Enter and leave full screen; the window returns to its previous size.
- [ ] The top bar appears on hover, hides after a moment, and stays while its menu is open.
- [ ] With 8+ sessions the bar's buttons stay visible and the tabs scroll with the mouse wheel.
- [ ] Windows shortcuts (Alt+Tab, Win+R) go to the remote computer while the session has focus, in full screen and in a window.
- [ ] Screenshot button saves a PNG of the remote desktop only to `Pictures\RDP Manager` and copies it to the clipboard.
- [ ] *(next release)* Edge arrows: resting on the left or right edge shows the neighbouring session; clicking slides there; with a second monitor next to that edge the half-circle hint appears.
- [ ] *(next release)* Display menu: automatic, 100-300 % and 75 % / 50 % zoom out apply to open sessions at once and are remembered.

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

### Three-finger swipe

Set Windows' own three-finger swipes to **Nothing** first (see [COMPATIBILITY.md](COMPATIBILITY.md#three-finger-swipe)).

- [ ] Precision Touchpad, 3+ sessions in full screen: swipe left goes to the next session, swipe right to the previous one, with the slide animation.
- [ ] At the first/last session, a swipe further does nothing.
- [ ] One swipe switches exactly once, even with a long movement.
- [ ] Two-finger scrolling and four-finger gestures do not switch sessions.
- [ ] Windowed mode (not full screen): swiping switches between open sessions too.
- [ ] Another app in the foreground: swiping there does not switch RDP Manager sessions.
- [ ] Settings > swipe option off: swipes do nothing.
- [ ] Inside the remote session, two-finger scrolling still works.
- [ ] Touchpad without Precision Touchpad support: the app starts normally (a warning in the log at most).

### Languages

- [ ] Windows in Turkish, Settings > Language = System: Turkish. Windows in English or another language: English.
- [ ] Switch to English and to Türkçe in Settings: every open window changes at once; Cancel restores the previous language; Save keeps it after a restart.
- [ ] Check every dialog, menu, tooltip, error and the full-screen bar in both languages for cut-off text.

## Manual test checklist (macOS)

Use test servers or VMs and synthetic accounts.

- [ ] First start of a downloaded zip: Gatekeeper blocks it; **Open Anyway** in *Privacy & Security* opens it.
- [ ] Add a connection with a saved password; restart; connect without a prompt. The Keychain item has service "RDP Manager".
- [ ] Open three sessions; switch from the sidebar, the full-screen bar, ⌃⌘← / ⌃⌘→ and a two-finger swipe. Every session stays connected.
- [ ] At the first and last session, a further swipe springs back instead of wrapping around.
- [ ] Copy text and a file on the Mac, paste on the server; and the other way round.
- [ ] Unknown server certificate: a prompt appears; after accepting, the next connection does not ask; a changed certificate asks again.
- [ ] Resize the window and enter full screen: the remote resolution follows; **Display** changes the remote scale.
- [ ] Import `connections.json` and `profiles.json` from the Windows app; connections appear, passwords are not imported.
- [ ] Groups: create, add by drag and drop and from the ⋯ menu, hide from *All connections*.
- [ ] Switch language and appearance; check for cut-off text.
