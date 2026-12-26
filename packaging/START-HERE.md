# HoshiLink 0.2.3 · Windows 11 x64

先在旧版点击「退出后台」。只关闭窗口会继续采集。新版使用独立的 v4 通信协议。完整解压到可写的新目录，普通权限运行 HoshiLink.exe。默认选择自动路由，只有点击启动麦克风后才采集。

## 游戏语音

1. 打开 HoshiLink，查看两组端点的检测结果。检测不启动录音。Steam 需启用播放侧「扬声器 (Steam Streaming Microphone)」和录音侧「麦克风 (Steam Streaming Microphone)」。不要选 Steam Streaming Speakers。驱动由 Steam 提供，本包不含 Valve 文件。若没有该设备，可按下面说明使用 VB-CABLE。
2. 连接平板并授权 USB 调试。选择平板、优先原音、自动选择、33 ms，启动麦克风。观察实际路由和电平。若平板不支持原音请求，停止后改试普通麦克风。
3. 状态显示 Steam 时，在 Windows 录音机和游戏中选择 Microphone (Steam Streaming Microphone)。显示 VB-CABLE 时选择 CABLE Output。请把电脑和游戏的播放输出保留为耳机或音箱。优先将两端均设为 48 kHz。未实测前先用录音机复听，再上游戏。
4. 手动选择前先停止麦克风。自动模式在启动或重连时优先 Steam，若端点不完整、重名、打不开或无法恢复播放则尝试 VB-CABLE。两者都不可用时停止重试后报错。手动模式不会换驱动。虚拟路由不回退到扬声器。
5. 若有两个驱动，可暂时禁用当前 Steam 端点，观察切换时摄像头是否继续出帧。后端变化后需在游戏中重新选择输入。重新启用 Steam 不会打断正常的 VB-CABLE，停止再启动可重新优选。实际录音质量和延迟请以录音端复听为准。尝试 24 ms 时检查声音是否断续。
6. 试用标题栏的拖动、双击最大化、最小化、贴靠、深浅主题与跨屏缩放。关闭窗口会保留后台。

## VB-CABLE 备选

1. 若系统已有可用的 VB-CABLE，跳过安装。否则单独解压 Drivers 下的 VBCABLE_Driver_Pack46.zip，阅读原包 readme.txt，同意后右键以管理员身份运行 VBCABLE_Setup_x64.exe，按提示安装并重启。该第三方驱动会留在系统中。移除时使用原厂安装程序卸载并重启。删除便携版不会卸载驱动。
2. 在 Windows 声音设置中确认日常默认播放设备仍是耳机或音箱。保留 CABLE Input 和 CABLE Output 的默认名称并启用两者，支持时都设为双声道 48 kHz。不要将系统或游戏播放输出设为 CABLE Input，否则其他人可能听到你的电脑声音。
3. 连接平板并授权 USB 调试。选择平板、优先原音、仅 VB-CABLE、33 ms，点击启动麦克风。在 Windows 录音机里选择 CABLE Output (VB-Audio Virtual Cable) 录音复听，确认后在游戏里选择相同的输入。若只支持默认通信设备，手动在 Windows 选择该录音端点。启动前后检查游戏的播放设备。
4. 本模式直接写入 CABLE Input，排除 16 声道端点。端点缺失、重名或改名时停止，绝不改投扬声器。若电平不动，先停麦再试普通麦克风。电平来自送入驱动前的 PCM，仍须用录音机确认下游。
5. VB-CABLE 由 Vincent Burel 提供，是独立的捐赠软件，官网 www.vb-cable.com。可以不安装，继续使用电平、WAV 或 Windows 播放模式。

## 文件

- Dependencies 存放应用、命令行、ADB 与运行时，Languages 存放语言资源。Windows 需在模块旁边查找 MUI，启动时仅按需复制当前语言及英文资源到 Dependencies。
- Drivers 存放驱动原包与相机注册、移除脚本。Tools 存放测试、样本、监测脚本及校验清单。
- Docs 存放音视频说明与许可，Notices 存放第三方声明，Source 存放对应项目源码。

## 双路检查和可选的 MIXLINE 路由

1. 在平板上确认 USB 调试授权。已成功注册 RC01、RC02 或 P02 的电脑，先直接用 Tools/02-Test.cmd 验证彩条。首次使用才以管理员运行 Drivers/01-Register.cmd。详见 CAMERA.md。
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
.\Dependencies\LinkHost.exe mic mic-unprocessed 33 meter
.\Dependencies\LinkHost.exe start 3 --orientation=0
.\Dependencies\LinkHost.exe status
.\Dependencies\LinkHost.exe stop camera
.\Dependencies\LinkHost.exe status mic
.\Dependencies\LinkHost.exe stop mic
.\Dependencies\LinkHost.exe quit
```

方向参数为 0、flip0、180 或 flip180。stop 不带参数停止两路，保留后台。退出后台并关闭消费端后，可直接回到原目录运行旧版。回退无需卸载共用注册。Drivers/99-Unregister.cmd 仅用于彻底移除。
