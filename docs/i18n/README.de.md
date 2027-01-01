# HoshiLink · W12

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · **Deutsch** · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Verwenden Sie Ihr Android-Mikrofon, Ihre Kamera und Ihren Lautsprecher unter Windows über USB oder Wi-Fi.

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [Kurzanleitung](../../docs/guides/de.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

Beenden Sie die alte Version und entfernen Sie die benutzerbezogene MSI. Installieren Sie die MSI systemweit oder entpacken Sie die ZIP vollständig und starten Sie HoshiLink.exe. Virtuelle Audiotreiber sind separat.

**MSI** · Kamera → Virtuelle Kamera registrieren / Virtuelle Kamera entfernen · **ZIP** · `Drivers/01-Register.cmd` / `Drivers/99-Unregister.cmd`

**HoshiLink Microphone · WaveRT** — Nur für isolierte Tests. MSI und ZIP enthalten den unsignierten Treiber nicht. Im Alltag bitte Steam oder VB-CABLE verwenden.

## Geräte und Übersicht · USB / Wi-Fi

Entsperren Sie Android und prüfen Sie den USB-Debugging-Fingerabdruck. Fordern Sie bei Bedarf die Freigabe erneut an. Scannen Sie ab Android 11 den QR-Code im selben vertrauenswürdigen LAN. Nach erneutem Einschalten des WLAN-Debuggings kann mDNS die neue IP und den Port ermitteln.

**WLAN-Gerät hinzufügen → Per QR-Code koppeln → QR-Code anzeigen** · USB-Freigabe erneut anfragen

Die Suche pausiert nach der Gerätewahl. Bei erneuter Verbindung hat das letzte Gerät Vorrang.

## Mikrofon + Kamera + Lautsprecher

1. **Mikrofon** · Prüfen Sie den Pegel, stoppen Sie die Aufnahme und wählen Sie Steam oder VB-CABLE. Stellen Sie im Spiel den passenden Eingang ein.
2. **Kamera** · Kamera → Virtuelle Kamera registrieren (UAC) → OBS / VTube Studio → scrcpy MF 5.2 · 1280 × 720 / 30 fps
3. **Lautsprecher** · Senken Sie die Lautstärke. Reine Fernausgabe schaltet den PC vorübergehend stumm. Für drei parallele Streams deaktivieren Sie das Mithören und nutzen ein virtuelles Mikrofon.

## Echounterdrückung · WebRTC AEC3

Nutzen Sie für PC-Musik dieselbe Verbindung für Aufnahme und Wiedergabe. Testen Sie Sprachpriorität mit Originalton und prüfen Sie die AEC3-Zeitsynchronisierung. Für Musik direkt von Android fehlt das Referenzsignal.

- **AAudio / AudioRecord** → Automatisch / PC · WebRTC AEC3 / PC · ♫ Stimme bevorzugen (AEC3) + Originalton
- **AudioRecord** → Android
- **WAV** · Raw-Aufzeichnung umgeht Echo-Kündung.

## Einstellungen · WinUI 3

- Darstellung → Anzeigesprache · Beenden Sie die App vollständig und öffnen Sie sie erneut, um die Sprache zu ändern.
- Design · Fensterhintergrund · Infobereichssymbol · SVG / DPI · Seitenübergänge
- Start und Schließung → Beim Schließen des Fensters → Immer fragen / In den Infobereich / Beenden
- Erweiterte Einstellungen → Layout Guides anzeigen · Neue QR-Code Lebensdauer
- Geräte und Überwachung → Übersichts-Aktualisierungsintervall

Öffnen Sie das Fenster im Infobereich. Nach einem Abbruch hat das letzte Gerät Vorrang. Starten Sie gestoppte Sitzungen manuell.

## Diagnose und Tools

Echtzeitmonitor → Mic.Aec / Clock / Power · Android Diagnostik → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](../../packaging/W09.md) · [W10](../../packaging/W10.md) · [W11](../../packaging/W11.md) · [W12](../../packaging/W12.md) · [MicLab](../../lab/GUIDE.md) · [CI](../../.github/workflows/windows.yml)

## Sprachprofil

| Sprachprofil | RNNoise | Automatische Lautstärke | dB |
| --- | :---: | :---: | ---: |
| Originalton | — | — | 0 |
| Spielchat | ✓ | ✓ | 0 |
| Leiser Stream | ✓ | — | +9 |
| RNNoise · Rauschunterdrückung | ✓ | — | 0 |

Testen Sie verschiedene Presets, indem Sie denselben Satz wiederholen. Reduzieren Sie den Gewinn, wenn der Begrenzer häufig aktiviert wird.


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
