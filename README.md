<div align="center">

![HoshiLink · 用一根 USB 线连接 Android 与 Windows](assets/hoshilink.svg)

**简体中文** · [繁體中文](docs/i18n/README.zh-TW.md) · [English](README.en.md) · [日本語](docs/i18n/README.ja.md) · [한국어](docs/i18n/README.ko.md) · [Français](docs/i18n/README.fr.md) · [Deutsch](docs/i18n/README.de.md) · [Español](docs/i18n/README.es.md) · [Português (Brasil)](docs/i18n/README.pt-BR.md) · [Italiano](docs/i18n/README.it.md) · [Русский](docs/i18n/README.ru.md) · [Polski](docs/i18n/README.pl.md) · [Türkçe](docs/i18n/README.tr.md) · [Bahasa Indonesia](docs/i18n/README.id.md) · [Tiếng Việt](docs/i18n/README.vi.md) · [ไทย](docs/i18n/README.th.md)

[使用指南](packaging/START-HERE.md) · [版本记录](https://github.com/HoshiriAki/HoshiLink/releases) · [反馈问题](https://github.com/HoshiriAki/HoshiLink/issues)

把 Android 手机或平板接到电脑，开麦打游戏、用前摄做面捕，或让平板播放电脑声音。

**[↓ 下载 Windows 11 x64 便携版 · A04.4 预览](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)**　·　[SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt)

</div>

> [!TIP]
> 日常使用只下载上面的主包。无需在 Android 上安装 APK。Windows 虚拟麦克风需要已有的音频端点，首次使用虚拟摄像头需要单独注册。A04.4 的软件界面为简体中文。

## 三步开麦

1. **连接**　退出旧版托盘后台，完整解压到新目录。用 USB 数据线接入平板，开启开发者选项中的 USB 调试，只在自己的电脑上允许授权。
2. **选声音**　打开根目录的 `HoshiLink.exe`，选择设备。推荐普通麦克风、系统方向、33 ms 和「游戏语音」。戴耳机选「监听」可先试听，无需虚拟驱动。
3. **送入游戏**　停麦后把「输出到」切至自动或指定后端，重新开麦，在游戏或语音软件中选择下表对应的录音设备。关闭窗口会保留后台采集，结束使用请停麦或从托盘退出。

| HoshiLink 输出 | 游戏或通话软件的麦克风 | 适用情况 |
|---|---|---|
| 仅 Steam | Steam Streaming Microphone | 已安装并可用，自动模式优先 |
| 仅 VB-CABLE | CABLE Output | 已安装 [VB-CABLE](https://vb-audio.com/Cable/) 时的备选 |
| 监听 | 耳机或自行配置的混音软件 | 对比音色，避免外放回授 |

## 选一个适合房间的声音

| 人声预设 | 降噪 | 自动音量 | 手动增益 |
|---|---|---|---:|
| 原声 | 关 | 关 | 0 dB |
| 游戏语音 | 固定 RNNoise | 开 | 0 dB |
| 安静直播 | 固定 RNNoise | 关 | +9 dB |
| 固定降噪 | 固定 RNNoise | 关 | 0 dB |

打游戏时先试「游戏语音」。想听自动音量的区别，切到「固定降噪」对比同一句话。近讲或限幅计数持续增加时，降低手动增益。想多保留一点原声，可在降噪开启时勾选「动态强度」。这些设置可在开麦时调整，不改变采集设备和输出路由。

## 再接上摄像头或扬声器

- **VTube Studio / OBS**　首次按[注册说明](packaging/CAMERA.md)操作，已注册 0.3.5 的用户无需重装。扫描镜头，选尺寸和帧率，开「自动协商」，再在客户端选择 `scrcpy MF 5.2`。只用麦克风可跳过注册。
- **平板扬声器**　先降低平板音量，再选电脑上的播放设备。「仅平板输出」会影响该设备的全部本地声音。[回传指南](docs/P04.md)

<details>
<summary><strong>没有声音、熄屏卡顿或相机无法启动？</strong></summary>

- 查不到麦克风时，先用耳机监听，再检查虚拟播放和录音端是否齐全、均为 48 kHz 双声道。Steam 的正增益由程序尝试补偿，避免叠加多个自动增益。
- 熄屏出现周期性卡顿时，可停麦后尝试实验性 AAudio（Android 12+ ARM64，普通麦克风、系统方向）。不同设备底噪会有差异。33 ms 是目标缓冲值。
- 本版沿用既有音频传输和相机实现。历史测试仍有运行补零、Steam 返回波形错位和部分环境的 `frame_file 80070005`。遇到后者请记录失败阶段和版本，勿手动删除在用帧文件。
- [诊断指南](packaging/START-HERE.md) · [音频处理说明](packaging/A04.md)。公开反馈请去掉设备标识、个人路径、录音和人脸视频。

</details>

<details>
<summary><strong>开发、构建与其他下载</strong></summary>

[全部制品](https://github.com/HoshiriAki/HoshiLink/releases/tag/v0.4.4-a04.4)中的 MicLab 用于可选的离线对照和采样，library-sources 提供第三方库对应源码。主包也含项目源码和许可声明。

[原生构建流程](.github/workflows/windows.yml) · [Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml) · [Mic Lab](lab/GUIDE.md) · [历史路线图](docs/ROADMAP.md) · [项目讨论](https://github.com/HoshiriAki/HoshiLink/issues/3)

扩展桌面暂缓。请勿将预览版测试结果视为所有机型的兼容性承诺。

</details>

## 致谢与许可

感谢 [scrcpy](https://github.com/Genymobile/scrcpy)、[RNNoise](https://github.com/xiph/rnnoise)、[TabletMonitor](https://github.com/hpixsel/TabletMonitor) 和 [AudioShare](https://github.com/ysbing/AudioShare)。项目原创代码采用 [Apache 2.0](LICENSE)，[第三方组件](THIRD_PARTY.md)沿用各自许可。

## 赞助项目

赞助完全自愿，不影响任何功能。点击二维码可放大，也可以直接在浏览器中打开 Ko-fi。

<table>
<tr><th>微信支付</th><th>支付宝</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="assets/sponsor/wechat.png"><img src="assets/sponsor/wechat.png" alt="微信支付" width="180"></a></td><td align="center"><a href="assets/sponsor/alipay.png"><img src="assets/sponsor/alipay.png" alt="支付宝" width="180"></a></td><td align="center"><a href="assets/sponsor/kofi.png"><img src="assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · 在浏览器中打开 ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
