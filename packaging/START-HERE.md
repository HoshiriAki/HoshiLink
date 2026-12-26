# HoshiLink 0.2.1 · P03b 双路验收

Windows 11 x64 · Android 12+ 摄像头 · USB 调试。完整解压到一个新目录。先退出旧版的后台，不要覆盖旧版。包未签名，请先核对 ZIP 摘要。除首次注册相机外，均使用普通账户。

## 最短路径

1. 在平板上确认 USB 调试授权。已成功注册 RC01、RC02 或 P02 的电脑，先直接用 02-Test.cmd 验证彩条。首次使用才以管理员运行 01-Register.cmd。详见 CAMERA.md。
2. 打开 HoshiLink.exe，选平板、优先原音、仅看电平，启动麦克风。说话时观察 peak 和 RMS。无声或启动失败可先停麦，再试普通麦克风。
3. 保持麦克风运行，选择相机 ID 3 和保持原方向，点击启动相机。画面异常时可单独停相机，改用 ID 1、镜像或 180°。用带字纸片检查方向，避免 VTube Studio 和采集端同时镜像。彩条的白、灰、黑应有层次，运动标记应持续变化。
4. VTube Studio 选择名称包含 scrcpy MF 5.2 的相机。佩戴耳机，单独停止麦克风，切换到「输出到 Windows」后重启麦克风。观察相机代次、画面和帧号是否连续。MIXLINE 可尝试添加正在播放的 scrcpy-mf.exe，只把该应用路由到虚拟录音端点。先用 Windows 录音验证，再在游戏中选同一端点。此包不安装虚拟麦克风驱动。麦克风对照与原音样本见 MIC.md。
5. 单独停止相机，确认语音和音频计时继续，再开相机。关闭界面不会结束采集。重开界面可管理两路，点「退出后台」才会同时退出。

## 连续性与恢复

- 两路出流后双击 04-Monitor.cmd。它每约 2 秒检查一次两路状态，默认 30 分钟，记录到 %LOCALAPPDATA%\HoshiLink\Checks。不会录音、录视频或上传。异常计数只反映抽样结果，请同时检查语音和面捕端。系统策略拦截脚本时可手工检查，不必修改策略。
- 长测与拔插分开进行。另开一次测试，拔线约 3 秒，接回同一台设备，观察两路各自的 Retry、代次和恢复结果。恢复过程中再单独停止一路，确认该路不会重启。一次连续故障最多重试四次，超出后需手动启动。撤销 USB 授权后需重新授权并启动。原音文件不会跨连接拼接。
- 请记录设备与系统版本、相机 ID、方向、音频输入、缓冲、路由、画面是否重选、掉音时间及错误码。反馈前请检查内容，不提交原始人脸、声音、设备序列号或完整 ADB 日志。

## PowerShell

在解压目录逐条执行。多设备时在 mic 命令末尾加 devices 返回的临时别名，摄像头则在 3 后面、方向参数前面加别名。

```powershell
.\LinkHost.exe devices
.\LinkHost.exe mic mic-unprocessed 33 meter
.\LinkHost.exe start 3 --orientation=0
.\LinkHost.exe status
.\LinkHost.exe stop camera
.\LinkHost.exe status mic
.\LinkHost.exe stop mic
.\LinkHost.exe quit
```

方向参数为 0、flip0、180 或 flip180。stop 不带参数停止两路，保留后台。退出后台并关闭消费端后，可直接回到原目录运行旧版。回退无需卸载共用注册。99-Unregister.cmd 仅用于彻底移除。
