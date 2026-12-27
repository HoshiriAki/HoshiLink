# HoshiLink 0.4.4-a04.4 · Windows 11 x64

English guide · Docs/START-HERE.en.md

先点旧版「退出后台」，关闭窗口仍会继续采集。解压至新目录。从 0.3.5 更新无需重新注册相机。日常使用不需要 Mic Lab 或运行验收脚本。

## 一分钟开麦

1. USB 数据线连接平板，打开 USB 调试并授权自己的电脑。双击 HoshiLink.exe。
2. 选普通麦克风、系统默认方向、33 ms。先戴耳机用「监听」试听「游戏语音」。可直接切换到「固定降噪」听自动音量的区别。
3. 停麦，切换输出到自动，重新开麦。游戏内选择 Steam Streaming Microphone 或 VB-CABLE 的 CABLE Output。需要已有的虚拟音频端点。只用音频可跳过相机步骤。
4. 关窗会继续采集。用完请从托盘退出。更多细节见 [人声说明](A04.md)。

## 0.4.4-a04.4 升级与验收

1. 退出所有 HoshiLink 后台、OBS、VTube Studio 和相机应用。已注册 0.3.3 或 0.3.4 的用户右键以管理员身份依次运行新版 Drivers/99-Unregister.cmd、Drivers/01-Register.cmd。首次使用只运行后者。仅用麦克风无需相机注册。若文件占用，重启后再试，不手动强删。
2. 普通权限运行 Tools/02-Test.cmd，分别对照默认、720p30 NV12、720p30 YUY2 动态彩条。开启相机后可单独运行 Tools/06-Formats.cmd 查询 DirectShow 端实际枚举和 SetFormat 结果，执行前请关闭其他消费端。
3. 扫描镜头，选择采集尺寸、帧率和输出模式，启动相机后再打开消费端。先试「自动协商」。更改模式或镜头后请重新打开客户端相机，避免旧格式缓存。详见 [相机实测指南](CAMERA.md)。
4. 麦克风按原生交付间隔启用保护，≥120 ms 时临时将预缓冲设为 240 ms。刚发生卡顿时可能已有短暂停顿。连续 3 秒恢复正常到达后先缩短静音，持续语音时缓慢回收积压。日志 mic guard=1 表示保护，2 表示恢复中，0 表示常规模式。native_gap_ms 是电脑端收到解码 PCM 的间隔。保护有延迟成本，不会修复源端缺失的数据。

## 0.4.4-a04.4 熄屏与诊断

- 面板关闭不锁屏，触摸仍可能有效。记录卡顿的本地时刻。活动会话临时请求保持 CPU 运行，不会点亮屏幕；厂商仍可能限制后台摄像头与录音。使用时可能增加耗电。
- 「诊断与工具 → 打开诊断日志」查看 session.log 和 previous.log。每份约 2 MiB，自动轮转，不上传。时间为 UTC，t 为主机单调毫秒。screen/idle/lock 三位依次表示 Android 可交互、设备空闲、已持有 CPU 锁。无状态时请检查 power unavailable 或 exit。loop_ms 为相邻处理间隔，age_ms 为最近数据或回执距今时间。区分 PTS 偏差、补零、跳帧、欠载及会话重试。分享前检查日志。
- 关闭「显示预览」仍可使用虚拟摄像头。停止扬声器后切换「仅平板输出」，将临时静音所选 Windows 设备的全部本地声音，正常停止或后台退出会释放静音，原本静音的保持静音。部分驱动可能连回环一起静音，可切回双输出。强制杀掉静音保护进程后若未恢复，请手动检查系统静音。
- 单独或联合开启自适应时，仅在语音概率和输入能量变化持续满足条件时自动向上增益，最高 +18 dB。手动增益始终生效，先从 0 dB 测试再按需上调。

## 其他实机检查

