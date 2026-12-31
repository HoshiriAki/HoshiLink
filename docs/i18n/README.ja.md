# HoshiLink

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · **日本語** · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Android のスマートフォンやタブレットを USB で接続し、Windows のマイク、カメラ、スピーカーとして使えます。

**[↓ ダウンロード · Windows 11 x64 · A04.4](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)** · [SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues)

> プレビュー版の画面は簡体字中国語です。Android に APK をインストールする必要はありません。

## 使い始めるには

1. 以前のバージョンをタスクトレイから終了し、ZIP を新しいフォルダーに展開します。Android で USB デバッグを有効にし、データ転送対応のケーブルで接続します。信頼できる PC だけを許可してください。
2. `HoshiLink.exe` → 端末を選び、標準マイクと 33 ms を設定します。まずヘッドホンでモニターし、停止してから出力先を選んで再開します。
3. ゲームや音声チャットアプリケーションで同じ録画デバイスを選択します。

| HoshiLink · 出力先 | ゲーム側の録音デバイス |
| --- | --- |
| Steam | Steam Streaming Microphone |
| [VB-CABLE](https://vb-audio.com/Cable/) | CABLE Output |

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
