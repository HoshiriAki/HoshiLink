# HoshiLink · W11

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · **Русский** · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Используйте свой Android-микрофон, камеру и динамик на Windows через USB или Wi-Fi.

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [Руководство](../../docs/guides/ru.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

Закройте предыдущую версию через системный трей. Установите MSI для текущего пользователя или полностью распакуйте ZIP и запустите HoshiLink.exe. Драйверы устанавливаются отдельно.

## Устройства и обзор · USB / Wi-Fi

Разблокируйте Android и проверьте отпечаток ключа отладки по USB. При необходимости повторите запрос. В Android 11 и новее отсканируйте QR-код в одной доверенной локальной сети. После повторного включения беспроводной отладки mDNS может найти новый IP и порт.

**Добавить устройство Wi-Fi → По QR-коду → Показать QR-код** · Повторить запрос USB

Поиск приостанавливается при выборе устройства. При повторном подключении приоритет имеет последнее устройство.

## Микрофон + Камера + Динамик

1. **Микрофон** · Проверьте уровень, остановите захват и выберите Steam или VB-CABLE. Укажите соответствующий вход в игре.
2. **Камера** · Найдите камеры и попробуйте 1280 × 720 при 30 fps. Один раз запустите Drivers/01-Register.cmd от имени администратора и выберите scrcpy MF 5.2 в OBS.
3. **Динамик** · Уменьшите громкость. Вывод только на Android временно отключает звук ПК. Для трёх одновременных потоков выключите локальное прослушивание и используйте виртуальный микрофон.

## Эхоподавление · WebRTC AEC3

Для музыки с ПК используйте одно соединение в обоих направлениях. Выберите приоритет голоса и исходный звук, проверьте синхронизацию AEC3. При воспроизведении на самом Android опорного сигнала нет.

- **AAudio / AudioRecord** → Авто / PC · WebRTC AEC3 / PC · ♫ Приоритет голоса (AEC3) + Исходный звук
- **AudioRecord** → Android
- **WAV** · Сырая запись обходит отмену эха.

## Настройки · WinUI 3

- Внешний вид → Язык интерфейса · Полностью закройте приложение и запустите его снова для смены языка.
- Тема · Оконный фон · Значок в трее · SVG / DPI · Переходы страниц
- Стартап и закрытие → При закрытии окна → Всегда спрашивать / Свернуть в трей / Выйти
- Дополнительно → Показать макет гидов · Срок службы QR-кода
- Устройства и мониторинг → Обзор интервала обновления

Восстановите окно из трея. После разрыва связи приоритет имеет последнее устройство. Запустите остановленные сеансы вручную.

## Диагностика и средства

Мониторинг → Mic.Aec / Clock / Power · Диагностика Android → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](../../packaging/W09.md) · [W10](../../packaging/W10.md) · [W11](../../packaging/W11.md) · [MicLab](../../lab/GUIDE.md) · [CI](../../.github/workflows/windows.yml)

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