- 先用原音，正常讲话，将输出增益从 0 dB 逐步调整到峰值约 −12 至 −6 dBFS。限幅持续增加时降低增益。RNNoise 和自适应音量默认关闭，可分别对照。降噪按 10 ms 双声道独立处理，WAV 样本保留处理前数据。
- PTS 异常表示来源时间与预计位置相差超过 5 ms。结合补静音、跳帧和听感判断。实验性拾音方向在停麦后切换，显示 Android 是否接受方向和聚焦请求。活动麦数量不能证明阵列实际增益。方向模式由样本计数生成时间戳，请用系统默认模式排查源时间。
- 连接授权后自动枚举镜头，必要时点「扫描镜头」。分辨率和普通帧率由设备分别报告，部分组合可能被拒绝。优先试 1920×1080、30 fps。预览复用同一路图像，虚拟相机输出由客户端协商。
- 关闭窗口后采集仍可继续。点击托盘或再次启动恢复面板。右击托盘可停用或退出。播放失败时请记录失败阶段和错误类型，勿公开设备标识。

## 将平板用作电脑扬声器

1. 降低平板媒体音量，连接 USB 并授权调试。无需安装 APK。打开根目录 HoshiLink.exe，选择平板。
2. 在「平板扬声器」选择跟随默认输出或指定电脑正在播放的设备。先用 30 ms，点击「开启扬声器」。平板打开媒体音量，Windows 播放本地音乐或视频。软件会转发该端点全部声音，包括通知。电脑可能仍会出声，直接静音系统可能使回传也静音。
3. 滑块单独控制回传，最高 100% 为单位增益。稳定后试 20 ms，声音断续可试 50 或 80 ms。检查已提交帧数是否递增。若无声，确认播放端点、Android 媒体输出与音量、Windows 共享模式及 48 kHz 双声道。
4. 与麦克风并发时请选择 Steam 或 VB-CABLE，禁止监听回灌。避免扬声器正对麦克风。退出后台停止所有会话。详细测试见 Docs/P04.md。

## 首次检查 Steam 或 VB-CABLE

1. 暂停麦克风，离开语音房间，关闭游戏语音和直播，避免他人听到测试音。无需连接平板。运行 Tools/05-AudioCheck.cmd，输入 S 选择 Steam，V 选择 VB-CABLE，Q 退出。再按 A 对照旧读取方式 4 秒与独立事件回采 6 秒，或按 L 长测 60 秒。仅向所选虚拟线发送低电平 997 Hz 测试音，事件模式随后有轻微测试噪声，只显示指标，不保存或上传录音。
2. 查看两声道结果与最终 exit code。分别看 Baseline 和 Event。0 通过，3 波形和帧位置通过但时序需复核，1 失败。脚本退出码取 Event。HLREJECT format 表示播放或录音格式不符合要求。按 Win+R 运行 mmsys.cpl，在播放和录制两页分别找到名称中带 Steam Streaming Microphone 的设备，属性 → 高级，双方都选双声道 48000 Hz，位深保持一致，支持时优先 32 位。不要选 Steam Streaming Speakers。只调整目标虚拟线，不要把它设为电脑默认播放设备。
3. Hz 为录回音高估计，burst_ms 为脉冲时长，residual_pct 为偏离参考正弦的相对残差，包含噪声、相位漂移和失真。gap_frames 为连续近静音帧数，jumps 为突变次数，clips 为接近满幅的样本数。虚拟录音端静音、音量过低、其他程序混入声音、驱动处理与权限也会造成失败。该短测不测 USB 或声学延迟。
4. 若 Steam 未通过但 VB-CABLE 通过，请手动选「仅 VB-CABLE」。若两者都通过，接平板，优先原音、33 ms，对照游戏和 Windows 录音机。电平过小可单独试普通麦克风。先比较 33 和 60 ms，稳定后再试 24 ms。上行 WAV 是渲染前样本。silence 与 skip 分别为缓冲不足补入和过量舍弃的累计帧数，gaps 为源时间戳跳变计数。关闭采集后再重跑测试。
5. 可记录两端格式、测试结果、后端、缓冲与计数变化。无需上传人声或设备序列号。

