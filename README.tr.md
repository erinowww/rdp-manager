<p align="center">
  <img src="src/RdpManager/Assets/logo.png" width="104" alt="RDP Manager logosu">
</p>

<h1 align="center">RDP Manager</h1>

<p align="center">
  <b>Birçok Uzak Masaüstü oturumu. Tek pencere. Bağlantı kopmadan.</b><br>
  Windows ve macOS için hafif, açık kaynak RDP yöneticisi.
</p>

<p align="center">
  <a href="https://github.com/erinowww/rdp-manager/releases/latest"><img src="https://img.shields.io/github/v/release/erinowww/rdp-manager?sort=semver&label=s%C3%BCr%C3%BCm" alt="Son sürüm"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/build.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/build.yml/badge.svg?branch=main" alt="Derleme"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/test.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/test.yml/badge.svg?branch=main" alt="Testler"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/erinowww/rdp-manager?label=lisans" alt="MIT lisansı"></a>
</p>

<p align="center">
  <a href="README.md">🇬🇧 English</a> &nbsp;|&nbsp; <b>🇹🇷 Türkçe</b>
</p>

## Platformunuzu seçin

<table>
  <tr>
    <th width="50%"><a href="WINDOWS.tr.md">🪟 Windows</a></th>
    <th width="50%"><a href="MACOS.tr.md">🍎 macOS</a></th>
  </tr>
  <tr>
    <td align="center"><a href="WINDOWS.tr.md"><img src="docs/media/windows-demo-tr.gif" width="400" alt="RDP Manager Windows: tam ekran ve kenar oklarıyla oturumlar arasında kayarak geçiş"></a></td>
    <td align="center"><a href="MACOS.tr.md"><img src="docs/media/mac-demo.gif" width="400" alt="RDP Manager macOS: gruplar ve tam ekranda iki parmakla geçiş"></a></td>
  </tr>
  <tr>
    <td>Windows 10 ve 11, 64 bit. Windows'un kendi Uzak Masaüstü motorunu kullanan tek, portable exe. Tam ekranda kenar okları, üst çubuk ve üç parmak kaydırma; uzaklaştırmalı Görüntü menüsü.<br><br><b><a href="WINDOWS.tr.md">Windows sayfası: özellikler, indirme, hızlı başlangıç</a></b></td>
    <td>macOS 12+, Apple silikon ve Intel. Kendi içindeki RDP motoru (FreeRDP), tam ekranda iki parmakla geçiş, iki yönlü metin ve dosya panosu, kendi gruplarınız.<br><br><b><a href="MACOS.tr.md">macOS sayfası: özellikler, indirme, kurulum</a></b></td>
  </tr>
</table>

<p align="center"><a href="https://github.com/erinowww/rdp-manager/releases/latest"><img src="https://img.shields.io/badge/%C4%B0ndir-Son%20S%C3%BCr%C3%BCm-0078D4?style=for-the-badge&logo=github&logoColor=white" alt="Son sürümü indir"></a></p>

<p align="center"><sub>İki tanıtım da gerçek uygulamalarla ve uydurma test sunucularıyla kaydedildi.</sub></p>

## Neden?

Birden fazla Windows sunucusu yönetiyorsanız her sunucu için ayrı bir `mstsc` penceresi, kalabalık bir görev çubuğu ve tekrar tekrar yazılan şifreler tanıdık gelir. RDP Manager kayıtlı bağlantılarınızı tek yerde toplar ve **tek pencerenin içinde** açar. Her oturum arka planda bağlı kalır; başka bir sunucuya geçmek anlıktır ve uzak taraftaki hiçbir iş kesilmez.

## İki uygulamada da

| | |
| --- | --- |
| **Çoklu oturum** | Birçok sunucu aynı anda bağlı kalır; geçiş kimsenin bağlantısını kesmez. |
| **Kesintisiz tam ekran geçiş** | Tam ekran oturumlar arasında yeniden bağlanmadan kayarak geçilir. |
| **Güvenli** | Şifreler yalnızca Windows Kimlik Yöneticisi'nde ya da macOS Anahtar Zinciri'nde, uygulama dosyalarında asla. Sunucu sertifikası denetlenir. |
| **Telemetri yok** | Uygulamalar kendi başına internete bağlanmaz. |
| **Türkçe ve İngilizce** | Dil, Ayarlar'dan istediğiniz zaman değiştirilir. |
| **Aynı veri biçimi** | macOS uygulaması Windows uygulamasının kayıtlı bağlantılarını içe aktarabilir. |
| **Açık kaynak** | MIT lisansı. |

Güvenlik politikası ve açık bildirimi: [SECURITY.md](SECURITY.md).

## Belgeler

| Belge | İçerik |
| --- | --- |
| [CHANGELOG.md](CHANGELOG.md) | Sürüm değişiklikleri, 1.3.2 ile 1.4.0 karşılaştırması |
| [ROADMAP.md](ROADMAP.md) | Planlananlar |
| [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md) | Windows sürümleri, veri dosyaları, yükseltme |
| [docs/PERFORMANCE.md](docs/PERFORMANCE.md) | Tasarım kararları ve ölçüm yöntemi |
| [docs/OLCUM-REHBERI.md](docs/OLCUM-REHBERI.md) | Türkçe ölçüm rehberi |
| [docs/TESTING.md](docs/TESTING.md) | Otomatik testler ve elle test planı |
| [docs/UPDATES.md](docs/UPDATES.md) | Ağ klasöründen ekip güncellemesi |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Kaynaktan derleme, dil ekleme, pull request |
| [WINDOWS.tr.md](WINDOWS.tr.md) / [MACOS.tr.md](MACOS.tr.md) | Her uygulama: özellikler, indirme, kurulum, derleme |

## Katkı

Hata bildirimi, çeviri, öneri ve pull request'ler memnuniyetle karşılanır: [CONTRIBUTING.md](CONTRIBUTING.md) (İngilizce). Bildirimlerde ve ekran görüntülerinde **gerçek sunucu adresi, kullanıcı adı veya şifre paylaşmayın.**

## Lisans

[MIT](LICENSE) © 2026 erinowww

RDP Manager, Microsoft Windows'un parçası olan Uzak Masaüstü ActiveX bileşenini kullanır. Microsoft ile bağlantılı değildir ve Microsoft tarafından onaylanmamıştır.
