# Architecture

RDP Manager consists of two separate desktop apps in one repository. They share the data format, part of the storage code and the interface texts, but each has its own user interface and its own way of running RDP sessions.

| | Windows app | macOS app |
| --- | --- | --- |
| Folder | `src/RdpManager`, `tests/RdpManager.Tests` | `mac/` |
| UI framework | WPF, .NET 8 (`net8.0-windows`) | Avalonia 11, .NET 8 (`net8.0`) |
| RDP engine | Microsoft RDP Client Control (`mstscax.dll`) hosted as ActiveX | FreeRDP 3, compiled statically into `librdpbridge.dylib` |
| Credential store | Windows Credential Manager | macOS Keychain |
| Output | Self-contained single-file `RDPManager.exe` (win-x64) | `RDP Manager.app` in a zip (osx-arm64, osx-x64), ad-hoc signed |
| Version on `main` | 1.4.0 (+ unreleased changes) | 1.0.10 (unreleased) |

## High-level view

```mermaid
flowchart LR
    subgraph shared["Shared code (src/RdpManager, compiled into both apps)"]
        store["ConnectionStore / ProfileStore / AppSettings<br/>AtomicFile, DataBackup"]
        loc["Loc + Localization/*.json"]
        log["Logger"]
    end

    subgraph win["Windows app (WPF)"]
        wui["MainWindow, SessionBar, dialogs"]
        wsess["RdpSession"]
        ax["RdpClientControl<br/>(ActiveX host)"]
        wcred["CredentialService<br/>(Credential Manager)"]
        upd["UpdateService<br/>(network folder)"]
    end

    subgraph mac["macOS app (Avalonia)"]
        mui["MainWindow, SessionView, dialogs"]
        msess["RdpSession"]
        bridge["RdpBridge (P/Invoke)"]
        native["librdpbridge<br/>(rdpbridge.c + FreeRDP + OpenSSL)"]
        mcred["CredentialService<br/>(Keychain)"]
    end

    mstscax["mstscax.dll<br/>(part of Windows)"]
    json[("JSON files in the<br/>user's data folder")]
    server[("RDP server")]

    wui --> wsess --> ax --> mstscax --> server
    mui --> msess --> bridge --> native --> server
    wui --> store
    mui --> store
    store --> json
    wui --> wcred
    mui --> mcred
    wui --> upd
    wui --> loc
    mui --> loc
    wui --> log
    mui --> log
```

## Shared components

`mac/src/RdpManager.Mac/RdpManager.Mac.csproj` links these files from the Windows project instead of copying them:

- `Models/CredentialProfile.cs`
- `Services/AppSettings.cs`, `AtomicFile.cs`, `ConnectionStore.cs`, `DataBackup.cs`, `Loc.cs`, `Logger.cs`, `ProfileStore.cs`
- `Localization/*.json` (embedded resources) and `Assets/logo.png`

Each app has its own `RdpConnection` model and `AppPaths` (data folder location). Settings that only one app uses are kept in the shared `settings.json`; unknown fields are preserved (`ExtensionData`), so neither app drops the other's settings.

## Windows app

| Part | Files | Role |
| --- | --- | --- |
| Main window | `Views/MainWindow.xaml(.cs)` | Connection list (tiles/list), open sessions, switching animation, full screen, screenshots |
| Full-screen bar and edge arrows | `Views/SessionBar`, `Views/EdgeArrow`, `Views/EdgeHint.cs`, `Services/EdgeHover.cs` | Auto-hiding bar at the top; arrows at the left and right edges (unreleased) |
| Session | `Services/RdpSession.cs` | One in-app session: settings, connect, resize, reconnect, disconnect, dispose |
| RDP control | `Services/RdpClientControl.cs` | `AxHost` wrapper for the Microsoft RDP Client Control; the password is passed through its non-scriptable interface |
| Separate window | `Services/RdpLauncher.cs` | Writes an `.rdp` file (no password) and starts `mstsc.exe` |
| Credentials | `Services/CredentialService.cs` | Reads and writes Windows Credential Manager entries |
| Touchpad | `Services/TouchpadInput.cs`, `SwipeRecognizer.cs` | Raw Input from Precision Touchpads while the app is in the foreground; three-finger swipe detection |
| Display scale | `Services/DisplayScale.cs` | Remote scale factor and zoom out (unreleased) |
| Thumbnails | `Services/ThumbnailStore.cs` | JPEG thumbnails for the tile view |
| Updates | `Services/UpdateService.cs`, `release.ps1` | Optional updates from a network folder, verified with SHA-256 |

