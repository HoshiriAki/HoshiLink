# HoshiLink

Use an Android device as a webcam, microphone, extra display or speaker for Windows over one USB cable.

HoshiLink 是一个个人开源项目，目标是让闲置的 Android 手机和平板承担电脑外设的工作。你可以只开麦克风进行语音通话，也可以把前置摄像头交给面捕软件，或将电脑音频回传到平板扬声器。扩展桌面暂缓。

**[0.4.2-a04.2.1 · Windows 11 x64 预览下载](https://github.com/HoshiriAki/HoshiLink/releases/tag/v0.4.2-a04.2.1)**

0.4.2-a04.2.1 新增 [采集对照与连续性诊断](docs/A042.md)、可选关闭显示面板和 [Mic Lab 增量实机任务书](lab/A042.md)。A04 将麦克风处理拆分为采样分块、降噪与语音判定、增益控制及限幅。修复自适应单开抬升固定底噪和切换降噪时丢弃半块的问题。[A04 验收与回放](packaging/A04.md)。沿用 0.3.5 相机注册，按镜头生成虚拟相机格式，支持原生直通、自动协商和兼容模式，可查看实际采集尺寸和 MF 交付状态。[升级和重注册说明](packaging/START-HERE.md)。已有功能包括熄屏 CPU 唤醒请求、单设备共享监测、诊断日志、相机预览开关和仅平板输出。提供实时增益、可选 RNNoise 降噪与自适应音量、实验性拾音方向、托盘、相机扫描和预览。Android 端由程序随会话启动，无需安装 APK。

新增 [USB 平板扬声器](docs/P04.md)，可将选定电脑播放设备的全部声音回传到 Android，支持独立音量、静音、跟随默认输出和三路并发。电脑端仍可能出声。只在用户开启时传输。 现可分别启停 USB 麦克风和虚拟摄像头，或在同一台设备上同时开启。[虚拟麦克风](docs/AudioBackends.md)优先 Steam Streaming Microphone，备选 VB-CABLE，支持手动锁定。驱动按原厂许可单独安装。原生 WASAPI 事件输出和配对录音自检见 [验收指南](packaging/START-HERE.md)。

[双路验收](packaging/START-HERE.md) · [构建与测试](docs/P03b.md) · [Windows Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)

[项目跟踪 #1](https://github.com/HoshiriAki/HoshiLink/issues/1) · [P02 任务 #2](https://github.com/HoshiriAki/HoshiLink/issues/2) · [开发路线](docs/ROADMAP.md) · [源码与许可审计](docs/P01.md)

## 计划支持

| 方向 | 功能 | 首个验收目标 |
| --- | --- | --- |
| Android → Windows | 麦克风 | 仅开启音频，测量 PCM 采集质量和语音延迟 |
| Android → Windows | 摄像头 | 原生 Media Foundation 虚拟摄像头，验证面捕和断开恢复 |
| Windows → Android | 扬声器 | 转发选定播放源，避免将麦克风回送给自己 |
| Windows → Android | 扩展桌面 | Windows 识别独立显示器，支持跨屏拖动和拔线恢复 |
| Android → Windows | 触摸与手写 | 先支持触摸，另行验证压感和倾斜 |

首期面向 Windows 11 x64 和支持 USB 调试的 Android 设备。优先在本地运行，按需启用采集。WinUI 3 提供设置界面，后台进程管理设备和各路媒体。相机注册和扩展屏驱动可能需要管理员权限。

## 参与开发

从 [P02](https://github.com/HoshiriAki/HoshiLink/issues/2) 的 ADB 多会话测试开始。审计清单见 [p01.lock.json](docs/p01.lock.json)，有对应源码快照和实验包时可运行 [离线校验脚本](tools/check_p01.py)。公开反馈可附系统版本、设备型号、复现步骤和经过脱敏的错误码。请勿上传人脸视频、录音、设备序列号或完整系统日志。

## 许可与致谢

原创内容采用 [Apache License 2.0](LICENSE)。感谢 [scrcpy](https://github.com/Genymobile/scrcpy)、[TabletMonitor](https://github.com/hpixsel/TabletMonitor) 和 [AudioShare](https://github.com/ysbing/AudioShare)。第三方组件保留各自许可，详见 [第三方清单](THIRD_PARTY.md)。
