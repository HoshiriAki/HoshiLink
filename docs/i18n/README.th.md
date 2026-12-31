# HoshiLink · W11

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · **ไทย**

ใช้ไมโครโฟน กล้อง และลำโพงของอุปกรณ์ Android บน Windows ผ่าน USB หรือ Wi-Fi

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [คู่มือเริ่มต้น](../../docs/guides/th.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

ออกจากรุ่นเก่าที่ถาดระบบ ติดตั้ง MSI สำหรับบัญชีปัจจุบัน หรือแตกไฟล์ ZIP ทั้งหมดแล้วเปิด HoshiLink.exe ติดตั้งไดรเวอร์แยกต่างหาก

## อุปกรณ์และภาพรวม · USB / Wi-Fi

ปลดล็อก Android แล้วตรวจสอบลายนิ้วมือของคีย์การแก้ไขข้อบกพร่อง USB ถ้าไม่มีข้อความให้ขอสิทธิ์อีกครั้ง สำหรับ Android 11 ขึ้นไปให้สแกน QR บนเครือข่ายเดียวกันที่เชื่อถือได้ เมื่อเปิดการแก้ไขข้อบกพร่องแบบไร้สายอีกครั้ง mDNS จะช่วยค้นหา IP และพอร์ตใหม่ได้

**เพิ่มอุปกรณ์ไร้สาย → จับคู่ด้วยรหัส QR → แสดงรหัส QR** · ขอสิทธิ์ USB อีกครั้ง

แอปจะหยุดค้นหาชั่วคราวเมื่อเลือกอุปกรณ์ และจะเชื่อมต่อกับอุปกรณ์ล่าสุดก่อน

## ไมโครโฟน + กล้อง + ลำโพง

1. **ไมโครโฟน** · ตรวจสอบระดับเสียง หยุดบันทึกแล้วเลือก Steam หรือ VB-CABLE เลือกอุปกรณ์รับเสียงที่ตรงกันในเกม
2. **กล้อง** · ค้นหาเลนส์และลองใช้ 1280 × 720 ที่ 30 fps เรียกใช้ Drivers/01-Register.cmd ในฐานะผู้ดูแลระบบหนึ่งครั้ง แล้วเลือก scrcpy MF 5.2 ใน OBS
3. **ลำโพง** · ลดเสียงก่อน โหมดส่งเสียงไปยังอุปกรณ์ปลายทางเท่านั้นจะปิดเสียง PC ชั่วคราว หากใช้ทั้งสามช่องพร้อมกัน ให้ปิดการฟังเสียงตัวเองและใช้ไมโครโฟนเสมือน

## ตัดเสียงสะท้อน · WebRTC AEC3

เมื่อเปิดเพลงจาก PC ให้ใช้การเชื่อมต่อเดียวกันทั้งสองทิศทาง ลองโหมดเน้นเสียงพูดร่วมกับเสียงต้นฉบับและตรวจสอบการซิงค์เวลา AEC3 เพลงที่เล่นบน Android โดยตรงไม่มีสัญญาณอ้างอิง

- **AAudio / AudioRecord** → อัตโนมัติ / PC · WebRTC AEC3 / PC · ♫ เน้นเสียงพูด (AEC3) + เสียงต้นฉบับ
- **AudioRecord** → Android
- **WAV** · การตัดผ่านการบันทึกเสียงแบบ Raws Echos ยกเลิก

## การตั้งค่า · WinUI 3

- ลักษณะที่ปรากฏ → ภาษาที่แสดง · ออกจากแอปโดยสมบูรณ์แล้วเปิดใหม่เพื่อเปลี่ยนภาษา
- ธีม · พื้นหลังของหน้าต่าง · ไอคอนถาดระบบ · SVG / DPI · การเปลี่ยนหน้า
- เริ่มและปิด → เมื่อปิดหน้าต่าง → ถามทุกครั้ง / ย่อไปที่ถาดระบบ / ออก
- การตั้งค่าขั้นสูง → แสดงเส้นนําทางของผังแป้นพิมพ์ · สร้างรหัส QR ใหม่
- อุปกรณ์และการตรวจสอบName → ช่วงของการรีเฟรชของภาพรวม

เปิดหน้าต่างอีกครั้งจากถาดระบบ เมื่อการเชื่อมต่อขาด แอปจะค้นหาอุปกรณ์ล่าสุดก่อน ให้เริ่มเซสชันที่หยุดไปแล้วด้วยตนเอง

## วินิจฉัยและเครื่องมือ

ตรวจสอบแบบเรียลไทม์ → Mic.Aec / Clock / Power · การวินิจฉัย Android → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](../../packaging/W09.md) · [W10](../../packaging/W10.md) · [W11](../../packaging/W11.md) · [MicLab](../../lab/GUIDE.md) · [CI](../../.github/workflows/windows.yml)

