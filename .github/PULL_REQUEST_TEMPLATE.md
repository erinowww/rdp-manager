## What does this change?

<!-- One or two sentences. Link the issue it fixes, e.g. "Fixes #12". -->

## Why?

<!-- The problem this solves for users. -->

## How was it tested?

<!-- Tick what you actually did. Untested is fine, just say so. -->

- [ ] `dotnet test` passes locally
- [ ] Built with `build.cmd` and ran the exe
- [ ] Connected to a real RDP server (Windows version of the server: ...)
- [ ] Tried with several open sessions (how many: ...)
- [ ] Checked light and dark theme
- [ ] Checked at more than 100% display scaling (which: ...)

## Checklist

- [ ] No new NuGet packages in the application (test-only packages are fine; explain if you need one)
- [ ] No telemetry, analytics, ads or new network connections
- [ ] Passwords stay in Windows Credential Manager and are never written to files or logs
- [ ] Existing user data (`%APPDATA%\RdpManager`) still loads
- [ ] `CHANGELOG.md` updated under **Unreleased** if users will notice the change
- [ ] Screenshots or a short clip attached for UI changes

<!-- Please do not include real server names, IP addresses, user names or passwords in screenshots or logs. -->
