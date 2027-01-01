# HoshiLink · W12

Windows 11 x64

USB 또는 Wi-Fi를 통해 Windows에서 Android 마이크, 카메라 및 스피커를 사용하십시오.

MSI · `%ProgramFiles%\HoshiLink` / ZIP · `HoshiLink.exe`

이전 버전을 종료하고 기존 사용자별 MSI를 제거하세요. 시스템 전체에 MSI를 설치하거나 ZIP을 모두 풀고 HoshiLink.exe를 실행하세요. 가상 오디오 드라이버는 별도로 설치합니다.

**MSI** · 카메라 → 가상 카메라 등록 / 가상 카메라 제거 · **ZIP** · `Drivers/01-Register.cmd` / `Drivers/99-Unregister.cmd`

**HoshiLink Microphone · WaveRT** — 격리된 환경에서만 테스트하세요. MSI 및 ZIP에는 서명되지 않은 드라이버가 포함되지 않습니다. 평소에는 Steam 또는 VB-CABLE을 사용하세요.

## 기기 및 개요 · USB / Wi-Fi

Android 잠금을 풀고 USB 디버깅 키 지문을 확인하세요. 창이 뜨지 않으면 인증을 다시 시도하세요. Android 11 이상에서는 신뢰할 수 있는 같은 LAN에서 QR 코드를 스캔하세요. 무선 디버깅을 다시 켜면 mDNS로 변경된 IP와 포트를 찾을 수 있습니다.

**무선 기기 추가 → QR 코드로 페어링 → 페어링 QR 코드 표시** · USB 승인 다시 시도

기기를 선택하면 검색이 중지됩니다. 다시 연결할 때는 마지막 기기를 우선합니다.

## 마이크 + 카메라 + 스피커

1. **마이크** · 입력 레벨을 확인한 뒤 녹음을 멈추고 Steam 또는 VB-CABLE을 선택하세요. 게임에서 해당 녹음 장치를 지정하세요.
2. **카메라** · 카메라 → 가상 카메라 등록 (UAC) → OBS / VTube Studio → scrcpy MF 5.2 · 1280 × 720 / 30 fps
3. **스피커** · 먼저 볼륨을 낮추세요. 원격 전용 출력은 PC 소리를 일시적으로 끕니다. 세 채널을 함께 쓰려면 로컬 모니터링을 끄고 가상 마이크를 사용하세요.

## 에코 제거 · WebRTC AEC3

PC 음악을 재생할 때는 같은 연결에서 스피커와 마이크를 켜세요. 음성 우선과 원음을 선택하고 AEC3 시간 동기화를 확인하세요. Android에서 직접 재생한 음악에는 참조 신호가 없습니다.

- **AAudio / AudioRecord** → 자동 / PC · WebRTC AEC3 / PC · ♫ 음성 우선 (AEC3) + 원음
- **AudioRecord** → Android
- **WAV** · echo 취소를 우회합니다.

## 설정 · WinUI 3

- 모양 → 표시 언어 · 앱을 완전히 종료한 후 다시 열면 언어가 변경됩니다.
- 앱 테마 · 창 배경 · 트레이 아이콘 · SVG / DPI · 페이지 전환
- 영업 및 종료 → 창문을 닫을 때 → 항상 묻기 / 트레이로 최소화 / 종료
- 고급 설정 → 본문 바로가기 · 새로운 QR 코드 수명
- 장치 및 모니터링 → 개요 새로 고침 간격

트레이에서 창을 복원하세요. 연결이 끊기면 마지막 기기를 먼저 찾습니다. 중지된 세션은 직접 다시 시작하세요.

## 진단 및 도구

실시간 모니터링 → Mic.Aec / Clock / Power · Android 진단 → `Dependencies/LinkHost.exe android` · `HoshiLink.android.v1`

### 연결 방법

- Android 11+ · 무선 디버깅에서 QR 코드로 페어링을 선택하세요. 본인 기기로만 스캔하세요.
- 페어링 대화 상자에서 표시된 주소와 코드를 입력합니다.
- 무선 디버깅 기본 화면의 IP와 포트를 사용하세요. 페어링 창의 포트는 페어링 전용입니다.
- 네트워크의 mDNS 지원 여부를 확인하거나 6자리 코드로 페어링하세요.

### 마이크

| 마이크 | Windows |
| --- | --- |
| Steam | Steam Streaming Microphone |
| VB-CABLE | CABLE Output |

48 kHz · PCM16 · 33 ms · AAudio (Android 12+ ARM64)

### 고급 설정

간격이 짧으면 CPU 사용량과 전력 소모가 늘고 길면 표시와 음량 조절이 늦어집니다. 켜면 저장된 값이 적용되며 끄거나 다시 시작하면 기본값으로 돌아갑니다.

표시를 끄십시오 / Restore 전시 · 화면이 꺼져도 잠기지 않으며 터치가 가능합니다. 기기 곁에 계세요.

### 앱 정보 → 프로젝트 후원

WeChat Pay · Alipay · Ko-fi → 브라우저에서 열기 ↗
