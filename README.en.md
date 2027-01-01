# HoshiLink · W12

[简体中文](README.md) · [繁體中文](docs/i18n/README.zh-TW.md) · **English** · [日本語](docs/i18n/README.ja.md) · [한국어](docs/i18n/README.ko.md) · [Français](docs/i18n/README.fr.md) · [Deutsch](docs/i18n/README.de.md) · [Español](docs/i18n/README.es.md) · [Português (Brasil)](docs/i18n/README.pt-BR.md) · [Italiano](docs/i18n/README.it.md) · [Русский](docs/i18n/README.ru.md) · [Polski](docs/i18n/README.pl.md) · [Türkçe](docs/i18n/README.tr.md) · [Bahasa Indonesia](docs/i18n/README.id.md) · [Tiếng Việt](docs/i18n/README.vi.md) · [ไทย](docs/i18n/README.th.md)

Use your Android microphone, camera and speaker on Windows via USB or Wi-Fi.

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [Quick start](docs/guides/en.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

Quit the previous version and uninstall any earlier per-user MSI. Install the system-wide MSI or extract the entire ZIP and run HoshiLink.exe. Virtual audio drivers are separate.

**MSI** · Camera → Register virtual camera / Remove virtual camera · **ZIP** · `Drivers/01-Register.cmd` / `Drivers/99-Unregister.cmd`

**HoshiLink Microphone · WaveRT** — For isolated testing only. MSI and ZIP exclude the unsigned driver. Use Steam or VB-CABLE for everyday use.

## Devices and overview · USB / Wi-Fi

Unlock Android and check the USB debugging fingerprint. Retry authorization if no prompt appears. On Android 11+, scan the pairing QR code on a trusted LAN. When wireless debugging is back on, mDNS can find a changed IP address and port.

**Add wireless device → Scan QR code → Show pairing QR code** · Retry USB authorization

Discovery pauses when a device is selected. The last device has priority on reconnection.

## Microphone + Camera + Speaker

1. **Microphone** · Check the meter, stop capture and select Steam or VB-CABLE. Choose the matching recording device in your game.
2. **Camera** · Camera → Register virtual camera (UAC) → OBS / VTube Studio → scrcpy MF 5.2 · 1280 × 720 / 30 fps
3. **Speaker** · Lower the volume first. Remote-only output temporarily mutes the PC. To run all three streams, use a virtual microphone and turn off local monitoring.

## Echo cancellation · WebRTC AEC3

For music from the PC, use the same connection for playback and capture. Try voice priority with the original preset and check AEC3 timestamp alignment. Music played locally on Android has no reference signal.

- **AAudio / AudioRecord** → Automatic · Recommended / Computer · WebRTC AEC3 / Computer · Music playback (voice priority) + Original · No noise reduction or gain
- **AudioRecord** → Android system
- **WAV** · Raw recording bypasses echo cancellation.

## Settings · WinUI 3

- Appearance → Display language · Exit completely and reopen the app to apply the language.
- App theme · Window background · Tray icon · SVG / DPI · Page transitions
- Startup and closing → When closing the window → Ask every time / Minimize to system tray / Exit
- Advanced settings → Show layout guides · New QR code lifetime
- Devices and monitoring → Overview refresh interval

Restore the window from the tray. After a disconnect, the last device takes priority. Restart stopped sessions manually.

## Diagnostics and tools

Live monitoring → Mic.Aec / Clock / Power · Android diagnostics → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](packaging/W09.md) · [W10](packaging/W10.md) · [W11](packaging/W11.md) · [W12](packaging/W12.md) · [MicLab](lab/GUIDE.md) · [CI](.github/workflows/windows.yml)

## Pick a voice preset

| Preset | Noise reduction | Adaptive volume | Trim |
|---|---|---|---:|
| Original | Off | Off | 0 dB |
| Gaming | Fixed RNNoise | On | 0 dB |
| Quiet streaming | Fixed RNNoise | Off | +9 dB |
| Noise reduction only | Fixed RNNoise | Off | 0 dB |

Switch between Gaming and Noise reduction only while saying the same sentence to judge the volume control. Reduce trim if the limiter keeps engaging. Enable dynamic strength for an optional blend that lets more of the original voice through. You can fine-tune any preset live without changing the input or output device.


## Credits and license

Thanks to [scrcpy](https://github.com/Genymobile/scrcpy), [RNNoise](https://github.com/xiph/rnnoise), [TabletMonitor](https://github.com/hpixsel/TabletMonitor) and [AudioShare](https://github.com/ysbing/AudioShare). Original code is licensed under [Apache 2.0](LICENSE). [Third-party components](THIRD_PARTY.md) retain their own licenses.

## Support this project

Support is optional. All features are available for free. Select a QR code to enlarge it or open Ko-fi in your browser.

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="assets/sponsor/wechat.png"><img src="assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="assets/sponsor/alipay.png"><img src="assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="assets/sponsor/kofi.png"><img src="assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · Open in browser ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
