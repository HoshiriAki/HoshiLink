# HoshiLink · W11

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · **日本語** · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

USBまたはWi-Fi経由でWindowsであなたのAndroidのマイク、カメラ、スピーカーを使用します。

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [使い方](../../docs/guides/ja.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

旧版をタスクトレイから終了します。MSI で現在のユーザーにインストールするか、ZIP をすべて展開して HoshiLink.exe を実行します。ドライバーは別途必要です。

## デバイスと概要 · USB / Wi-Fi

Android のロックを解除し、USB デバッグの指紋を確認します。表示されなければ認証を再試行します。Android 11 以降では同じ信頼できる LAN で QR コードを読み取ります。ワイヤレス デバッグを再度有効にすると、mDNS で変更後の IP とポートを検出できます。

**ワイヤレスデバイスを追加 → QR コードでペアリング → ペアリング用 QR コードを表示** · USB 認証を再試行

端末を選択すると検索を一時停止します。再接続時は前回の端末を優先します。

## マイク + カメラ + スピーカー

1. **マイク** · レベルを確認して録音を停止し、Steam または VB-CABLE を選びます。ゲーム側で対応する録音デバイスを指定します。
2. **カメラ** · レンズを検索し、1280 × 720、30 fps で試します。初回は Drivers/01-Register.cmd を管理者として実行し、OBS で scrcpy MF 5.2 を選択します。
3. **スピーカー** · 先に音量を下げます。リモート出力のみの場合、PC は一時的にミュートされます。3 系統の同時利用時はモニターを切り、仮想マイクを使います。

## エコー除去 · WebRTC AEC3

PC の音楽を流すときは同じ接続で再生と録音を行い、音声優先と原音を選択します。AEC3 の時刻同期を確認します。Android 内で再生した音楽には参照信号がありません。

- **AAudio / AudioRecord** → 自動 / PC · WebRTC AEC3 / PC · ♫ 音声優先 (AEC3) + 原音
- **AudioRecord** → Android
- **WAV** · 未加工録音はエコーキャンセルをバイパスします。

## 設定 · WinUI 3

- 外観 → 表示言語 · 完全に終了してから再度開くと、言語が変わります。
- テーマ · ウィンドウの背景 · トレイアイコン · SVG / DPI · ページの遷移
- スタートアップとクローズ → ウィンドウを閉じるとき → 毎回確認 / トレイに最小化 / 終了
- 詳細設定 → レイアウトガイドを表示 · 新しいQRコードの寿命
- デバイスと監視 → 概要 リフレッシュ間隔

トレイからウィンドウを復元します。切断後は前回の端末が優先されます。停止したセッションは手動で再開します。

## 診断とツール

リアルタイム監視 → Mic.Aec / Clock / Power · Android 診断 → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](../../packaging/W09.md) · [W10](../../packaging/W10.md) · [W11](../../packaging/W11.md) · [MicLab](../../lab/GUIDE.md) · [CI](../../.github/workflows/windows.yml)

## 音声プリセット

| 音声プリセット | RNNoise | 自動音量調整 | dB |
| --- | :---: | :---: | ---: |
| 原音 | — | — | 0 |
| ゲーム通話 | ✓ | ✓ | 0 |
| 静かな配信 | ✓ | — | +9 |
| RNNoise · ノイズ抑制 | ✓ | — | 0 |

同じ文を繰り返すことで異なるプリセットをテストします。 リミッターが頻繁に作動する場合のゲインを減らして下さい。

## カメラ

初回のみ管理者として登録スクリプトを実行します。0.3.3 と 0.3.4 の場合は先に旧版の登録を解除してください。0.3.5 からの再登録は不要です。

- 0.3.3 / 0.3.4 → `Drivers/99-Unregister.cmd` → `Drivers/01-Register.cmd`
- カメラ → `Drivers/01-Register.cmd`

アプリは通常権限で起動し、カメラを検索して解像度とフレームレートを選びます。プレビューを確認してから、受信側で下記のカメラを選んでください。

**OBS / VTube Studio** → `scrcpy MF 5.2`

## スピーカー

音量を下げてから Windows の再生デバイスを選びます。端末だけに出力すると PC の音が一時的にミュートされます。

## トラブルシューティング

- **48 kHz** · 仮想オーディオケーブルの両端が同じサンプルレートでステレオサウンドを使用することを確認してください。
- **AAudio · Android 12+ ARM64** · 画面が消えた場合は、実験的な録画方法を試してください。
- **33 ms** · バッファターゲットはトータルレイテンシを測定しません。
- デバイス識別子、ローカルパス、録画、ビデオを削除し、診断を共有します。

## オプションのツールとダウンロード

メインアーカイブにはソースコードとライセンス通知が含まれます。

[MicLab](../../lab/GUIDE.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases) · [Windows CI](../../.github/workflows/windows.yml) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues/3)

## クレジット・ライセンス

[scrcpy](https://github.com/Genymobile/scrcpy) · [RNNoise](https://github.com/xiph/rnnoise) · [TabletMonitor](https://github.com/hpixsel/TabletMonitor) · [AudioShare](https://github.com/ysbing/AudioShare)

[Apache 2.0](../../LICENSE) · [Third-party licenses](../../THIRD_PARTY.md)

## 開発を支援する

支援は任意です。すべての機能を無料で利用できます。

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · ブラウザーで開く ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
