# RDP Manager for macOS

A macOS version of RDP Manager. It lives in this folder and is built and released separately;
the Windows app in `src/` is not changed by it.

<p align="center"><img src="../docs/media/mac-demo-en.gif" width="820" alt="RDP Manager on macOS: library, groups, full screen and sliding between sessions (sample test servers)"></p>

> **Status: 1.0.10.** Used daily on an Apple silicon Mac; built and tested for Apple silicon and Intel.
> Please report what you find in the issues.

## What it does

- Connects to Windows computers and servers **by itself**, with a built-in Remote Desktop engine
  ([FreeRDP](https://github.com/FreeRDP/FreeRDP)). No other app is needed.
- Sessions open **inside the RDP Manager window**. Keep several connected and switch between them from
  the sidebar; full screen with ⌃⌘F.
- **Clipboard in both directions**, text and files (e.g. an Excel file or a whole folder): copy on the Mac and
  paste on the server, or the other way round. ⌘C / ⌘V work on the remote side too (Command acts as Ctrl there).
- **Full screen like Windows App:** move the pointer to the top edge for a bar with every open session; swipe
  left or right with two fingers on the trackpad (or ⌃⌘← / ⌃⌘→) and the desktops slide. A short label shows
  which session you are on; at the first or last one the picture springs back instead of wrapping around.
- **Your own groups:** **+** next to *Groups* in the sidebar, drag a connection onto a group or use its ⋯ menu.
  Grouped connections stay in *All connections*, unless you right-click the group and hide it there.
- The remote resolution follows the window size, so the picture stays sharp. Text and icons on the remote
  Windows are scaled to match the Mac screen (200% on Retina); change it under **Display** in the session bar
  or in Settings. Lost connections reconnect by themselves.
- Passwords only in the **macOS Keychain**, never in the app's files; credential profiles as on Windows.
  Keychain items are readable only while the Mac is unlocked and never leave it (no iCloud sync).
  Server certificates are checked and remembered; a changed certificate is always shown to you before
  connecting. TLS/NLA only (the old RDP security layer is off). App data folders are readable by you only.
- Saved connections in a modern library (tiles or list, favorites, recent, search). Reads and writes
  the **same JSON files** as the Windows app and can import them: **⋯ > Import from the Windows app**.
- English and Turkish, light and dark appearance. No telemetry.

## Requirements

- macOS 12 (Monterey) or later, Apple silicon or Intel.

## Install

1. Download `RDPManager-<version>-osx-arm64.zip` (Apple silicon: M1/M2/M3/M4) or
   `RDPManager-<version>-osx-x64.zip` (Intel) and unzip it.
2. Move **RDP Manager.app** to *Applications*.
3. First launch: the app is ad-hoc signed but not notarized by Apple, so macOS stops the first
   double-click ("Apple could not verify..."). Click **Done**, then open *System Settings > Privacy &
   Security*, scroll down and click **Open Anyway** next to RDP Manager. On macOS 14 and earlier,
   right-click the app > **Open** > **Open** also works. You only do this once.

   If macOS still refuses, remove the download flag in Terminal and open it again:

   ```sh
   xattr -cr "/Applications/RDP Manager.app"
   ```

## Differences from the Windows app

| Windows app | macOS app |
| --- | --- |
| Three-finger swipe between sessions | Two-finger swipe in full screen, the top bar or ⌃⌘← / ⌃⌘→. |
| Screenshot thumbnails on the tiles, in-app screenshot | Not yet. Tiles show a color and the connection's initial. |
| Printer redirection, sound | Sound plays on the Mac. Printers are not redirected yet. |
| Update check from a shared folder, start-up logo | Not included. |

Passwords saved on Windows stay in Windows Credential Manager; after an import, save them again on the Mac if you want.

## Data

`~/Library/Application Support/RdpManager/` (`connections.json`, `profiles.json`, `settings.json`, `logs/`).
Keychain items: service **RDP Manager**, account `TERMSRV/<server>` or `RdpManager/Profil/<id>`.

## Build

On a Mac with the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), Xcode command line
tools and `brew install cmake ninja pkgconf` (OpenSSL is built from source by the script):

```sh
mac/native/build-native.sh osx-arm64   # RDP engine: FreeRDP (static) + bridge -> mac/native/out/
mac/build-app.sh osx-arm64             # -> mac/dist/RDPManager-<version>-osx-arm64.zip
dotnet test mac/RdpManager.Mac.sln
```

Use `osx-x64` for Intel Macs. `build-native.sh linux-x64` builds the same engine on Linux for development.

The UI uses [Avalonia](https://avaloniaui.net/) (MIT), the RDP engine is FreeRDP (Apache-2.0); see
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Platform-neutral code (storage, settings, profiles,
interface text) is compiled in from `src/RdpManager` as links,
so both apps keep the same file format. CI: `.github/workflows/mac.yml` (runs only for `mac/` and
those shared files).

---

## Türkçe özet

RDP Manager'ın macOS sürümü. Windows uygulamasından ayrı derlenir ve yayınlanır; `src/` altındaki
Windows koduna dokunmaz. Uzak Masaüstü bağlantısını **kendi içindeki motorla** (FreeRDP) kurar,
başka uygulama gerekmez. Oturumlar uygulama penceresinde açılır, kenar çubuğundan aralarında geçilir,
⌃⌘F ile tam ekran olur. Tam ekranda **iki parmakla yatay kaydırarak** açık bağlantılar arasında geçilir
(sonda/başta geri sekme, ortada hangi bağlantıda olduğunuzu gösteren etiket); üst kenara gelince bağlantı
çubuğu kayarak iner, ⌃⌘← / ⌃⌘→ de çalışır. **Pano iki yönlü çalışır**: metin ve dosyalar (Excel dahil)
Mac'te kopyalanıp sunucuda yapıştırılabilir, tersi de olur. Bağlantıları **kendi gruplarınızda**
toplayabilir (kenar çubuğunda *Gruplar +*), bir grubu sağ tıklayıp *Tüm bağlantılarda gizle* diyebilirsiniz. Uzak Windows'taki yazı boyutu Mac ekranına göre ayarlanır (Retina'da %200);
oturum çubuğundaki **Görüntü** menüsünden veya Ayarlar'dan değiştirilebilir. Şifreler yalnızca bu Mac'e bağlı **Anahtar Zinciri**'nde tutulur (iCloud'a gitmez); sunucu sertifikası ilk bağlantıda sabitlenir, değişirse sorulur; yalnızca TLS/NLA kullanılır; kayıt dosyaları Windows
sürümüyle aynı biçimdedir (**⋯ > Windows uygulamasından içe aktar**).

Kurulum: zip'i açın, **RDP Manager.app**'i *Uygulamalar*'a taşıyın. Uygulama Apple tarafından
onaylanmadığı (notarize edilmediği) için ilk açılışta macOS durdurur: **Bitti**'ye basın, *Sistem
Ayarları > Gizlilik ve Güvenlik*'te aşağı inip RDP Manager'ın yanındaki **Yine de Aç**'a tıklayın.
Yine açılmazsa Terminal'de `xattr -cr "/Applications/RDP Manager.app"` çalıştırıp tekrar açın.
