# HoshiLink Mic Lab 0.4.0-a04.1 · A04 回放及 A01 / A02

A04 复验时无需重录。保留原 Mic Lab 和 Results，另解压此版本，运行 Start.cmd replay "原始录音.wav"。使用 12 秒标准朗读的原始文件，生成同一输入的旁路、降噪、自动增益及联合输出，包含静音、朗读和尾部窗口。其他时长请用 tune。此版本对齐原声与降噪，回放会排空最后一块。当前实时输出仍有一块前视。

这是独立的 Windows 11 x64 实验包。保留原来的 HoshiLink 0.3.5 和相机注册。无需管理员权限、额外 SDK、Python 或安装 APK。先核对外层 SHA256SUMS.txt，完整解压到可写目录。程序未签名。

## 第一轮建议

1. 退出 HoshiLink 后台、通话、直播、监听，断开蓝牙耳机和外置音频设备。连接一台已授权 USB 调试的 Android 设备，建议 Android 10 及以上。确认周围人员同意录音。操作中勿关闭命令窗。
2. 双击 Start.cmd，运行 7 离线自检。每次执行完成后重新打开菜单。运行 1 获取静态清单及 Windows 虚拟端点配对情况。获取活动映射需要后续录音。
3. 运行 2，横放平板，屏幕面向自己，嘴距约 40 cm，位置不变。每组按回车开始，前 2 秒安静，提示后以平时游戏语音的音量重复同一句话，例如「前方三百米发现目标，请检查起落架，准备返回空间站」。第 9 秒停下，安静到结束。每组 12 秒。四个系统采集源加原始源朝前、朝后共六组。厂商拒绝某组时保留错误，继续下一组。比较请听原声及三种处理版本，关注气声、齿音、尾音、呼吸、底噪和音量抽动。再在固定风扇噪声下重复。
4. 运行 5 测 Steam，安装了 VB-CABLE 才运行 6。退出使用虚拟麦克风的程序后确认。997 Hz 测试及编码标记会进入所选虚拟麦克风。读取配对录音端，不保存其声音。退出码 3 代表波形可用但有时序警告，1 代表失败。检查 return.json 的 Hz、burst_ms、residual_pct、gap_frames、jumps、clips、CLOCK、POSITION 和 VERDICT。双端目标 48 kHz 双声道。此步骤只测虚拟链路。
5. 如有可用外放再运行 4。摘掉耳机，先降低默认扬声器音量，确认无监听回授。左右依次发出短标记和 125 Hz 至 12 kHz 的八档测试音。9 秒内保持安静。不要为补偿高频或低频衰减而大幅提高音量。固定音量和距离，将平板分别以屏幕朝向、侧向、背向同一声源重复采样，每次记下角度和距离。左右独立输出才可比较左右声道。单声道或系统空间音效会影响结论。无外放可跳过。
6. Results 中每次生成单独目录。Summary.zip 包含 JSON 和时间 CSV，不含录音。原声及处理版本 WAV 仅保存在本机。如需音色判断，请听过并另行选择可以分享的片段。不要直接发整个 Results。脚本 Collect.ps1 可按开始时间合并各次报告，详见 CODEX.md。设备型号、系统版本和声学指标也属于个人环境信息，分享前请检查。

## 命令行与扩展实验

在解压根目录的 PowerShell 中操作。录音及播放命令默认需输入 YES。仅在明确授权的批次内，才在命令末尾加 --yes 跳过提示。矩阵批量模式会立即连续采样，真人说话推荐交互模式。命令不会上传结果。

~~~powershell
.\Start.cmd selftest
.\Start.cmd probe
.\Start.cmd matrix
.\Start.cmd voice mic-unprocessed front 0.65
.\Start.cmd take mic-unprocessed system 0 20
.\Start.cmd space mic-unprocessed front 0.65
.\Start.cmd return steam
.\Start.cmd return cable
.\Start.cmd analyze "D:\Audio\test.wav"
.\Start.cmd tune "D:\Audio\test.wav"
.\Start.cmd tune "D:\Audio\test.wav" 3
.\Start.cmd mix "D:\Audio\speech.wav" "D:\Audio\noise.wav"
~~~

- voice 为 12 秒脚本和同一原声的四组离线结果。take 最后一个参数可设 1 至 120 秒。输入源可选 mic-unprocessed、mic、mic-voice-recognition、mic-voice-communication，方向 system、front、back，聚焦 -1 至 1，system 忽略聚焦。空间测量必须用 space。固定角度与音量后对比 system、front 0、front 0.65、front 1 和 back 0.65，区分系统方向请求与物理转动。
- 输入 WAV 要求 48 kHz 双声道 PCM16，1 至 120 秒。tune 使用原始输入重放旁路、RNNoise、AGC 和二者联合，默认增益 0、6、12 dB，可另指定 -12 至 42 的单档。先小音量试听，优先选限幅少、噪声低且尾音完整的一档。离线处理只取完整 10 ms 块，不写回主程序。
- mix 用 take 分别录制安静房间内的语音和等长、无人说话的风扇或键盘噪声。混合目标为整段 RMS 的 0、10、20 dB，短噪声会循环，峰值过高会整体衰减。比较各自相对旁路的 siSdrDb 差值。干净样本也会带有房间和设备的影响。算法对齐在 0 至 960 样本间寻找相关峰，lag 只表示离线对齐偏移。此指标不能代替可懂度、音色判断或真实端到端延迟。
- 离线采用主程序的 voice.h 和相同 RNNoise 对象。自动增益依赖帧长，实验固定为 10 ms。采集由 scrcpy 5.2 的录音工厂完成，诊断传输使用独立 ADB exec-out。PC 到达间隔包含 ADB 缓冲，不可直接换算主程序丢包率。Android 临时 JAR 正常退出时清理。对比熄屏和亮屏时分别运行 60 秒 take 并记录切换时刻。
- 每个 12 秒采样的 windows 在 1–2 秒、3–9 秒、10–11 秒计算底噪、语音段和尾部电平。contrastDb 只是段间差值。identical 和 bestLagSamples 可识别重复双声道及近似延时，双声道也可能是厂商处理产物。channelMapping 第一列为通道号，第二列 1 为直接映射，2 为处理后映射。空映射、未知坐标或系统未提供信息不能证明缺少阵列。accepted、focus 仅表示请求被接受。
- 空间报告按输出左右与录音左右列出相关标记和各频点相对电平。valid=false 时不要引用频带结果。核对同侧两次测试是否稳定，再按相同输出通道和角度比较。markerFrame 含录音预留时间。房间、扬声器、系统音效和录音处理都会改变曲线，结果不提供绝对声压、标准混响时间、声源定位或独立麦克风消声室频响。
- 首轮建议只发 1、2、5 与有条件时的 4 的 Summary.zip，并附平板摆放、距离、噪声、是否熄屏、输出端和主观听感。离线自检目录不需要发回。
