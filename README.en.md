<div align="center">

![HoshiLink · Android and Windows over USB](assets/hoshilink.svg)

[简体中文](README.md) · [繁體中文](docs/i18n/README.zh-TW.md) · **English** · [日本語](docs/i18n/README.ja.md) · [한국어](docs/i18n/README.ko.md) · [Français](docs/i18n/README.fr.md) · [Deutsch](docs/i18n/README.de.md) · [Español](docs/i18n/README.es.md) · [Português (Brasil)](docs/i18n/README.pt-BR.md) · [Italiano](docs/i18n/README.it.md) · [Русский](docs/i18n/README.ru.md) · [Polski](docs/i18n/README.pl.md) · [Türkçe](docs/i18n/README.tr.md) · [Bahasa Indonesia](docs/i18n/README.id.md) · [Tiếng Việt](docs/i18n/README.vi.md) · [ไทย](docs/i18n/README.th.md)

[Releases](https://github.com/HoshiriAki/HoshiLink/releases) · [Report an issue](https://github.com/HoshiriAki/HoshiLink/issues)

Use an Android phone or tablet as a microphone, webcam or speaker for your Windows PC over one USB cable.

**[↓ Download for Windows 11 x64 · A04.4 portable preview](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)**　·　[SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt)

</div>

> [!TIP]
> You only need the main ZIP for everyday use. The A04.4 Windows interface is in Simplified Chinese. No Android APK is required. Virtual audio devices and camera registration are separate from the portable app.

## Get your mic into a game

1. **Connect.** Exit the previous version from the system tray. Extract the whole ZIP to a fresh folder and open `HoshiLink.exe`. Enable USB debugging on Android, connect a data cable and authorize only a trusted PC.
2. **Listen first.** Select your device, 普通麦克风 (standard mic), 系统默认 (system direction) and 33 ms. Choose 游戏语音 under 人声预设. Select 监听 under 输出到 to listen on headphones. Start the mic. Avoid speaker feedback.
3. **Route the sound.** Stop the mic and choose 自动 (automatic) or a specific backend. Restart the mic, then choose the matching recording device in your game. Closing the window leaves capture running. Stop capture or exit via the tray when finished.

| Output in HoshiLink | Input in your game | When to use it |
|---|---|---|
| 仅 Steam | Steam Streaming Microphone | Preferred by Auto when available |
| 仅 VB-CABLE | CABLE Output | Alternative with [VB-CABLE](https://vb-audio.com/Cable/) installed |
| 监听 | Headphones or a mixer you configure | Local audition without a virtual driver |

## Pick a voice preset

| Preset | Noise reduction | Adaptive volume | Trim |
|---|---|---|---:|
| 原声 · Original | Off | Off | 0 dB |
| 游戏语音 · Gaming | Fixed RNNoise | On | 0 dB |
| 安静直播 · Quiet streaming | Fixed RNNoise | Off | +9 dB |
| 固定降噪 · Noise reduction only | Fixed RNNoise | Off | 0 dB |

Switch between Gaming and Noise reduction only while saying the same sentence to judge the volume control. Reduce trim if the limiter keeps engaging. Enable 动态强度 for an optional blend that lets more of the original voice through. You can fine-tune any preset live without changing the input or output device.

## Camera and speaker

- **VTube Studio or OBS.** First-time camera users run `Drivers/01-Register.cmd` as administrator once. Existing 0.3.5 registrations can stay. For 0.3.3 or 0.3.4, unregister the old component first using `Drivers/99-Unregister.cmd`. Run the app as a regular user. Scan lenses (扫描镜头), pick a resolution and frame rate, choose 自动协商 and start the camera. Select the device containing `scrcpy MF 5.2` in the receiving app.
- **Play PC sound on Android.** Lower the tablet volume first. Under 平板扬声器 choose a Windows playback device. 仅平板输出 mutes the selected local output for all apps while active.

<details>
<summary><strong>Troubleshooting and preview limits</strong></summary>

- If listening works but your game is silent, check that both virtual endpoints exist and use 48 kHz stereo. Avoid stacking multiple automatic gain controls.
- For periodic stutter with the screen off, stop the mic and try experimental AAudio on Android 12+ ARM64 with the standard mic and system direction. Noise levels vary. The 33 ms setting is a buffer target, not a latency measurement.
- Previous tests found occasional audio padding, Steam return shifts and camera access errors in some environments. A04.4 keeps the existing transport and camera paths. For `frame_file 80070005`, include the stage and version in a report.
- Remove serial numbers, local paths, recordings and face footage before sharing diagnostics.

</details>

<details>
<summary><strong>Development and optional downloads</strong></summary>

[Release assets](https://github.com/HoshiriAki/HoshiLink/releases/tag/v0.4.4-a04.4) include MicLab for optional audio experiments and library-sources for corresponding third-party sources. The main archive includes project source and notices. Extended desktop support is on hold.

[Windows build](.github/workflows/windows.yml) · [Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml) · [Project discussion](https://github.com/HoshiriAki/HoshiLink/issues/3)

</details>

## Credits and license

Thanks to [scrcpy](https://github.com/Genymobile/scrcpy), [RNNoise](https://github.com/xiph/rnnoise), [TabletMonitor](https://github.com/hpixsel/TabletMonitor) and [AudioShare](https://github.com/ysbing/AudioShare). Original code is licensed under [Apache 2.0](LICENSE). [Third-party components](THIRD_PARTY.md) retain their own licenses.

## Support this project

Support is optional. All features are available for free. Select a QR code to enlarge it or open Ko-fi in your browser.

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="assets/sponsor/wechat.png"><img src="assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="assets/sponsor/alipay.png"><img src="assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="assets/sponsor/kofi.png"><img src="assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · Open in browser ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
