# HoshiLink

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · **Türkçe** · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Android telefonunuzu veya tabletinizi USB üzerinden Windows için mikrofon, kamera ya da hoparlör olarak kullanın.

**[↓ İndir · Windows 11 x64 · A04.4](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)** · [SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues)

> Bu önizleme sürümünün arayüzü basitleştirilmiş Çincedir. Android’e APK yüklemek gerekmez.

## İlk adımlar

1. Önceki sürümü sistem tepsisinden kapatın ve ZIP dosyasını yeni bir klasöre çıkarın. Android’de USB hata ayıklamayı açıp veri kablosunu bağlayın. Yalnızca güvendiğiniz bilgisayarlara izin verin.
2. `HoshiLink.exe` → Cihazı, standart mikrofonu ve 33 ms arabelleği seçin. Kulaklıkla deneyin, mikrofonu durdurun, çıkışı seçin ve mikrofonu yeniden açın.
3. Oyununuzda veya ses sohbet uygulamanızda aynı kayıt cihazı seçin.

| HoshiLink · Çıkış | Oyundaki giriş |
| --- | --- |
| Steam | Steam Streaming Microphone |
| [VB-CABLE](https://vb-audio.com/Cable/) | CABLE Output |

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
