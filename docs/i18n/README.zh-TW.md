<div align="center">

![HoshiLink · 用一根 USB 線連線 Android 與 Windows](../../assets/hoshilink.svg)

[简体中文](../../README.md) · **繁體中文** · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

[使用指南](../../packaging/START-HERE.md) · [版本記錄](https://github.com/HoshiriAki/HoshiLink/releases) · [反饋問題](https://github.com/HoshiriAki/HoshiLink/issues)

把 Android 手機或平板接到電腦，開麥打遊戲、用前攝做面捕，或讓平板播放電腦聲音。

**[↓ 下載 Windows 11 x64 便攜版 · A04.4 預覽](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)**　·　[SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt)

</div>

> [!TIP]
> 日常使用只下載上面的主包。無需在 Android 上安裝 APK。Windows 虛擬麥克風需要已有的音訊端點，首次使用虛擬攝像頭需要單獨註冊。介面為簡體中文。

## 三步開麥

1. **連線**　退出舊版托盤後臺，完整解壓到新目錄。用 USB 資料線接入平板，開啟開發者選項中的 USB 除錯，只在自己的電腦上允許授權。
2. **選聲音**　開啟根目錄的 `HoshiLink.exe`，選擇裝置。推薦普通麥克風、系統方向、33 ms 和「遊戲語音」。戴耳機選「監聽」可先試聽，無需虛擬驅動。
3. **送入遊戲**　停麥後把「輸出到」切至自動或指定後端，重新開麥，在遊戲或語音軟體中選擇下表對應的錄音裝置。關閉視窗會保留後臺採集，結束使用請停麥或從托盤退出。

| HoshiLink 輸出 | 遊戲或通話軟體的麥克風 | 適用情況 |
|---|---|---|
| 僅 Steam | Steam Streaming Microphone | 已安裝並可用，自動模式優先 |
| 僅 VB-CABLE | CABLE Output | 已安裝 [VB-CABLE](https://vb-audio.com/Cable/) 時的備選 |
| 監聽 | 耳機或自行配置的混音軟體 | 對比音色，避免外放回授 |

## 選一個適合房間的聲音

| 人聲預設 | 降噪 | 自動音量 | 手動增益 |
|---|---|---|---:|
| 原聲 | 關 | 關 | 0 dB |
| 遊戲語音 | 固定 RNNoise | 開 | 0 dB |
| 安靜直播 | 固定 RNNoise | 關 | +9 dB |
| 固定降噪 | 固定 RNNoise | 關 | 0 dB |

打遊戲時先試「遊戲語音」。想聽自動音量的區別，切到「固定降噪」對比同一句話。近講或限幅計數持續增加時，降低手動增益。想多保留一點原聲，可在降噪開啟時勾選「動態強度」。這些設定可在開麥時調整，不改變採集裝置和輸出路由。

## 再接上攝像頭或揚聲器

- **VTube Studio / OBS**　首次按[註冊說明](../../packaging/CAMERA.md)操作，已註冊 0.3.5 的使用者無需重灌。掃描鏡頭，選尺寸和幀率，開「自動協商」，再在客戶端選擇 `scrcpy MF 5.2`。只用麥克風可跳過註冊。
- **平板揚聲器**　先降低平板音量，再選電腦上的播放裝置。「僅平板輸出」會影響該裝置的全部本地聲音。[回傳指南](../../docs/P04.md)

<details>
<summary><strong>沒有聲音、熄屏卡頓或相機無法啟動？</strong></summary>

- 查不到麥克風時，先用耳機監聽，再檢查虛擬播放和錄音端是否齊全、均為 48 kHz 雙聲道。Steam 的正增益由程式嘗試補償，避免疊加多個自動增益。
- 熄屏出現週期性卡頓時，可停麥後嘗試實驗性 AAudio（Android 12+ ARM64，普通麥克風、系統方向）。不同裝置底噪會有差異。33 ms 是目標緩衝值。
- 本版沿用既有音訊傳輸和相機實現。歷史測試仍有執行補零、Steam 返回波形錯位和部分環境的 `frame_file 80070005`。遇到後者請記錄失敗階段和版本，勿手動刪除在用幀檔案。
- [診斷指南](../../packaging/START-HERE.md) · [音訊處理說明](../../packaging/A04.md)。公開反饋請去掉裝置標識、個人路徑、錄音和人臉影片。

</details>

<details>
<summary><strong>開發、構建與其他下載</strong></summary>

[全部製品](https://github.com/HoshiriAki/HoshiLink/releases/tag/v0.4.4-a04.4)中的 MicLab 用於可選的離線對照和取樣，library-sources 提供第三方庫對應原始碼。主包也含專案原始碼和許可宣告。

[原生構建流程](../../.github/workflows/windows.yml) · [Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml) · [Mic Lab](../../lab/GUIDE.md) · [歷史路線圖](../../docs/ROADMAP.md) · [專案討論](https://github.com/HoshiriAki/HoshiLink/issues/3)

擴充套件桌面暫緩。請勿將預覽版測試結果視為所有機型的相容性承諾。

</details>

## 致謝與許可

感謝 [scrcpy](https://github.com/Genymobile/scrcpy)、[RNNoise](https://github.com/xiph/rnnoise)、[TabletMonitor](https://github.com/hpixsel/TabletMonitor) 和 [AudioShare](https://github.com/ysbing/AudioShare)。專案原創程式碼採用 [Apache 2.0](../../LICENSE)，[第三方元件](../../THIRD_PARTY.md)沿用各自許可。

## 贊助專案

贊助完全自願，不影響任何功能。點選 QR 碼可放大，也可以直接在瀏覽器中開啟 Ko-fi。

<table>
<tr><th>微信支付</th><th>支付寶</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="微信支付" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="支付寶" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · 在瀏覽器中開啟 ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
