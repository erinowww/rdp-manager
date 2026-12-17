<p align="center">
  <img src="src/RdpManager/Assets/logo.png" width="88" alt="RDP Manager logosu">
</p>

<h1 align="center">RDP Manager - macOS</h1>

<p align="center">
  Mac'ten Windows'a Uzak Masaüstü, birçok oturum tek pencerede. Apple silikon ve Intel, macOS 12+.<br>
  <a href="README.tr.md">Genel bakış</a> &nbsp;·&nbsp; <a href="WINDOWS.tr.md">Windows</a> &nbsp;·&nbsp; <b>macOS</b> &nbsp;|&nbsp; <a href="MACOS.md">🇬🇧 English</a> · <b>🇹🇷 Türkçe</b>
</p>

<p align="center"><img src="docs/media/mac-demo.gif" width="820" alt="RDP Manager macOS: kitaplık, gruplar, tam ekran ve oturumlar arasında kayarak geçiş (örnek test sunucuları)"></p>
<p align="center"><sub><code>main</code> dalındaki kaynak koddan, örnek bağlantılar ve uydurma test sunucularıyla kaydedildi.</sub></p>

> [!IMPORTANT]
> **Henüz yayımlanmış bir macOS sürümü yok.** [GitHub Releases](https://github.com/erinowww/rdp-manager/releases) sayfasında şu anda yalnızca Windows uygulaması var. macOS uygulaması (kaynak kodda 1.0.10 sürümü) [kaynaktan derlenebilir](#kaynaktan-derleme). CI, ilgili her değişiklikte uygulamayı Apple silikon ve Intel için derler; ancak bu CI dosyaları geçici derleme çıktılarıdır, sürüm değildir.

## Özellikler

- Windows bilgisayarlara ve sunuculara **kendi içindeki** Uzak Masaüstü motoruyla
  ([FreeRDP](https://github.com/FreeRDP/FreeRDP)) bağlanır. Başka bir uygulama gerekmez.
- Oturumlar **RDP Manager penceresinin içinde** açılır. Birkaçını bağlı tutup kenar çubuğundan aralarında geçebilirsiniz.
- **İki yönlü pano**: metin ve dosyalar (örneğin bir tablo dosyası ya da bütün bir klasör). ⌘C / ⌘V uzak
  tarafta da çalışır (Command orada Ctrl gibi davranır).
- **Tam ekran:** imleci üst kenara götürünce tüm açık oturumların bulunduğu çubuk açılır; dokunmatik yüzeyde
  iki parmakla sola ya da sağa kaydırınca masaüstleri kayar. Kısa bir etiket hangi oturumda olduğunuzu
  gösterir; ilk ya da son oturumda görüntü başa sarmak yerine geri seker.
- **Kendi gruplarınız:** kenar çubuğunda *Gruplar*'ın yanındaki **+**, ardından bağlantıyı gruba sürükleyin
  ya da ⋯ menüsünü kullanın. Gruptaki bağlantılar *Tüm bağlantılar*'da da kalır; grubu sağ tıklayıp orada gizleyebilirsiniz.
- Uzak çözünürlük pencere boyutunu izler. Uzak Windows'taki yazı ve simgeler Mac ekranına göre ölçeklenir
  (Retina'da %200); oturum çubuğundaki **Görüntü** menüsünden ya da Ayarlar'dan değiştirilebilir. Kopan
  bağlantılar kendiliğinden yeniden bağlanır.
- Kayıtlı bağlantılar için kitaplık (kare ya da liste, favoriler, son kullanılanlar, arama) ve kimlik profilleri.
  Windows uygulamasıyla **aynı JSON biçimini** kullanır ve onun dosyalarını içe aktarabilir: **⋯ > Windows uygulamasından içe aktar**.
- Türkçe ve İngilizce, açık ve koyu görünüm. Telemetri yok.

## Klavye kısayolları ve hareketler

| İşlem | Kısayol |
| --- | --- |
| Tam ekranı aç / kapat | ⌃⌘F |
| Önceki / sonraki oturum | ⌃⌘← / ⌃⌘→ |
| Tam ekranda oturum değiştirme | Dokunmatik yüzeyde iki parmakla yatay kaydırma (en az iki açık oturumla) |
| Uzak bilgisayarda kopyala / yapıştır | ⌘C / ⌘V (Ctrl+C / Ctrl+V olarak gönderilir) |

İki parmak kaydırma henüz çok çeşitli dokunmatik yüzeylerde ve tüm macOS hareket ayarlarıyla doğrulanmadı.

## Gereksinimler

- macOS 12 (Monterey) veya üstü.
- Apple silikon (`osx-arm64`) ya da Intel (`osx-x64`).

## Bir derlemeyi kurma

Bu adımlar kendi derlediğiniz zip için ve yayımlandığında macOS sürümü için geçerlidir.

1. `RDPManager-<sürüm>-osx-arm64.zip` (Apple silikon) ya da `RDPManager-<sürüm>-osx-x64.zip` (Intel) dosyasını açın.
2. **RDP Manager.app**'i *Uygulamalar*'a taşıyın.
3. İlk açılış: uygulama **ad-hoc imzalıdır**; bu bir Developer ID imzası değildir. Apple tarafından **notarize
   edilmemiştir**. Bu yüzden macOS ilk çift tıklamada durdurur ("Apple doğrulayamadı..."). Zip'in kaynağına
   güveniyorsanız **Bitti**'ye basın, *Sistem Ayarları > Gizlilik ve Güvenlik*'te aşağı inip RDP Manager'ın
   yanındaki **Yine de Aç**'a tıklayın. Bunu bir kez yaparsınız.

macOS yine de açmazsa [Sorun giderme](docs/TROUBLESHOOTING.md#macos-gatekeeper) (İngilizce) sayfasına bakın. Gatekeeper'ı sistemin tamamı için kapatmayın.

## Güvenlik ve gizlilik

- Şifreler yalnızca **macOS Anahtar Zinciri**'nde (hizmet: **RDP Manager**) tutulur, uygulama dosyalarına yazılmaz.
  Kayıtlar yalnızca Mac'in kilidi açıkken okunabilir ve bu Mac'te kalır (iCloud Anahtar Zinciri ile eşitlenmez).
- Sunucu sertifikaları denetlenir. Kabul ettiğiniz sertifika hatırlanır; **değişen** bir sertifika bağlanmadan
  önce her zaman size gösterilir. Yalnızca TLS ve NLA kullanılır; eski RDP güvenlik katmanı kapalıdır.
- Uygulamanın veri klasörlerini yalnızca sizin macOS kullanıcınız okuyabilir.
- Uzak bilgisayardan kopyalanan dosyalar en fazla bir gün yerel önbellekte tutulur.

Neyin nerede saklandığı: [docs/PRIVACY.md](docs/PRIVACY.md) (İngilizce). Güvenlik açığı bildirimi: [SECURITY.md](SECURITY.md).

## Veriler

| Ne | Nerede |
| --- | --- |
| Bağlantılar, profiller (şifresiz), ayarlar, gruplar | `~/Library/Application Support/RdpManager/` (`connections.json`, `profiles.json`, `settings.json`) |
| Günlükler (30 gün tutulur) | `~/Library/Application Support/RdpManager/logs/` |
| Uzak bilgisayardan kopyalanan dosyalar | `~/Library/Caches/RdpManager/Clipboard/` (bir gün sonra silinir) |
| Kabul edilen sunucu sertifikaları | FreeRDP'nin `~/.config/freerdp/` içindeki sertifika deposu |
| Şifreler | Anahtar Zinciri, hizmet **RDP Manager**, hesap `TERMSRV/<sunucu>` ya da `RdpManager/Profil/<id>` |

Windows uygulamasında kaydedilen şifreler Windows Kimlik Yöneticisi'nde kalır, içe aktarılmaz. İsterseniz Mac'te yeniden kaydedin.

## Windows uygulamasından farkları

| Windows uygulaması | macOS uygulaması |
| --- | --- |
| Windows'un içindeki Uzak Masaüstü ActiveX bileşeni | Uygulamanın içindeki FreeRDP motoru |
| Tam ekranda üç parmak kaydırma ve kenar okları | İki parmak kaydırma, üst çubuk ya da ⌃⌘← / ⌃⌘→ |
| Karelerde oturum önizlemesi, uygulama içi ekran görüntüsü | Yok. Kareler bir renk ve bağlantının baş harfini gösterir. |
| Yazıcı yönlendirme | Yok |
| Windows RDP bileşeninin pano yönlendirmesi | Uygulamada yazılmış metin ve dosya panosu |
| Ağ klasöründen isteğe bağlı güncelleme, açılış logosu | Yok |
| Grup yok | Kullanıcının oluşturduğu gruplar |

## Bilinen sınırlamalar

- Henüz yayımlanmış sürüm, Developer ID imzası ve Apple notarization yok.
- Yazıcı, sürücü ve akıllı kart yönlendirme yok. Uzak ses henüz belgelenmedi ve doğrulanmadı.
- Bir oturum birden fazla ekrana yayılamaz.

## Kaynaktan derleme

[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), Xcode komut satırı araçları ve
`brew install cmake ninja pkgconf` kurulu bir Mac'te (OpenSSL betik tarafından kaynaktan derlenir):

```sh
git clone https://github.com/erinowww/rdp-manager.git
cd rdp-manager
mac/native/build-native.sh osx-arm64   # RDP motoru: FreeRDP (statik) + köprü -> mac/native/out/
mac/build-app.sh osx-arm64             # -> mac/dist/RDPManager-<sürüm>-osx-arm64.zip
dotnet test mac/RdpManager.Mac.sln
```

Intel Mac'ler için `osx-x64` kullanın. Motorun ilk derlemesi FreeRDP ve OpenSSL'i indirip derler ve birkaç dakika sürer.
Geliştirici notları (klasör yapısı, ortak kod, CI, Mac olmadan test): [mac/README.md](mac/README.md) (İngilizce).

Arayüz [Avalonia](https://avaloniaui.net/) (MIT), RDP motoru FreeRDP (Apache-2.0) kullanır; bkz.
[mac/THIRD-PARTY-NOTICES.md](mac/THIRD-PARTY-NOTICES.md).
