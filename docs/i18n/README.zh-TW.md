# HoshiLink · W12

[简体中文](../../README.md) · **繁體中文** · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

透過 USB 或 Wi-Fi，在 Windows 上使用 Android 裝置的麥克風、相機和揚聲器。

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [使用嚮導](../../docs/guides/zh-TW.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

結束舊版，解除安裝舊的個人版。使用 MSI 安裝至系統，或完整解壓縮 ZIP 後執行 HoshiLink.exe。虛擬音訊驅動程式另裝。

**MSI** · 相機 → 註冊虛擬相機 / 移除虛擬相機 · **ZIP** · `Drivers/01-Register.cmd` / `Drivers/99-Unregister.cmd`

**HoshiLink Microphone · WaveRT** — 僅供隔離測試。MSI 和 ZIP 不含未簽署的驅動程式。平時請使用 Steam 或 VB-CABLE。

## 裝置與概覽 · USB / Wi-Fi

先解鎖 Android，再核對 USB 偵錯授權指紋。若未出現提示，請重試授權。Android 11+ 可在同一可信任區域網路掃碼配對。重新開啟無線偵錯後，mDNS 可找到新的 IP 和連接埠。

**新增無線裝置 → 掃碼配對 → 顯示配對QR 碼** · 重試 USB 授權

選中裝置後暫停查詢。斷開後優先連線上次使用的裝置。

## 麥克風 + 相機 + 揚聲器

1. **麥克風** · 先確認音量表有反應，再停止擷取並選擇 Steam 或 VB-CABLE。在遊戲中選取對應的錄音裝置。
2. **相機** · 相機 → 註冊虛擬相機 (UAC) → OBS / VTube Studio → scrcpy MF 5.2 · 1280 × 720 / 30 fps
3. **揚聲器** · 先調低音量。僅遠端輸出會暫時將電腦靜音。三路並行時請使用虛擬麥克風並關閉本機監聽。

## 回聲消除 · WebRTC AEC3

播放電腦音樂時，透過同一連線開啟喇叭和麥克風。選擇人聲優先與原聲，查看 AEC3 時間戳記對齊狀態。Android 本機音樂沒有參考訊號。

- **AAudio / AudioRecord** → 自動 · 推薦 / 電腦端 · WebRTC AEC3 / 電腦端 · 音樂外放（人聲優先） + 原聲 · 關閉降噪與增益
- **AudioRecord** → Android 系統
- **WAV** · 原音取樣不啟用回聲消除。

## 設定 · WinUI 3

- 外觀 → 介面語言 · 完全退出後重新開啟即可應用語言設定。
- 應用主題 · 視窗背景 · 托盤圖示 · SVG / DPI · 頁面切換動畫
- 啟動與關閉 → 點選視窗關閉按鈕時 → 每次詢問 / 最小化到系統托盤 / 完全退出
- 高階設定 → 顯示佈局輔助線 · 新QR 碼有效期
- 裝置與監控 → 概覽更新間隔

從系統匣還原視窗。斷線後會優先尋找上次的裝置，已停止的工作階段需手動重新啟動。

## 診斷與工具

實時監控 → Mic.Aec / Clock / Power · Android 診斷 → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](../../packaging/W09.md) · [W10](../../packaging/W10.md) · [W11](../../packaging/W11.md) · [W12](../../packaging/W12.md) · [MicLab](../../lab/GUIDE.md) · [CI](../../.github/workflows/windows.yml)

## 選一個適合房間的聲音

| 人聲預設 | 降噪 | 自動音量 | 手動增益 |
|---|---|---|---:|
| 原聲 | 關 | 關 | 0 dB |
| 遊戲語音 | 固定 RNNoise | 開 | 0 dB |
| 安靜直播 | 固定 RNNoise | 關 | +9 dB |
| 固定降噪 | 固定 RNNoise | 關 | 0 dB |

打遊戲時先試「遊戲語音」。想聽自動音量的區別，切到「固定降噪」對比同一句話。近講或限幅計數持續增加時，降低手動增益。想多保留一點原聲，可在降噪開啟時勾選「動態強度」。這些設定可在開麥時調整，不改變採集裝置和輸出路由。


## 致謝與許可

感謝 [scrcpy](https://github.com/Genymobile/scrcpy)、[RNNoise](https://github.com/xiph/rnnoise)、[TabletMonitor](https://github.com/hpixsel/TabletMonitor) 和 [AudioShare](https://github.com/ysbing/AudioShare)。專案原創程式碼採用 [Apache 2.0](../../LICENSE)，[第三方元件](../../THIRD_PARTY.md)沿用各自許可。

## 贊助專案

贊助完全自願，不影響任何功能。點選 QR 碼可放大，也可以直接在瀏覽器中開啟 Ko-fi。

<table>
<tr><th>微信支付</th><th>支付寶</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="微信支付" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="支付寶" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · 在瀏覽器中開啟 ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
