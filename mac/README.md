# RDP Manager for macOS: developer notes

User documentation for the macOS app (features, install, data, limitations) is in
[MACOS.md](../MACOS.md) ([Türkçe](../MACOS.tr.md)). This page is for people who build or change the code in `mac/`.

**Status:** version 1.0.10 in `mac/src/RdpManager.Mac/RdpManager.Mac.csproj`. No public macOS release has been published yet.

## Layout

```
mac/
  RdpManager.Mac.sln
  build-app.sh                 builds "RDP Manager.app" and zips it -> mac/dist/
  native/
    build-native.sh            builds FreeRDP + OpenSSL (static) and the bridge -> mac/native/out/<rid>/
    rdpbridge/rdpbridge.c      small C library between the app and FreeRDP (librdpbridge.dylib / .so)
  src/RdpManager.Mac/          Avalonia app (.NET 8)
    Services/                  Keychain, RDP bridge interop, sessions, clipboard files, import, groups
    Views/                     main window, session view, dialogs, settings
    Packaging/                 Info.plist, app icon
  tests/RdpManager.Mac.Tests/  xUnit tests (synthetic data only)
  THIRD-PARTY-NOTICES.md
```

The Windows app in `src/` is not changed by anything in this folder.

## Code shared with the Windows app

These files are compiled into the macOS app as links from `src/RdpManager` (see `RdpManager.Mac.csproj`),
so both apps keep the same data format and interface texts:

- `Models/CredentialProfile.cs`
- `Services/AppSettings.cs`, `AtomicFile.cs`, `ConnectionStore.cs`, `DataBackup.cs`, `Loc.cs`, `Logger.cs`, `ProfileStore.cs`
- `Localization/*.json`
- `Assets/logo.png`

A change to one of them affects both apps. Run the Windows **and** macOS tests, and keep the JSON format
backward compatible (add fields with safe defaults; unknown fields are preserved).

## Building

Requirements on a Mac: the .NET 8 SDK, Xcode command line tools, `brew install cmake ninja pkgconf`.

```sh
mac/native/build-native.sh osx-arm64   # or osx-x64; FREERDP_VERSION / OPENSSL_VERSION can override the pinned versions
mac/build-app.sh osx-arm64             # -> mac/dist/RDPManager-<version>-osx-arm64.zip
dotnet test mac/RdpManager.Mac.sln
```

`build-app.sh` publishes a self-contained single-file app, so `Contents/MacOS` holds only Mach-O files, and
signs it **ad-hoc** (`codesign` on macOS, or `rcodesign` on Linux if installed). It is not signed with a
Developer ID and not notarized. Licenses of the bundled components are copied to
`RDP Manager.app/Contents/Resources/Licenses/`.

## Developing without a Mac

`mac/native/build-native.sh linux-x64` builds the same bridge on Linux (needs cmake, ninja, a C compiler and
`libssl-dev`). The unit tests are written to run on Linux too (`dotnet test mac/RdpManager.Mac.sln`). Keychain tests
do their work only on macOS, and the Keychain round-trip test only when `RDPMANAGER_KEYCHAIN_TEST=1` is set;
elsewhere they return early and are reported as passed. Real app builds for macOS come from CI.

Set `RDPMANAGER_DATA` to a temporary folder to keep test data away from your real connections.

## CI

[`.github/workflows/mac.yml`](../.github/workflows/mac.yml) runs on pushes to `main` and `macos` and on pull
requests to `main`, but only when files in `mac/`, the shared files above or the workflow itself change. It:

1. runs the unit tests on `macos-latest` with a temporary keychain,
2. builds FreeRDP, the bridge and the app for `osx-arm64` (`macos-latest`) and `osx-x64` (`macos-15-intel`),
3. starts the app for a few seconds as a smoke test (checks the code signature, that the process stays up and that the log reports the FreeRDP engine),
4. uploads the zips as workflow artifacts for 14 days.

Workflow artifacts are for testing. They are not releases; see [RELEASING.md](../RELEASING.md).

## License

The app's own code is MIT. FreeRDP and OpenSSL are Apache-2.0, Avalonia and .NET are MIT; see
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
