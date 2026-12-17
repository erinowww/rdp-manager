# Team updates from a network folder

This feature exists only in the **Windows app**. The macOS app has no update mechanism.

RDP Manager can update itself from a shared folder that you control. This is optional: if no update folder is set, the app never checks for updates. There is no automatic download from the internet and nothing is installed without the user clicking **Update**.

## How it works

1. A maintainer builds and tests a new version, then publishes it to the share:
   ```powershell
   build.cmd                                   # -> publish\RDPManager.exe
   powershell -File release.ps1 -Folder \\fileserver\share\RDPManager -Notes "What's new"
   ```
   `release.ps1` copies the exe and writes `version.json` with the version, the notes and the exe's SHA-256.
2. Users enter the same folder in **Settings > Update folder**.
3. When the app starts (or on **Check for updates** in the logo menu) it reads `version.json`. If the version is newer, a banner shows **New version available**.
4. When the user clicks **Update**:
   - the new exe is copied next to the current one as `RDPManager.exe.new`;
   - its SHA-256 is compared with `version.json`; on a mismatch the update stops and nothing changes;
   - `connections.json`, `profiles.json` and `settings.json` are copied to `%APPDATA%\RdpManager\backups\<time>-before-<version>\` (the five newest backups are kept);
   - the exe is swapped (the old one is kept as `RDPManager.exe.old` until the next start) and the app restarts.

Open RDP sessions are disconnected when the app restarts; sessions on the servers stay signed in. The user is asked first.

## Requirements and advice

- The user needs write access to the folder that holds the exe (so not `Program Files`).
- Only release maintainers should be able to write to the share.
- Older `version.json` files without a hash still work; the hash check is skipped for them.

## Restoring data from a backup

Backups are plain copies of the JSON files and contain no passwords. To roll back, close RDP Manager and copy the files from the backup folder back to `%APPDATA%\RdpManager`. The previous exe is `RDPManager.exe.old` in the exe's folder until the app is started again.

## GitHub Releases

Public releases on GitHub are separate from this mechanism. They are downloaded by hand; the app does not check GitHub. See [WINDOWS.md](../WINDOWS.md#download-and-install) for verifying a download with `SHA256SUMS.txt`.
