# HoshiLink

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · **Español** · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Usa tu teléfono o tableta Android como micrófono, cámara o altavoz en Windows con un cable USB.

**[↓ Descargar · Windows 11 x64 · A04.4](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)** · [SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues)

> La interfaz de esta versión preliminar está en chino simplificado. No hace falta instalar un APK en Android.

## Primeros pasos

1. Cierra la versión anterior desde la bandeja del sistema y extrae el ZIP en una carpeta nueva. Activa la depuración USB en Android y conecta un cable de datos. Autoriza solo equipos de confianza.
2. `HoshiLink.exe` → Elige el dispositivo, el micrófono estándar y un búfer de 33 ms. Prueba con auriculares, detén el micrófono, elige la salida y vuelve a iniciarlo.
3. Elija el mismo dispositivo de grabación en su juego o aplicación de chat de voz.

| HoshiLink · Salida | Entrada en el juego |
| --- | --- |
| Steam | Steam Streaming Microphone |
| [VB-CABLE](https://vb-audio.com/Cable/) | CABLE Output |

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
