# HoshiLink · W11

Windows 11 x64

Użyj swojego mikrofonu, kamery i głośnika z systemem Android w systemie Windows za pośrednictwem USB lub Wi-Fi.

MSI · %LOCALAPPDATA%\Programs\HoshiLink  /  ZIP · HoshiLink.exe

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

### Metoda połączenia

- Android 11+ · W opcjach debugowania bezprzewodowego wybierz parowanie kodem QR. Zeskanuj go tylko własnym urządzeniem.
- Wprowadź adres i kod pokazany w oknie parowania.
- Użyj adresu IP i portu z głównego ekranu debugowania bezprzewodowego. Port parowania służy tylko do parowania.
- Sprawdź obsługę mDNS w sieci lub użyj sześciocyfrowego kodu.

### Mikrofon

| Mikrofon | Windows |
| --- | --- |
| Steam | Steam Streaming Microphone |
| VB-CABLE | CABLE Output |

48 kHz · PCM16 · 33 ms · AAudio (Android 12+ ARM64)

### Ustawienia zaawansowane

Krótkie odstępy zwiększają obciążenie procesora i zużycie energii. Długie opóźniają odświeżanie i regulację głośności. Włączenie przywraca zapisane wartości. Wyłącz opcję lub uruchom aplikację ponownie, aby wrócić do ustawień domyślnych.

Wyłącz wyświetlacz / Przywróć wyświetlacz · Wygaszenie ekranu nie blokuje urządzenia. Dotyk nadal działa. Pozostań przy urządzeniu.

### O programie → Wesprzyj projekt

WeChat Pay · Alipay · Ko-fi → Otwórz w przeglądarce ↗
