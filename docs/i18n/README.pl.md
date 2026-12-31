# HoshiLink

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · **Polski** · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Podłącz telefon lub tablet z Androidem przez USB i używaj go jako mikrofonu, kamery lub głośnika w systemie Windows.

**[↓ Pobierz · Windows 11 x64 · A04.4](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)** · [SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues)

> Ta wersja testowa ma interfejs w uproszczonym języku chińskim. Nie wymaga instalacji APK na Androidzie.

## Pierwsze kroki

1. Zamknij poprzednią wersję w zasobniku systemowym i rozpakuj ZIP do nowego folderu. Włącz debugowanie USB na Androidzie i podłącz kabel do transmisji danych. Zezwól na dostęp tylko zaufanemu komputerowi.
2. `HoshiLink.exe` → Wybierz urządzenie, standardowy mikrofon i bufor 33 ms. Sprawdź dźwięk w słuchawkach, zatrzymaj mikrofon, wybierz wyjście i włącz go ponownie.
3. Wybierz to samo urządzenie nagrywające w aplikacji gry lub rozmowy głosowej.

| HoshiLink · Wyjście | Wejście w grze |
| --- | --- |
| Steam | Steam Streaming Microphone |
| [VB-CABLE](https://vb-audio.com/Cable/) | CABLE Output |

## Profil głosu

| Profil głosu | RNNoise | Automatyczna głośność | dB |
| --- | :---: | :---: | ---: |
| Oryginalny dźwięk | — | — | 0 |
| Czat głosowy | ✓ | ✓ | 0 |
| Cicha transmisja | ✓ | — | +9 |
| RNNoise · Redukcja szumów | ✓ | — | 0 |

Sprawdzić różne założenia powtarzając to samo zdanie. Zmniejszyć przyrost, jeśli ogranicznik aktywuje się często.

## Kamera

Uruchom skrypt rejestracji jako administrator tylko raz. W przypadku 0.3.3 lub 0.3.4 najpierw wyrejestruj starą kamerę. Zachowaj rejestrację z 0.3.5.

- 0.3.3 / 0.3.4 → `Drivers/99-Unregister.cmd` → `Drivers/01-Register.cmd`
- Kamera → `Drivers/01-Register.cmd`

Uruchom aplikację bez uprawnień administratora, wyszukaj kamery, wybierz rozdzielczość i liczbę klatek. Sprawdź podgląd i wybierz poniższą kamerę.

**OBS / VTube Studio** → `scrcpy MF 5.2`

## Głośnik

Zmniejsz głośność i wybierz urządzenie odtwarzania w systemie Windows. Wyjście tylko na Androidzie tymczasowo wycisza komputer.

## Rozwiązywanie problemów

- **48 kHz** · Sprawdź, czy oba końce wirtualnego kabla audio używają dźwięku stereo z taką samą częstotliwością próbkowania.
- **AAudio · Android 12+ ARM64** · W przypadku przerw po wyłączeniu ekranu należy zastosować eksperymentalną metodę zapisu.
- **33 ms** · Docelowy poziom bufora nie mierzy całkowitego opóźnienia.
- Usuwanie identyfikatorów urządzeń, lokalnych ścieżek, nagrań i wideo przed udostępnianiem diagnostyki.

## Opcjonalne narzędzia i pobieranie

Główne archiwum zawiera kod źródłowy i ogłoszenia licencyjne.

[MicLab](../../lab/GUIDE.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases) · [Windows CI](../../.github/workflows/windows.yml) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues/3)

## Podziękowania i licencje

[scrcpy](https://github.com/Genymobile/scrcpy) · [RNNoise](https://github.com/xiph/rnnoise) · [TabletMonitor](https://github.com/hpixsel/TabletMonitor) · [AudioShare](https://github.com/ysbing/AudioShare)

[Apache 2.0](../../LICENSE) · [Third-party licenses](../../THIRD_PARTY.md)

## Wesprzyj projekt

Wsparcie jest dobrowolne. Wszystkie funkcje są bezpłatne.

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · Otwórz w przeglądarce ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
