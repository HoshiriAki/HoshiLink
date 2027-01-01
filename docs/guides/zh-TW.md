# HoshiLink · W12

Windows 11 x64

透過 USB 或 Wi-Fi，在 Windows 上使用 Android 裝置的麥克風、相機和揚聲器。

MSI · `%ProgramFiles%\HoshiLink` / ZIP · `HoshiLink.exe`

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

### 連線方式

- Android 11+ · 在平板的「無線偵錯」裡選擇「使用QR 碼配對裝置」。只讓自己的裝置掃描。
- 輸入「使用配對碼配對裝置」彈窗裡的地址與配對碼。
- 使用無線偵錯主頁面的 IP 和埠。配對彈窗裡的埠僅用於配對。
- 未能完成掃碼，請檢查區域網的 mDNS 功能，或改用六位配對碼。

### 麥克風

| 麥克風 | Windows |
| --- | --- |
| Steam | Steam Streaming Microphone |
| VB-CABLE | CABLE Output |

48 kHz · PCM16 · 33 ms · AAudio (Android 12+ ARM64)

### 高階設定

過短的間隔可能增加 CPU 佔用和耗電，過長會讓狀態顯示和音量調整變慢。啟用後將使用上次儲存的偵錯引數。關閉此開關或重新啟動應用即可恢復預設執行引數。

僅關閉顯示 / 恢復顯示 · 黑屏不鎖屏，觸控仍有效。請留在裝置旁。

### 關於 → 贊助專案

WeChat Pay · Alipay · Ko-fi → 在瀏覽器中開啟 ↗
