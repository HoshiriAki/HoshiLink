# HoshiLink · W12

**简体中文** · [繁體中文](docs/i18n/README.zh-TW.md) · [English](README.en.md) · [日本語](docs/i18n/README.ja.md) · [한국어](docs/i18n/README.ko.md) · [Français](docs/i18n/README.fr.md) · [Deutsch](docs/i18n/README.de.md) · [Español](docs/i18n/README.es.md) · [Português (Brasil)](docs/i18n/README.pt-BR.md) · [Italiano](docs/i18n/README.it.md) · [Русский](docs/i18n/README.ru.md) · [Polski](docs/i18n/README.pl.md) · [Türkçe](docs/i18n/README.tr.md) · [Bahasa Indonesia](docs/i18n/README.id.md) · [Tiếng Việt](docs/i18n/README.vi.md) · [ไทย](docs/i18n/README.th.md)

通过 USB 或 Wi-Fi，在 Windows 上使用 Android 设备的麦克风、摄像头和扬声器。

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [使用向导](docs/guides/zh-CN.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

退出旧版，卸载旧的按用户安装版。使用 MSI 安装到系统，或完整解压 ZIP 并启动 HoshiLink.exe。虚拟音频驱动另装。

**MSI** · 摄像头 → 注册虚拟摄像头 / 移除虚拟摄像头 · **ZIP** · `Drivers/01-Register.cmd` / `Drivers/99-Unregister.cmd`

**HoshiLink Microphone · WaveRT** — 仅供隔离测试。MSI 和 ZIP 不含未签名驱动。日常使用请选择 Steam 或 VB-CABLE。

## 设备与概览 · USB / Wi-Fi

USB 连接前请解锁 Android 并核对授权指纹。没有弹窗时重试授权。Android 11+ 可在同一可信局域网内扫描配对二维码。重开无线调试后，mDNS 可发现变化后的 IP 和端口。

**添加无线设备 → 扫码配对 → 显示配对二维码** · 重试 USB 授权

选中设备后暂停查找。断开后优先连接上次使用的设备。

## 麦克风 + 摄像头 + 扬声器

1. **麦克风** · 先看电平，再停止采集并选择 Steam 或 VB-CABLE。在游戏里选择对应的录音设备。
2. **摄像头** · 摄像头 → 注册虚拟摄像头 (UAC) → OBS / VTube Studio → scrcpy MF 5.2 · 1280 × 720 / 30 fps
3. **扬声器** · 先调低音量。仅远端输出会暂时静音电脑。三路并发时用虚拟麦克风，关闭本地监听。

## 回声消除 · WebRTC AEC3

外放电脑音乐时，在同一连接上开启扬声器和麦克风。选择人声优先与原声，观察 AEC3 时间戳对齐状态。Android 本地音乐没有参考信号。

- **AAudio / AudioRecord** → 自动 · 推荐 / 电脑端 · WebRTC AEC3 / 电脑端 · 音乐外放（人声优先） + 原声 · 关闭降噪与增益
- **AudioRecord** → Android 系统
- **WAV** · 原音采样不启用回声消除。

## 设置 · WinUI 3

- 外观 → 界面语言 · 完全退出后重新打开即可应用语言设置。
- 应用主题 · 窗口背景 · 托盘图标 · SVG / DPI · 页面切换动画
- 启动与关闭 → 点击窗口关闭按钮时 → 每次询问 / 最小化到系统托盘 / 完全退出
- 高级设置 → 显示布局辅助线 · 新二维码有效期
- 设备与监控 → 概览更新间隔

托盘可恢复窗口。设备断开后会优先查找上次设备，已停止的会话需手动重启。

## 诊断与工具

实时监控 → Mic.Aec / Clock / Power · Android 诊断 → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](packaging/W09.md) · [W10](packaging/W10.md) · [W11](packaging/W11.md) · [W12](packaging/W12.md) · [MicLab](lab/GUIDE.md) · [CI](.github/workflows/windows.yml)

## 选一个适合房间的声音

| 人声预设 | 降噪 | 自动音量 | 手动增益 |
|---|---|---|---:|
| 原声 | 关 | 关 | 0 dB |
| 游戏语音 | 固定 RNNoise | 开 | 0 dB |
| 安静直播 | 固定 RNNoise | 关 | +9 dB |
| 固定降噪 | 固定 RNNoise | 关 | 0 dB |

打游戏时先试「游戏语音」。想听自动音量的区别，切到「固定降噪」对比同一句话。近讲或限幅计数持续增加时，降低手动增益。想多保留一点原声，可在降噪开启时勾选「动态强度」。这些设置可在开麦时调整，不改变采集设备和输出路由。


## 致谢与许可

感谢 [scrcpy](https://github.com/Genymobile/scrcpy)、[RNNoise](https://github.com/xiph/rnnoise)、[TabletMonitor](https://github.com/hpixsel/TabletMonitor) 和 [AudioShare](https://github.com/ysbing/AudioShare)。项目原创代码采用 [Apache 2.0](LICENSE)，[第三方组件](THIRD_PARTY.md)沿用各自许可。

## 赞助项目

赞助完全自愿，不影响任何功能。点击二维码可放大，也可以直接在浏览器中打开 Ko-fi。

<table>
<tr><th>微信支付</th><th>支付宝</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="assets/sponsor/wechat.png"><img src="assets/sponsor/wechat.png" alt="微信支付" width="180"></a></td><td align="center"><a href="assets/sponsor/alipay.png"><img src="assets/sponsor/alipay.png" alt="支付宝" width="180"></a></td><td align="center"><a href="assets/sponsor/kofi.png"><img src="assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · 在浏览器中打开 ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