### Session lifecycle (Windows)

1. The user opens a connection. `RdpSession` creates an `RdpClientControl`, applies the connection's options (resolution, redirection, certificate handling), reads the password from Credential Manager and connects.
2. Several sessions stay connected. Only the shown session is visible; the others are hidden (`Visibility.Hidden`), not disconnected.
3. Switching takes a half-resolution snapshot of both sessions and slides the two images, because the ActiveX window cannot be animated by WPF. Then the real session is shown and repainted.
4. Resizing sends a new resolution to the server only when the size really changed.
5. **Disconnect** ends the connection but leaves the user's session on the server running. The control's event handlers are detached when the session is disposed.

## macOS app

| Part | Files | Role |
| --- | --- | --- |
| Main window | `Views/MainWindow.axaml(.cs)` | Library (tiles/list, favourites, recent, groups, search), sidebar with open sessions, full screen bar |
| Session view | `Views/SessionView.cs` | Draws the remote picture, sends keyboard and mouse, handles the two-finger swipe |
| Session | `Services/RdpSession.cs` | One FreeRDP session; picture in a `WriteableBitmap`; native callbacks are posted to the UI thread |
| Native interop | `Services/RdpBridge.cs`, `mac/native/rdpbridge/rdpbridge.c` | Small C API (`rb_create`, `rb_connect`, `rb_mouse`, `rb_key`, `rb_resize`, clipboard functions ...) over FreeRDP |
| Clipboard files | `Services/ClipboardFiles.cs` | File transfers through the RDP clipboard channel; cache folder with size limits and cleanup |
| Credentials | `Services/CredentialService.cs` | Keychain items (service "RDP Manager", this device only) |
| Import | `Services/ImportService.cs` | Imports the Windows app's `connections.json` and `profiles.json` (not passwords) |
| Groups, scale, keys | `Services/GroupStore.cs`, `RemoteScale.cs`, `Keymap.cs` | User groups (stored in `settings.json`), remote scale factor, key mapping |

The native engine is built by `mac/native/build-native.sh`: OpenSSL and FreeRDP are compiled from source as static libraries with only the client features the app needs (no printer, drive, smart card, audio input or USB redirection), then linked with `rdpbridge.c` into one `librdpbridge.dylib`. `mac/build-app.sh` publishes the .NET app as a single file, adds the dylib, icon, `Info.plist` and licenses, and signs the bundle ad-hoc.

## Data persistence

- `ConnectionStore`, `ProfileStore` and `AppSettings` read and write `connections.json`, `profiles.json` and `settings.json` with `System.Text.Json`.
- Writes go through `AtomicFile` (write to a temporary file, then replace), so a crash cannot leave a half-written file.
- `DataBackup` copies the three files to `backups/` before an update (Windows) or an import (macOS).
- Passwords are never part of these files. Locations: [PRIVACY.md](PRIVACY.md).

## Localization

All interface texts are in `src/RdpManager/Localization/en.json` and `tr.json`. `Loc` picks the language from the setting or the system language and falls back to English for missing keys. Both apps use the same files.

## Build and distribution

| | Windows | macOS |
| --- | --- | --- |
| Local build | `build.cmd` → `publish\RDPManager.exe` | `mac/native/build-native.sh <rid>` then `mac/build-app.sh <rid>` |
| CI | `build.yml`, `test.yml` (windows-latest) | `mac.yml` (macos-latest, macos-15-intel), path-filtered |
| Release | `release.yml` attaches the exe and `SHA256SUMS.txt` to a published GitHub Release | No release automation yet |

Details: [RELEASING.md](../RELEASING.md).
