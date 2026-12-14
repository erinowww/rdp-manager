# Contributing to RDP Manager

Thanks for your interest in improving RDP Manager. This is a small project with one maintainer, so clear, focused contributions are the easiest to review and merge.

## Ground rules

RDP Manager has a few principles that every change must keep:

- **Portable.** One exe, no installer, no admin rights (`asInvoker`). User data stays in `%APPDATA%\RdpManager`.
- **Lightweight.** No new NuGet packages in the application without a strong reason discussed in an issue first. Test-only packages are fine.
- **Private.** No telemetry, analytics, ads, crash upload or "phone home". The app must not open network connections other than the RDP connections the user starts and the optional update folder the user configures.
- **Passwords stay in Windows Credential Manager.** Never write a password, token or secret to a file, a log, a command line or the clipboard.
- **Don't break existing data.** Old `connections.json`, `profiles.json` and `settings.json` files must keep loading. Add fields with safe defaults instead of renaming or removing them.
- **Keep the feel.** Switching sessions should stay instant and smooth; measure before and after if you touch rendering, switching or full screen (see [docs/PERFORMANCE.md](docs/PERFORMANCE.md)).

## Before you start

- **Bugs:** open an issue with the bug template, or comment on an existing one.
- **Features:** please open a feature request or comment on the [roadmap](ROADMAP.md) item first, so we can agree on the approach before you spend time on it.
- **Small fixes** (typos, docs, obvious one-line bugs) can go straight to a pull request.

## Development setup

Requirements:

- Windows 10 or 11, x64
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022, JetBrains Rider or VS Code with the C# extension (any of them)

```powershell
git clone https://github.com/erinowww/rdp-manager.git
cd rdp-manager
dotnet run --project src/RdpManager          # run in Debug
dotnet test                                  # run the unit tests
build.cmd                                    # produce publish\RDPManager.exe
```

Use a separate data folder while developing so you don't touch your real connections:

```powershell
$env:RDPMANAGER_DATA = "$env:TEMP\RdpManager-dev"
dotnet run --project src/RdpManager
```

The project also compiles on Linux and macOS with the .NET 8 SDK (`EnableWindowsTargeting`), but the app and most tests only run on Windows.

## Project layout

```
src/RdpManager/
  Models/      RdpConnection, CredentialProfile
  Services/    Storage, Credential Manager, RDP ActiveX session, updates, theme, logging
  Views/       WPF windows (main window, full-screen session bar, dialogs)
tests/RdpManager.Tests/   xUnit tests (synthetic data, temporary data folder)
docs/                     Performance, testing and compatibility notes
```

## Coding guidelines

- Follow the existing style: C# 12, nullable enabled, file-scoped namespaces, small methods.
- Keep changes focused. A pull request that fixes one thing is reviewed much faster than one that also reformats or refactors unrelated code.
- Code comments in the existing code are in Turkish. New comments may be in English; please don't mass-translate existing comments in unrelated pull requests.
- User-facing text is never hard-coded. Add a key to **both** `src/RdpManager/Localization/en.json` and `tr.json`, then use `{DynamicResource L.<Key>}` in XAML or `Loc.T("<Key>", args)` in code. The tests fail if a key is missing, if the two files have different keys or placeholders, or if Turkish text is left in XAML.

### Adding a language

1. Copy `src/RdpManager/Localization/en.json` to `<code>.json` (two-letter ISO code, e.g. `de.json`) and translate the values. Keep `{0}`, `{1}` placeholders and their formats.
2. Add the code to `Loc.Supported` and its own name to `Loc.NativeNames` in `src/RdpManager/Services/Loc.cs`.
3. If Windows in that language should pick it automatically, extend `Loc.ResolveLanguage`.
4. Run `dotnet test`, then open every window in the new language and look for text that is cut off.

Missing keys fall back to English, so a partial translation still works.
- Dispose COM/ActiveX and GDI objects deterministically and unsubscribe event handlers you add.
- Anything that can fail at runtime (file I/O, COM calls) should log a warning and keep the app running.

## Tests

- Add or update unit tests in `tests/RdpManager.Tests` for logic you change (storage, parsing, version checks, etc.).
- Tests must not use real servers, real credentials or the network. Use synthetic values such as `server.example.test`.
- Behaviour that needs a real RDP server goes into the manual checklist in [docs/TESTING.md](docs/TESTING.md). Please say in your pull request which manual checks you ran.

## Pull requests

1. Fork the repository and create a branch from `main`.
2. Make your change, add tests, run `dotnet test`.
3. Update `CHANGELOG.md` under **Unreleased** if users will notice the change.
4. Open the pull request and fill in the template. CI (build and tests) must pass.
5. The maintainer aims to give a first response within a week. Please be patient and feel free to ping after that.

By contributing you agree that your contribution is licensed under the [MIT License](LICENSE).

## Privacy in issues and pull requests

Never post real server addresses, IP addresses, domain or user names, passwords, or screenshots of remote desktops that show internal data. Log files contain connection names, server addresses and user names: redact them before sharing.

## Code of conduct

This project follows the [Contributor Covenant](CODE_OF_CONDUCT.md). Be kind and assume good intent.
