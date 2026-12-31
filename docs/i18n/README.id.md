# HoshiLink · W11

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · **Bahasa Indonesia** · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Gunakan mikrofon, kamera, dan speaker Android di Windows melalui USB atau Wi-Fi.

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [Panduan awal](../../docs/guides/id.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

Tutup versi lama dari baki sistem. Pasang MSI untuk akun Anda atau ekstrak seluruh ZIP dan jalankan HoshiLink.exe. Driver dipasang terpisah.

## Perangkat dan ringkasan · USB / Wi-Fi

Buka kunci Android dan periksa sidik jari kunci debug USB. Ulangi permintaan izin jika perlu. Di Android 11 ke atas, pindai QR di jaringan lokal tepercaya yang sama. Saat debug nirkabel diaktifkan kembali, mDNS dapat menemukan IP dan port baru.

**Tambah perangkat nirkabel → Pasangkan via QR → Tampilkan kode QR** · Ulangi izin USB

Pencarian dijeda saat perangkat dipilih. Perangkat terakhir diprioritaskan saat menyambung kembali.

## Mikrofon + Kamera + Speaker

1. **Mikrofon** · Periksa level, hentikan perekaman dan pilih Steam atau VB-CABLE. Pilih masukan yang sesuai di gim.
2. **Kamera** · Pindai lensa dan coba 1280 × 720 pada 30 fps. Jalankan Drivers/01-Register.cmd sekali sebagai administrator, lalu pilih scrcpy MF 5.2 di OBS.
3. **Speaker** · Kecilkan volume. Keluaran jarak jauh saja akan membisukan PC untuk sementara. Untuk tiga aliran sekaligus, matikan pemantauan lokal dan gunakan mikrofon virtual.

## Peredam gema · WebRTC AEC3

Untuk musik dari PC, gunakan koneksi yang sama di kedua arah. Coba prioritas suara dengan suara asli dan periksa sinkronisasi AEC3. Musik yang diputar langsung di Android tidak memiliki sinyal referensi.

- **AAudio / AudioRecord** → Otomatis / PC · WebRTC AEC3 / PC · ♫ Prioritas suara (AEC3) + Suara asli
- **AudioRecord** → Android
- **WAV** · Rekaman raw bypass pembatalan echo.

## Pengaturan · WinUI 3

- Tampilan → Bahasa tampilan · Keluar sepenuhnya lalu buka kembali untuk mengganti bahasa.
- Tema · Latar belakang jendela · Ikon baki · SVG / DPI · Transisi halaman
- Startup dan penutupan → Ketika menutup jendela → Selalu tanyakan / Minimalkan ke baki / Keluar
- Pengaturan lanjutan → Tampilkan panduan tata letak · Kode QR baru seumur hidup
- Perangkat dan pemantau → Interval penyegaran tinjauan

Pulihkan jendela dari baki sistem. Setelah koneksi putus, perangkat terakhir diprioritaskan. Mulai ulang sesi yang berhenti secara manual.

## Diagnostik dan alat

Pemantauan langsung → Mic.Aec / Clock / Power · Diagnosa Android → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](../../packaging/W09.md) · [W10](../../packaging/W10.md) · [W11](../../packaging/W11.md) · [MicLab](../../lab/GUIDE.md) · [CI](../../.github/workflows/windows.yml)

## Profil suara

| Profil suara | RNNoise | Volume adaptif | dB |
| --- | :---: | :---: | ---: |
| Suara asli | — | — | 0 |
| Obrolan suara | ✓ | ✓ | 0 |
| Siaran tenang | ✓ | — | +9 |
| RNNoise · Peredam bising | ✓ | — | 0 |

Uji preset yang berbeda dengan mengulang kalimat yang sama. Mengurangi keuntungan jika limiter mengaktifkan sering.

## Kamera

Jalankan skrip pendaftaran sekali sebagai administrator. Untuk versi 0.3.3 atau 0.3.4, batalkan pendaftaran lama terlebih dahulu. Pendaftaran versi 0.3.5 tetap berlaku.

- 0.3.3 / 0.3.4 → `Drivers/99-Unregister.cmd` → `Drivers/01-Register.cmd`
- Kamera → `Drivers/01-Register.cmd`

Jalankan aplikasi sebagai pengguna biasa, cari kamera, pilih resolusi dan laju bingkai, lalu periksa pratinjau. Pilih kamera di bawah ini.

**OBS / VTube Studio** → `scrcpy MF 5.2`

## Speaker

Kecilkan volume sebelum memilih perangkat pemutaran Windows. Jika hanya Android yang memutar audio, suara PC dinonaktifkan sementara.

## Pemecahan masalah

- **48 kHz** · Periksa bahwa kedua ujung kabel audio virtual menggunakan suara stereo pada tingkat sampel yang sama.
- **AAudio · Android 12+ ARM64** · Untuk interupsi ketika layar dimatikan, coba metode rekaman eksperimental.
- **33 ms** · Target penyangga tidak mengukur latensi total.
- Hapus identifier perangkat, path lokal, rekaman dan video sebelum berbagi diagnosa.

## Perkakas opsional dan pengunduhan

Arsip utama berisi kode sumber dan pemberitahuan lisensi.

[MicLab](../../lab/GUIDE.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases) · [Windows CI](../../.github/workflows/windows.yml) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues/3)

## Kredit dan lisensi

[scrcpy](https://github.com/Genymobile/scrcpy) · [RNNoise](https://github.com/xiph/rnnoise) · [TabletMonitor](https://github.com/hpixsel/TabletMonitor) · [AudioShare](https://github.com/ysbing/AudioShare)

[Apache 2.0](../../LICENSE) · [Third-party licenses](../../THIRD_PARTY.md)

## Dukung proyek

Donasi bersifat sukarela. Semua fitur tetap gratis.

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · Buka di peramban ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
