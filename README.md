# RDP Manager

![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows)
![.NET 8](https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet)
![Sürüm](https://img.shields.io/badge/s%C3%BCr%C3%BCm-1.3.2-blue)
![Lisans: MIT](https://img.shields.io/badge/lisans-MIT-green)

Kayıtlı Uzak Masaüstü (RDP) bağlantılarını tek pencerede toplayan, bağlantıları uygulamanın içinde (sekmeli, tam ekran) açan Windows uygulaması. Kurulum gerektirmez: tek exe, kopyala ve çalıştır.

![Kare görünüm](docs/screenshots/kare-gorunum.png)

## Özellikler

- **Uygulama içi bağlantılar:** Windows'un kendi RDP motoruyla, ayrı mstsc penceresi açmadan. Birden fazla oturum aynı anda açık kalır.
- **Tam ekran ve hızlı geçiş:** Üstteki çubuktan 1-2-3 diye oturumlar arasında kaydırmalı geçiş; tam ekrandan yeni bağlantı açma.
- **Kare ve liste görünümü:** Kare görünümde her bağlantının son ekran görüntüsü.
- **Kimlik profilleri:** Kullanıcı adı ve şifreyi bir kez girip birçok sunucuda kullanma; şifreler yalnızca Windows Kimlik Yöneticisi'nde.
- **Favoriler, arama, açık/koyu tema** (Windows temasını izler).
- **Pano, yazıcı ve ekran görüntüsü:** Kopyala-yapıştır, yazıcı yönlendirme, yalnızca uzak masaüstünün ekran görüntüsü.
- **Düşük tüketim:** 10 oturumda uygulamanın kendi yükü ~320 MB bellek, boşta işlemci ~%0.
- **Onaylı güncelleme:** Yeni sürüm ağ klasörüne yayınlanınca kullanıcılar tek tıkla güncelleme yapar.

| Liste görünümü (koyu tema) | Yeni bağlantı |
| --- | --- |
| ![Liste görünümü, koyu tema](docs/screenshots/liste-koyu.png) | ![Yeni bağlantı penceresi](docs/screenshots/yeni-baglanti.png) |

## Kullanıcılara dağıtım

`publish\RDPManager.exe` tek başına yeterlidir: kurulum, .NET veya yönetici izni gerekmez. Exe'yi istediğiniz klasöre kopyalayıp çalıştırın, isterseniz masaüstüne kısayol oluşturun.

- Gereksinim: Windows 10 veya 11, 64 bit. Uzak Masaüstü istemcisi Windows'ta zaten vardır.
- Boyut ~140 MB. Sıkıştırma bilerek kapalı; sıkıştırılmış exe açıkken ~90 MB daha fazla bellek kullanıyor.
- İlk açılışta exe'nin içindeki birkaç Windows bileşeni kullanıcının geçici klasörüne (`%TEMP%\.net\RDPManager`) açılır; bu normaldir.
- Her kullanıcının bağlantıları, profilleri ve ayarları kendi hesabındadır (`%APPDATA%\RdpManager`). Exe'yi başka birine vermek kimsenin kayıtlarını ya da şifresini taşımaz.

### İlk açılışta görülebilecek uyarılar

- **"Windows bilgisayarınızı korudu" (SmartScreen):** Exe dijital olarak imzalı olmadığı için, internetten, e-postadan veya Teams'ten indirilen kopyada çıkabilir. "Ek bilgi > Yine de çalıştır" ile açılır ya da dosyanın Özellikler'inde "Engellemeyi kaldır" işaretlenir. Ağ paylaşımından veya USB'den kopyalanınca genelde çıkmaz. Kalıcı çözüm: exe'yi bir kod imzalama sertifikasıyla imzalamak veya BT'nin exe'yi izinli listeye eklemesi.
- **Uzak sunucunun sertifika uyarısı:** Sunucunun sertifikası tanınmıyorsa çıkar. İç sunucular için bağlantı ayarında "Sunucu sertifikası uyarısını sorma" işaretlenebilir.

## Güncelleme (onaylı)

1. Değişiklik yapılır, `build.cmd` ile `publish\RDPManager.exe` üretilir ve önce yalnızca kendi bilgisayarınızda denenir.
2. Uygun bulununca yayınlanır: `powershell -File release.ps1 -Folder \\sunucu\paylasim\RDPManager -Notes "Yenilikler"`. Bu, exe'yi ve `version.json`'u paylaşım klasörüne koyar.
3. Kullanıcılar uygulamayı açtığında (ya da menüden "Güncellemeleri denetle") üstte "Yeni sürüm hazır" bildirimi görür; **Güncelle**'ye basınca exe kendi yerinde değişir ve uygulama yeniden açılır. Kayıtlar, profiller ve ayarlar korunur.

Güncelleme klasörü Ayarlar'dan girilir (boşsa hiç denetlenmez). Uygulama yalnızca bu klasördeki iki dosyayı okur; internete çıkmaz. Exe'nin bulunduğu klasöre kullanıcının yazma izni olmalıdır (Masaüstü, Belgeler vb.; `Program Files` olmaz).

## Güvenlik

- **Şifreler** hiçbir dosyaya yazılmaz; yalnızca Windows Kimlik Yöneticisi'nde, o kullanıcıya ve o bilgisayara özel şifreli olarak tutulur (`TERMSRV/<sunucu>` ve profiller için `RdpManager/Profil/<Id>`). Bağlantı veya profil silinince kaydı da silinir.
- **Yönetici izni** istenmez (`asInvoker`); uygulama kullanıcının kendi yetkileriyle çalışır.
- **Ağ:** Uygulama kendisi internete bağlanmaz; arka planda tarama, ping veya veri gönderimi yoktur. Tek istisna: güncelleme klasörü ayarlıysa açılışta o paylaşım klasöründeki `version.json` okunur. RDP bağlantısını Windows'un kendi Uzak Masaüstü bileşeni (mstscax) kurar.
- **Sertifika denetimi** varsayılan olarak açıktır; yalnızca bağlantı başına kapatılabilir.
- **Günlükler** (`%APPDATA%\RdpManager\logs`) yalnızca bağlantı adı, sunucu ve kullanıcı adını içerir, şifre içermez; 30 günden eskiler silinir.
- **Ekran görüntüsü:** Kare görünüm için yalnızca bağlanınca ve bağlantı kapatılırken uygulamanın kendi penceresinden küçük bir önizleme alınır (`%APPDATA%\RdpManager\thumbs`); sürekli görüntü alınmaz, hiçbir yere gönderilmez.

## Derleme

```
build.cmd
```

Çıktı: `publish\RDPManager.exe` (self-contained, tek dosya). Geliştirme sırasında: `dotnet run --project src\RdpManager`. .NET 8 SDK gerekir.

## Dosya yapısı

```
src/RdpManager/
  Models/                  RdpConnection, CredentialProfile
  Services/
    RdpClientControl.cs    Windows'un RDP bileşeni (ActiveX)
    RdpSession.cs          Uygulama içi oturum: bağlan, kes, çözünürlük
    RdpLauncher.cs         "Ayrı pencerede aç (mstsc)" için .rdp dosyası
    CredentialService.cs   Windows Kimlik Yöneticisi
    ProfileStore.cs        Kimlik bilgisi profilleri
    ConnectionStore.cs     connections.json
    AppSettings.cs         settings.json
    ThemeService.cs        Açık / koyu tema
    Logger.cs              Günlükler
  Views/                   Pencereler (ana pencere, açılış, ayarlar, profiller, geçiş çubuğu)
```

## Lisans

[MIT](LICENSE) © 2026 erinowww
