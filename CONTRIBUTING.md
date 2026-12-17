# Contributing to RDP Manager

Thanks for your interest in improving RDP Manager. This is a small project with one maintainer, so clear, focused contributions are the easiest to review and merge.

## Ground rules

Every change must keep these principles, on both platforms:

- **No administrator rights.** The Windows app is a portable exe (`asInvoker`, no installer); the macOS app runs as a normal user.
- **Private.** No telemetry, analytics, ads, crash upload or "phone home". The apps must not open network connections other than the RDP connections the user starts and, on Windows, the optional update folder the user configures.
- **Passwords stay in the operating system's credential store** (Windows Credential Manager, macOS Keychain). Never write a password, token or secret to a file, a log, a command line or the clipboard.
- **Don't break existing data.** Old `connections.json`, `profiles.json` and `settings.json` files must keep loading in both apps. Add fields with safe defaults instead of renaming or removing them.
- **Lightweight.** No new NuGet packages in the applications without a strong reason discussed in an issue first. Test-only packages are fine.
- **Keep the feel.** Switching sessions should stay instant and smooth; measure before and after if you touch rendering, switching or full screen (see [docs/PERFORMANCE.md](docs/PERFORMANCE.md)).

## Before you start

- **Bugs:** open an issue with the [bug template](https://github.com/erinowww/rdp-manager/issues/new?template=bug_report.yml), or comment on an existing one.
- **Features:** open a [feature request](https://github.com/erinowww/rdp-manager/issues/new?template=feature_request.yml) or comment on the related [roadmap](ROADMAP.md) item first, so the approach is agreed before you spend time on it.
- **Small fixes** (typos, documentation, obvious one-line bugs) can go straight to a pull request.
- **Security problems:** do not open an issue; follow [SECURITY.md](SECURITY.md).

## Repository structure

```
src/RdpManager/            Windows app (WPF, .NET 8)
  Models/  Services/  Views/  Localization/  Assets/
tests/RdpManager.Tests/    Windows unit tests (xUnit)
mac/                       macOS app (Avalonia, .NET 8) and its native RDP engine; see mac/README.md
  src/  tests/  native/
docs/                      Technical and user documentation
tools/                     Measure-RdpManager.ps1 (Windows performance measurement)
build.cmd, release.ps1     Windows build and network-folder publishing
.github/                   Workflows, issue and pull request templates
```

Some files in `src/RdpManager` (data storage, settings, profiles, logging, interface texts) are also compiled into the macOS app. A change there affects **both** apps. The list is in [mac/README.md](mac/README.md#code-shared-with-the-windows-app); an overview is in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Windows development

Requirements: Windows 10 or 11 (x64), the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), and Visual Studio 2022, JetBrains Rider or VS Code with the C# extension.

```powershell
git clone https://github.com/erinowww/rdp-manager.git
cd rdp-manager
dotnet run --project src/RdpManager          # run in Debug
dotnet test                                  # Windows unit tests (RdpManager.sln)
build.cmd                                    # produce publish\RDPManager.exe
```

Use a separate data folder so you don't touch your real connections:

```powershell
$env:RDPMANAGER_DATA = "$env:TEMP\RdpManager-dev"
dotnet run --project src/RdpManager
```

The Windows project also compiles on Linux and macOS (`EnableWindowsTargeting`), but the app only runs on Windows, and tests that load WPF types need Windows.

## macOS development

Requirements: a Mac with macOS 12 or later, the .NET 8 SDK, the Xcode command line tools and `brew install cmake ninja pkgconf`.

```sh
mac/native/build-native.sh osx-arm64   # once, and after changing the native code (osx-x64 on Intel)
dotnet test mac/RdpManager.Mac.sln     # macOS unit tests
mac/build-app.sh osx-arm64             # -> mac/dist/RDPManager-<version>-osx-arm64.zip
```

Details, including developing the bridge on Linux: [mac/README.md](mac/README.md).

## Coding guidelines

- Follow the existing style: C# 12, nullable enabled, file-scoped namespaces, small methods.
- Keep changes focused. A pull request that fixes one thing is reviewed much faster than one that also reformats or refactors unrelated code.
- Code comments in the existing code are mostly in Turkish. New comments may be in English; please don't mass-translate existing comments in unrelated pull requests.
- Dispose COM/ActiveX, GDI and native objects deterministically and unsubscribe event handlers you add.
- Anything that can fail at runtime (file I/O, COM calls, native calls) should log a warning and keep the app running.
- Never log passwords, clipboard content or remote screen content.

## Localization

User-facing text is never hard-coded. Both apps read their texts from `src/RdpManager/Localization/<language>.json`. Add a key to **both** `en.json` and `tr.json`, then use `{DynamicResource L.<Key>}` in WPF XAML or `Loc.T("<Key>", args)` in code. The Windows tests fail if a key is missing, if the two files have different keys or placeholders, or if Turkish text is left in XAML.

### Adding a language

1. Copy `src/RdpManager/Localization/en.json` to `<code>.json` (two-letter ISO code, for example `de.json`) and translate the values. Keep `{0}`, `{1}` placeholders and their formats.
2. Add the code to `Loc.Supported` and its own name to `Loc.NativeNames` in `src/RdpManager/Services/Loc.cs`.
3. If the system language should pick it automatically, extend `Loc.ResolveLanguage`.
4. Run the Windows and macOS tests, then open every window in the new language and look for text that is cut off.

Missing keys fall back to English, so a partial translation still works.

## Documentation

- English is the main language. `README`, `WINDOWS` and `MACOS` pages have Turkish copies (`*.tr.md`); if you change one language, change the other or say in the pull request that a translation is needed.
- Keep Windows content on the Windows pages and macOS content on the macOS pages. English pages use English screenshots, Turkish pages Turkish ones.
- Describe only what the code does today. Mark features that are on `main` but not in a release yet.
- Do not add performance numbers, test results or compatibility claims that were not measured or run.

## Tests

- Add or update unit tests for logic you change: `tests/RdpManager.Tests` (Windows) or `mac/tests/RdpManager.Mac.Tests` (macOS).
- Tests must not use real servers, real credentials or the network. Use synthetic values such as `server.example.test`.
- Behaviour that needs a real RDP server goes into the manual checklist in [docs/TESTING.md](docs/TESTING.md). Say in your pull request which manual checks you ran.
- Documentation-only changes don't need application tests.

## Pull requests

1. Fork the repository and create a branch from `main`.
2. Make your change, add tests, and run the tests for the platform(s) you touched.
3. Update `CHANGELOG.md` under **Unreleased** if users will notice the change, and say which platform it affects.
4. Open the pull request and fill in the template. CI must pass: `Build` and `Test` for Windows changes, `macOS` for changes in `mac/` or the shared files.
5. The maintainer aims to give a first response within a week. Feel free to ping after that.

By contributing you agree that your contribution is licensed under the [MIT License](LICENSE).

## Reporting bugs and requesting features

Use the issue templates. They ask for the platform, app version and operating system so problems can be reproduced. Questions are welcome as issues too.

## Privacy in issues and pull requests

Never post real server addresses, IP addresses, domain or user names, passwords, or screenshots of remote desktops that show internal data. Log files contain connection names, server addresses and user names: redact them before sharing. See [docs/PRIVACY.md](docs/PRIVACY.md#sharing-diagnostic-information-safely).

## Code of conduct

This project follows the [Contributor Covenant](CODE_OF_CONDUCT.md). Be kind and assume good intent.
