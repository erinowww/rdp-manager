<p align="center">
  <img src="src/RdpManager/Assets/logo.png" width="112" alt="RDP Manager logosu">
</p>

<h1 align="center">RDP Manager</h1>

<p align="center"><b>Birçok sunucu. Tek pencere.</b></p>

<p align="center">
Windows için hafif, kurulum gerektirmeyen, açık kaynak Uzak Masaüstü yöneticisi.<br>
Birçok RDP oturumunu tek pencerede açık tutun, tam ekranda bağlantı kesilmeden aralarında kayarak geçin.
</p>

<p align="center">
  <a href="https://github.com/erinowww/rdp-manager/releases/latest"><img src="https://img.shields.io/github/v/release/erinowww/rdp-manager?sort=semver&label=s%C3%BCr%C3%BCm" alt="Son sürüm"></a>
  <a href="https://github.com/erinowww/rdp-manager/releases"><img src="https://img.shields.io/github/downloads/erinowww/rdp-manager/total?label=indirme" alt="İndirme"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/build.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/build.yml/badge.svg?branch=main" alt="Derleme"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/test.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/test.yml/badge.svg?branch=main" alt="Testler"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/erinowww/rdp-manager?label=lisans" alt="MIT lisansı"></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D4?logo=windows" alt="Windows 10 | 11 x64">
  <img src="https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet" alt=".NET 8">
</p>

<p align="center"><a href="README.md">English</a> · <b>Türkçe</b></p>

![Kare görünüm](docs/screenshots/kare-gorunum.png)

## Neden?

Birden fazla Windows sunucusu yönetiyorsanız her sunucu için ayrı bir `mstsc` penceresi, kalabalık bir görev çubuğu ve tekrar tekrar yazılan şifreler tanıdık gelir. RDP Manager kayıtlı bağlantılarınızı tek yerde toplar ve **tek pencerenin içinde** açar. Her oturum arka planda bağlı kalır; başka bir sunucuya geçmek anlıktır ve uzak taraftaki hiçbir iş kesilmez.

## Özellikler

### Bağlı kalan oturumlar

- **Uygulama içi bağlantılar:** Windows'un kendi Uzak Masaüstü motoruyla (mstsc'nin kullandığı), ayrı pencere açmadan. Ek bir istemci kurulmaz.
- **Aynı anda birçok oturum:** Geçiş yalnızca diğer oturumları gizler; oturumlar çalışmaya ve bağlı kalmaya devam eder.
- **Animasyonlu tam ekran geçiş:** Tam ekranda, fareyle üst kenara gelince açılan ince bir çubukta oturumlar 1, 2, 3 diye sıralanır. Birini seçince mevcut masaüstü yana kayar, yenisi gelir; macOS'taki masaüstü geçişi gibi.
- **Tam ekrandan yeni bağlantı** (`+`), ekran görüntüsü, bağlantıyı kesme ve tam ekrandan çıkma aynı çubuktan.
- **Windows kısayolları uzak bilgisayarda** çalışır (Alt+Tab, Win+R vb.; tam ekran açılacak şekilde ayarlı bağlantılarda).
- **Otomatik yeniden bağlanma:** Ağ kısa süre koparsa oturum kendiliğinden yeniden kurulur.

### Düzenli bağlantılar

- **Kare görünüm** (her sunucunun son ekran görüntüsüyle) veya **liste görünümü**.
- **Arama**, **favoriler**, Windows temasını izleyen **açık/koyu tema**.
- **Kimlik profilleri:** Kullanıcı adı ve şifreyi bir kez girip birçok sunucuda kullanma.
- **Pano ve yazıcı yönlendirme**; **yalnızca uzak masaüstünün ekran görüntüsü** (`Resimler\RDP Manager` klasörüne kaydedilir ve panoya kopyalanır).
- Gerekirse **ayrı pencerede aç (mstsc)**.

### Göze batmayan yapı

