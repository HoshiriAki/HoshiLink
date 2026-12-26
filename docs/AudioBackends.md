# 0.2.5 · 原生 WASAPI 与音频质量验证

## 当前实现

HoshiLink 音频模式直接消费已解码的双声道 S16LE RAW，绕过 SDL 播放流和原 scrcpy 音频调节器。普通 scrcpy 播放路径保留。会话协议 v5。原始 WAV 在进入队列前获取，未增加自动增益、降噪、声道混合或压缩。收到的每个 16 位幅度在无补偿区间按 1/32768 转换为 float32。

- 原生线程独占 COM、IMMDevice 与 IAudioClient。只匹配唯一的播放和录音设备对。检查两端的设备属性及共享混音格式。混音需 48 kHz 双声道浮点，已知的设备格式需双声道 48 kHz 且已知位深一致。属性未知时按混音检查，可用 backends 查看 0 值。不会写入默认端点或设备格式。只有显式 listen 才能打开系统默认输出并允许 Windows 转换。
- 优先请求 IAudioClient3 支持的接近 5 ms 的共享周期，失败后按同一流格式重开事件模式默认周期。按缓冲余量填充，设备失效、事件超时或流调用失败交回 Host 重建。设备 ID 由本次打开所持有的 COM 对象固定。保持自动顺序和手动锁定。可打开但音质异常时需要人工选择。
- 固定 160 ms 上限，正常只预缓冲选定目标。过量时舍弃过旧帧，欠载时短渐出、补零、重新预缓冲并渐入。只对持续偏移每 100 ms 最多修正一个采样帧，约 208 ppm。异常恢复会改变样本，不承诺全过程逐位一致。事件周期和目标缓冲均不代表实际延迟。配置生成见 contracts/session.json 和 native/clock.inc。
- tests/cable.c 检查端点组合、队列、渐变和合成音故障。tests/loopback.py 经本地 socket 把合成 RAW 送入正式解码对象，tests/wire.c 替代硬件时钟与设备端测试队列，测试二进制不随包提供。WAV 另行逐字节校验。
- 真机命令见 START-HERE.md。05-AudioCheck 运行正式渲染线程和真实 IAudioCaptureClient，基线以四秒窗口收取两秒 997 Hz 脉冲，两声道分别检查。短测要求音高偏差小于 2 Hz、时长误差小于 25 ms、连续近静音小于 2 ms、相对拟合残差小于 5%，无满幅与异常突变。指标为诊断门限，并非标准 THD+N 或硬件延迟测量。测试从 Windows 队列到配对录音端，平板需单独进行 USB 与语音长测。

以下为 0.2.3 的历史设计对照，SDL 播放与 v4 部分已由本节取代。

# 0.2.3 · 虚拟麦克风后端审计与复验

## 上游对照

