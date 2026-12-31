# HoshiLink · W11

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · **Français** · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Utilisez votre microphone, appareil photo et haut-parleur Android sur Windows via USB ou Wi-Fi.

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [Guide rapide](../../docs/guides/fr.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

Quittez l’ancienne version depuis la zone de notification. Installez le MSI pour votre compte ou extrayez tout le ZIP et lancez HoshiLink.exe. Les pilotes sont séparés.

## Appareils et aperçu · USB / Wi-Fi

Déverrouillez Android et vérifiez l’empreinte du PC pour le débogage USB. Relancez la demande si nécessaire. Sous Android 11 ou plus, scannez le QR sur le même réseau local de confiance. À la réactivation du débogage sans fil, mDNS peut retrouver la nouvelle IP et le nouveau port.

**Ajouter un appareil sans fil → Associer par QR code → Afficher le QR code** · Réessayer l’autorisation USB

La recherche s’arrête à la sélection d’un appareil. Le dernier appareil est prioritaire à la reconnexion.

## Microphone + Caméra + Haut-parleur

1. **Microphone** · Vérifiez le niveau, arrêtez la capture et sélectionnez Steam ou VB-CABLE. Choisissez l’entrée correspondante dans le jeu.
2. **Caméra** · Recherchez les objectifs et essayez 1280 × 720 à 30 fps. Exécutez une fois Drivers/01-Register.cmd en tant qu’administrateur, puis sélectionnez scrcpy MF 5.2 dans OBS.
3. **Haut-parleur** · Baissez le volume. La sortie distante seule coupe temporairement le son du PC. Pour les trois flux simultanés, désactivez l’écoute locale et utilisez un micro virtuel.

## Annulation d’écho · WebRTC AEC3

Pour écouter de la musique du PC, utilisez la même connexion pour les deux sens. Essayez la priorité à la voix et le son original. Vérifiez la synchronisation AEC3. La musique lue directement sur Android ne fournit aucun signal de référence.

- **AAudio / AudioRecord** → Automatique / PC · WebRTC AEC3 / PC · ♫ Priorité à la voix (AEC3) + Son original
- **AudioRecord** → Android
- **WAV** · L'enregistrement brut contourne l'annulation de l'écho.

## Paramètres · WinUI 3

- Apparence → Langue d’affichage · Quittez complètement l’application, puis relancez-la pour changer la langue.
- Thème · Fond de la fenêtre · Icône de notification · SVG / DPI · Transitions des pages
- Démarrage et fermeture → Lorsque vous fermez la fenêtre → Toujours demander / Réduire dans la barre / Quitter
- Paramètres avancés → Afficher les guides de mise en page · Nouvelle durée de vie du code QR
- Dispositifs et surveillance → Aperçu de l'intervalle de rafraichissement

Restaurez la fenêtre depuis la zone de notification. Après une coupure, le dernier appareil est prioritaire. Relancez les sessions arrêtées.

## Diagnostic et outils

Suivi en direct → Mic.Aec / Clock / Power · Diagnostics Android → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](../../packaging/W09.md) · [W10](../../packaging/W10.md) · [W11](../../packaging/W11.md) · [MicLab](../../lab/GUIDE.md) · [CI](../../.github/workflows/windows.yml)

## Préréglage vocal

| Préréglage vocal | RNNoise | Volume adaptatif | dB |
| --- | :---: | :---: | ---: |
| Son original | — | — | 0 |
| Chat vocal | ✓ | ✓ | 0 |
| Diffusion calme | ✓ | — | +9 |
| RNNoise · Réduction du bruit | ✓ | — | 0 |

Testez différents préréglages en répétant la même phrase. Réduire le gain si le limiteur s'active fréquemment.

## Caméra

Exécutez le script d’enregistrement une fois en tant qu’administrateur. Pour les versions 0.3.3 et 0.3.4, désinscrivez d’abord l’ancienne caméra. Gardez l’enregistrement de la version 0.3.5.

- 0.3.3 / 0.3.4 → `Drivers/99-Unregister.cmd` → `Drivers/01-Register.cmd`
- Caméra → `Drivers/01-Register.cmd`

Lancez l’application sans droits administrateur, détectez les caméras, choisissez la résolution et la cadence, puis vérifiez l’aperçu. Sélectionnez ensuite la caméra ci-dessous.

**OBS / VTube Studio** → `scrcpy MF 5.2`

## Haut-parleur

Baissez le volume avant de choisir le périphérique de lecture Windows. La sortie distante seule coupe temporairement le son du PC.

## Dépannage

- **48 kHz** · Vérifiez que les deux extrémités du câble audio virtuel utilisent le son stéréo au même taux d'échantillonnage.
- **AAudio · Android 12+ ARM64** · Pour les interruptions lorsque l'écran est éteint, essayez la méthode d'enregistrement expérimentale.
- **33 ms** · La cible tampon ne mesure pas la latence totale.
- Supprimer les identificateurs d'appareil, les chemins locaux, les enregistrements et la vidéo avant de partager des diagnostics.

## Outils et téléchargements optionnels

L'archive principale comprend le code source et les avis de licence.

[MicLab](../../lab/GUIDE.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases) · [Windows CI](../../.github/workflows/windows.yml) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues/3)

## Crédits et licence

[scrcpy](https://github.com/Genymobile/scrcpy) · [RNNoise](https://github.com/xiph/rnnoise) · [TabletMonitor](https://github.com/hpixsel/TabletMonitor) · [AudioShare](https://github.com/ysbing/AudioShare)

[Apache 2.0](../../LICENSE) · [Third-party licenses](../../THIRD_PARTY.md)

## Soutenir le projet

Les dons sont facultatifs. Toutes les fonctions restent gratuites.

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · Ouvrir dans le navigateur ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
