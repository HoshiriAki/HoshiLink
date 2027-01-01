# HoshiLink · W12

Windows 11 x64

Android cihazınızın mikrofonunu, kamerasını ve hoparlörünü USB veya Wi-Fi üzerinden Windows’ta kullanın.

MSI · `%ProgramFiles%\HoshiLink` / ZIP · `HoshiLink.exe`

Eski sürümü kapatın ve kullanıcıya özel MSI kurulumunu kaldırın. MSI ile tüm kullanıcılara kurun veya ZIP dosyasını açıp HoshiLink.exe dosyasını çalıştırın. Sanal ses sürücüleri ayrıdır.

**MSI** · Kamera → Sanal kamerayı kaydet / Sanal kamerayı kaldır · **ZIP** · `Drivers/01-Register.cmd` / `Drivers/99-Unregister.cmd`

**HoshiLink Microphone · WaveRT** — Yalnızca yalıtılmış ortamlarda test içindir. MSI ve ZIP imzasız sürücüyü içermez. Günlük kullanım için Steam veya VB-CABLE seçin.

## Cihazlar ve genel bakış · USB / Wi-Fi

Android kilidini açıp USB hata ayıklama anahtarının parmak izini doğrulayın. Gerekirse yetkilendirmeyi tekrar deneyin. Android 11 ve üzerinde aynı güvenilir yerel ağda QR kodunu tarayın. Kablosuz hata ayıklamayı tekrar açınca mDNS yeni IP ve bağlantı noktasını bulabilir.

**Kablosuz cihaz ekle → QR ile eşleştir → QR kodunu göster** · USB iznini yeniden iste

Cihaz seçildiğinde arama duraklar. Yeniden bağlanırken son cihaza öncelik verilir.

## Mikrofon + Kamera + Hoparlör

1. **Mikrofon** · Seviyeyi kontrol edin, kaydı durdurup Steam veya VB-CABLE seçin. Oyunda ilgili giriş aygıtını seçin.
2. **Kamera** · Kamera → Sanal kamerayı kaydet (UAC) → OBS / VTube Studio → scrcpy MF 5.2 · 1280 × 720 / 30 fps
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

### Bağlantı yöntemi

- Android 11+ · Kablosuz hata ayıklama ekranında QR koduyla eşleştirmeyi seçin. Kodu yalnızca kendi cihazınızla tarayın.
- Eşleştirme penceresindeki adres ve kodu girin.
- Kablosuz hata ayıklama ana ekranındaki IP adresini ve bağlantı noktasını kullanın. Eşleştirme bağlantı noktası yalnızca eşleştirme içindir.
- Ağın mDNS desteğini kontrol edin veya altı haneli kodu kullanın.

### Mikrofon

| Mikrofon | Windows |
| --- | --- |
| Steam | Steam Streaming Microphone |
| VB-CABLE | CABLE Output |

48 kHz · PCM16 · 33 ms · AAudio (Android 12+ ARM64)

### Gelişmiş ayarlar

Kısa aralıklar CPU yükünü ve güç tüketimini artırır. Uzun aralıklar güncellemeleri ve ses ayarını geciktirir. Açıldığında kayıtlı değerler kullanılır. Varsayılanlar için kapatın veya uygulamayı yeniden başlatın.

Ekranı kapat / Geri yükleme ekranı · Ekranı kapatmak cihazı kilitlemez. Dokunmatik ekran etkin kalır. Cihazın yanında kalın.

### Hakkında → Projeyi destekle

WeChat Pay · Alipay · Ko-fi → Tarayıcıda aç ↗
