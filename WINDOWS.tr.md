<p align="center">
  <img src="src/RdpManager/Assets/logo.png" width="88" alt="RDP Manager logosu">
</p>

<h1 align="center">RDP Manager - Windows</h1>

<p align="center">
  Windows 10 ve 11 için, birçok Uzak Masaüstü oturumu tek pencerede.<br>
  <a href="README.tr.md">Genel bakış</a> &nbsp;·&nbsp; <b>Windows</b> &nbsp;·&nbsp; <a href="MACOS.tr.md">macOS</a> &nbsp;|&nbsp; <a href="WINDOWS.md">🇬🇧 English</a> · <b>🇹🇷 Türkçe</b>
</p>

<p align="center">
  <a href="https://github.com/erinowww/rdp-manager/releases/tag/v1.4.0"><img src="https://img.shields.io/badge/%C4%B0ndir-Windows%20i%C3%A7in%201.4.0-0078D4?style=for-the-badge&logo=windows&logoColor=white" alt="RDP Manager 1.4.0 Windows sürümünü indir"></a>
</p>

<p align="center"><img src="docs/media/windows-demo-tr.gif" width="820" alt="RDP Manager Windows: bağlanma, tam ekran, kenar oklarıyla üç oturum arasında kayarak geçiş, pencereye dönüş ve Görüntü menüsü"></p>
<p align="center"><sub>Gerçek uygulamayla, geçici bir test makinesinde kaydedildi; sunucular ve ekranlarındaki veriler uydurmadır.</sub></p>

