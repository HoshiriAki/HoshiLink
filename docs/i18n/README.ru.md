# HoshiLink

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · **Русский** · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Подключите телефон или планшет Android по USB и используйте его как микрофон, камеру или динамик в Windows.

**[↓ Скачать · Windows 11 x64 · A04.4](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)** · [SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues)

> Интерфейс этой предварительной версии на упрощённом китайском языке. Установка APK на Android не требуется.

## Начало работы

1. Закройте предыдущую версию через системный трей и распакуйте ZIP в новую папку. Включите отладку по USB на Android и подключите кабель передачи данных. Разрешайте доступ только доверенным компьютерам.
2. `HoshiLink.exe` → Выберите устройство, обычный микрофон и буфер 33 мс. Проверьте звук в наушниках, остановите микрофон, выберите выход и снова включите микрофон.
3. Выберите одно и то же записывающее устройство в вашей игре или голосовом чате.

| HoshiLink · Выход | Вход в игре |
| --- | --- |
| Steam | Steam Streaming Microphone |
| [VB-CABLE](https://vb-audio.com/Cable/) | CABLE Output |

## Профиль голоса

| Профиль голоса | RNNoise | Автогромкость | dB |
| --- | :---: | :---: | ---: |
| Исходный звук | — | — | 0 |
| Голосовой чат | ✓ | ✓ | 0 |
| Тихий стрим | ✓ | — | +9 |
| RNNoise · Шумоподавление | ✓ | — | 0 |

Проверяйте различные предустановки, повторяя одно и то же предложение. Уменьшите коэффициент усиления, если ограничитель активируется часто.

## Камера

Один раз запустите скрипт регистрации от имени администратора. Для 0.3.3 и 0.3.4 сначала отмените старую регистрацию. Регистрацию 0.3.5 можно сохранить.

- 0.3.3 / 0.3.4 → `Drivers/99-Unregister.cmd` → `Drivers/01-Register.cmd`
- Камера → `Drivers/01-Register.cmd`

Запустите приложение с обычными правами, найдите камеры, выберите разрешение и частоту кадров. Проверьте предпросмотр и выберите указанную ниже камеру.

**OBS / VTube Studio** → `scrcpy MF 5.2`

## Динамик

Убавьте громкость и выберите устройство воспроизведения Windows. При выводе только на Android звук на ПК временно отключается.

## Устранение неполадок

- **48 kHz** · Убедитесь, что оба конца виртуального аудиокабеля используют стереозвук с одинаковой частотой выборки.
- **AAudio · Android 12+ ARM64** · Для перерывов, когда экран выключен, попробуйте экспериментальный метод записи.
- **33 ms** · Буферная цель не измеряет общую задержку.
- Удалите идентификаторы устройств, локальные пути, записи и видео, прежде чем делиться диагностикой.

## Дополнительные инструменты и загрузки

Основной архив включает в себя исходный код и лицензионные уведомления.

[MicLab](../../lab/GUIDE.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases) · [Windows CI](../../.github/workflows/windows.yml) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues/3)

## Благодарности и лицензии

[scrcpy](https://github.com/Genymobile/scrcpy) · [RNNoise](https://github.com/xiph/rnnoise) · [TabletMonitor](https://github.com/hpixsel/TabletMonitor) · [AudioShare](https://github.com/ysbing/AudioShare)

[Apache 2.0](../../LICENSE) · [Third-party licenses](../../THIRD_PARTY.md)

## Поддержать проект

Поддержка добровольна. Все функции бесплатны.

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · Открыть в браузере ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
