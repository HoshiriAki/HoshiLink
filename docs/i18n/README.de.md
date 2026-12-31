# HoshiLink

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · **Deutsch** · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Verwende dein Android-Smartphone oder Tablet über USB als Mikrofon, Kamera oder Lautsprecher unter Windows.

**[↓ Herunterladen · Windows 11 x64 · A04.4](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)** · [SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues)

> Diese Vorschau hat eine Oberfläche in vereinfachtem Chinesisch. Auf Android ist keine APK nötig.

## Erste Schritte

1. Beende die alte Version im Infobereich und entpacke das ZIP in einen neuen Ordner. Aktiviere USB-Debugging auf Android und schließe ein Datenkabel an. Erlaube den Zugriff nur auf vertrauenswürdigen PCs.
2. `HoshiLink.exe` → Wähle das Gerät, das Standardmikrofon und 33 ms Puffer. Höre zunächst über Kopfhörer mit. Stoppe das Mikrofon, wähle die Ausgabe und starte es erneut.
3. Wählen sie das gleiche aufnahmegerät in ihrer spiel- oder voice-chat-anwendung.

| HoshiLink · Ausgabe | Eingabe im Spiel |
| --- | --- |
| Steam | Steam Streaming Microphone |
| [VB-CABLE](https://vb-audio.com/Cable/) | CABLE Output |

## Sprachprofil

| Sprachprofil | RNNoise | Automatische Lautstärke | dB |
| --- | :---: | :---: | ---: |
| Originalton | — | — | 0 |
| Spielchat | ✓ | ✓ | 0 |
| Leiser Stream | ✓ | — | +9 |
| RNNoise · Rauschunterdrückung | ✓ | — | 0 |

Testen Sie verschiedene Presets, indem Sie denselben Satz wiederholen. Reduzieren Sie den Gewinn, wenn der Begrenzer häufig aktiviert wird.

## Kamera

Führe das Registrierungsskript einmal als Administrator aus. Entferne bei 0.3.3 oder 0.3.4 zuerst die alte Registrierung. Die Registrierung von 0.3.5 bleibt gültig.

- 0.3.3 / 0.3.4 → `Drivers/99-Unregister.cmd` → `Drivers/01-Register.cmd`
- Kamera → `Drivers/01-Register.cmd`

Starte die App ohne Administratorrechte, suche die Kameras und wähle Auflösung und Bildrate. Prüfe die Vorschau und wähle anschließend die unten genannte Kamera.

**OBS / VTube Studio** → `scrcpy MF 5.2`

## Lautsprecher

Senke die Lautstärke und wähle das Windows-Wiedergabegerät. Bei ausschließlicher Ausgabe auf Android wird der PC vorübergehend stummgeschaltet.

## Fehlerbehebung

- **48 kHz** · Stellen Sie sicher, dass beide Enden des virtuellen Audiokabels Stereo-Sound mit der gleichen Abtastrate verwenden.
- **AAudio · Android 12+ ARM64** · Für Unterbrechungen, wenn der Bildschirm ausgeschaltet ist, versuchen Sie die experimentelle Aufzeichnungsmethode.
- **33 ms** · Das Pufferziel misst nicht die Gesamtlatenz.
- Entfernen Sie Gerätekennungen, lokale Pfade, Aufnahmen und Videos, bevor Sie Diagnosen teilen.

## Optionale Tools und Downloads

Das Hauptarchiv enthält Quellcode- und Lizenzhinweise.

[MicLab](../../lab/GUIDE.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases) · [Windows CI](../../.github/workflows/windows.yml) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues/3)

## Credits und Lizenzen

[scrcpy](https://github.com/Genymobile/scrcpy) · [RNNoise](https://github.com/xiph/rnnoise) · [TabletMonitor](https://github.com/hpixsel/TabletMonitor) · [AudioShare](https://github.com/ysbing/AudioShare)

[Apache 2.0](../../LICENSE) · [Third-party licenses](../../THIRD_PARTY.md)

## Projekt unterstützen

Spenden sind freiwillig. Alle Funktionen bleiben kostenlos.

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · Im Browser öffnen ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
