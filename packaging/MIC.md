# HoshiLink 0.2 · P03a 麦克风验收

Windows 11 x64 · Android 11+ · USB 调试 · 不需要注册摄像头，也不安装音频驱动。包未签名，先核对下载摘要，完整解压到独立目录，勿覆盖 P02。为避免占用同一设备，测试前结束旧采集。推荐先插耳机、调低音量。先授权可信电脑，Android 11 启动时保持解锁。

## 先听原音

1. 普通权限打开 HoshiLink.exe。选平板，选择「优先原音」和「仅看电平」，点启动麦克风。说话时 peak 和 RMS 应变化。此档不播放也不保存文件。停止麦克风后再切换模式。
2. 选「保存 10 秒原音 WAV」。启动后前 2 秒安静，后 8 秒用平时语音的距离说话。收到 480000 帧后自动停止，显示 Saved。双击 Tools/03-Samples.cmd 查看本机样本分析并打开目录。该文件来自播放缓冲之前，默认不会上传。样本请自行管理。
3. 对照「普通麦克风」「语音识别」「语音通话」。同一位置、音量、话术，每种至少两次。未处理请求可能被系统忽略或拒绝。无声或启动失败先试普通麦克风，检查系统麦克风开关及其他录音程序。程序不会偷偷切换输入源。
4. First2sDbFS 是前两秒的均方根电平，安静时可估计背景声。Last8sDbFS 是后八秒，PeakDbFS 为全段峰值。FullScaleSamples 统计达到数字极值的样本，频繁出现应降低声压或拉远距离。IdenticalChannels 为 true 表示两路逐样本相同。数字静音用 -120 表示。

## 游戏虚拟麦克风

默认 auto 在启动及重连时优先 Steam，备选 VB-CABLE。steam 和 cable 分别锁定一种驱动。点击刷新设备可重新检查。录音端分别为 Steam Streaming Microphone 和 CABLE Output。详情见根目录 START-HERE.md。命令行可先执行 `.\Dependencies\LinkHost.exe backends`，再执行 `.\Dependencies\LinkHost.exe mic mic-unprocessed 33 auto`。

## 可选的监听模式

选择「输出到 Windows」，默认 33 ms 缓冲，另请求 5 ms 输出周期。请佩戴耳机，避免麦克风拾取自身播放。程序不会自动创建系统录音端点，不会更改默认设备。

- 开始采集后，在 MIXLINE 中尝试添加正在播放音频的 scrcpy-mf.exe，把它单独送到可供录音使用的虚拟输出。不要混入桌面、游戏或队友的声音，关闭不需要的监听。若应用截取不可用，可将播放路径指定到已有虚拟音频线的播放端，再选其录音端。MIXLINE 不随包提供，兼容性待验证。
- 先在 Windows 录音应用中选择对应录音端点，确认只有人声，再到语音程序或游戏中选择同一端点。听到本地回放只证明播放链路可用。
- 观察 silence、skip 和 gaps 的增量。持续增加或有爆音，先试 36，再试 60 ms。24 ms 为实验档。所有毫秒设置都是请求值。output 是 WASAPI 客户端采样率、通道数和协商周期帧数。drift 是最近一次微调的方向。配对虚拟录音自检见 Tools/05-AudioCheck.cmd。
- 测试说话、静音、连续 10 分钟、短时拔插、恢复期停止、关闭界面后重开。记录输入、缓冲、实际路由、异常时间和计数，反馈时不要附录音和设备序列号。完整退出请点击「退出后台」。关闭设置窗口会保留采集。

## 命令行

在便携包根目录打开 PowerShell，以下命令逐条运行。启动后等几秒再查询。多设备时在 mic 命令最后追加 devices 显示的临时别名。

```powershell
.\Dependencies\LinkHost.exe devices
.\Dependencies\LinkHost.exe mic mic-unprocessed 33 meter
.\Dependencies\LinkHost.exe status
.\Dependencies\LinkHost.exe stop mic
.\Dependencies\LinkHost.exe mic mic-unprocessed 33 listen
.\Dependencies\LinkHost.exe status
.\Dependencies\LinkHost.exe quit
```

第二个参数可用 mic-unprocessed、mic、mic-voice-recognition、mic-voice-communication。最后一项可用 auto、steam、cable、meter、listen、sample。虚拟麦克风及 listen 使用缓冲。分析单个样本可运行 .\Dependencies\LinkHost.exe analyze "完整文件路径"。

## 退出与回退

本版与 P02 分开控制后台，两版不要同时操作相机。结束本版后台后即可回到 P02。单独用麦克风无需运行 01、02 或 99 脚本。相机另见 CAMERA.md。通过麦克风验收不代表音视频并发已通过。
