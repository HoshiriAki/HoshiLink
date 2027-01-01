# HoshiLink · W12

Windows 11 x64

Utilizzare il microfono, la fotocamera e l'altoparlante Android su Windows tramite USB o Wi-Fi.

MSI · `%ProgramFiles%\HoshiLink` / ZIP · `HoshiLink.exe`

Chiudi la versione precedente e disinstalla il vecchio MSI per utente. Installa il nuovo MSI per tutti o estrai tutto lo ZIP e avvia HoshiLink.exe. I driver audio virtuali sono separati.

**MSI** · Fotocamera → Registra videocamera virtuale / Rimuovi videocamera virtuale · **ZIP** · `Drivers/01-Register.cmd` / `Drivers/99-Unregister.cmd`

**HoshiLink Microphone · WaveRT** — Solo per test in ambienti isolati. MSI e ZIP non includono il driver non firmato. Per l’uso quotidiano scegli Steam o VB-CABLE.

## Dispositivi e riepilogo · USB / Wi-Fi

Sblocca Android e verifica l’impronta del PC per il debug USB. Se necessario ripeti la richiesta. Da Android 11, scansiona il QR sulla stessa rete locale fidata. Riattivando il debug wireless, mDNS può trovare il nuovo IP e la porta.

**Aggiungi dispositivo wireless → Associa con QR → Mostra codice QR** · Riprova autorizzazione USB

La ricerca si interrompe alla selezione di un dispositivo. Alla riconnessione ha priorità l’ultimo dispositivo.

## Microfono + Fotocamera + Altoparlante

1. **Microfono** · Verifica il livello, ferma la registrazione e scegli Steam o VB-CABLE. Seleziona l’ingresso corrispondente nel gioco.
2. **Fotocamera** · Fotocamera → Registra videocamera virtuale (UAC) → OBS / VTube Studio → scrcpy MF 5.2 · 1280 × 720 / 30 fps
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

### Metodo di connessione

- Android 11+ · Nel debug wireless scegli l’associazione tramite QR. Scansiona il codice solo con il tuo dispositivo.
- Inserisci l'indirizzo e il codice mostrato nella finestra di dialogo di accoppiamento.
- Usa IP e porta della schermata principale del debug wireless. La porta di associazione serve solo per associare i dispositivi.
- Verifica il supporto mDNS della rete o usa il codice a sei cifre.

### Microfono

| Microfono | Windows |
| --- | --- |
| Steam | Steam Streaming Microphone |
| VB-CABLE | CABLE Output |

48 kHz · PCM16 · 33 ms · AAudio (Android 12+ ARM64)

### Impostazioni avanzate

Intervalli brevi aumentano il carico della CPU e i consumi. Intervalli lunghi rallentano la visualizzazione e il volume. Attivando si usano i valori salvati. Disattiva o riavvia per ripristinare i valori predefiniti.

Spegnere il display / Ripristino del display · Spegnere lo schermo non lo blocca. Il tocco resta attivo. Rimani vicino al dispositivo.

### Informazioni → Sostieni il progetto

WeChat Pay · Alipay · Ko-fi → Apri nel browser ↗
