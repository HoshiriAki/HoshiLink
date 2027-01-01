# HoshiLink · W12

Windows 11 x64

Use your Android microphone, camera and speaker on Windows via USB or Wi-Fi.

MSI · `%ProgramFiles%\HoshiLink` / ZIP · `HoshiLink.exe`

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

### Connection method

- Android 11+ · In Wireless debugging select pairing by QR code. Only scan with your own device.
- Enter the address and code shown in the pairing dialog.
- Use the IP address and port on the main Wireless debugging screen. The pairing port is only for pairing.
- Scan failed. Check network support for mDNS or use a six-digit code.

### Microphone

| Microphone | Windows |
| --- | --- |
| Steam | Steam Streaming Microphone |
| VB-CABLE | CABLE Output |

48 kHz · PCM16 · 33 ms · AAudio (Android 12+ ARM64)

### Advanced settings

Short intervals can increase CPU usage and power consumption. Long intervals can slow updates and volume changes. Enabling this uses saved parameters. Turn it off or restart to restore defaults.

Turn off display / Restore display · The screen stays unlocked and touch remains active. Keep the device nearby.

### About → Support this project

WeChat Pay · Alipay · Ko-fi → Open in browser ↗
