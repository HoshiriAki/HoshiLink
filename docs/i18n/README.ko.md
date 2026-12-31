# HoshiLink

[简体中文](../../README.md) · [繁體中文](../../docs/i18n/README.zh-TW.md) · [English](../../README.en.md) · [日本語](../../docs/i18n/README.ja.md) · **한국어** · [Français](../../docs/i18n/README.fr.md) · [Deutsch](../../docs/i18n/README.de.md) · [Español](../../docs/i18n/README.es.md) · [Português (Brasil)](../../docs/i18n/README.pt-BR.md) · [Italiano](../../docs/i18n/README.it.md) · [Русский](../../docs/i18n/README.ru.md) · [Polski](../../docs/i18n/README.pl.md) · [Türkçe](../../docs/i18n/README.tr.md) · [Bahasa Indonesia](../../docs/i18n/README.id.md) · [Tiếng Việt](../../docs/i18n/README.vi.md) · [ไทย](../../docs/i18n/README.th.md)

Android 스마트폰이나 태블릿을 USB로 연결해 Windows PC의 마이크, 카메라 또는 스피커로 사용할 수 있습니다.

**[↓ 다운로드 · Windows 11 x64 · A04.4](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/HoshiLink-0.4.4-a04.4-win-x64.zip)** · [SHA-256](https://github.com/HoshiriAki/HoshiLink/releases/download/v0.4.4-a04.4/SHA256SUMS.txt) · [GitHub Issues](https://github.com/HoshiriAki/HoshiLink/issues)

> 이 미리 보기 버전은 중국어 간체 UI를 사용합니다. Android에 APK를 설치할 필요가 없습니다.

## 시작하기

1. 트레이에서 이전 버전을 종료하고 새 폴더에 ZIP 파일의 압축을 풉니다. Android에서 USB 디버깅을 켜고 데이터 케이블을 연결합니다. 신뢰하는 PC만 승인하세요.
2. `HoshiLink.exe` → 기기를 선택하고 일반 마이크와 33 ms 버퍼를 설정합니다. 헤드폰으로 먼저 확인한 다음 마이크를 끄고 출력 장치를 선택한 뒤 다시 켭니다.
3. 게임이나 음성 채팅 응용 프로그램에서 동일한 녹음 장치를 선택하십시오.

| HoshiLink · 출력 대상 | 게임에서 선택할 입력 장치 |
| --- | --- |
| Steam | Steam Streaming Microphone |
| [VB-CABLE](https://vb-audio.com/Cable/) | CABLE Output |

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
