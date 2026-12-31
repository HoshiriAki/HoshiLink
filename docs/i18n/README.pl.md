# HoshiLink · W11

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · [한국어](../../docs/i18n/README.ko.md) · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · **Polski** · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Użyj swojego mikrofonu, kamery i głośnika z systemem Android w systemie Windows za pośrednictwem USB lub Wi-Fi.

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [Przewodnik](../../docs/guides/pl.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

Zamknij poprzednią wersję w zasobniku. Zainstaluj MSI dla swojego konta lub rozpakuj całe archiwum ZIP i uruchom HoshiLink.exe. Sterowniki instaluje się osobno.

## Urządzenia i przegląd · USB / Wi-Fi

Odblokuj Androida i sprawdź odcisk klucza debugowania USB. W razie potrzeby ponów prośbę. Od Androida 11 zeskanuj kod QR w tej samej zaufanej sieci lokalnej. Po ponownym włączeniu debugowania bezprzewodowego mDNS może wykryć nowy adres IP i port.

**Dodaj urządzenie Wi-Fi → Sparuj kodem QR → Pokaż kod QR** · Ponów autoryzację USB

Po wyborze urządzenia wyszukiwanie zostaje wstrzymane. Przy ponownym łączeniu pierwszeństwo ma ostatnie urządzenie.

## Mikrofon + Kamera + Głośnik

1. **Mikrofon** · Sprawdź poziom, zatrzymaj nagrywanie i wybierz Steam lub VB-CABLE. W grze ustaw odpowiednie wejście.
2. **Kamera** · Wyszukaj obiektywy i wypróbuj 1280 × 720 przy 30 fps. Uruchom raz Drivers/01-Register.cmd jako administrator i wybierz scrcpy MF 5.2 w OBS.
3. **Głośnik** · Zmniejsz głośność. Wyjście tylko zdalne tymczasowo wycisza komputer. Aby używać trzech strumieni, wyłącz lokalny odsłuch i użyj wirtualnego mikrofonu.

## Usuwanie echa · WebRTC AEC3

Dla muzyki z komputera użyj tego samego połączenia w obu kierunkach. Wypróbuj priorytet głosu z oryginalnym dźwiękiem i sprawdź synchronizację AEC3. Muzyka odtwarzana na Androidzie nie daje sygnału odniesienia.

- **AAudio / AudioRecord** → Automatycznie / PC · WebRTC AEC3 / PC · ♫ Priorytet głosu (AEC3) + Oryginalny dźwięk
- **AudioRecord** → Android
- **WAV** · Surowe nagrywanie pomija anulowanie echo.

## Ustawienia · WinUI 3

- Wygląd → Język interfejsu · Zakończ działanie aplikacji i otwórz ją ponownie, aby zmienić język.
- Motyw · Tło okna · Ikona w zasobniku · SVG / DPI · Przejścia stron
- Rozpocząć i zamknąć → Podczas zamykania okna → Zawsze pytaj / Zminimalizuj do zasobnika / Zakończ
- Ustawienia zaawansowane → Pokaż prowadnice układu · Czas trwania nowego kodu QR
- Urządzenia i monitorowanie → Przedział odświeżania przeglądów

Przywróć okno z zasobnika. Po rozłączeniu pierwszeństwo ma ostatnie urządzenie. Wznów zatrzymane sesje ręcznie.

## Diagnostyka i narzędzia

Monitorowanie → Mic.Aec / Clock / Power · Diagnostyka systemu Android → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

[W09](../../packaging/W09.md) · [W10](../../packaging/W10.md) · [W11](../../packaging/W11.md) · [MicLab](../../lab/GUIDE.md) · [CI](../../.github/workflows/windows.yml)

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