> [!NOTE]
> **Son yayımlanan sürüm: [1.4.0](https://github.com/erinowww/rdp-manager/releases/tag/v1.4.0).** Tanıtım ve aşağıda *(sonraki sürüm)* olarak işaretlenen özellikler `main` dalındaki kaynak koddan gelir; 1.4.0 indirmesinde henüz yoktur. Hemen denemek için [kaynaktan derleyin](#kaynaktan-derleme). 1.4.0'dan bu yana değişenler: [CHANGELOG.md](CHANGELOG.md#unreleased) (İngilizce).

## Özellikler

**Bağlı kalan oturumlar**
- Windows Uzak Masaüstü bileşeniyle (mstsc'nin motoru) uygulama içinde açılan oturumlar.
- Aynı anda birçok oturum; arkadakiler yalnızca gizlenir.
- Tam ekranda fareyle üst kenara gelince açılan çubuk: oturum numarasını seçin, masaüstü Mac'teki gibi yana kayar.
- Tam ekranda **kenar okları** *(sonraki sürüm)*: fareyi sol ya da sağ kenarda kısa bir süre bekletin, o taraftaki oturumun adıyla bir ok kayarak çıkar; tıklayınca o oturuma kayarak geçilir. Tekrar tıklayıp devam edebilirsiniz.
- Precision Touchpad'de **üç parmakla kaydırma**: sola sonraki oturum, sağa önceki oturum.
- Aynı çubuktan yeni bağlantı, yalnızca uzak ekranın görüntüsü, bağlantıyı kesme ve tam ekrandan çıkma.
- Windows kısayolları (Alt+Tab, Win+R ...) oturumda çalışırken uzak bilgisayara gider. 1.4.0'da bu tam ekranda çalışır; sonraki sürümden itibaren pencerede de. Kısa ağ kopmalarında otomatik yeniden bağlanma.
- **Görüntü** menüsü *(sonraki sürüm)*: uzak Windows'ta yazı ve simge boyutu (otomatik, %100-300) ya da **uzaklaştırma** (%75 / %50): uzak masaüstünün daha fazlası ekrana sığar. Açık oturumlara hemen uygulanır.

**Düzenli bağlantılar**
- Son ekran görüntüleriyle kare görünüm ya da liste görünümü. Arama ve favoriler.
- Kimlik profilleri: kullanıcı adı ve şifreyi bir kez girip birçok sunucuda kullanın.
- Pano ve yazıcı yönlendirme. Gerekirse ayrı `mstsc` penceresinde açma.
- Windows'u izleyen açık/koyu tema. Türkçe ve İngilizce arayüz.

**Göze batmayan yapı**
- Tek portable exe; kullanıcı verileri `%APPDATA%\RdpManager` içinde. Veri dosyalarındaki tanınmayan alanlar korunur, güncellemeden önce veriler otomatik yedeklenir.
- İsteğe bağlı ekip güncellemesi: ağ klasöründen, kurulmadan önce SHA-256 ile doğrulanır. Kullanıcı **Güncelle**'ye basmadan hiçbir şey güncellenmez. Ayrıntı: [docs/UPDATES.md](docs/UPDATES.md) (İngilizce).

## Ekran görüntüleri

<table>
  <tr>
    <td align="center"><img src="docs/screenshots/tr/kare-gorunum.png" width="400" alt="Kare görünüm"><br><sub>Kare görünüm</sub></td>
    <td align="center"><img src="docs/screenshots/tr/liste-koyu.png" width="400" alt="Liste görünümü, koyu tema"><br><sub>Liste görünümü, koyu tema</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/screenshots/tr/yeni-baglanti.png" width="240" alt="Yeni bağlantı penceresi"><br><sub>Yeni bağlantı</sub></td>
    <td><sub>Görüntülerde örnek test sunucuları kullanılmıştır, gerçek veri yoktur.</sub></td>
  </tr>
</table>

## İndirme ve kurulum

1. **[1.4.0 sürümünden](https://github.com/erinowww/rdp-manager/releases/tag/v1.4.0)** `RDPManager-1.4.0-win-x64.exe` ve `SHA256SUMS.txt` dosyalarını indirin (tüm sürümler: [Releases](https://github.com/erinowww/rdp-manager/releases)).
2. İsteğe bağlı, önerilir: dosyayı doğrulayın.
   ```powershell
   (Get-FileHash .\RDPManager-1.4.0-win-x64.exe -Algorithm SHA256).Hash.ToLower()
   # SHA256SUMS.txt içindeki satırla karşılaştırın
   ```
   Sağlama toplamı, dosyanın yayımlandıktan sonra değişmediğini ya da bozulmadığını gösterir. Dosyayı kimin yayımladığını kanıtlamaz; exe kod imzalı değildir.
3. Exe'yi yazma izniniz olan bir klasöre koyun ve çalıştırın.

Exe henüz dijital imzalı olmadığı için SmartScreen "Windows bilgisayarınızı korudu" diyebilir. Önce sağlama toplamını doğrulayın, sonra **Ek bilgi > Yine de çalıştır** seçin ya da dosyanın Özellikler'inde **Engellemeyi kaldır**'ı işaretleyin.

**Gereksinimler:** Windows 10 veya 11, 64 bit. Başka bir şey gerekmez: .NET exe'nin içindedir, Uzak Masaüstü istemcisi Windows'ta vardır. Yaklaşık 140 MB disk alanı. Ayrıntı: [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md) (İngilizce).

## Hızlı başlangıç

1. **Yeni bağlantı**'ya tıklayın, sunucuyu ve isterseniz kullanıcı adı ile şifreyi (Kimlik Yöneticisi'nde saklanır) ya da bir kimlik profilini girin.
2. Bağlantıya çift tıklayın. Uygulamanın içinde, ayarlıysa tam ekranda açılır.
3. Tam ekranda fareyi üst kenara götürünce oturum çubuğu açılır; sol ya da sağ kenarda bekletince yandaki oturuma bir ok çıkar; ya da dokunmatik yüzeyde üç parmakla sola/sağa kaydırın.
4. **Bağlantıyı kes** bağlantıyı kapatır ama sunucudaki oturumunuz açık kalır (mstsc'yi kapatmak gibi).

Ayarlar (logo menüsü > **Ayarlar**): dil (Türkçe ya da İngilizce), tema, üç parmak kaydırma, kenar okları *(sonraki sürüm)*, yeni bağlantılar tam ekran, kapatırken sor, yazıcı yönlendirme, güncelleme klasörü.

> **Üç parmak kaydırma ve Windows:** Windows üç parmak kaydırmayı kendisi de kullanır (uygulama değiştirme). Yalnızca RDP Manager tepki versin diye **Ayarlar > Bluetooth ve cihazlar > Dokunmatik yüzey > Üç parmak hareketleri > Kaydırmalar** seçeneğini **Hiçbir şey** yapın (Windows 10'da **Ayarlar > Cihazlar > Dokunmatik yüzey**). Kaydırma yalnızca RDP Manager etkin penceredeyken çalışır.

## Güvenlik ve gizlilik

- Şifreler hiçbir dosyaya, günlüğe ya da komut satırına yazılmaz; yalnızca Windows Kimlik Yöneticisi'nde tutulur ve bağlantı ya da profil silinince kaldırılır.
- Normal kullanıcı olarak çalışır (`asInvoker`). Telemetri, analiz ve otomatik indirme yoktur.
- Sunucu sertifikası, belirli bir iç sunucu için uyarıyı kapatmadığınız sürece doğrulanır.
- Günlükler ve kare görünüm önizlemeleri bilgisayarınızda, `%APPDATA%\RdpManager` içinde kalır.

Neyin nerede saklandığı: [docs/PRIVACY.md](docs/PRIVACY.md) (İngilizce). Güvenlik açığı bildirimi: [SECURITY.md](SECURITY.md) (lütfen herkese açık issue açmayın).

## Veriler ve günlükler

| Ne | Nerede |
| --- | --- |
| Bağlantılar, kimlik profilleri (şifresiz), ayarlar | `%APPDATA%\RdpManager\connections.json`, `profiles.json`, `settings.json` |
| Günlükler (30 gün tutulur) | `%APPDATA%\RdpManager\logs\` |
| Kare görünüm önizlemeleri | `%APPDATA%\RdpManager\thumbs\` |
| Güncelleme öncesi yedekler | `%APPDATA%\RdpManager\backups\` |
| Uygulamada alınan ekran görüntüleri | `Resimler\RDP Manager\` |
| Şifreler | Windows Kimlik Yöneticisi (`TERMSRV/<sunucu>`, `RdpManager/Profil/<id>`) |

## Bilinen sınırlamalar

- Exe kod imzalı değildir; SmartScreen ilk açılışta uyarabilir.
- Bir oturum birden fazla monitöre yayılamaz.
- Aynı sunucuya kayıtlı iki bağlantı tek bir kayıtlı şifreyi paylaşır, çünkü Windows şifreyi sunucu başına saklar (`TERMSRV/<sunucu>`).
- Üç parmak kaydırma henüz çok çeşitli fiziksel dokunmatik yüzeylerde doğrulanmadı.

Daha fazlası: [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md) ve [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) (İngilizce).

## Performans

Arka plandaki oturumlar yeniden çizilmez, yalnızca gizlenir; çözünürlük yalnızca boyut gerçekten değişince gönderilir; geçiş animasyonu yarım çözünürlükte iki anlık görüntüyü kaydırır; boştayken arka planda hiçbir şey çalışmaz. Ölçüm yöntemi ve ölçülünce sonuçlar: [docs/PERFORMANCE.md](docs/PERFORMANCE.md), Türkçe adım adım rehber: [docs/OLCUM-REHBERI.md](docs/OLCUM-REHBERI.md). Bu yöntemle ölçülmemiş bir değer iddia edilmez.

## Kaynaktan derleme

Windows 10/11 ve [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0):

```powershell
git clone https://github.com/erinowww/rdp-manager.git
cd rdp-manager
dotnet test                               # birim testleri
build.cmd                                 # -> publish\RDPManager.exe (self-contained, tek dosya)
```

Gerçek kayıtlarınıza dokunmadan geliştirmek için `RDPMANAGER_DATA` ortam değişkenini geçici bir klasöre ayarlayın.
