<p align="center">
  <img src="src/RdpManager/Assets/logo.png" width="104" alt="RDP Manager logosu">
</p>

<h1 align="center">RDP Manager</h1>

<p align="center">
  <b>Birçok Uzak Masaüstü oturumu. Tek pencere. Bağlantı kopmadan.</b><br>
  Windows ve macOS için açık kaynak RDP bağlantı yöneticisi.
</p>

<p align="center">
  <a href="https://github.com/erinowww/rdp-manager/releases"><img src="https://img.shields.io/github/v/release/erinowww/rdp-manager?sort=semver&label=s%C3%BCr%C3%BCm" alt="Son sürüm"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/build.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/build.yml/badge.svg?branch=main" alt="Windows derleme durumu"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/test.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/test.yml/badge.svg?branch=main" alt="Windows test durumu"></a>
  <a href="https://github.com/erinowww/rdp-manager/actions/workflows/mac.yml"><img src="https://github.com/erinowww/rdp-manager/actions/workflows/mac.yml/badge.svg?branch=main" alt="macOS derleme ve test durumu"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/erinowww/rdp-manager?label=lisans" alt="MIT lisansı"></a>
</p>

<p align="center">
  <a href="README.md">🇬🇧 English</a> &nbsp;|&nbsp; <b>🇹🇷 Türkçe</b>
</p>

RDP Manager kayıtlı Uzak Masaüstü bağlantılarınızı tek yerde toplar ve **tek pencerenin içinde** açar. Her oturum arka planda bağlı kalır; sunucular arasında yeniden bağlanmadan geçersiniz. Aynı anda birden fazla Windows bilgisayarında ya da sunucusunda çalışan sistem yöneticileri, geliştiriciler ve destek ekipleri için yazılmıştır.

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
    <td>Windows 10 ve 11, x64. Windows'un kendi Uzak Masaüstü motorunu kullanan portable exe.<br><br><b>İndirme:</b> <a href="https://github.com/erinowww/rdp-manager/releases/tag/v1.4.0">1.4.0 sürümü</a> (portable exe + SHA-256 sağlama toplamı)<br><br><b><a href="WINDOWS.tr.md">Windows sayfası: özellikler, indirme, hızlı başlangıç</a></b></td>
    <td>macOS 12 veya üstü, Apple silikon ve Intel. Kendi içindeki RDP motoru (FreeRDP).<br><br><b>İndirme:</b> henüz yayımlanmış bir sürüm yok. <a href="MACOS.tr.md#kaynaktan-derleme">Kaynaktan derleyin</a>.<br><br><b><a href="MACOS.tr.md">macOS sayfası: özellikler, durum, derleme</a></b></td>
  </tr>
</table>

<p align="center"><sub>İki tanıtım da <code>main</code> dalındaki kaynak koddan, örnek bağlantılar ve uydurma test sunucularıyla kaydedildi. Windows tanıtımında 1.4.0 indirmesinde henüz bulunmayan özellikler görünür (aşağıya bakın).</sub></p>

## Yayımlananlar ve geliştirmedekiler