## 控制台

窗口每 0.5 秒请求会话状态，每 4 秒刷新设备和虚拟端点。手选 USB 设备后锁定，勾选自动选择可恢复。采集中固定设备，拔线后只恢复原设备。不会自动打开麦克风或摄像头。自动输出在建立和重建时优先 Steam，VB-CABLE 正常时保留至下次启动。切换后需要在游戏中选择相应录音设备。点开音频详情查看请求值和实际输出。窄窗口改为单栏。

## 游戏语音

1. 打开 HoshiLink，查看两组端点的检测结果。检测不启动录音。Steam 需启用播放侧「扬声器 (Steam Streaming Microphone)」和录音侧「麦克风 (Steam Streaming Microphone)」。不要选 Steam Streaming Speakers。驱动由 Steam 提供，本包不含 Valve 文件。若没有该设备，可按下面说明使用 VB-CABLE。
2. 连接平板并授权 USB 调试。选择平板、优先原音、自动选择、33 ms，启动麦克风。观察实际路由和电平。若平板不支持原音请求，停止后改试普通麦克风。
3. 状态显示 Steam 时，在 Windows 录音机和游戏中选择 Microphone (Steam Streaming Microphone)。显示 VB-CABLE 时选择 CABLE Output。请把电脑和游戏的播放输出保留为耳机或音箱。优先将两端均设为 48 kHz。未实测前先用录音机复听，再上游戏。
4. 手动选择前先停止麦克风。自动模式在启动或重连时优先 Steam，若端点不完整、重名、打不开或无法恢复播放则尝试 VB-CABLE。两者都不可用时停止重试后报错。手动模式不会换驱动。虚拟路由不回退到扬声器。
5. 若有两个驱动，可暂时禁用当前 Steam 端点，观察切换时摄像头是否继续出帧。后端变化后需在游戏中重新选择输入。重新启用 Steam 不会打断正常的 VB-CABLE，停止再启动可重新优选。实际录音质量和延迟请以录音端复听为准。尝试 24 ms 时检查声音是否断续。
6. 试用标题栏的拖动、双击最大化、最小化、贴靠、深浅主题与跨屏缩放。关闭窗口会保留后台。

## VB-CABLE 备选

1. 若系统已有可用的 VB-CABLE，跳过安装。否则从 https://vb-audio.com/Cable/ 下载并解压原厂驱动，阅读原包 readme.txt，同意后右键以管理员身份运行 VBCABLE_Setup_x64.exe，按提示安装并重启。该第三方驱动会留在系统中。移除时使用原厂安装程序卸载并重启。删除便携版不会卸载驱动。
2. 在 Windows 声音设置中确认日常默认播放设备仍是耳机或音箱。保留 CABLE Input 和 CABLE Output 的默认名称并启用两者，支持时都设为双声道 48 kHz。不要将系统或游戏播放输出设为 CABLE Input，否则其他人可能听到你的电脑声音。
3. 连接平板并授权 USB 调试。选择平板、优先原音、仅 VB-CABLE、33 ms，点击启动麦克风。在 Windows 录音机里选择 CABLE Output (VB-Audio Virtual Cable) 录音复听，确认后在游戏里选择相同的输入。若只支持默认通信设备，手动在 Windows 选择该录音端点。启动前后检查游戏的播放设备。
4. 本模式直接写入 CABLE Input，排除 16 声道端点。端点缺失、重名或改名时停止，绝不改投扬声器。若电平不动，先停麦再试普通麦克风。电平来自送入驱动前的 PCM，仍须用录音机确认下游。
5. VB-CABLE 由 Vincent Burel 提供，是独立的捐赠软件，官网 www.vb-cable.com。可以不安装，继续使用电平、WAV 或 Windows 播放模式。

## 文件

