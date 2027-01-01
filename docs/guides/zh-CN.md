# HoshiLink · W12

Windows 11 x64

通过 USB 或 Wi-Fi，在 Windows 上使用 Android 设备的麦克风、摄像头和扬声器。

MSI · `%ProgramFiles%\HoshiLink` / ZIP · `HoshiLink.exe`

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

### 连接方式

- Android 11+ · 在平板的「无线调试」里选择「使用二维码配对设备」。只让自己的设备扫描。
- 输入「使用配对码配对设备」弹窗里的地址与配对码。
- 使用无线调试主页面的 IP 和端口。配对弹窗里的端口仅用于配对。
- 未能完成扫码，请检查局域网的 mDNS 功能，或改用六位配对码。

### 麦克风

| 麦克风 | Windows |
| --- | --- |
| Steam | Steam Streaming Microphone |
| VB-CABLE | CABLE Output |

48 kHz · PCM16 · 33 ms · AAudio (Android 12+ ARM64)

### 高级设置

过短的间隔可能增加 CPU 占用和耗电，过长会让状态显示和音量调整变慢。启用后将使用上次保存的调试参数。关闭此开关或重新启动应用即可恢复默认运行参数。

仅关闭显示 / 恢复显示 · 黑屏不锁屏，触摸仍有效。请留在设备旁。

### 关于 → 赞助项目

WeChat Pay · Alipay · Ko-fi → 在浏览器中打开 ↗
