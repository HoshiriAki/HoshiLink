# HoshiLink · W12

Windows 11 x64

Dùng micrô, camera và loa của thiết bị Android trên Windows qua USB hoặc Wi-Fi.

MSI · `%ProgramFiles%\HoshiLink` / ZIP · `HoshiLink.exe`

Đóng bản cũ và gỡ MSI theo tài khoản. Cài MSI cho mọi người dùng hoặc giải nén ZIP và chạy HoshiLink.exe. Trình điều khiển âm thanh ảo được cài riêng.

**MSI** · Camera → Đăng ký camera ảo / Gỡ camera ảo · **ZIP** · `Drivers/01-Register.cmd` / `Drivers/99-Unregister.cmd`

**HoshiLink Microphone · WaveRT** — Chỉ thử nghiệm trong môi trường cách ly. MSI và ZIP không chứa trình điều khiển chưa ký. Hãy dùng Steam hoặc VB-CABLE hằng ngày.

## Thiết bị và tổng quan · USB / Wi-Fi

Mở khóa Android và kiểm tra dấu vân tay của khóa gỡ lỗi USB. Yêu cầu cấp quyền lại nếu cần. Trên Android 11 trở lên, quét mã QR trong cùng mạng LAN tin cậy. Khi bật lại gỡ lỗi không dây, mDNS có thể tìm địa chỉ IP và cổng mới.

**Thêm thiết bị không dây → Ghép nối bằng QR → Hiện mã QR** · Yêu cầu lại quyền USB

Tạm dừng tìm kiếm khi chọn thiết bị. Ưu tiên thiết bị gần nhất khi kết nối lại.

## Micrô + Camera + Loa

1. **Micrô** · Kiểm tra mức âm, dừng thu rồi chọn Steam hoặc VB-CABLE. Chọn đầu vào tương ứng trong trò chơi.
2. **Camera** · Camera → Đăng ký camera ảo (UAC) → OBS / VTube Studio → scrcpy MF 5.2 · 1280 × 720 / 30 fps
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

### Phương pháp kết nối

- Android 11+ · Trong phần gỡ lỗi không dây, chọn ghép nối bằng mã QR. Chỉ quét bằng thiết bị của bạn.
- Hãy nhập địa chỉ và mã được hiển thị trong hộp thoại đôi.
- Dùng IP và cổng ở màn hình chính của tính năng gỡ lỗi không dây. Cổng ghép nối chỉ dùng để ghép nối.
- Kiểm tra hỗ trợ mDNS của mạng hoặc dùng mã sáu chữ số.

### Micrô

| Micrô | Windows |
| --- | --- |
| Steam | Steam Streaming Microphone |
| VB-CABLE | CABLE Output |

48 kHz · PCM16 · 33 ms · AAudio (Android 12+ ARM64)

### Cài đặt nâng cao

Khoảng thời gian ngắn làm tăng tải CPU và điện năng tiêu thụ. Khoảng dài làm chậm cập nhật và chỉnh âm lượng. Khi bật, ứng dụng dùng thông số đã lưu. Tắt hoặc khởi động lại để về mặc định.

Tắt hiển thị / Hiển thị phục hồi · Tắt màn hình không khóa thiết bị. Cảm ứng vẫn hoạt động. Hãy ở gần thiết bị.

### Giới thiệu → Ủng hộ dự án

WeChat Pay · Alipay · Ko-fi → Mở trong trình duyệt ↗