- **Portable:** Tek exe. Kurulum yok, .NET kurulumu yok, **yönetici izni yok**.
- **Düşük kaynak tüketimi:** Arka plandaki oturumlar yeniden çizilmez, çözünürlük yalnızca boyut gerçekten değişince gönderilir, arka planda tarama yapılmaz. Bkz. [Performans](#performans).
- **Varsayılan olarak güvenli:** Şifreler yalnızca **Windows Kimlik Yöneticisi**'nde, sunucu sertifikası denetimi açık, telemetri yok. Bkz. [Güvenlik](#güvenlik).
- **Onaylı güncelleme:** Yeni exe bir ağ klasörüne yayınlanır; kullanıcılar "Güncelle" bildirimini görür, exe SHA-256 doğrulamasından sonra kendi yerinde değişir.

## 1.4.0'da neler değişti?

1.4.0 ilk herkese açık sürümdür. Uygulamanın özellikleri, tasarımı ve davranışı 1.3.2 ile aynıdır; bu sürüm güvenlik denetimleri ekler, birkaç uç durum hatasını giderir ve projeyi açık geliştirmek için gerekenleri getirir.

| Konu | 1.3.2 (önce) | 1.4.0 (şimdi) |
| --- | --- | --- |
| Güncelleme bütünlüğü | Güncelleme klasöründeki exe denetlenmeden kuruluyordu | `release.ps1` exe'nin SHA-256 özetini `version.json`'a yazar; uygulama eşleşmeyen güncellemeyi reddeder (eski `version.json` dosyaları çalışmaya devam eder) |
| Ayarların ve profillerin kaydı | `settings.json` ve `profiles.json` yerinde üzerine yazılıyordu; kayıt sırasında çökme dosyayı bozabilirdi | `connections.json` gibi atomik yazılıyor |
| Bozuk `connections.json` | Dosya bozuk ve yedeği alınamıyorsa uygulama açılmayabiliyordu | Uygulama açılır, sorunu günlüğe yazar, bozuk dosyaya dokunmaz |
| Kapanan oturumlar | Olay bağlantıları RDP bileşenine bağlı kalıyordu | Oturum kapanınca ayrılıyor |
| "Ayrı pencerede aç" | Her açılışta bir süreç tutamacı kalıyordu | Tutamaç hemen bırakılıyor; mstsc açık kalır |
| Oluşturulan `.rdp` dosyaları | Elle düzenlenmiş sunucu/kullanıcı adındaki satır sonu ek ayar ekleyebilirdi | Kontrol karakterleri temizleniyor |
| `release.ps1` ile yayın | Exe sürümü okunamasa da yayınlıyordu | Hata verip duruyor |
| Performans ölçümü | Yerleşik yol yoktu | İsteğe bağlı geçiş süresi günlüğü (`RDPMANAGER_PERFLOG=1`) ve `tools/Measure-RdpManager.ps1` |
| Otomatik testler | Yoktu | 60 birim testi (kayıtlar, JSON bütünlüğü, `.rdp` üretimi, güncelleme mantığı, günlükler) |
| Derleme ve sürüm | `build.cmd` ile elle | GitHub Actions her değişikliği derleyip test eder; sürümlere exe ve `SHA256SUMS.txt` otomatik eklenir |
| Dokümantasyon | Türkçe README | İngilizce ve Türkçe README, güvenlik politikası, katkı rehberi, yol haritası, sürüm geçmişi, performans/test/uyumluluk dokümanları, issue ve PR şablonları |

Değişmeyenler: arayüz, kayma animasyonu, tam ekran çubuğu, `%APPDATA%\RdpManager` içindeki verileriniz ve ağ klasöründen güncelleme akışı. Tam liste: [CHANGELOG.md](CHANGELOG.md).

## Ekran görüntüleri

| Kare görünüm | Liste görünümü (koyu tema) | Yeni bağlantı |
| --- | --- | --- |
| ![Kare görünüm](docs/screenshots/kare-gorunum.png) | ![Liste görünümü, koyu tema](docs/screenshots/liste-koyu.png) | ![Yeni bağlantı penceresi](docs/screenshots/yeni-baglanti.png) |

## Kurulum

1. [Son sürümden](https://github.com/erinowww/rdp-manager/releases/latest) `RDPManager-<sürüm>-win-x64.exe` dosyasını indirin.
2. İsteğe bağlı ama önerilir: Aynı sürümdeki `SHA256SUMS.txt` ile doğrulayın:
   ```powershell
   Get-FileHash .\RDPManager-1.4.0-win-x64.exe -Algorithm SHA256
   ```
3. Exe'yi yazma izniniz olan bir klasöre koyun (ör. `Belgeler\RDP Manager`) ve çalıştırın. İsterseniz kısayol oluşturun.

İlk açılışta görülebilecek uyarılar:

- **"Windows bilgisayarınızı korudu" (SmartScreen):** Exe henüz dijital olarak imzalı olmadığı için indirilen kopyada çıkabilir. "Ek bilgi > Yine de çalıştır" ile açılır ya da dosyanın Özellikler'inde "Engellemeyi kaldır" işaretlenir. Ağ paylaşımından veya USB'den kopyalanınca genelde çıkmaz.
- **Uzak sunucunun sertifika uyarısı:** Sunucunun sertifikası tanınmıyorsa çıkar. İç sunucular için bağlantı ayarında "Sunucu sertifikası uyarısını sorma" işaretlenebilir (bu, sunucunun taklit edilmesine karşı korumayı kaldırır).
- İlk açılışta exe'nin içindeki birkaç Windows bileşeni `%TEMP%\.net\RDPManager` klasörüne açılır; bu normaldir.

Her kullanıcının bağlantıları, profilleri ve ayarları kendi hesabındadır (`%APPDATA%\RdpManager`). Exe'yi yenisiyle değiştirmek kayıtları silmez; exe'yi başka birine vermek de kimsenin kayıtlarını ya da şifresini taşımaz.

## Gereksinimler

- Windows 10 veya 11, 64 bit
- Başka bir şey gerekmez: .NET exe'nin içindedir, Uzak Masaüstü istemcisi Windows'ta vardır
- Exe için ~140 MB disk alanı (sıkıştırma bilerek kapalı; sıkıştırılmış exe açıkken ~90 MB daha fazla bellek kullanıyor)

Ayrıntılar: [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md) (İngilizce).

## Kullanım

1. **+ Yeni bağlantı** ile sunucu adresini, isterseniz kullanıcı adı ve şifreyi (Kimlik Yöneticisi'nde saklanır) ya da bir kimlik profilini girin.
2. Bağlantıya çift tıklayın ya da bağlan düğmesine basın. Uygulamanın içinde, ayarlıysa tam ekranda açılır.
3. **Tam ekran:** Fareyi üst kenara götürünce oturum çubuğu açılır. Bir oturum numarasına tıklayınca ona kayarak geçilir; `+` ile başka bir kayıtlı bağlantı açılır; kamera ile ekran görüntüsü alınır; çıkış düğmesiyle pencereye dönülür.
4. **Pencere modu:** Açık oturumlar sol menüde listelenir; tıklayarak geçilir.
5. **Bağlantıyı kes** bağlantıyı kapatır ama sunucudaki oturumunuz açık kalır (mstsc'yi kapatmak gibi).

Ayarlar (logo menüsü > Ayarlar): tema, yeni bağlantılar tam ekran açılsın, açık bağlantı varken kapatırken sor, yazıcı yönlendirme, güncelleme klasörü.

### Güncelleme (onaylı, isteğe bağlı)

1. Değişiklik yapılır, `build.cmd` ile `publish\RDPManager.exe` üretilir ve önce kendi bilgisayarınızda denenir.
2. Uygun bulununca yayınlanır: `powershell -File release.ps1 -Folder \\sunucu\paylasim\RDPManager -Notes "Yenilikler"`. Bu, exe'yi ve SHA-256 özetini içeren `version.json`'u paylaşım klasörüne koyar.
3. Kullanıcılar uygulamayı açtığında (ya da menüden "Güncellemeleri denetle") üstte "Yeni sürüm hazır" bildirimini görür; **Güncelle**'ye basınca exe doğrulanır, kendi yerinde değişir ve uygulama yeniden açılır. Kayıtlar, profiller ve ayarlar korunur.

Güncelleme klasörü Ayarlar'dan girilir (boşsa hiç denetlenmez). Uygulama yalnızca bu klasördeki iki dosyayı okur; internete çıkmaz. Exe'nin bulunduğu klasöre kullanıcının yazma izni olmalıdır (`Program Files` olmaz). Paylaşım klasörüne yalnızca sürüm yayınlayan kişilerin yazabilmesi önerilir.

## Güvenlik

- **Şifreler** hiçbir dosyaya, günlüğe ya da komut satırına yazılmaz; yalnızca Windows Kimlik Yöneticisi'nde, o kullanıcıya özel tutulur (`TERMSRV/<sunucu>` ve profiller için `RdpManager/Profil/<Id>`). Bağlantı veya profil silinince kaydı da silinir.
- **Yönetici izni** istenmez (`asInvoker`). **Telemetri yoktur.** Uygulama kendisi internete bağlanmaz; tek ağ erişimi açtığınız RDP oturumları ve ayarlıysa güncelleme klasörüdür.
- **Sertifika denetimi** varsayılan olarak açıktır; yalnızca bağlantı başına kapatılabilir.
- **Günlükler** (`%APPDATA%\RdpManager\logs`) bağlantı adı, sunucu ve kullanıcı adını içerir, şifre içermez; 30 günden eskiler silinir.
- **Önizlemeler:** Kare görünüm için yalnızca bağlandıktan birkaç saniye sonra ve bağlantı kapatılırken küçük bir ekran görüntüsü alınır (`%APPDATA%\RdpManager\thumbs`); hiçbir yere gönderilmez. Kapatma seçeneği yol haritasında.

Güvenlik açığı bildirimi için: [SECURITY.md](SECURITY.md) (lütfen herkese açık issue açmayın).

## Performans

- Arka plandaki oturumlar gizlenir (kapatılmaz, boyutu değişmez); geri dönünce uzak ekran baştan çizilmez.
- Geçiş animasyonu canlı oturumu değil, yarım çözünürlükteki iki anlık görüntüyü 380 ms kaydırır.
- Önizlemeler oturum başına yalnızca iki kez diske yazılır; boştayken zamanlayıcı, ping veya tarama yoktur.

1, 5, 10 ve 20 oturum, uzun süreli kullanım ve aç-kapa senaryoları için ölçüm yöntemi: [docs/PERFORMANCE.md](docs/PERFORMANCE.md). Bu yöntemle ölçülmemiş değerler burada iddia edilmez.

## Kaynaktan derleme

Gereksinim: Windows 10/11 ve [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```
build.cmd                                  -> publish\RDPManager.exe (self-contained, tek dosya)
dotnet run --project src\RdpManager        geliştirme sırasında
dotnet test                                birim testleri
```

Gerçek kayıtlarınıza dokunmadan geliştirmek için `RDPMANAGER_DATA` ortam değişkenini geçici bir klasöre ayarlayın.

## Katkı

Hata bildirimi, öneri ve pull request'ler memnuniyetle karşılanır: [CONTRIBUTING.md](CONTRIBUTING.md) (İngilizce). Bildirimlerde **gerçek sunucu adresi, kullanıcı adı veya şifre paylaşmayın.**

## Lisans

[MIT](LICENSE) © 2026 erinowww
