# HoshiLink · W12

Windows 11 x64

Utilice su micrófono Android, cámara y altavoz en Windows a través de USB o Wi-Fi.

MSI · `%ProgramFiles%\HoshiLink` / ZIP · `HoshiLink.exe`

Cierra la versión anterior y desinstala el MSI por usuario. Instala el MSI para todos o extrae el ZIP completo y ejecuta HoshiLink.exe. Los controladores de audio virtual van aparte.

**MSI** · Cámara → Registrar cámara virtual / Quitar cámara virtual · **ZIP** · `Drivers/01-Register.cmd` / `Drivers/99-Unregister.cmd`

**HoshiLink Microphone · WaveRT** — Solo para pruebas en entornos aislados. El controlador sin firmar no se incluye en el MSI ni en el ZIP. Para el uso diario, elige Steam o VB-CABLE.

## Dispositivos y resumen · USB / Wi-Fi

Desbloquea Android y comprueba la huella de depuración USB. Vuelve a solicitar permiso si hace falta. En Android 11 o posterior, escanea el QR en la misma red local de confianza. Al reactivar la depuración inalámbrica, mDNS puede detectar la nueva IP y el puerto.

**Añadir dispositivo inalámbrico → Vincular por QR → Mostrar código QR** · Reintentar autorización USB

La búsqueda se pausa al elegir un dispositivo. Al reconectar se da prioridad al último dispositivo.

## Micrófono + Cámara + Altavoz

1. **Micrófono** · Comprueba el nivel, detén la captura y elige Steam o VB-CABLE. Selecciona la entrada correspondiente en el juego.
2. **Cámara** · Cámara → Registrar cámara virtual (UAC) → OBS / VTube Studio → scrcpy MF 5.2 · 1280 × 720 / 30 fps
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

### Método de conexión

- Android 11+ · En Depuración inalámbrica, elige vincular por QR. Escanea el código solo con tu propio dispositivo.
- Introduzca la dirección y el código mostrados en el diálogo de emparejamiento.
- Usa la IP y el puerto de la pantalla principal de depuración inalámbrica. El puerto de vinculación solo sirve para vincular.
- Comprueba mDNS en la red o usa el código de seis dígitos.

### Micrófono

| Micrófono | Windows |
| --- | --- |
| Steam | Steam Streaming Microphone |
| VB-CABLE | CABLE Output |

48 kHz · PCM16 · 33 ms · AAudio (Android 12+ ARM64)

### Configuración avanzada

Los intervalos cortos aumentan el consumo y el uso de CPU. Los largos retrasan la pantalla y el volumen. Al activar se recuperan los ajustes guardados. Desactiva o reinicia para volver a los valores predeterminados.

Apaga la pantalla / Restaurar la pantalla · Apagar la pantalla no la bloquea. El control táctil sigue activo. Quédate junto al dispositivo.

### Acerca de → Apoyar el proyecto

WeChat Pay · Alipay · Ko-fi → Abrir en el navegador ↗