## โปรไฟล์เสียง

| โปรไฟล์เสียง | RNNoise | ปรับระดับเสียงอัตโนมัติ | dB |
| --- | :---: | :---: | ---: |
| เสียงต้นฉบับ | — | — | 0 |
| แชตเสียง | ✓ | ✓ | 0 |
| สตรีมเสียงเบา | ✓ | — | +9 |
| RNNoise · ลดเสียงรบกวน | ✓ | — | 0 |

การ ทดสอบ ชุด ที่ ต่าง กัน โดย ทํา ซ้ํา ประโยค เดียว กัน. ลด ผล ประโยชน์ หาก ตัว จํากัด ทํา งาน บ่อย ๆ.

## กล้อง

เรียกใช้สคริปต์ลงทะเบียนในฐานะผู้ดูแลระบบเพียงครั้งเดียว หากใช้เวอร์ชัน 0.3.3 หรือ 0.3.4 ให้ยกเลิกการลงทะเบียนเดิมก่อน เวอร์ชัน 0.3.5 ใช้การลงทะเบียนเดิมได้

- 0.3.3 / 0.3.4 → `Drivers/99-Unregister.cmd` → `Drivers/01-Register.cmd`
- กล้อง → `Drivers/01-Register.cmd`

เปิดแอปด้วยสิทธิ์ผู้ใช้ทั่วไป ค้นหากล้อง เลือกความละเอียดและอัตราเฟรม ตรวจสอบภาพตัวอย่าง แล้วเลือกกล้องด้านล่าง

**OBS / VTube Studio** → `scrcpy MF 5.2`

## ลำโพง

ลดเสียงก่อนเลือกอุปกรณ์เล่นเสียงของ Windows หากส่งเสียงไปยัง Android เท่านั้น คอมพิวเตอร์จะปิดเสียงชั่วคราว

## การแก้ไขปัญหา

- **48 kHz** · ตรวจสอบว่าปลายทั้งสองของสายเสียงเสมือน ใช้เสียงสเตอริโอในอัตราตัวอย่างเดียวกัน
- **AAudio · Android 12+ ARM64** · สําหรับขัดจังหวะเมื่อหน้าจอถูกปิด ลองวิธีการบันทึกการทดลอง
- **33 ms** · เป้าหมายบัฟเฟอร์ไม่ได้วัดความล่าช้าทั้งหมด
- ลบส่วนแสดงตัวของอุปกรณ์, พาธภายใน, บันทึกเสียง และวิดีโอ ก่อนที่จะใช้ร่วมกันในการตรวจสอบ

## เครื่องมือเสริมและการดาวน์โหลด

แฟ้มจัดเก็บหลักมีรหัสแหล่ง และใบแจ้งหนี้ใบอนุญาต

[MicLab](../../lab/GUIDE.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases) · [Windows CI](../../.github/workflows/windows.yml) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues/3)

## เครดิตและใบอนุญาต

[scrcpy](https://github.com/Genymobile/scrcpy) · [RNNoise](https://github.com/xiph/rnnoise) · [TabletMonitor](https://github.com/hpixsel/TabletMonitor) · [AudioShare](https://github.com/ysbing/AudioShare)

[Apache 2.0](../../LICENSE) · [Third-party licenses](../../THIRD_PARTY.md)

## สนับสนุนโครงการ

การสนับสนุนเป็นไปโดยสมัครใจ ทุกฟีเจอร์ใช้งานได้ฟรี

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · เปิดในเบราว์เซอร์ ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
