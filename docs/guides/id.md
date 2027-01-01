# HoshiLink · W12

Windows 11 x64

Gunakan mikrofon, kamera, dan speaker Android di Windows melalui USB atau Wi-Fi.

MSI · `%ProgramFiles%\HoshiLink` / ZIP · `HoshiLink.exe`

Tutup versi lama dan hapus MSI per pengguna. Pasang MSI untuk semua pengguna atau ekstrak ZIP lalu jalankan HoshiLink.exe. Driver audio virtual dipasang terpisah.

**MSI** · Kamera → Daftarkan kamera virtual / Hapus kamera virtual · **ZIP** · `Drivers/01-Register.cmd` / `Drivers/99-Unregister.cmd`

**HoshiLink Microphone · WaveRT** — Hanya untuk pengujian di lingkungan terisolasi. MSI dan ZIP tidak menyertakan driver tanpa tanda tangan. Gunakan Steam atau VB-CABLE untuk pemakaian sehari-hari.

## Perangkat dan ringkasan · USB / Wi-Fi

Buka kunci Android dan periksa sidik jari kunci debug USB. Ulangi permintaan izin jika perlu. Di Android 11 ke atas, pindai QR di jaringan lokal tepercaya yang sama. Saat debug nirkabel diaktifkan kembali, mDNS dapat menemukan IP dan port baru.

**Tambah perangkat nirkabel → Pasangkan via QR → Tampilkan kode QR** · Ulangi izin USB

Pencarian dijeda saat perangkat dipilih. Perangkat terakhir diprioritaskan saat menyambung kembali.

## Mikrofon + Kamera + Speaker

1. **Mikrofon** · Periksa level, hentikan perekaman dan pilih Steam atau VB-CABLE. Pilih masukan yang sesuai di gim.
2. **Kamera** · Kamera → Daftarkan kamera virtual (UAC) → OBS / VTube Studio → scrcpy MF 5.2 · 1280 × 720 / 30 fps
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

### Metode koneksi

- Android 11+ · Di menu debug nirkabel, pilih pemasangan lewat QR. Pindai hanya dengan perangkat Anda sendiri.
- Masukkan alamat dan kode yang ditampilkan dalam dialog pasangan.
- Gunakan IP dan port di layar utama debug nirkabel. Port pemasangan hanya digunakan untuk memasangkan perangkat.
- Periksa dukungan mDNS jaringan atau gunakan kode enam digit.

### Mikrofon

| Mikrofon | Windows |
| --- | --- |
| Steam | Steam Streaming Microphone |
| VB-CABLE | CABLE Output |

48 kHz · PCM16 · 33 ms · AAudio (Android 12+ ARM64)

### Pengaturan lanjutan

Interval pendek meningkatkan beban CPU dan konsumsi daya. Interval panjang memperlambat pembaruan dan pengaturan volume. Saat aktif, nilai tersimpan digunakan. Nonaktifkan atau mulai ulang untuk memulihkan nilai bawaan.

Matikan tampilan / Tampilan pengembalian · Mematikan layar tidak mengunci perangkat. Layar sentuh tetap aktif. Tetaplah di dekat perangkat.

### Tentang → Dukung proyek

WeChat Pay · Alipay · Ko-fi → Buka di peramban ↗
