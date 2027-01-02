# HoshiLink W13 U10 · Windows 11 x64 实机验收

基线为 [Windows #46](https://github.com/HoshiriAki/HoshiLink/actions/runs/53162300695)，提交 e98be27cf4b00077a7e266c4be0d013686cf0911。工具与 W13 分开，主程序无需重新构建。CI 仅检查工具，实机结果来自本地 ZIP。

1. 使用普通桌面账号。先在安装包目录对照 SHA256SUMS.txt 检查 MSI。已有更新版本、共享驱动或其他会话时先核对，不自动降级、移除或覆盖。先在主程序配置虚拟摄像头。按 Docs/W13.md 检查共享控制器和恢复条件。安装 usbip-win2 会重启 USB 集线器，请先停止传输、保存工作、创建还原点，准备好重新启动 Windows。不要在仅依赖 USB 输入的远程会话中安装。保持系统签名策略不变。
2. 解锁并授权 SM-X820。核对平板摄像头与麦克风权限。关闭敏感播放内容和通话，电脑用耳机，平板选外放并调低音量。保持环境有光和运动。开始测试前完全退出 HoshiLink 托盘和后台。脚本拒绝复用运行中的 Host。首次用 USB，第二次拔掉 USB 并先确认 Wi-Fi ADB 可用。使用 Python 3.12 x64，在工具目录打开普通 PowerShell。

```powershell
py -3.12 -m venv .venv
.\.venv\Scripts\python.exe -m pip install --only-binary=:all: -r requirements.txt
.\.venv\Scripts\python.exe test_accept.py
.\.venv\Scripts\python.exe accept.py --run --transport USB --chirp --seconds 90
.\.venv\Scripts\python.exe accept.py --run --transport WiFi --reader record --aec auto --seconds 90 --reconnect
```

3. 仅在 WiFi 脚本提示时关闭无线调试约 5 秒再打开。脚本观察原会话是否自行恢复，不执行网络重置或强制重连。此处测量 Host 重试窗口，未覆盖 WinUI 在 IP 改变后的重新发现。摄像头可指定 --camera 1。--root 指向含 Dependencies 的安装根目录。完整补测可交叉组合两种传输、两种 reader、AEC 开关，长测 --seconds 1800。--allow-version-only 仅用于已独立校验但缺少提交号的 0.5.0-w13，结果会标为 REVIEW。
4. 按提示说话。--chirp 使用三次短扫频信号，AEC 必须关闭，避免电脑扬声器直达平板。时间为输出回调到录音回调的声学往返估计，既包括两方向传输也包含设备缓冲。无可信峰值、串音、耳机漏音等需人工复查。没有测量单向延迟或主观音质。CPU 以进程树消耗的逻辑核数估算，RSS 为进程工作集合计。Probe.exe 实际读取 60 帧 MF 视频。录音只选择和指定 USB 设备处于同一容器、名称唯一的 WASAPI 输入。遇到歧义直接退出，不用默认录音设备兜底。
5. 每次在当前目录生成 U10-*.zip。只上传这些 ZIP 供复核，里面只有数值和状态，不含音视频、用户名、平板序列号、IP、原始 CLI 输出。错误详情仅在本机终端显示。检查 cleanup，异常退出时确认会话已停止。设备消失不代表共享驱动已卸载。工具不安装或卸载驱动，不切换系统默认设备，不改防护策略，不发布或上传。实机还需人工核对默认端点、托盘恢复、主观听感和其他 USB 设备。仅在专门隔离环境中核对独立安装、卸载和重启。