本次核对 [logabell/apollo-microphone](https://github.com/logabell/apollo-microphone/tree/997940627f8942f8091610280ceffead55bbf0ce) 的固定快照 997940627f8942f8091610280ceffead55bbf0ce。

| 文件 | 核对结果 | HoshiLink 的选择 |
|---|---|---|
| [LICENSE](https://github.com/logabell/apollo-microphone/blob/997940627f8942f8091610280ceffead55bbf0ce/LICENSE) | GPL v3 正文 | 只研究行为，独立实现，未复制、编译、链接或分发该分支代码 |
| docs/remote_microphone.md、src/platform/windows/apollo_vmic.cpp | 解码后送到 Steam 麦克风的播放侧，游戏读取同一驱动的录音侧 | 只使用用户已有的 Windows 端点。未取得 Valve 驱动再分发授权，不打包驱动，不接入 Steam 账号或串流协议 |
| src/platform/windows/mic_write.cpp 第 163–223、305–325、350–480 行 | 枚举两侧、区分共享浮点混音格式与设备格式。可调用 SetDeviceFormat，目标为双声道 48 kHz、32 位。共享模式请求缓冲时长 100 ms | 不写系统配置。复用 SDL3 WASAPI 和 scrcpy 音频调节器，按实际设备周期运行。当前识别依据为 SDL 端点显示名称和方向，不核验厂商身份，手工改名可能影响匹配 |
| 同文件第 780–920 行 | 渲染线程按可写空间填充，部分设备失效路径终止循环，不能仅凭辅助重建函数断言所有故障都能恢复 | 复用 Host 的麦克风会话重试，重建工作进程和 SDL 环境，USB 采集也会短暂中断。摄像头独立运行 |

## 设计边界

- contracts/backends.json 按顺序定义候选，tools/generate.py 同步 C 与 C#，契约版本 4。auto 优先尝试 Steam，其次 VB-CABLE。手动只尝试指定项。播放和录音设备必须各自唯一。Steam Streaming Speakers 不参与，允许 Steam 麦克风设备名带本地化角色前缀。VB-CABLE 仅匹配标准端点。无虚拟设备时不会打开默认播放设备。
- 端点探测仅枚举。启动时重新检查，只有打开并恢复输出才报告 HLBOUND。每 500 ms 复查两个 ID，渲染回调停滞约 2 秒或写入失败触发恢复。Host 按 2、3、5、8 秒重试。保持当前可用链路直到下一次重建，避免中途抢回。若 Steam 仍能打开却持续无声，无法由上游电平判断，手动选 VB-CABLE。切换后需要消费端另选输入。
- USB 用 48 kHz 双声道 S16LE RAW，无新增 Opus、声道折叠或增强。WAV 在调节前取得。输出经过浮点转换、缓冲和必要的时钟补偿，Windows 还可能重采样。33 ms 目标与 5 ms 请求不等于实测延迟。24 ms 用于低延迟试验。建议设备两端都使用 48 kHz。
- 只读探测命令为 Dependencies/LinkHost.exe backends。无须连接平板。输出分别列出两端是否唯一、采样率和声道。0 表示未取得。可以在启动前、禁用端点后与恢复后分别比较。程序不会调整录音权限、默认设备或格式。
- WinUI 3 TitleBar 独占顶部一行，系统负责拖动与窗口控制，内容独立滚动。Windows 冒烟测试检查控件 Loaded、扩展标题栏、DPI、窗口关闭和后台留存。实际主题切换、拖动、贴靠与多显示器仍需桌面验证。

## 自动化与硬件

tests/cable.c 使用模拟 SDL 表和渲染回调计数运行原生选择及健康检查。tests/loopback.py 使用正式客户端与本地协议对端验证 WAV 和缺失设备的拒绝路径。tests/dual.py 用正式 Host 与替代进程注入故障。它们不证明真实端点可收音。按 packaging/START-HERE.md 验证 Steam 单独、VB-CABLE 单独、并存和两个都不可用四种情况，另记录持续时间、设备格式、断音、恢复后游戏输入，以及缩放和标题栏交互。

## 0.2.5 · 时序对照

0.2.4 的 109 是标志包数。旧版 GetBuffer 未取得位置或时间戳，无法追溯这些包。现在 A 由播放线程排空回采，B 使用独立的 WASAPI 事件与 MMCSS 线程。二者均检查 GetBuffer 的帧位置、100 ns 单位 QPC 时间戳与本机读取时刻。首包标志单列。测试只读指定虚拟端点，正常 USB 会话不启动回采。两个窗口时长不同，比较 tone 内的标志，避免直接比较总数。可交替重复，另用 L 长测。

- CLOCK 的 before / tone / after / code 按回采中左声道脉冲起点近似分段，silent 是有 SILENT 标志的异常包子集。aligned 是标志包中帧位置仍连续的数量。
- POSITION 逐包比较前包起点加帧数。missing 和 overlap 是设备报告的正负位置差累计，重置也可造成大值，不能单独证明可闻丢帧。invalid_ts 包不计 QPC 抖动。jitter 为包时间间隔偏离前包标称时长超过 2 ms 的次数。late_reads 是读取间隔超过标称值 2 ms 的次数，线程调度和分批到达均可影响它。
- CODE 自第 3 秒生成确定性非周期序列，按增益归一化匹配，起始 ±64 帧对齐，每完整 20 ms 相关性低于 0.985 计 weak。声效、滤波、时钟漂移与插删样本均可影响匹配。长测 60 秒。测试音之后请勿调高音量。
- 若 A 异常且多轮 B 消失，优先调查读取节奏。若两者均有标志但位置连续、波形正常，优先调查位置标记和时间戳。若位置跳变伴随波形异常，再查丢帧和重采样。任何位置差或波形失败均 FAIL，只有时序告警则 WARN。两次运行独立，无法从相关性单独认定驱动责任。
