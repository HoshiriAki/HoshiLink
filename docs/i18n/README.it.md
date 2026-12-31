# HoshiLink · W11

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · **Italiano** · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Utilizzare il microfono, la fotocamera e l'altoparlante Android su Windows tramite USB o Wi-Fi.

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [Guida rapida](../../docs/guides/it.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

Chiudi la versione precedente dall’area di notifica. Installa il pacchetto MSI per il tuo account o estrai l’intero ZIP e avvia HoshiLink.exe. I driver sono separati.

## Dispositivi e riepilogo · USB / Wi-Fi

Sblocca Android e verifica l’impronta del PC per il debug USB. Se necessario ripeti la richiesta. Da Android 11, scansiona il QR sulla stessa rete locale fidata. Riattivando il debug wireless, mDNS può trovare il nuovo IP e la porta.

**Aggiungi dispositivo wireless → Associa con QR → Mostra codice QR** · Riprova autorizzazione USB

La ricerca si interrompe alla selezione di un dispositivo. Alla riconnessione ha priorità l’ultimo dispositivo.

## Microfono + Fotocamera + Altoparlante

1. **Microfono** · Verifica il livello, ferma la registrazione e scegli Steam o VB-CABLE. Seleziona l’ingresso corrispondente nel gioco.
2. **Fotocamera** · Cerca gli obiettivi e prova 1280 × 720 a 30 fps. Esegui una volta Drivers/01-Register.cmd come amministratore e seleziona scrcpy MF 5.2 in OBS.
3. **Altoparlante** · Abbassa il volume. La sola uscita remota silenzia temporaneamente il PC. Per i tre flussi simultanei, disattiva l’ascolto locale e usa un microfono virtuale.

## Cancellazione eco · WebRTC AEC3

Per la musica del PC usa la stessa connessione in entrambe le direzioni. Prova la priorità alla voce con audio originale e controlla la sincronizzazione AEC3. La musica riprodotta su Android non offre un segnale di riferimento.

- **AAudio / AudioRecord** → Automatico / PC · WebRTC AEC3 / PC · ♫ Priorità alla voce (AEC3) + Audio originale
- **AudioRecord** → Android
- **WAV** · La registrazione cruda bypassa la cancellazione eco.

## Impostazioni · WinUI 3

- Aspetto → Lingua dell’interfaccia · Esci completamente e riapri l’app per cambiare lingua.
- Tema · Sfondo della finestra · Icona di notifica · SVG / DPI · Transizioni di pagina
- Avvio e chiusura → Quando si chiude la finestra → Chiedi sempre / Riduci a icona / Esci
- Impostazioni avanzate → Mostra le guide di layout · Nuova durata del codice QR
- Dispositivi e monitoraggio → Intervallo di aggiornamento

Ripristina la finestra dall’area di notifica. Dopo una disconnessione ha priorità l’ultimo dispositivo. Riavvia le sessioni interrotte.

## Diagnostica e strumenti

Monitoraggio in tempo reale → Mic.Aec / Clock / Power · Diagnostica Android → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](../../packaging/W09.md) · [W10](../../packaging/W10.md) · [W11](../../packaging/W11.md) · [MicLab](../../lab/GUIDE.md) · [CI](../../.github/workflows/windows.yml)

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
