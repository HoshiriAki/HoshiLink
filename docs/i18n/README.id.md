# HoshiLink

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · **Bahasa Indonesia** · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Gunakan ponsel atau tablet Android sebagai mikrofon, kamera, atau speaker di Windows melalui USB.

**[↓ Unduh · Windows 11 x64 · A04.4](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)** · [SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues)

> Antarmuka versi pratinjau ini menggunakan bahasa Mandarin sederhana. Tidak perlu memasang APK di Android.

## Mulai

1. Tutup versi sebelumnya dari baki sistem dan ekstrak ZIP ke folder baru. Aktifkan proses debug USB di Android lalu sambungkan kabel data. Hanya izinkan komputer tepercaya.
2. `HoshiLink.exe` → Pilih perangkat, mikrofon standar, dan buffer 33 ms. Uji dengan headphone, hentikan mikrofon, pilih keluaran, lalu aktifkan kembali mikrofon.
3. Pilih perangkat rekaman yang sama dalam aplikasi game atau voice chat.

| HoshiLink · Keluaran | Masukan di gim |
| --- | --- |
| Steam | Steam Streaming Microphone |
| [VB-CABLE](https://vb-audio.com/Cable/) | CABLE Output |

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
