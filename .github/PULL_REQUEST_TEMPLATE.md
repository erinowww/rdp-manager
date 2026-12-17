## What does this change?

<!-- One or two sentences. Link the issue it fixes, e.g. "Fixes #12". -->

## Why?

<!-- The problem this solves for users. -->

## Type of change

<!-- Tick all that apply. -->

- [ ] Windows app (`src/`, `tests/`)
- [ ] macOS app (`mac/`)
- [ ] Shared code used by both apps (files in `src/RdpManager` that `mac/` compiles in, `Localization/*.json`)
- [ ] Documentation only
- [ ] CI/CD or repository configuration (`.github/`)

## How was it tested?

<!-- Tick what you actually did. "Not tested" is fine, just say so.
     Documentation-only changes: describe how you checked links and rendering, and skip the app checks. -->

- [ ] Windows unit tests pass (`dotnet test`)
- [ ] macOS unit tests pass (`dotnet test mac/RdpManager.Mac.sln`)
- [ ] Built and started the app (Windows: `build.cmd`; macOS: `mac/build-app.sh`)
- [ ] Connected to a real RDP server (server Windows version: ...)
- [ ] Tried with several open sessions (how many: ...)
- [ ] Checked light and dark theme, English and Turkish
- [ ] Checked at more than 100% display scaling (which: ...)
- [ ] Documentation: links and images checked, English and Turkish pages kept in sync

## Checklist

- [ ] No new NuGet packages in the applications (test-only packages are fine; explain if you need one)
- [ ] No telemetry, analytics, ads or new network connections
- [ ] Passwords stay in Windows Credential Manager / the macOS Keychain and are never written to files or logs
- [ ] Existing user data (`connections.json`, `profiles.json`, `settings.json`) still loads
- [ ] `CHANGELOG.md` updated under **Unreleased** (with the platform) if users will notice the change
- [ ] Screenshots or a short clip attached for UI changes

<!-- Do not include real server names, IP addresses, user names, passwords or unredacted logs in screenshots or text. -->
