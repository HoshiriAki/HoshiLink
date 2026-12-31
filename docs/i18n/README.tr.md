# HoshiLink · W11

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · **Türkçe** · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Android cihazınızın mikrofonunu, kamerasını ve hoparlörünü USB veya Wi-Fi üzerinden Windows’ta kullanın.

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [Hızlı başlangıç](../../docs/guides/tr.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

Önceki sürümü sistem tepsisinden kapatın. MSI ile kendi hesabınıza kurun veya ZIP dosyasını tamamen açıp HoshiLink.exe dosyasını çalıştırın. Sürücüler ayrı kurulur.

## Cihazlar ve genel bakış · USB / Wi-Fi

Android kilidini açıp USB hata ayıklama anahtarının parmak izini doğrulayın. Gerekirse yetkilendirmeyi tekrar deneyin. Android 11 ve üzerinde aynı güvenilir yerel ağda QR kodunu tarayın. Kablosuz hata ayıklamayı tekrar açınca mDNS yeni IP ve bağlantı noktasını bulabilir.

**Kablosuz cihaz ekle → QR ile eşleştir → QR kodunu göster** · USB iznini yeniden iste

Cihaz seçildiğinde arama duraklar. Yeniden bağlanırken son cihaza öncelik verilir.

## Mikrofon + Kamera + Hoparlör

1. **Mikrofon** · Seviyeyi kontrol edin, kaydı durdurup Steam veya VB-CABLE seçin. Oyunda ilgili giriş aygıtını seçin.
2. **Kamera** · Kameraları tarayın ve 1280 × 720, 30 fps deneyin. Drivers/01-Register.cmd dosyasını bir kez yönetici olarak çalıştırın ve OBS içinde scrcpy MF 5.2 seçin.
3. **Hoparlör** · Önce sesi kısın. Yalnızca uzak çıkış bilgisayarı geçici olarak sessize alır. Üç akış için yerel dinlemeyi kapatıp sanal mikrofon kullanın.

## Yankı giderme · WebRTC AEC3

Bilgisayardan müzik çalarken iki yönde de aynı bağlantıyı kullanın. Konuşma önceliğini özgün sesle deneyip AEC3 zaman eşlemesini kontrol edin. Android üzerinde çalan müzik için referans sinyali yoktur.

- **AAudio / AudioRecord** → Otomatik / PC · WebRTC AEC3 / PC · ♫ Ses önceliği (AEC3) + Orijinal ses
- **AudioRecord** → Android
- **WAV** · Raw kaydı yankı iptal eder.

## Ayarlar · WinUI 3

- Görünüm → Arayüz dili · Dili değiştirmek için uygulamadan tamamen çıkıp yeniden açın.
- Tema · Pencere arka plan · Tepsi simgesi · SVG / DPI · Sayfa geçişleri
- Startup ve kapanış → Pencereyi kapatdığınızda → Her zaman sor / Tepsiye küçült / Çıkış
- Gelişmiş ayarlar → Gösterme kılavuzları · Yeni QR kodu ömür boyu
- Cihazlar ve izleme → Genel Bakış yenileme aralığı

Pencereyi sistem tepsisinden geri açın. Bağlantı kesilirse son cihaza öncelik verilir. Duran oturumları elle yeniden başlatın.

## Tanılama ve araçlar

Canlı izleme → Mic.Aec / Clock / Power · Android tanıları → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](../../packaging/W09.md) · [W10](../../packaging/W10.md) · [W11](../../packaging/W11.md) · [MicLab](../../lab/GUIDE.md) · [CI](../../.github/workflows/windows.yml)

## Ses profili

| Ses profili | RNNoise | Uyarlanabilir ses | dB |
| --- | :---: | :---: | ---: |
| Orijinal ses | — | — | 0 |
| Sesli sohbet | ✓ | ✓ | 0 |
| Sessiz yayın | ✓ | — | +9 |
| RNNoise · Gürültü azaltma | ✓ | — | 0 |

Aynı cümleyi tekrarlayarak farklı başlangıçları test edin. Limiter sık etkinleştirirse kazancı azaltın.

## Kamera

Kayıt betiğini bir kez yönetici olarak çalıştırın. 0.3.3 veya 0.3.4 kullanıyorsanız önce eski kaydı kaldırın. 0.3.5 kaydını koruyabilirsiniz.

- 0.3.3 / 0.3.4 → `Drivers/99-Unregister.cmd` → `Drivers/01-Register.cmd`
- Kamera → `Drivers/01-Register.cmd`

Uygulamayı normal kullanıcı olarak açın, kameraları tarayın, çözünürlüğü ve kare hızını seçin. Önizlemeyi kontrol edip aşağıdaki kamerayı seçin.

**OBS / VTube Studio** → `scrcpy MF 5.2`

## Hoparlör

Windows oynatma cihazını seçmeden önce sesi kısın. Yalnızca Android’e ses gönderirken bilgisayarın sesi geçici olarak kapatılır.

## Sorun Giderme

- **48 kHz** · Sanal ses kablonun her ikisinin de aynı örnek hızda stereo ses kullandığını kontrol edin.
- **AAudio · Android 12+ ARM64** · Ekran kapalıyken ses kesiliyorsa deneysel kayıt modunu deneyin.
- **33 ms** · Arabellek hedefi toplam gecikmeyi göstermez.
- Tanılama verilerini paylaşmadan önce cihaz kimliklerini, yerel dosya yollarını, ses ve video kayıtlarını kaldırın.

## Seçmeli araçlar ve indirmeler

Ana arşiv kaynak kodu ve lisans bildirimlerini içerir.

[MicLab](../../lab/GUIDE.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases) · [Windows CI](../../.github/workflows/windows.yml) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues/3)

## Teşekkürler ve lisans

[scrcpy](https://github.com/Genymobile/scrcpy) · [RNNoise](https://github.com/xiph/rnnoise) · [TabletMonitor](https://github.com/hpixsel/TabletMonitor) · [AudioShare](https://github.com/ysbing/AudioShare)

[Apache 2.0](../../LICENSE) · [Third-party licenses](../../THIRD_PARTY.md)

## Projeyi destekle

Destek isteğe bağlıdır. Tüm özellikler ücretsizdir.

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · Tarayıcıda aç ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
