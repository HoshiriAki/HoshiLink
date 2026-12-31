# HoshiLink

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · **Tiếng Việt** · [ไทย](../../docs/i18n/README.th.md)

Dùng điện thoại hoặc máy tính bảng Android làm micrô, camera hoặc loa cho Windows qua USB.

**[↓ Tải xuống · Windows 11 x64 · A04.4](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)** · [SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues)

> Giao diện bản xem trước này dùng tiếng Trung giản thể. Không cần cài APK trên Android.

## Bắt đầu

1. Thoát phiên bản cũ từ khay hệ thống rồi giải nén ZIP vào thư mục mới. Bật gỡ lỗi USB trên Android và kết nối bằng cáp dữ liệu. Chỉ cấp quyền cho máy tính đáng tin cậy.
2. `HoshiLink.exe` → Chọn thiết bị, micrô thường và bộ đệm 33 ms. Nghe thử bằng tai nghe, tắt micrô, chọn đầu ra rồi bật lại.
3. Chọn cùng một thiết bị ghi âm trong trò chơi của bạn hoặc ứng dụng trò chuyện bằng giọng nói.

| HoshiLink · Đầu ra | Đầu vào trong trò chơi |
| --- | --- |
| Steam | Steam Streaming Microphone |
| [VB-CABLE](https://vb-audio.com/Cable/) | CABLE Output |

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
