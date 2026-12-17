# Releasing

How RDP Manager releases are versioned, built, checked and published. The Windows and macOS apps are versioned and released **separately**.

Only the maintainer publishes releases. Nothing in this document runs automatically except where it says *automated*.

## Versions and tags

| | Windows | macOS |
| --- | --- | --- |
| Version source | `<Version>` in `src/RdpManager/RdpManager.csproj` and `version` in `src/RdpManager/app.manifest` (`<Version>.0`) | `<Version>` in `mac/src/RdpManager.Mac/RdpManager.Mac.csproj` |
| Current version on `main` | 1.4.0 | 1.0.10 |
| Tag format | `v<version>`, for example `v1.4.0` (required by `release.yml`) | `mac-v<version>`, for example `mac-v1.0.10` (convention; no macOS release exists yet) |
| Release title | `RDP Manager <version> for Windows` | `RDP Manager <version> for macOS` |
| Files | `RDPManager-<version>-win-x64.exe`, `SHA256SUMS.txt` | `RDPManager-<version>-osx-arm64.zip`, `RDPManager-<version>-osx-x64.zip`, `SHA256SUMS.txt` |

Both apps follow [Semantic Versioning](https://semver.org/): patch for fixes, minor for new features, major for incompatible changes (for example to the data files, which should be avoided).

### Why links must not rely on `releases/latest`

GitHub's `releases/latest` points to the most recent non-prerelease **of either app**. Once a macOS release exists, `releases/latest` would show it to Windows users, and the other way round. Download links in the documentation therefore point to a specific tag (for example `releases/tag/v1.4.0`) and must be updated after each release (see the checklist).

## What is automated today

| Step | Windows | macOS |
| --- | --- | --- |
| Build and unit tests on every push and pull request to `main` | Automated: `build.yml`, `test.yml` | Automated: `mac.yml` (only when `mac/` or the shared files change) |
| Version consistency check (csproj, manifest, exe, tag) | Automated in `release.yml` | Not automated |
| Release files and `SHA256SUMS.txt` | Automated: `release.yml` runs when a GitHub Release is **published**, builds the exe, writes `SHA256SUMS.txt` and attaches both | Not automated: `mac.yml` produces zips as workflow artifacts (kept 14 days); they must be downloaded, checked and attached by hand |
| Code signing | None | Ad-hoc signature only, by `mac/build-app.sh` |
| Network-folder update for teams | Manual: `release.ps1` (see [docs/UPDATES.md](docs/UPDATES.md)) | Not applicable |

Workflow artifacts are temporary and are not releases. Never link to them from the documentation.

> [!WARNING]
> `release.yml` runs for **every** published release. For a macOS release its tag check fails on purpose (the tag is not `v<Windows version>`), so it attaches nothing. Expect that failed run until the workflow is made platform-aware.

## Windows release

1. **Prepare on `main`:** bump `<Version>` in `RdpManager.csproj` and `version` in `app.manifest`. Move the Windows entries under *Unreleased* in `CHANGELOG.md` to a new `## [x.y.z] - YYYY-MM-DD` section and update the compare links at the bottom.
2. **Verify:** `build.yml` and `test.yml` are green for the commit. Optionally run `release.yml` with *Run workflow* (`workflow_dispatch`) to build the files without publishing.
3. **Manual checks** on a real Windows machine (see [docs/TESTING.md](docs/TESTING.md)): start, connect, several sessions, switching, full screen, settings, both languages. Write down which checks were done.
4. **Publish:** create a GitHub Release with the tag `v<version>` on that commit and the release notes from the changelog. Publishing starts `release.yml`, which attaches the exe and `SHA256SUMS.txt`.
5. **After publishing:** see *After every release*.

## macOS release (manual)

1. **Prepare on `main`:** bump `<Version>` in `RdpManager.Mac.csproj` and add a macOS section to `CHANGELOG.md`.
2. **Verify:** `mac.yml` is green for the commit (unit tests, both builds, smoke test).
3. **Get the files:** download the `RDPManager-mac-osx-arm64-<sha>` and `RDPManager-mac-osx-x64-<sha>` artifacts of that run, or build them yourself with `mac/native/build-native.sh` and `mac/build-app.sh`.
4. **Checksums:**
   ```sh
   shasum -a 256 RDPManager-<version>-osx-arm64.zip RDPManager-<version>-osx-x64.zip > SHA256SUMS.txt
   ```
5. **Manual checks** on a real Mac: first start with Gatekeeper (**Open Anyway**), connect, several sessions, full screen, two-finger swipe, clipboard both ways, Keychain password, import from Windows files.
6. **Publish:** create a GitHub Release with the tag `mac-v<version>` and the title `RDP Manager <version> for macOS`, attach both zips and `SHA256SUMS.txt`. In the notes, state that the app is ad-hoc signed and not notarized.
7. **After publishing:** see *After every release*.

## After every release

- [ ] Download every attached file from the release page and check it with `SHA256SUMS.txt` (`sha256sum -c` / `shasum -a 256 -c`).
- [ ] Update the download links and version numbers in `README.md`, `README.tr.md`, `WINDOWS*.md` or `MACOS*.md`, `SECURITY.md` (supported versions) and `ROADMAP.md`.
- [ ] Make sure no document still describes the released features as unreleased, or the other way round.
- [ ] For team deployments on Windows, publish to the update folder with `release.ps1` if needed.

## Rolling back

- **Bad release files:** mark the GitHub Release as a pre-release or delete its assets, publish a fixed patch version with a new tag, and say what happened in the release notes. Do not move or reuse an existing tag.
- **Network-folder update (Windows):** put the previous exe and its `version.json` back in the update folder. Clients only install strictly newer versions, so users who already updated keep the new version until a newer fixed one is published. Data backups are in `%APPDATA%\RdpManager\backups`.
- **Data format problems:** never remove fields from the data files; older builds keep working because unknown fields are preserved (Windows 1.4.0 and later, macOS app).

## Possible future automation

Not implemented; listed so the current state is clear:

- A macOS release workflow that builds both architectures, writes `SHA256SUMS.txt` and attaches the files for `mac-v*` tags.
- Making `release.yml` run only for `v*` tags.
- Code signing (Windows) and Developer ID signing plus notarization (macOS).
- Build provenance attestations for release files.
