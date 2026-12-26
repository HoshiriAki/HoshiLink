# HoshiLink v0.1 · P02 Windows 11 x64 实机验收

相机模式默认 1920×1080、30 fps、H.264 24 Mbps、软件解码、NV12 输出。相机模式不采音。使用 USB 调试，先在平板上确认信任这台电脑。程序未签名，请先核对 ZIP 的 SHA-256。完整解压到独立短路径，勿覆盖旧版。

1. 退出旧版 Host 和其他相机采集程序。已安装 0.3.3 的电脑先以管理员运行新版 Drivers/99-Unregister.cmd。随后或首次安装时用同一账户右键以管理员身份运行 Drivers/01-Register.cmd。它复制 DLL 到 Program Files、创建 ProgramData 帧目录并注册系统 COM 类。遇到已有注册不会覆盖。其余步骤均用普通权限。
2. 双击 Tools/02-Test.cmd，等到 PASS CLI, host, moving MF frames。脚本先校验文件，再启动动态彩条，用独立 MF 探针检查 60 帧和运动并停止。若系统策略禁止运行 ps1，保留策略，按下方手动验证。失败请记下阶段和错误码。
3. 双击 HoshiLink.exe。选择已授权的平板、摄像头 ID 3，启动后等状态变为采集中。画面异常可先停止再选 1。VTube Studio 选择名称含 scrcpy MF 5.2 的设备。关闭设置页后采集继续，重开检查会话号。结束采集请点停止相机，或点退出后台。
4. 连续运行至少 10 分钟，尤其记录前 90 秒。观察面捕和帧号。在一次独立测试中短暂拔线约 3 秒再接回同一设备。检查画面自动恢复、VTube Studio 是否需要重选相机，再测试恢复期间点击停止，确认不会自行重开。失败后如要重试需重新启动采集。
5. 退出后台并关闭消费端后，检查 %ProgramData%\ScrcpyMF52-Frames\live.nv12 已消失，确认其他 ADB 连接仍可用。公开反馈只提供系统版本、设备型号、模式、时间、状态与错误码。勿提交序列号、完整 adb 输出和人脸画面。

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

关闭面捕软件，执行 .\Dependencies\LinkHost.exe quit，退出界面。要切回原型请保留共用注册，直接启动旧版。彻底移除时，确认原型也不再使用该注册，再以管理员运行 Drivers/99-Unregister.cmd，最后删除解压目录。若文件占用先重启再试。不要全局清理 ADB 映射。
