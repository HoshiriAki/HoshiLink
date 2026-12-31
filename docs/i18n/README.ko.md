# HoshiLink · W11

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · **한국어** · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

USB 또는 Wi-Fi를 통해 Windows에서 Android 마이크, 카메라 및 스피커를 사용하십시오.

**[Windows 11 x64 · MSI / ZIP · GitHub Actions](https://github.com/HoshiriAki/HoshiLink/actions/workflows/windows.yml)** · [사용 가이드](../../docs/guides/ko.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases)

트레이에서 이전 버전을 종료하세요. MSI로 현재 사용자 계정에 설치하거나 ZIP을 모두 풀고 HoshiLink.exe를 실행하세요. 드라이버는 별도로 설치합니다.

## 기기 및 개요 · USB / Wi-Fi

Android 잠금을 풀고 USB 디버깅 키 지문을 확인하세요. 창이 뜨지 않으면 인증을 다시 시도하세요. Android 11 이상에서는 신뢰할 수 있는 같은 LAN에서 QR 코드를 스캔하세요. 무선 디버깅을 다시 켜면 mDNS로 변경된 IP와 포트를 찾을 수 있습니다.

**무선 기기 추가 → QR 코드로 페어링 → 페어링 QR 코드 표시** · USB 승인 다시 시도

기기를 선택하면 검색이 중지됩니다. 다시 연결할 때는 마지막 기기를 우선합니다.

## 마이크 + 카메라 + 스피커

1. **마이크** · 입력 레벨을 확인한 뒤 녹음을 멈추고 Steam 또는 VB-CABLE을 선택하세요. 게임에서 해당 녹음 장치를 지정하세요.
2. **카메라** · 렌즈를 검색하고 1280 × 720, 30 fps로 시작하세요. 처음에는 관리자 권한으로 Drivers/01-Register.cmd를 실행한 뒤 OBS에서 scrcpy MF 5.2를 선택하세요.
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

[W09](../../packaging/W09.md) · [W10](../../packaging/W10.md) · [W11](../../packaging/W11.md) · [MicLab](../../lab/GUIDE.md) · [CI](../../.github/workflows/windows.yml)

## 음성 프리셋

| 음성 프리셋 | RNNoise | 자동 음량 조절 | dB |
| --- | :---: | :---: | ---: |
| 원음 | — | — | 0 |
| 게임 음성 | ✓ | ✓ | 0 |
| 조용한 방송 | ✓ | — | +9 |
| RNNoise · 소음 억제 | ✓ | — | 0 |

동일한 문장을 반복해서 다른 presets를 시험하십시오. limiter가 자주 활성화되면 이득을 줄입니다.

## 카메라

처음 한 번만 관리자 권한으로 등록 스크립트를 실행하세요. 0.3.3 또는 0.3.4는 먼저 등록을 해제하고 0.3.5는 그대로 사용하세요.

- 0.3.3 / 0.3.4 → `Drivers/99-Unregister.cmd` → `Drivers/01-Register.cmd`
- 카메라 → `Drivers/01-Register.cmd`

앱은 일반 권한으로 실행합니다. 카메라를 검색하고 해상도와 프레임 속도를 선택한 다음 미리 보기를 확인하고 아래 장치를 선택하세요.

**OBS / VTube Studio** → `scrcpy MF 5.2`

## 스피커

음량을 낮춘 뒤 Windows 재생 장치를 선택하세요. 원격 출력만 사용하면 PC의 소리가 일시적으로 꺼집니다.

## 문제 해결

- **48 kHz** · 같은 샘플 속도에서 가상 오디오 케이블 사용 스테레오 사운드의 양쪽 끝을 확인합니다.
- **AAudio · Android 12+ ARM64** · 화면이 꺼질 때 중단을 위해 실험적인 기록 방법을 시도하십시오.
- **33 ms** · 버퍼 대상은 총 대기 시간을 측정하지 않습니다.
- 진단을 공유하기 전에 장치 식별자, 로컬 경로, 녹음 및 비디오를 제거하십시오.

## 옵션 도구 및 다운로드

주요 아카이브에는 소스 코드 및 라이센스 통지가 포함되어 있습니다.

[MicLab](../../lab/GUIDE.md) · [GitHub Releases](https://github.com/HoshiriAki/HoshiLink/releases) · [Windows CI](../../.github/workflows/windows.yml) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues/3)

## 크레딧 및 라이센스

[scrcpy](https://github.com/Genymobile/scrcpy) · [RNNoise](https://github.com/xiph/rnnoise) · [TabletMonitor](https://github.com/hpixsel/TabletMonitor) · [AudioShare](https://github.com/ysbing/AudioShare)

[Apache 2.0](../../LICENSE) · [Third-party licenses](../../THIRD_PARTY.md)

## 프로젝트 후원

후원은 선택 사항이며 모든 기능을 무료로 사용할 수 있습니다.

<table>
<tr><th>WeChat Pay</th><th>Alipay</th><th>Ko-fi</th></tr>
<tr><td align="center"><a href="../../assets/sponsor/wechat.png"><img src="../../assets/sponsor/wechat.png" alt="WeChat Pay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/alipay.png"><img src="../../assets/sponsor/alipay.png" alt="Alipay" width="180"></a></td><td align="center"><a href="../../assets/sponsor/kofi.png"><img src="../../assets/sponsor/kofi.png" alt="Ko-fi" width="180"></a></td></tr>
</table>

**[Ko-fi · 브라우저에서 열기 ↗](https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2)**
