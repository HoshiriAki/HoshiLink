# HoshiLink

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · **Français** · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Utilisez votre téléphone ou tablette Android comme microphone, caméra ou haut-parleur sous Windows avec un câble USB.

**[↓ Télécharger · Windows 11 x64 · A04.4](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)** · [SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues)

> Cette préversion est en chinois simplifié. Aucune installation d’APK sur Android.

## Premiers pas

1. Quittez la version précédente depuis la zone de notification. Décompressez le ZIP dans un nouveau dossier. Activez le débogage USB sur Android et branchez un câble de données. Autorisez uniquement un PC de confiance.
2. `HoshiLink.exe` → Sélectionnez l’appareil, le micro standard et un tampon de 33 ms. Écoutez au casque, arrêtez le micro, choisissez la sortie et relancez le micro.
3. Choisissez le même appareil d'enregistrement dans votre application de jeu ou de chat vocal.

| HoshiLink · Sortie | Entrée dans le jeu |
| --- | --- |
| Steam | Steam Streaming Microphone |
| [VB-CABLE](https://vb-audio.com/Cable/) | CABLE Output |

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