- Dependencies 存放应用、命令行、ADB 与运行时，Languages 存放语言资源。Windows 需在模块旁边查找 MUI，启动时仅按需复制当前语言及英文资源到 Dependencies。
- Drivers 存放驱动原包与相机注册、移除脚本。Tools 存放测试、样本、监测脚本及校验清单。
- Docs 存放音视频说明与许可，Notices 存放第三方声明，Source 存放对应项目源码。

## 双路检查和可选的 MIXLINE 路由

1. 在平板上确认 USB 调试授权。先完成本版注册，再用 Tools/02-Test.cmd 验证彩条。详见 Docs/CAMERA.md。
2. 打开 HoshiLink.exe，选平板、优先原音、仅看电平，启动麦克风。说话时观察 peak 和 RMS。无声或启动失败可先停麦，再试普通麦克风。
3. 保持麦克风运行，选择相机 ID 3 和保持原方向，点击启动相机。画面异常时可单独停相机，改用 ID 1、镜像或 180°。用带字纸片检查方向，避免 VTube Studio 和采集端同时镜像。彩条的白、灰、黑应有层次，运动标记应持续变化。
4. VTube Studio 选择名称包含 scrcpy MF 5.2 的相机。佩戴耳机，单独停止麦克风，切换到「输出到 Windows」后重启麦克风。观察相机代次、画面和帧号是否连续。MIXLINE 可尝试添加正在播放的 scrcpy-mf.exe，只把该应用路由到虚拟录音端点。先用 Windows 录音验证，再在游戏中选同一端点。此包不安装虚拟麦克风驱动。麦克风对照与原音样本见 MIC.md。
5. 单独停止相机，确认语音和音频计时继续，再开相机。关闭界面不会结束采集。重开界面可管理两路，点「退出后台」才会同时退出。

## 连续性与恢复

- 两路出流后双击 Tools/04-Monitor.cmd。它每约 2 秒检查一次两路状态，默认 30 分钟，记录到 %LOCALAPPDATA%\HoshiLink\Checks。不会录音、录视频或上传。异常计数只反映抽样结果，请同时检查语音和面捕端。系统策略拦截脚本时可手工检查，不必修改策略。
- 长测与拔插分开进行。另开一次测试，拔线约 3 秒，接回同一台设备，观察两路各自的 Retry、代次和恢复结果。恢复过程中再单独停止一路，确认该路不会重启。一次连续故障最多重试四次，超出后需手动启动。撤销 USB 授权后需重新授权并启动。原音文件不会跨连接拼接。
- 请记录设备与系统版本、相机 ID、方向、音频输入、缓冲、路由、画面是否重选、掉音时间及错误码。反馈前请检查内容，不提交原始人脸、声音、设备序列号或完整 ADB 日志。

## PowerShell

在便携包根目录逐条执行。多设备时在 mic 命令末尾加 devices 返回的临时别名，摄像头则在 3 后面、方向参数前面加别名。

```powershell
.\Dependencies\LinkHost.exe devices
.\Dependencies\LinkHost.exe outputs
.\Dependencies\LinkHost.exe speaker default 30 60
.\Dependencies\LinkHost.exe volume 0
.\Dependencies\LinkHost.exe volume 60
.\Dependencies\LinkHost.exe status speaker
.\Dependencies\LinkHost.exe stop speaker
.\Dependencies\LinkHost.exe mic mic-unprocessed 33 meter
.\Dependencies\LinkHost.exe start 3 --orientation=0
.\Dependencies\LinkHost.exe status
.\Dependencies\LinkHost.exe stop camera
.\Dependencies\LinkHost.exe status mic
.\Dependencies\LinkHost.exe stop mic
.\Dependencies\LinkHost.exe quit
```

方向参数为 0、flip0、180 或 flip180。stop 不带参数停止两路，保留后台。退出后台并关闭消费端后，可直接回到原目录运行旧版。回退相机需先用新版 99-Unregister.cmd 卸载，再用旧版注册。
