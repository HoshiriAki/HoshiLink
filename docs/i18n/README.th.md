# HoshiLink

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · **ไทย**

ใช้โทรศัพท์หรือแท็บเล็ต Android เป็นไมโครโฟน กล้อง หรือลำโพงสำหรับ Windows ผ่านสาย USB

**[↓ ดาวน์โหลด · Windows 11 x64 · A04.4](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)** · [SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues)

> เวอร์ชันตัวอย่างนี้ใช้ภาษาจีนตัวย่อ ไม่ต้องติดตั้ง APK บน Android

## เริ่มต้นใช้งาน

1. ออกจากเวอร์ชันเดิมในถาดระบบแล้วแตกไฟล์ ZIP ไปยังโฟลเดอร์ใหม่ เปิดการแก้ไขข้อบกพร่องผ่าน USB บน Android แล้วต่อสายข้อมูล อนุญาตเฉพาะคอมพิวเตอร์ที่เชื่อถือเท่านั้น
2. `HoshiLink.exe` → เลือกอุปกรณ์ ไมโครโฟนมาตรฐาน และบัฟเฟอร์ 33 ms ทดสอบด้วยหูฟัง จากนั้นปิดไมโครโฟน เลือกเอาต์พุต แล้วเปิดไมโครโฟนอีกครั้ง
3. เลือกอุปกรณ์บันทึกเสียงแบบเดียวกันในโปรแกรมสนทนาเสียงของคุณ

| HoshiLink · เอาต์พุต | อินพุตในเกม |
| --- | --- |
| Steam | Steam Streaming Microphone |
| [VB-CABLE](https://vb-audio.com/Cable/) | CABLE Output |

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
