# HoshiLink · W11

Windows 11 x64

Utilisez votre microphone, appareil photo et haut-parleur Android sur Windows via USB ou Wi-Fi.

MSI · %LOCALAPPDATA%\Programs\HoshiLink  /  ZIP · HoshiLink.exe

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

### Méthode de connexion

- Android 11+ · Dans Débogage sans fil, choisissez l’association par QR code. Scannez le code uniquement avec votre appareil.
- Saisissez l'adresse et le code affichés dans la boîte de dialogue de jumelage.
- Utilisez l’IP et le port de l’écran principal du débogage sans fil. Le port d’association sert uniquement à associer les appareils.
- Vérifiez que le réseau prend en charge mDNS ou utilisez le code à six chiffres.

### Microphone

| Microphone | Windows |
| --- | --- |
| Steam | Steam Streaming Microphone |
| VB-CABLE | CABLE Output |

48 kHz · PCM16 · 33 ms · AAudio (Android 12+ ARM64)

### Paramètres avancés

Des intervalles courts sollicitent le processeur et la batterie. Des intervalles longs retardent l’affichage et le volume. L’activation reprend les valeurs enregistrées. Désactivez ou redémarrez pour revenir aux valeurs par défaut.

Éteignez l'affichage / Restaurer l'affichage · Éteindre l’écran ne le verrouille pas. Le tactile reste actif. Restez près de l’appareil.

### À propos → Soutenir le projet

WeChat Pay · Alipay · Ko-fi → Ouvrir dans le navigateur ↗
