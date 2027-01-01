# HoshiLink · W12

Windows 11 x64

Verwenden Sie Ihr Android-Mikrofon, Ihre Kamera und Ihren Lautsprecher unter Windows über USB oder Wi-Fi.

MSI · `%ProgramFiles%\HoshiLink` / ZIP · `HoshiLink.exe`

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

### Verbindungsmethode

- Android 11+ · Wählen Sie beim WLAN-Debugging die Kopplung per QR-Code. Scannen Sie den Code nur mit Ihrem eigenen Gerät.
- Geben Sie die Adresse und den Code ein, die im Pairing-Dialog angezeigt werden.
- Verwenden Sie IP und Port der Hauptseite für WLAN-Debugging. Der Kopplungsport dient nur zum Koppeln.
- Prüfen Sie mDNS im LAN oder verwenden Sie den sechsstelligen Code.

### Mikrofon

| Mikrofon | Windows |
| --- | --- |
| Steam | Steam Streaming Microphone |
| VB-CABLE | CABLE Output |

48 kHz · PCM16 · 33 ms · AAudio (Android 12+ ARM64)

### Erweiterte Einstellungen

Kurze Intervalle erhöhen CPU-Last und Stromverbrauch. Lange verzögern Anzeige und Lautstärkeregelung. Beim Einschalten gelten die gespeicherten Werte, nach Ausschalten oder Neustart die Standardwerte.

Display ausschalten / Anzeige wiederherstellen · Das Display bleibt entsperrt und reagiert auf Berührungen. Bleiben Sie beim Gerät.

### Über HoshiLink → Projekt unterstützen

WeChat Pay · Alipay · Ko-fi → Im Browser öffnen ↗
