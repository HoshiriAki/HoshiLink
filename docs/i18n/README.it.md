# HoshiLink

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · **Italiano** · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Usa il telefono o tablet Android come microfono, fotocamera o altoparlante per Windows tramite USB.

**[↓ Scarica · Windows 11 x64 · A04.4](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)** · [SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues)

> L’interfaccia di questa anteprima è in cinese semplificato. Non serve installare un APK su Android.

## Primi passi

1. Chiudi la versione precedente dall’area di notifica ed estrai lo ZIP in una cartella nuova. Attiva il debug USB su Android e collega un cavo dati. Autorizza solo PC fidati.
2. `HoshiLink.exe` → Seleziona il dispositivo, il microfono standard e un buffer di 33 ms. Prova con le cuffie, ferma il microfono, scegli l’uscita e riattivalo.
3. Scegli lo stesso dispositivo di registrazione nel tuo gioco o applicazione chat vocale.

| HoshiLink · Uscita | Ingresso nel gioco |
| --- | --- |
| Steam | Steam Streaming Microphone |
| [VB-CABLE](https://vb-audio.com/Cable/) | CABLE Output |

## Profilo vocale

| Profilo vocale | RNNoise | Volume adattivo | dB |
| --- | :---: | :---: | ---: |
| Audio originale | — | — | 0 |
| Chat vocale | ✓ | ✓ | 0 |
| Streaming tranquillo | ✓ | — | +9 |
| RNNoise · Riduzione del rumore | ✓ | — | 0 |

Prova diverse preset ripetendo la stessa frase. Ridurre il guadagno se il limitatore si attiva frequentemente.

## Fotocamera

Esegui lo script di registrazione una sola volta come amministratore. Per le versioni 0.3.3 e 0.3.4 annulla prima la vecchia registrazione. Mantieni quella della 0.3.5.

- 0.3.3 / 0.3.4 → `Drivers/99-Unregister.cmd` → `Drivers/01-Register.cmd`
- Fotocamera → `Drivers/01-Register.cmd`

Apri l’app senza privilegi amministrativi, cerca le fotocamere, scegli risoluzione e frequenza dei fotogrammi e controlla l’anteprima. Seleziona la fotocamera indicata sotto.

**OBS / VTube Studio** → `scrcpy MF 5.2`

## Altoparlante

Abbassa il volume prima di scegliere il dispositivo di riproduzione di Windows. La sola uscita remota disattiva temporaneamente l’audio del PC.

## Risoluzione dei problemi

- **48 kHz** · Controllare che entrambe le estremità del cavo audio virtuale utilizzare il suono stereo con la stessa frequenza di campionamento.
- **AAudio · Android 12+ ARM64** · Per interruzioni quando lo schermo è spento, prova il metodo di registrazione sperimentale.
- **33 ms** · L'obiettivo del buffer non misura la latenza totale.
- Rimuovere gli identificatori del dispositivo, i percorsi locali, le registrazioni e il video prima di condividere la diagnostica.

## Strumenti e download opzionali

L'archivio principale comprende il codice sorgente e le note di licenza.

[MicLab](../../lab/GUIDE.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases) · [Windows CI](../../.github/workflows/windows.yml) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues/3)

## Crediti e licenze

[scrcpy](https://github.com/Genymobile/scrcpy) · [RNNoise](https://github.com/xiph/rnnoise) · [TabletMonitor](https://github.com/hpixsel/TabletMonitor) · [AudioShare](https://github.com/ysbing/AudioShare)

[Apache 2.0](../../LICENSE) · [Third-party licenses](../../THIRD_PARTY.md)

## Sostieni il progetto

Le donazioni sono facoltative. Tutte le funzioni sono gratuite.

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · Apri nel browser ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