| | Windows | macOS |
| --- | --- | --- |
| Son yayımlanan sürüm | [1.4.0](https://github.com/erinowww/rdp-manager/releases/tag/v1.4.0) (2026-12-14) | Henüz yok |
| Kaynak koddaki sürüm (`main`) | 1.4.0 ve henüz yayımlanmamış değişiklikler | 1.0.10 |
| Henüz bir sürümde olmayanlar | Kenar okları, **Görüntü** menüsü (uzak ölçek ve uzaklaştırma), güvenlik düzeltmeleri. Bkz. [CHANGELOG.md](CHANGELOG.md#unreleased). | Uygulamanın tamamı |

## Özellikler

| | Windows | macOS |
| --- | :---: | :---: |
| Aynı anda birçok oturum, bağlantı kesmeden geçiş | ✓ | ✓ |
| Oturum çubuklu tam ekran ve kayarak geçiş | ✓ | ✓ |
| Tam ekranda dokunmatik yüzeyle oturum değiştirme | Üç parmak | İki parmak |
| Şifreler yalnızca işletim sisteminin kimlik deposunda | Windows Kimlik Yöneticisi | macOS Anahtar Zinciri |
| Kimlik profilleri, favoriler, arama | ✓ | ✓ |
| Karelerde oturum önizlemesi | ✓ | — |
| Pano | Windows RDP bileşeninin yönlendirmesi | Metin ve dosya, iki yönlü |
| Yazıcı yönlendirme | ✓ | — |
| Kullanıcının oluşturduğu gruplar | — | ✓ |
| Türkçe ve İngilizce arayüz, açık ve koyu tema | ✓ | ✓ |
| İsteğe bağlı, ağ klasöründen ekip güncellemesi | ✓ | — |

İki uygulama da telemetri göndermez ve internetteki bir güncelleme sunucusuna bağlanmaz. Platforma özgü ayrıntılar [Windows](WINDOWS.tr.md) ve [macOS](MACOS.tr.md) sayfalarındadır.

## Güvenlik ve gizlilik

- Şifreler yalnızca Windows Kimlik Yöneticisi'nde ya da macOS Anahtar Zinciri'nde tutulur; uygulamanın JSON dosyalarına ve günlüklerine yazılmaz.
- Bağlantı adları, sunucu adresleri ve kullanıcı adları kullanıcı profilinizde düz JSON olarak saklanır. Günlükler ve (Windows'ta) oturum önizlemeleri de yerel olarak tutulur.
- Telemetri ve analiz yoktur. Uygulamalar yalnızca açtığınız sunuculara ve Windows'ta ayarladığınız güncelleme klasörüne bağlanır.
- Sürüm dosyaları SHA-256 sağlama toplamıyla gelir. Windows exe'si henüz kod imzalı değildir, macOS uygulaması henüz notarize edilmemiştir.

Neyin nerede saklandığı: [docs/PRIVACY.md](docs/PRIVACY.md) (İngilizce). Güvenlik açığı bildirimi: [SECURITY.md](SECURITY.md).

## Belgeler

Ayrıntılı belgeler İngilizcedir; platform sayfalarının Türkçe kopyaları vardır.

| Kullanıcılar için | Katkı verenler için |
| --- | --- |
| [Windows](WINDOWS.tr.md) ve [macOS](MACOS.tr.md) sayfaları | [CONTRIBUTING.md](CONTRIBUTING.md): kurulum, derleme, testler, pull request |
| [SSS (FAQ)](docs/FAQ.md) | [Mimari](docs/ARCHITECTURE.md) |
| [Sorun giderme](docs/TROUBLESHOOTING.md) | [Testler](docs/TESTING.md) ve [performans ölçümü](docs/PERFORMANCE.md) ([Türkçe ölçüm rehberi](docs/OLCUM-REHBERI.md)) |
| [Gizlilik](docs/PRIVACY.md) ve [güvenlik politikası](SECURITY.md) | [Sürüm yayımlama](RELEASING.md) |
| [Uyumluluk](docs/COMPATIBILITY.md) (Windows) | [Yol haritası](ROADMAP.md) ve [değişiklik günlüğü](CHANGELOG.md) |
| [Ağ klasöründen güncelleme](docs/UPDATES.md) (Windows) | [Bakımcılar](MAINTAINERS.md) |

## Katkı ve destek

Hata bildirimi, çeviri, belge düzeltmesi ve pull request'ler memnuniyetle karşılanır. Lütfen önce [CONTRIBUTING.md](CONTRIBUTING.md) dosyasını okuyun. **Bildirimlerde gerçek sunucu adresi, kullanıcı adı, şifre ya da temizlenmemiş ekran görüntüsü ve günlük paylaşmayın.**

[Hata bildir](https://github.com/erinowww/rdp-manager/issues/new?template=bug_report.yml) · [Özellik iste](https://github.com/erinowww/rdp-manager/issues/new?template=feature_request.yml) · [Performans sorunu bildir](https://github.com/erinowww/rdp-manager/issues/new?template=performance_issue.yml)

RDP Manager'ın bakımını tek bir kişi boş zamanında yapıyor; neler bekleyebileceğiniz [MAINTAINERS.md](MAINTAINERS.md) dosyasında. Proje [Contributor Covenant](CODE_OF_CONDUCT.md) davranış kurallarını izler.

## Lisans

[MIT](LICENSE) © 2026 erinowww

Windows uygulaması, Microsoft Windows'un parçası olan Uzak Masaüstü ActiveX bileşenini kullanır. macOS uygulaması [FreeRDP](https://github.com/FreeRDP/FreeRDP) ve [Avalonia](https://avaloniaui.net/) kullanır; bkz. [mac/THIRD-PARTY-NOTICES.md](mac/THIRD-PARTY-NOTICES.md). RDP Manager, Microsoft ya da Apple ile bağlantılı değildir ve onlar tarafından onaylanmamıştır.
