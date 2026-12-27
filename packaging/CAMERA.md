# HoshiLink 0.4.2-a04.2.1 · 虚拟相机 Windows 11 x64 实机验收

相机模式默认 1920×1080、30 fps、H.264 目标码率按像素和帧率计算，限制在 24 至 100 Mbps、软件解码、NV12 输出。相机模式不采音。使用 USB 调试，先在平板上确认信任这台电脑。程序未签名，请先核对 ZIP 的 SHA-256。完整解压到独立短路径，勿覆盖旧版。

1. 退出旧版 Host 和其他相机采集程序。已安装 0.3.3 或 0.3.4 的电脑先以管理员运行新版 Drivers/99-Unregister.cmd。已从 0.3.5 更新的用户无需操作。注销旧 DLL 后或首次安装时用同一账户右键以管理员身份运行 Drivers/01-Register.cmd。它复制 DLL 到 Program Files、创建 ProgramData 帧目录并注册系统 COM 类。遇到已有注册不会覆盖。其余步骤均用普通权限。
2. 双击 Tools/02-Test.cmd，等到 PASS CLI, host, moving MF frames。脚本先校验文件，再启动动态彩条，用独立 MF 探针检查 60 帧和运动并停止。若系统策略禁止运行 ps1，保留策略，按下方手动验证。失败请记下阶段和错误码。
3. 双击 HoshiLink.exe。选择已授权的平板、摄像头 ID 3，启动后等状态变为采集中。画面异常可先停止再选 1。VTube Studio 选择名称含 scrcpy MF 5.2 的设备。关闭设置页后采集继续，重开检查会话号。结束采集请点停止相机，或点退出后台。
4. 连续运行至少 10 分钟，尤其记录前 90 秒。观察面捕和帧号。在一次独立测试中短暂拔线约 3 秒再接回同一设备。检查画面自动恢复、VTube Studio 是否需要重选相机，再测试恢复期间点击停止，确认不会自行重开。失败后如要重试需重新启动采集。
5. 退出后台并关闭消费端后，检查 %ProgramData%\ScrcpyMF52-Frames\live35.nv12 和同目录的 live35.stats 已消失，确认其他 ADB 连接仍可用。公开反馈只提供系统版本、设备型号、模式、时间、状态与错误码。勿提交序列号、完整 adb 输出和人脸画面。

## 选哪一种输出

- 自动协商为扫描成功后的界面默认值。按当前镜头生成 NV12、YUY2、RGB32，起始采集规格的 NV12 排在首位。若 MF 连续选择另一尺寸或帧率约 750 ms，仅重启相机采集进程，切换时可能短暂黑屏。新规格启动失败会尝试恢复原规格并转换，麦克风和扬声器保持独立。
- 原生直通仅提供所选尺寸和帧率的 NV12。解码后的同尺寸 NV12 直接复制，I420 只重排色度。USB 上仍然传输 H.264。先试前置 ID 3 的 1440×1440 或 1728×1080，以当前扫描为准。
- 兼容模式保留 7 种尺寸、4 种帧率、3 种像素格式。用 OBS 自定义或 VTube Studio 试 1280×720、30 fps、YUY2。转换时保持比例并留边，交付比采集快会重复帧。客户端可以覆盖首选项。

界面显示解码尺寸和估算输入帧率，MF 行显示最近的源端取帧格式、交付速率、累计样本和占位黑帧数。停止取帧约 1.5 秒后反馈过期。多客户端可能共享 Windows 帧服务器，读数无法区分应用或反映应用内部二次转换。若等不到反馈，请检查重注册、相机权限并用 Tools/06-Formats.cmd 复核。

候选来自 scrcpy 普通模式列表，尽可能结合 Camera2 各尺寸最低帧时长、固定帧率及 AVC 编码能力筛选。补充信息缺失时使用原始候选。仅支持偶数宽高，单边至 8192，最多 16,777,216 像素、120 fps、768 项格式，优先保留所选尺寸。硬件资源、温度和 Windows 客户端都可能限制实际结果。请分别记录所选镜头、采集与 MF 读数、应用可选格式和是否出图。

## PowerShell 手动路径

逐条执行，彩条启动后等两秒。此路径不执行包内哈希校验。Probe 在彩条模式下应报告 PASS moving video through Windows MF。

```powershell
.\Dependencies\LinkHost.exe start pattern
Start-Sleep 2
.\Dependencies\Probe.exe
.\Dependencies\LinkHost.exe stop camera
.\Dependencies\LinkHost.exe devices
.\Dependencies\LinkHost.exe start 3
.\Dependencies\LinkHost.exe status
.\Dependencies\LinkHost.exe quit
```

多设备需在 start 3 后加 devices 返回的 USB- 别名。status 会在后台不存在时启动空闲 Host。WinUI 无法打开时也可以按上述命令操作。采集期间相机访问权限需保持开启。

## 回退

关闭面捕软件，执行 .\Dependencies\LinkHost.exe quit，退出界面。要切回旧版，先用新版注销，再用旧包注册。两个版本的共享帧协议不同。彻底移除时，确认原型也不再使用该注册，再以管理员运行 Drivers/99-Unregister.cmd，最后删除解压目录。若文件占用先重启再试。不要全局清理 ADB 映射。

## A04.2 启动失败

请先记录 Broker HLMF 后面的阶段和 HRESULT。frame_file 表示共享文件创建失败，可关闭占用的客户端并等候旧会话退出，不要手动删除正在使用的文件。create 和 start 分别指虚拟相机创建与启动。80070005 表示拒绝访问，检查相机隐私、桌面应用访问权限和当前账号对注册目录的访问。仅凭错误码无法确定具体策略。请在正常用户会话测试。
