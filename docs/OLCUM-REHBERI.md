# Performans ölçüm rehberi (Türkçe)

Bu rehber, RDP Manager'ın bellek, işlemci ve oturum geçiş sürelerini kendi bilgisayarınızda nasıl ölçeceğinizi adım adım anlatır. İngilizce ayrıntılar için [PERFORMANCE.md](PERFORMANCE.md).

Ölçüm aracı (`tools/Measure-RdpManager.ps1`) isteğe bağlıdır ve uygulamadan bağımsızdır: yalnızca Windows'un zaten gösterdiği işlem sayaçlarını ve uygulamanın kendi yerel günlük dosyasını okur. Hiçbir yere veri göndermez, uygulamayı değiştirmez.

## Ne ölçülür

| Değer | Kaynağı |
| --- | --- |
| Özel bellek (Private), çalışma kümesi (Working set) | Windows işlem sayaçları |
| İşlemci kullanımı (tüm çekirdeklerin yüzdesi) | Windows işlem sayaçları |
| Thread, handle, GDI ve USER nesne sayıları | Windows işlem sayaçları |
| Açık oturum sayısı | Uygulama günlüğü (`RDPMANAGER_PERFLOG=1` gerekir) |
| Oturum geçiş süreleri, üç parmak kaydırma sayısı | Uygulama günlüğü (`RDPMANAGER_PERFLOG=1` gerekir) |
| Uzun süreli bellek değişimi | Ölçüm boyunca özel belleğin saatlik eğimi |
| Bağlan/kes döngüsü | Günlükteki bağlan ve kes olayları |

Ölçülemeyen bir değer raporda **boş** bırakılır. Tahmini değer yazılmaz.

## Hazırlık

1. Gerçek kayıtlarınızı etkilememek için ayrı bir veri klasörü kullanın (önerilir):
   ```powershell
   $env:RDPMANAGER_DATA = "C:\RdpManagerOlcum"
   ```
   Bu klasörde test bağlantılarını yeniden oluşturun. Gerçek sunucular yerine test sunucuları kullanın.
2. Ölçüm günlüğünü açın ve uygulamayı **aynı PowerShell penceresinden** başlatın:
   ```powershell
   $env:RDPMANAGER_PERFLOG = "1"
   Start-Process .\RDPManager-1.4.0-win-x64.exe
   ```
3. Başka bir PowerShell penceresi açın ve depo klasörüne gidin. `RDPMANAGER_DATA` kullandıysanız bu pencerede de aynı değeri verin (aracın günlüğü bulması için).

## Senaryolar

Her senaryoda oturumları **uygulamada siz açarsınız**, araç yalnızca ölçer.

| Senaryo | Ne yapılır | Örnek komut |
| --- | --- | --- |
| `Idle` | Uygulama açık, hiç oturum yok | `-Scenario Idle -Minutes 5` |
| `Sessions1` | 1 oturum açık | `-Scenario Sessions1 -Minutes 10` |
| `Sessions5` | 5 oturum açık, aralarda geçiş yapın | `-Scenario Sessions5 -Minutes 10` |
| `Sessions10` | 10 oturum açık | `-Scenario Sessions10 -Minutes 10` |
| `Sessions20` | 20 oturum açık | `-Scenario Sessions20 -Minutes 10` |
| `MaxTested` | Açabildiğiniz en çok oturum | `-Scenario MaxTested -TargetSessions 25 -Minutes 10` |
| `LongRun` | Birkaç oturum uzun süre açık kalır | `-Scenario LongRun -Minutes 120 -IntervalSeconds 10` |
| `ConnectChurn` | Ölçüm boyunca oturumları tekrar tekrar bağlayıp kesin | `-Scenario ConnectChurn -Minutes 15` |

Komutun tamamı:

```powershell
powershell -ExecutionPolicy Bypass -File tools\Measure-RdpManager.ps1 -Scenario Sessions5 -Minutes 10 -OutputDir .\olcumler
```

## Adım adım (örnek: 5 oturum)

1. Uygulamada 5 test bağlantısını açın ve masaüstlerinin yerleşmesi için 1 dakika bekleyin.
2. Ölçümü başlatın: `-Scenario Sessions5 -Minutes 10`.
3. Ölçüm sürerken oturumlar arasında geçiş yapın: soldaki listeden, tam ekran çubuğundan ya da dokunmatik yüzeyde üç parmakla sola/sağa kaydırarak. Yaklaşık 20 geçiş yeterlidir.
4. Süre dolunca araç üç dosya yazar:
   - `...-samples.csv`: her örnekleme anı için bir satır
   - `...-switches.csv`: her oturum geçişinin süresi (ms)
   - `...-summary.md`: özet tablo (ortalama, en düşük, en yüksek, ilk, son, değişim; geçişlerin medyanı ve 95. yüzdeliği)
5. `summary.md` dosyasındaki tabloyu [PERFORMANCE.md](PERFORMANCE.md) içindeki sonuç tablosuna taşıyın. Ölçmediğiniz satırları boş bırakın.

## Sonuçları okuma

- **Özel bellek** oturum başına ne kadar arttığını gösterir; `Idle` ile `Sessions5` farkını 5'e bölün.
- **LongRun** ve **ConnectChurn** için "Private memory trend" (saatte MB) ve handle/GDI "Change" sütununa bakın. Sürekli artış sızıntıya işaret edebilir; tek seferlik artış normaldir.
- **Geçiş süresi** kaydırmanın başından gerçek oturum tekrar görünene kadar geçen süredir. Kaydırma başlamadan önceki 60 ms bekleme, 380 ms animasyon ve 250 ms bekleme bu süreye bilerek dahildir; bu yüzden sorunsuz bir geçiş bile yaklaşık 690 ms veya daha uzun kaydedilir. Bu değer RDP bağlantısının tepki süresini değil, görünen geçişin tamamını ölçer.
- Sonuçlar bilgisayarınıza, ekran çözünürlüğüne ve sunucuya bağlıdır; başka bir makinenin sonucu olarak sunmayın.

## Temizlik

```powershell
Remove-Item Env:RDPMANAGER_PERFLOG
Remove-Item Env:RDPMANAGER_DATA
```

Test veri klasörünü (`C:\RdpManagerOlcum`) işiniz bitince silebilirsiniz. Test bağlantılarında şifre kaydettiyseniz Windows Kimlik Yöneticisi'nden (`TERMSRV/<sunucu>`) de silin.
