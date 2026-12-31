# HoshiLink · W11

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · **Tiếng Việt** · [ไทย](../../docs/i18n/README.th.md)

Dùng micrô, camera và loa của thiết bị Android trên Windows qua USB hoặc Wi-Fi.

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [Hướng dẫn](../../docs/guides/vi.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

Thoát phiên bản cũ từ khay hệ thống. Cài MSI cho tài khoản hiện tại hoặc giải nén toàn bộ ZIP rồi chạy HoshiLink.exe. Cài trình điều khiển riêng.

## Thiết bị và tổng quan · USB / Wi-Fi

Mở khóa Android và kiểm tra dấu vân tay của khóa gỡ lỗi USB. Yêu cầu cấp quyền lại nếu cần. Trên Android 11 trở lên, quét mã QR trong cùng mạng LAN tin cậy. Khi bật lại gỡ lỗi không dây, mDNS có thể tìm địa chỉ IP và cổng mới.

**Thêm thiết bị không dây → Ghép nối bằng QR → Hiện mã QR** · Yêu cầu lại quyền USB

Tạm dừng tìm kiếm khi chọn thiết bị. Ưu tiên thiết bị gần nhất khi kết nối lại.

## Micrô + Camera + Loa

1. **Micrô** · Kiểm tra mức âm, dừng thu rồi chọn Steam hoặc VB-CABLE. Chọn đầu vào tương ứng trong trò chơi.
2. **Camera** · Quét ống kính và thử 1280 × 720 ở 30 fps. Chạy Drivers/01-Register.cmd một lần với quyền quản trị rồi chọn scrcpy MF 5.2 trong OBS.
3. **Loa** · Giảm âm lượng trước. Chỉ phát từ xa sẽ tạm tắt tiếng PC. Để chạy cả ba luồng, tắt nghe trực tiếp và dùng micrô ảo.

## Khử tiếng vọng · WebRTC AEC3

Khi phát nhạc từ PC, dùng cùng một kết nối cho cả hai chiều. Thử ưu tiên giọng nói với âm thanh gốc và kiểm tra đồng bộ AEC3. Nhạc phát trực tiếp trên Android không có tín hiệu tham chiếu.

- **AAudio / AudioRecord** → Tự động / PC · WebRTC AEC3 / PC · ♫ Ưu tiên giọng nói (AEC3) + Âm thanh gốc
- **AudioRecord** → Android
- **WAV** · Ghi âm thô sẽ phá hủy sóng siêu âm.

## Cài đặt · WinUI 3

- Giao diện → Ngôn ngữ hiển thị · Thoát hẳn rồi mở lại ứng dụng để đổi ngôn ngữ.
- Chủ đề · Nền cửa sổ · Biểu tượng khay · SVG / DPI · Chuyển đổi Trang
- Khởi động và đóng → Khi đóng cửa sổ → Luôn hỏi / Thu nhỏ xuống khay / Thoát
- Cài đặt nâng cao → Hiện hướng dẫn bố trí · Thời hạn mã QR
- Thiết bị và giám sát → Xem lại khoảng thời gian cập nhật

Khôi phục cửa sổ từ khay hệ thống. Sau khi mất kết nối, thiết bị gần nhất được ưu tiên. Hãy khởi động lại các phiên đã dừng.

## Chẩn đoán và công cụ

Theo dõi trực tiếp → Mic.Aec / Clock / Power · Chẩn đoán Android → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](../../packaging/W09.md) · [W10](../../packaging/W10.md) · [W11](../../packaging/W11.md) · [MicLab](../../lab/GUIDE.md) · [CI](../../.github/workflows/windows.yml)

## Cấu hình giọng nói

| Cấu hình giọng nói | RNNoise | Âm lượng thích ứng | dB |
| --- | :---: | :---: | ---: |
| Âm thanh gốc | — | — | 0 |
| Trò chuyện thoại | ✓ | ✓ | 0 |
| Phát trực tiếp | ✓ | — | +9 |
| RNNoise · Khử nhiễu | ✓ | — | 0 |

Kiểm tra định sẵn bằng cách lặp lại cùng một câu. Giảm tối đa nếu máy giới hạn hoạt động thường xuyên.

## Camera

Chạy tập lệnh đăng ký một lần với quyền quản trị viên. Với bản 0.3.3 hoặc 0.3.4, hãy hủy đăng ký cũ trước. Giữ nguyên đăng ký của bản 0.3.5.

- 0.3.3 / 0.3.4 → `Drivers/99-Unregister.cmd` → `Drivers/01-Register.cmd`
- Camera → `Drivers/01-Register.cmd`

Mở ứng dụng với quyền người dùng thông thường, tìm camera, chọn độ phân giải và tốc độ khung hình. Kiểm tra bản xem trước và chọn camera bên dưới.

**OBS / VTube Studio** → `scrcpy MF 5.2`

## Loa

Giảm âm lượng trước khi chọn thiết bị phát của Windows. Chế độ chỉ phát trên Android sẽ tạm tắt tiếng máy tính.

## Khắc phục sự cố

- **48 kHz** · Kiểm tra rằng cả hai đầu của cáp âm thanh ảo sử dụng âm thanh stereo ở cùng tốc độ mẫu.
- **AAudio · Android 12+ ARM64** · Để ngắt quãng khi màn hình tắt, hãy thử phương pháp ghi âm thử nghiệm.
- **33 ms** · Mục tiêu đệm không đo toàn bộ độ trễ.
- Gỡ bỏ bộ nhận diện thiết bị, đường dẫn địa phương, băng ghi hình và video trước khi chia sẻ chẩn đoán.

## Công cụ và tải về tùy chọn

Kho lưu trữ chính bao gồm mã nguồn và giấy phép lái xe.

[MicLab](../../lab/GUIDE.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases) · [Windows CI](../../.github/workflows/windows.yml) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues/3)

## Lời cảm ơn và giấy phép

[scrcpy](https://github.com/Genymobile/scrcpy) · [RNNoise](https://github.com/xiph/rnnoise) · [TabletMonitor](https://github.com/hpixsel/TabletMonitor) · [AudioShare](https://github.com/ysbing/AudioShare)

[Apache 2.0](../../LICENSE) · [Third-party licenses](../../THIRD_PARTY.md)

## Ủng hộ dự án

Ủng hộ hoàn toàn tự nguyện. Mọi tính năng đều miễn phí.

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · Mở trong trình duyệt ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
