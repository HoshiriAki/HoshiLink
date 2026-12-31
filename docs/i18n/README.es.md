# HoshiLink · W11

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · **Español** · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Utilice su micrófono Android, cámara y altavoz en Windows a través de USB o Wi-Fi.

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [Guía rápida](../../docs/guides/es.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

Cierra la versión anterior desde la bandeja. Instala el MSI para tu cuenta o extrae todo el ZIP y ejecuta HoshiLink.exe. Los controladores se instalan aparte.

## Dispositivos y resumen · USB / Wi-Fi

Desbloquea Android y comprueba la huella de depuración USB. Vuelve a solicitar permiso si hace falta. En Android 11 o posterior, escanea el QR en la misma red local de confianza. Al reactivar la depuración inalámbrica, mDNS puede detectar la nueva IP y el puerto.

**Añadir dispositivo inalámbrico → Vincular por QR → Mostrar código QR** · Reintentar autorización USB

La búsqueda se pausa al elegir un dispositivo. Al reconectar se da prioridad al último dispositivo.

## Micrófono + Cámara + Altavoz

1. **Micrófono** · Comprueba el nivel, detén la captura y elige Steam o VB-CABLE. Selecciona la entrada correspondiente en el juego.
2. **Cámara** · Busca las cámaras y prueba 1280 × 720 a 30 fps. Ejecuta Drivers/01-Register.cmd una vez como administrador y selecciona scrcpy MF 5.2 en OBS.
3. **Altavoz** · Baja el volumen. La salida solo remota silencia temporalmente el PC. Para usar los tres canales a la vez, desactiva la escucha local y usa un micrófono virtual.

## Cancelación de eco · WebRTC AEC3

Para reproducir música del PC, usa la misma conexión en ambos sentidos. Prueba la prioridad de voz con sonido original y revisa la sincronización de AEC3. La música local de Android no aporta señal de referencia.

- **AAudio / AudioRecord** → Automático / PC · WebRTC AEC3 / PC · ♫ Prioridad de voz (AEC3) + Sonido original
- **AudioRecord** → Android
- **WAV** · Grabación cruda bypasses eco cancelación.

## Configuración · WinUI 3

- Apariencia → Idioma de la interfaz · Cierra la aplicación por completo y vuelve a abrirla para cambiar el idioma.
- Tema · Fondo de ventana · Icono de bandeja · SVG / DPI · Transiciones de páginas
- Inicio y cierre → Al cerrar la ventana → Preguntar siempre / Minimizar a la bandeja / Salir
- Configuración avanzada → Mostrar guías de diseño · Nueva vida útil de código QR
- Dispositivos y vigilancia → Intervalo de actualización general

Restaura la ventana desde la bandeja. Tras una desconexión se da prioridad al último dispositivo. Reinicia las sesiones detenidas.

## Diagnóstico y herramientas

Monitor en vivo → Mic.Aec / Clock / Power · Android diagnósticos → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](../../packaging/W09.md) · [W10](../../packaging/W10.md) · [W11](../../packaging/W11.md) · [MicLab](../../lab/GUIDE.md) · [CI](../../.github/workflows/windows.yml)

## Perfil de voz

| Perfil de voz | RNNoise | Volumen adaptativo | dB |
| --- | :---: | :---: | ---: |
| Sonido original | — | — | 0 |
| Chat de voz | ✓ | ✓ | 0 |
| Transmisión tranquila | ✓ | — | +9 |
| RNNoise · Reducción de ruido | ✓ | — | 0 |

Prueba diferentes presets repitiendo la misma frase. Reduzca la ganancia si el limitador se activa con frecuencia.

## Cámara

Ejecuta el script de registro una vez como administrador. Si usas 0.3.3 o 0.3.4, anula primero el registro anterior. Conserva el de 0.3.5.

- 0.3.3 / 0.3.4 → `Drivers/99-Unregister.cmd` → `Drivers/01-Register.cmd`
- Cámara → `Drivers/01-Register.cmd`

Abre la aplicación sin privilegios de administrador. Busca las cámaras, elige la resolución y la frecuencia de fotogramas y comprueba la vista previa. Selecciona la cámara indicada abajo.

**OBS / VTube Studio** → `scrcpy MF 5.2`

## Altavoz

Baja el volumen y selecciona el dispositivo de reproducción de Windows. La salida solo en Android silencia temporalmente el PC.

## Solución de problemas

- **48 kHz** · Comprueba que ambos extremos del cable de audio virtual usan sonido estéreo a la misma velocidad de muestra.
- **AAudio · Android 12+ ARM64** · Para interrupciones cuando la pantalla esté apagada, prueba el método de grabación experimental.
- **33 ms** · El objetivo de amortiguación no mide latencia total.
- Eliminar identificadores de dispositivos, caminos locales, grabaciones y vídeo antes de compartir diagnósticos.

## Herramientas opcionales y descargas

El archivo principal incluye código fuente y avisos de licencia.

[MicLab](../../lab/GUIDE.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases) · [Windows CI](../../.github/workflows/windows.yml) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues/3)

## Créditos y licencia

[scrcpy](https://github.com/Genymobile/scrcpy) · [RNNoise](https://github.com/xiph/rnnoise) · [TabletMonitor](https://github.com/hpixsel/TabletMonitor) · [AudioShare](https://github.com/ysbing/AudioShare)

[Apache 2.0](../../LICENSE) · [Third-party licenses](../../THIRD_PARTY.md)

## Apoyar el proyecto

Las donaciones son opcionales. Todas las funciones son gratuitas.

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · Abrir en el navegador ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
