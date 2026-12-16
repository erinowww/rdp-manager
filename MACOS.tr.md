<p align="center">
  <img src="src/RdpManager/Assets/logo.png" width="88" alt="RDP Manager logosu">
</p>

<h1 align="center">RDP Manager - macOS</h1>

<p align="center">
  Mac'ten Windows'a Uzak Masaüstü, birçok oturum tek pencerede. Apple silikon ve Intel, macOS 12+.<br>
  <a href="README.tr.md">Genel bakış</a> &nbsp;·&nbsp; <a href="WINDOWS.tr.md">Windows</a> &nbsp;·&nbsp; <b>macOS</b> &nbsp;|&nbsp; <a href="MACOS.md">🇬🇧 English</a> · <b>🇹🇷 Türkçe</b>
</p>

<p align="center">
  <a href="https://github.com/erinowww/rdp-manager/releases/latest"><img src="https://img.shields.io/badge/%C4%B0ndir-macOS%20uygulamas%C4%B1-000000?style=for-the-badge&logo=apple&logoColor=white" alt="Son macOS sürümünü indir"></a>
</p>

<p align="center"><img src="docs/media/mac-demo.gif" width="820" alt="RDP Manager macOS: kitaplık, gruplar, tam ekran ve oturumlar arasında kayarak geçiş (örnek test sunucuları)"></p>
<p align="center"><sub>Örnek bağlantılar ve uydurma test sunucularıyla kaydedildi.</sub></p>

## Ne yapar?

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

## Gereksinimler

macOS 12 (Monterey) veya üstü, Apple silikon ya da Intel.

## Kurulum

1. `RDPManager-<sürüm>-osx-arm64.zip` (Apple silikon: M1/M2/M3/M4) ya da `RDPManager-<sürüm>-osx-x64.zip` (Intel) dosyasını indirip açın.
2. **RDP Manager.app**'i *Uygulamalar*'a taşıyın.
3. İlk açılış: uygulama Apple tarafından onaylanmadığı (notarize edilmediği) için macOS ilk çift tıklamada durdurur. **Bitti**'ye basın, *Sistem Ayarları > Gizlilik ve Güvenlik*'te aşağı inip RDP Manager'ın yanındaki **Yine de Aç**'a tıklayın. Bunu bir kez yaparsınız.

   Yine açılmazsa Terminal'de indirme işaretini kaldırıp tekrar açın:

   ```sh
   xattr -cr "/Applications/RDP Manager.app"
   ```

## Veriler

`~/Library/Application Support/RdpManager/` (`connections.json`, `profiles.json`, `settings.json`, `logs/`). Anahtar Zinciri kayıtları: hizmet **RDP Manager**.

## Kaynaktan derleme

Derleme adımları ve geliştirici notları: [MACOS.md](MACOS.md#building-from-source) ve [mac/README.md](mac/README.md) (İngilizce).
