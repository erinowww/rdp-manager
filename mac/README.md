# RDP Manager for macOS

A macOS version of RDP Manager. It lives in this folder and is built and released separately;
the Windows app in `src/` is not changed by it.

> **Status: preview (1.0.0).** Unit-tested and built for both Mac types, but not yet tried widely on real Macs.
> Please report what you find in the issues.

## What it does

- Keeps your saved Remote Desktop connections in one list (tile or list view), with search and favorites.
- Opens a connection in Microsoft's free **Windows App** (formerly *Microsoft Remote Desktop*) with
  one click, using the same connection settings as the Windows app (auto-reconnect, clipboard,
  printers, certificate check, full screen).
- Keeps passwords only in the **macOS Keychain**, never in its files. Credential profiles work as on Windows.
- Reads and writes the **same JSON files** as the Windows app, and can import `connections.json`
  (and `profiles.json` next to it) from a Windows PC: menu **⋯ > Import from the Windows app**.
- English and Turkish, light and dark appearance, macOS menu bar with ⌘N, ⌘F and ⌘,.
- No telemetry; the app makes no network connections of its own.

## Requirements

- macOS 12 (Monterey) or later, Apple silicon or Intel.
- [Windows App](https://apps.apple.com/app/id1295203466) from the App Store (free).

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

macOS has no built-in Remote Desktop engine that another app can embed, so some features cannot
be ported as they are:

| Windows app | macOS app |
| --- | --- |
| Sessions inside the RDP Manager window, switching between them | Each connection opens in Windows App, which has its own window and session switching. In full screen, macOS's own three/four-finger swipe moves between sessions. |
| Password passed to the session automatically | Windows App can't take a password from another app. A saved password is put on the clipboard for 60 seconds: paste it with ⌘V when Windows App asks. |
| Screenshot thumbnails on the tiles, in-app screenshot | Not available (the session is not in this app). Tiles show the connection's initial. |
| Update check from a shared folder | Not included. |
| Start-up logo | Not included. |

Passwords saved on Windows stay in Windows Credential Manager; after an import, save them again on the Mac if you want.

## Data

`~/Library/Application Support/RdpManager/` (`connections.json`, `profiles.json`, `settings.json`, `logs/`).
Keychain items: service **RDP Manager**, account `TERMSRV/<server>` or `RdpManager/Profil/<id>`.

## Build

Needs the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```sh
mac/build-app.sh            # Apple silicon -> mac/dist/RDPManager-<version>-osx-arm64.zip
mac/build-app.sh osx-x64    # Intel
dotnet test mac/RdpManager.Mac.sln
```

The UI uses [Avalonia](https://avaloniaui.net/) (MIT). Platform-neutral code (storage, settings,
profiles, the `.rdp` file writer, interface text) is compiled in from `src/RdpManager` as links,
so both apps keep the same file format. CI: `.github/workflows/mac.yml` (runs only for `mac/` and
those shared files).

---

## Türkçe özet

RDP Manager'ın macOS sürümü. Windows uygulamasından ayrı derlenir ve yayınlanır; `src/` altındaki
Windows koduna dokunmaz. Bağlantılar Microsoft'un ücretsiz **Windows App** uygulamasında açılır,
şifreler yalnızca **Anahtar Zinciri**'nde tutulur, kayıt dosyaları Windows sürümüyle aynı biçimdedir
(**⋯ > Windows uygulamasından içe aktar** ile Windows'taki bağlantılar alınabilir).

Kurulum: zip'i açın, **RDP Manager.app**'i *Uygulamalar*'a taşıyın. Uygulama Apple tarafından
onaylanmadığı (notarize edilmediği) için ilk açılışta macOS durdurur: **Bitti**'ye basın, *Sistem
Ayarları > Gizlilik ve Güvenlik*'te aşağı inip RDP Manager'ın yanındaki **Yine de Aç**'a tıklayın.
Yine açılmazsa Terminal'de `xattr -cr "/Applications/RDP Manager.app"` çalıştırıp tekrar açın.

Windows'taki uygulama içi oturumlar, otomatik şifre girişi, ekran görüntüsü kareleri ve klasörden
güncelleme Mac'te yok: macOS'ta gömülebilir bir Uzak Masaüstü bileşeni bulunmuyor. Kayıtlı şifre
bağlanırken 60 saniyeliğine panoya kopyalanır; Windows App sorduğunda ⌘V ile yapıştırın.
